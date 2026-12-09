using System.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 联机会话与网络物品同步管理器（Host-Client 房主权威架构）。
/// 负责统一管理 Host/Client 启动、地址配置以及食材的网络生成、转移与销毁。
/// 当未启动网络会话时，所有检查均自动回退到单机/本地双人行为。
/// </summary>
public class KitchenGameMultiplayer : NetworkBehaviour
{
    public static KitchenGameMultiplayer Instance { get; private set; }

    [SerializeField] private KitchenObjectListSO kitchenObjectListSO;

    private static (bool IsHost, string Address, ushort Port, GameMode PreviousMode)? pendingSession;
    private bool restoreRunInBackground;
    private bool previousRunInBackground;
    private NetworkManager activeManager;
    private readonly NetworkVariable<bool> roomReady = new NetworkVariable<bool>(false);
    public bool RoomReady => IsSpawned && roomReady.Value;

    public void ReleaseRoomCountdown()
    {
        if (IsServer && IsSpawned)
            roomReady.Value = true;
    }

    /// <summary>当前是否处于已启动的 NGO 联机会话中。</summary>
    public static bool IsOnlineSession =>
        NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;

    /// <summary>当前是否拥有服务端权威（未联机时默认视为拥有本地权威）。</summary>
    public static bool IsServerOrOffline =>
        !IsOnlineSession || NetworkManager.Singleton.IsServer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        Instance = null;
        pendingSession = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (!pendingSession.HasValue)
            return;

        var request = pendingSession.Value;
        pendingSession = null;

        // 新厨房的 Awake 已完成：旧单机物品已卸载，预置本地玩家也已隐藏。
        NetworkManager manager = NetworkManager.Singleton;
        if (manager != null)
        {
            previousRunInBackground = Application.runInBackground;
            restoreRunInBackground = true;
            // 本机双开切换焦点时，后台窗口也要继续收发 NGO 消息。
            Application.runInBackground = true;
            ConfigureTransport(request.IsHost ? "127.0.0.1" : request.Address,
                request.Port, request.IsHost ? request.Address : null);

            activeManager = manager;
            manager.OnClientConnectedCallback += LogConnectedClient;
            if (request.IsHost ? manager.StartHost() : manager.StartClient())
                return;
        }

