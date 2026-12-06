using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

/// <summary>
/// 联机会话与网络物品同步管理器（Host-Client 房主权威架构）。
/// 负责统一管理 Host/Client 启动、地址配置以及食材的网络生成、转移与销毁。
/// 当未启动网络会话时，所有检查均自动回退到单机/本地双人行为。
/// </summary>
public class KitchenGameMultiplayer : NetworkBehaviour
{
    public static KitchenGameMultiplayer Instance { get; private set; }

    [SerializeField] private KitchenObjectListSO kitchenObjectListSO;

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

    public override void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        base.OnDestroy();
    }

    public void StartHost(string listenAddress = "0.0.0.0", ushort port = 7777)
    {
        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("KitchenGameMultiplayer: 场景中缺少 NetworkManager。");
            return;
        }

        ConfigureTransport("127.0.0.1", port, listenAddress);
        GameModeSelection.Select(GameMode.OnlineMultiplayer);
        NetworkManager.Singleton.StartHost();
    }

    public void StartClient(string serverAddress = "127.0.0.1", ushort port = 7777)
    {
        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("KitchenGameMultiplayer: 场景中缺少 NetworkManager。");
            return;
        }

        ConfigureTransport(string.IsNullOrWhiteSpace(serverAddress) ? "127.0.0.1" : serverAddress.Trim(), port);
        GameModeSelection.Select(GameMode.OnlineMultiplayer);
        NetworkManager.Singleton.StartClient();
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
        KitchenObjectSO kitchenObjectSO = GetKitchenObjectSOFromIndex(kitchenObjectSOIndex);
        if (kitchenObjectSO == null || kitchenObjectSO.prefab == null)
            return;

        if (!holderReference.TryGet(out NetworkObject holderNetworkObject))
            return;

        KitchenObjectHolder holder = holderNetworkObject.GetComponent<KitchenObjectHolder>();
        if (holder == null || holder.IsHaveKitchenObject())
            return;

        GameObject spawnedGameObject = Instantiate(kitchenObjectSO.prefab);
        NetworkObject spawnedNetworkObject = spawnedGameObject.GetComponent<NetworkObject>();
        if (spawnedNetworkObject == null)
        {
            Debug.LogError($"KitchenGameMultiplayer: 食材预制体 {kitchenObjectSO.prefab.name} 缺少 NetworkObject 组件。");
            Destroy(spawnedGameObject);
            return;
        }

        spawnedNetworkObject.Spawn(true);
        BindKitchenObjectToHolderClientRpc(spawnedNetworkObject, holderReference);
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
        if (kitchenObject == null || holder == null)
            return;

        kitchenObject.AttachToHolder(holder);
        holder.SetKitchenObjectLocal(kitchenObject);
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
