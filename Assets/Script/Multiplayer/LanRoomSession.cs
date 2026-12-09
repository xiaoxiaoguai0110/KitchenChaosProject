using System;
using System.Collections;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class LanRoomSession : MonoBehaviour
{
    private const string KitchenScene = "2-GameScene";
    private const ushort Port = 7777;
    public static LanRoomSession Current { get; private set; }
    public string Code { get; private set; }
    public string Status { get; private set; }
    public bool IsWaiting { get; private set; }
    public bool IsHostRoom { get; private set; }

    private NetworkManager manager;
    private byte[] ticket;
    private ulong? guest;
    private bool guestSynchronized, loading, enteredKitchen, leaving;
    private float deadline;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => Current = null;

    public static bool StartRoom(bool host, bool localOnly, string input, out string error)
    {
        error = null;
        if (Current != null || NetworkManager.Singleton != null)
        {
            error = "上一场会话尚未退出，请稍后重试。";
            return false;
        }

        IPAddress address;
        byte[] roomTicket;
        if (host)
        {
            address = localOnly ? IPAddress.Loopback : FindLanAddress();
            if (address == null)
            {
                error = "没有找到局域网 IPv4，可切换为本机双开。";
                return false;
            }
            roomTicket = new byte[4];
            using (var random = RandomNumberGenerator.Create())
                random.GetBytes(roomTicket);
        }
        else if (!TryReadCode(input, out address, out roomTicket))
        {
            error = "房间码无效，请粘贴房主提供的完整房间码。";
            return false;
        }

        var prefab = Resources.Load<GameObject>("KitchenLobbyNetwork");
        if (prefab == null)
        {
            error = "房间配置没有加载。";
            return false;
        }

        var root = Instantiate(prefab);
        var session = root.AddComponent<LanRoomSession>();
        Current = session;
        if (session.Open(host, address, roomTicket))
            return true;

        session.Leave(false);
        error = host ? "房间创建失败，请确认没有其他游戏窗口占用端口。" : "连接未能启动。";
        return false;
    }

    private bool Open(bool host, IPAddress address, byte[] secret)
    {
        manager = GetComponent<NetworkManager>();
        var transport = GetComponent<UnityTransport>();
        if (manager == null || transport == null)
            return false;

        IsHostRoom = host;
        ticket = secret;
        Code = Encode(address, secret);
        Status = host ? "等待另一位玩家加入  1 / 2" : "正在连接房主…";
        IsWaiting = true;
        deadline = Time.realtimeSinceStartup + 15f;

        manager.NetworkConfig.ConnectionApproval = true;
        manager.NetworkConfig.ConnectionData = secret;
        if (host)
            manager.ConnectionApprovalCallback = Approve;
        manager.OnClientDisconnectCallback += OnDisconnected;
        // 房间码包含直连地址和随机票据；它不是公网中继或账号密码。
        transport.SetConnectionData(address.ToString(), Port, host ? address.ToString() : null);
        GameModeSelection.Select(GameMode.OnlineMultiplayer);
        bool started = host ? manager.StartHost() : manager.StartClient();
        if (started && host)
        {
            manager.SceneManager.OnSynchronizeComplete += OnGuestSynchronized;
            manager.SceneManager.OnSceneEvent += OnSceneEvent;
        }
        return started;
    }

    private void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        // 大厅不生成角色。只预留一个访客名额，等场景加载完毕再生成两名玩家。
        bool isHost = request.ClientNetworkId == NetworkManager.ServerClientId;
        bool valid = request.Payload != null && request.Payload.SequenceEqual(ticket);
        bool available = !loading && !guest.HasValue;
        response.Approved = isHost || (valid && available);
        response.CreatePlayerObject = false;
        response.Pending = false;
        if (!response.Approved)
            response.Reason = valid ? "房间已满或已开局。" : "房间码不正确。";
        else if (!isHost)
            guest = request.ClientNetworkId;
    }

    private void Update()
    {
        if (leaving || !IsWaiting || manager == null)
            return;

        if (!IsHostRoom)
        {
            if (KitchenGameMultiplayer.Instance != null && KitchenGameMultiplayer.Instance.RoomReady)
                IsWaiting = false;
            else if (manager.IsConnectedClient)
                Status = "已加入  2 / 2，正在进入厨房…";
            else if (Time.realtimeSinceStartup > deadline && manager.IsListening)
                Fail("连接超时，请检查两台电脑是否在同一局域网。");
            return;
        }

        // 连接列表含房主本人；访客必须完成 NGO 的连接同步后才能启动场景加载。
        if (!loading && guestSynchronized && guest.HasValue && manager.ConnectedClients.ContainsKey(guest.Value))
        {
            loading = true;
            Status = "玩家已齐  2 / 2，正在加载厨房…";
            var result = manager.SceneManager.LoadScene(KitchenScene, LoadSceneMode.Single);
            if (result != SceneEventProgressStatus.Started)
                Fail("无法加载厨房：" + result);
        }
    }

    private void OnGuestSynchronized(ulong clientId)
    {
        if (guest.HasValue && clientId == guest.Value)
            guestSynchronized = true;
    }

    private void OnSceneEvent(SceneEvent sceneEvent)
    {
        if (leaving || !loading || enteredKitchen || sceneEvent.SceneName != KitchenScene
            || sceneEvent.SceneEventType != SceneEventType.LoadEventCompleted)
            return;

        if (!guest.HasValue || !manager.ConnectedClients.ContainsKey(guest.Value)
            || !sceneEvent.ClientsThatCompleted.Contains(NetworkManager.ServerClientId)
            || !sceneEvent.ClientsThatCompleted.Contains(guest.Value)
            || KitchenGameMultiplayer.Instance == null)
        {
            Fail("另一位玩家未完成场景加载。");
            return;
        }

        var ids = new[] { NetworkManager.ServerClientId, guest.Value };
        foreach (ulong id in ids)
        {
            var avatar = Instantiate(manager.NetworkConfig.PlayerPrefab);
            avatar.GetComponent<NetworkObject>().SpawnAsPlayerObject(id, true);
        }
        enteredKitchen = true;
        IsWaiting = false;
        KitchenGameMultiplayer.Instance.ReleaseRoomCountdown();
        Debug.Log("[KitchenRoom] Both players loaded; countdown released.");
    }

    private void OnDisconnected(ulong id)
    {
        if (leaving)
            return;
        if (!IsHostRoom)
        {
            if (id != manager.LocalClientId && manager.IsConnectedClient)
                return;
            string reason = manager.DisconnectReason;
            Fail(string.IsNullOrEmpty(reason) ? "未连上房主，或房主已退出。" : reason);
        }
        else if (guest.HasValue && id == guest.Value)
        {
            guest = null;
            guestSynchronized = false;
            if (loading)
                Fail("另一位玩家已退出。");
        }
    }

    private void Fail(string message)
    {
        Status = message;
        IsWaiting = false;
        if (SceneManager.GetActiveScene().name == KitchenScene || loading)
            Leave(true);
        else if (manager.IsListening)
            manager.Shutdown();
    }

    public void Leave(bool returnToMenu)
    {
        if (leaving)
            return;
        leaving = true;
        IsWaiting = false;
        if (manager != null && manager.IsListening)
            manager.Shutdown();
        GameModeSelection.Select(GameMode.SinglePlayer);
        StartCoroutine(FinishLeave(returnToMenu));
    }

    private IEnumerator FinishLeave(bool returnToMenu)
    {
        // 先让 NGO 处理关闭，再销毁常驻管理器；下一次建房使用新的配置和票据。
        yield return null;
        if (returnToMenu)
            Loader.Load(Loader.Scene.GameMenuScene);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (Current == this)
            Current = null;
    }

    private static string Encode(IPAddress address, byte[] secret)
    {
        string hex = BitConverter.ToString(address.GetAddressBytes().Concat(secret).ToArray()).Replace("-", "");
        return string.Join("-", Enumerable.Range(0, 4).Select(i => hex.Substring(4 * i, 4)));
    }

    private static bool TryReadCode(string input, out IPAddress address, out byte[] secret)
    {
        address = null;
        secret = null;
        string hex = new string((input ?? "").Where(c => c != '-' && !char.IsWhiteSpace(c)).ToArray());
        if (hex.Length != 16 || hex.Any(c => !Uri.IsHexDigit(c)))
            return false;

        byte[] bytes = Enumerable.Range(0, 8).Select(i => Convert.ToByte(hex.Substring(2 * i, 2), 16)).ToArray();
        if (!IsLocalAddress(bytes))
            return false;
        address = new IPAddress(bytes.Take(4).ToArray());
        secret = bytes.Skip(4).ToArray();
        return true;
    }

    private static bool IsLocalAddress(byte[] bytes) =>
        bytes[0] == 127 || bytes[0] == 10 || (bytes[0] == 192 && bytes[1] == 168)
        || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31);

    private static IPAddress FindLanAddress()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(x => x.OperationalStatus == OperationalStatus.Up && x.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .Select(x => x.GetIPProperties())
                .OrderByDescending(x => x.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork &&
                    !IPAddress.Any.Equals(g.Address)))
                .SelectMany(x => x.UnicastAddresses)
                .Select(x => x.Address)
                .FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(x) &&
                    IsLocalAddress(x.GetAddressBytes()));
        }
        catch (NetworkInformationException) { return null; }
    }
}