        Debug.LogError("KitchenGameMultiplayer: failed to start the network session.");
        GameModeSelection.Select(request.PreviousMode);
        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }

    private void LogConnectedClient(ulong clientId)
    {
        Debug.Log($"KitchenChaos NGO: {(activeManager.IsHost ? "Host" : "Client")} connected client {clientId}.");
    }

    public override void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (activeManager != null)
            activeManager.OnClientConnectedCallback -= LogConnectedClient;

        if (restoreRunInBackground)
            Application.runInBackground = previousRunInBackground;

        base.OnDestroy();
    }

    public void StartHost(string listenAddress = "0.0.0.0", ushort port = 7777)
    {
        RequestSession(true, listenAddress, port);
    }

    public void StartClient(string serverAddress = "127.0.0.1", ushort port = 7777)
    {
        string address = string.IsNullOrWhiteSpace(serverAddress) ? "127.0.0.1" : serverAddress.Trim();
        RequestSession(false, address, port);
    }

    private void RequestSession(bool isHost, string address, ushort port)
    {
        if (pendingSession.HasValue || IsOnlineSession)
            return;

        GameMode previousMode = GameModeSelection.Current;
        pendingSession = (isHost, address, port, previousMode);
        GameModeSelection.Select(GameMode.OnlineMultiplayer);
        // 不直接在单机厨房开 NGO，否则本地克隆可能被误登记为场景自带的网络对象。
        StartCoroutine(ReloadForSession(gameObject.scene.buildIndex));
    }

    private IEnumerator ReloadForSession(int sceneIndex)
    {
        // NGO 会把 NetworkManager 留在 DontDestroyOnLoad；先释放旧单例再载入新场景。
        if (NetworkManager.Singleton != null)
            Destroy(NetworkManager.Singleton.gameObject);
        yield return null;
        SceneManager.LoadScene(sceneIndex);
    }

    public void ShutdownSession()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();
    }

    private static void ConfigureTransport(string address, ushort port, string listenAddress = null)
    {
        UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        if (transport == null)
            return;

        if (!string.IsNullOrEmpty(listenAddress))
            transport.SetConnectionData(address, port, listenAddress);
        else
            transport.SetConnectionData(address, port);
    }

    public int GetKitchenObjectSOIndex(KitchenObjectSO kitchenObjectSO)
    {
        if (kitchenObjectListSO == null || kitchenObjectSO == null)
            return -1;

        return kitchenObjectListSO.kitchenObjectSOList.IndexOf(kitchenObjectSO);
    }

    public KitchenObjectSO GetKitchenObjectSOFromIndex(int index)
    {
        if (kitchenObjectListSO == null || index < 0 || index >= kitchenObjectListSO.kitchenObjectSOList.Count)
            return null;

        return kitchenObjectListSO.kitchenObjectSOList[index];
    }

    public void TakeIngredientFromContainer(ContainerCounter counter)
    {
        if (IsSpawned && counter != null && counter.IsSpawned)
            TakeIngredientFromContainerServerRpc(counter.NetworkObject);
    }

    [ServerRpc(RequireOwnership = false)]
    private void TakeIngredientFromContainerServerRpc(
        NetworkObjectReference counterReference,
        ServerRpcParams rpcParams = default)
    {
        // 食材由柜台配置决定，收件人由发起 RPC 的连接决定，不由客户端指定。
        if (!counterReference.TryGet(out NetworkObject counterNetObj, NetworkManager)
            || !counterNetObj.TryGetComponent(out ContainerCounter counter)
            || !NetworkManager.ConnectedClients.TryGetValue(rpcParams.Receive.SenderClientId, out NetworkClient client)
            || client.PlayerObject == null
            || !client.PlayerObject.TryGetComponent(out Player player)
            || !player.IsSpawned
            || GameManager.Instance == null
            || !GameManager.Instance.IsGameSimulationRunning()
            || !counter.CanInteract(player, out _))
        {
            return;
        }

        if (TrySpawnKitchenObject(counter.KitchenObjectSO, player))
            PlayContainerOpenClientRpc(counterReference);
    }

    [ClientRpc]
    private void PlayContainerOpenClientRpc(NetworkObjectReference counterReference)
    {
        if (counterReference.TryGet(out NetworkObject counterNetObj, NetworkManager)
            && counterNetObj.TryGetComponent(out ContainerCounter counter))
        {
            counter.PlayOpenVisual();
        }
    }

    public void SpawnKitchenObject(KitchenObjectSO kitchenObjectSO, KitchenObjectHolder targetHolder)
    {
        int index = GetKitchenObjectSOIndex(kitchenObjectSO);
        if (index < 0)
        {
            Debug.LogError($"KitchenGameMultiplayer: KitchenObjectListSO 中未注册食材 {kitchenObjectSO?.name}。");
            return;
        }

        if (targetHolder == null || targetHolder.NetworkObject == null)
        {
            Debug.LogError("KitchenGameMultiplayer: 目标容器缺少 NetworkObject，无法执行网络生成。");
            return;
        }

        SpawnKitchenObjectServerRpc(index, targetHolder.NetworkObject);
    }

    [ServerRpc(RequireOwnership = false)]
    private void SpawnKitchenObjectServerRpc(int kitchenObjectSOIndex, NetworkObjectReference holderReference)
    {
        if (holderReference.TryGet(out NetworkObject holderNetworkObject, NetworkManager)
            && holderNetworkObject.TryGetComponent(out KitchenObjectHolder holder))
        {
            TrySpawnKitchenObject(GetKitchenObjectSOFromIndex(kitchenObjectSOIndex), holder);
        }
    }

    private bool TrySpawnKitchenObject(KitchenObjectSO kitchenObjectSO, KitchenObjectHolder holder)
    {
        if (kitchenObjectSO == null || kitchenObjectSO.prefab == null
            || !holder.IsSpawned || holder.IsHaveKitchenObject())
            return false;

        GameObject spawnedGameObject = Instantiate(kitchenObjectSO.prefab);
        if (!spawnedGameObject.TryGetComponent(out NetworkObject spawnedNetworkObject)
            || !spawnedGameObject.TryGetComponent(out KitchenObject kitchenObject))
        {
            Debug.LogError($"KitchenGameMultiplayer: 食材预制体 {kitchenObjectSO.prefab.name} 缺少网络物品组件。");
            Destroy(spawnedGameObject);
            return false;
        }

        spawnedNetworkObject.Spawn(true);
        // 先更新房主持有状态，连点发来的下一次请求不能再生成一份。
        holder.AddKitchenObject(kitchenObject);
        BindKitchenObjectToHolderClientRpc(spawnedNetworkObject, holder.NetworkObject);
        return true;
    }

    public void TransferKitchenObject(KitchenObjectHolder sourceHolder, KitchenObjectHolder targetHolder)
    {
        if (sourceHolder == null || targetHolder == null
            || sourceHolder.NetworkObject == null || targetHolder.NetworkObject == null)
        {
            Debug.LogError("KitchenGameMultiplayer: 转移食材失败，容器缺少 NetworkObject。");
            return;
        }

        TransferKitchenObjectServerRpc(sourceHolder.NetworkObject, targetHolder.NetworkObject);
    }

    [ServerRpc(RequireOwnership = false)]
    private void TransferKitchenObjectServerRpc(
        NetworkObjectReference sourceReference,
        NetworkObjectReference targetReference)
    {
        if (!sourceReference.TryGet(out NetworkObject sourceNetObj)
            || !targetReference.TryGet(out NetworkObject targetNetObj))
        {
            return;
        }

        KitchenObjectHolder sourceHolder = sourceNetObj.GetComponent<KitchenObjectHolder>();
        KitchenObjectHolder targetHolder = targetNetObj.GetComponent<KitchenObjectHolder>();
        if (sourceHolder == null || targetHolder == null)
            return;

        KitchenObject kitchenObject = sourceHolder.GetKitchenObject();
        if (kitchenObject == null || targetHolder.IsHaveKitchenObject() || kitchenObject.NetworkObject == null)
            return;

        ClearHolderClientRpc(sourceReference);
        BindKitchenObjectToHolderClientRpc(kitchenObject.NetworkObject, targetReference);
    }

    public void DestroyKitchenObject(KitchenObjectHolder holder)
    {
        if (holder == null || holder.NetworkObject == null)
            return;

        DestroyKitchenObjectServerRpc(holder.NetworkObject);
    }

    [ServerRpc(RequireOwnership = false)]
    private void DestroyKitchenObjectServerRpc(NetworkObjectReference holderReference)
    {
        if (!holderReference.TryGet(out NetworkObject holderNetObj))
            return;

        KitchenObjectHolder holder = holderNetObj.GetComponent<KitchenObjectHolder>();
        if (holder == null)
            return;

        KitchenObject kitchenObject = holder.GetKitchenObject();
        if (kitchenObject == null)
            return;

        ClearHolderClientRpc(holderReference);

        if (kitchenObject.NetworkObject != null && kitchenObject.NetworkObject.IsSpawned)
            kitchenObject.NetworkObject.Despawn(true);
        else
            Destroy(kitchenObject.gameObject);
    }

    [ClientRpc]
    private void BindKitchenObjectToHolderClientRpc(
        NetworkObjectReference kitchenObjectReference,
        NetworkObjectReference holderReference)
    {
        if (!kitchenObjectReference.TryGet(out NetworkObject kitchenNetObj)
            || !holderReference.TryGet(out NetworkObject holderNetObj))
        {
            return;
        }

        KitchenObject kitchenObject = kitchenNetObj.GetComponent<KitchenObject>();
        KitchenObjectHolder holder = holderNetObj.GetComponent<KitchenObjectHolder>();
        if (kitchenObject == null || holder == null || holder.GetKitchenObject() == kitchenObject)
            return;

        holder.AddKitchenObject(kitchenObject);
    }

    [ClientRpc]
    private void ClearHolderClientRpc(NetworkObjectReference holderReference)
    {
        if (!holderReference.TryGet(out NetworkObject holderNetObj))
            return;

        KitchenObjectHolder holder = holderNetObj.GetComponent<KitchenObjectHolder>();
        holder?.ClearKitchenObject();
    }
}
