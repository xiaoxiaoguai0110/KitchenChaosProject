using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 极简联机调试控制面板。
/// 用于在开发阶段快速验证本机双开（ParrelSync / Build+Editor）或局域网 Host/Client 连接。
/// </summary>
public class NetworkTestUI : MonoBehaviour
{
    [SerializeField] private Button hostButton;
    [SerializeField] private Button clientButton;
    [SerializeField] private Button shutdownButton;
    [SerializeField] private TMP_InputField addressInputField;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private ushort defaultPort = 7777;

    private void Awake()
    {
        if (hostButton != null)
            hostButton.onClick.AddListener(HandleStartHost);
        if (clientButton != null)
            clientButton.onClick.AddListener(HandleStartClient);
        if (shutdownButton != null)
            shutdownButton.onClick.AddListener(HandleShutdown);
    }

    private void Update()
    {
        RefreshStatus();
    }

    private void HandleStartHost()
    {
        if (KitchenGameMultiplayer.Instance != null)
        {
            KitchenGameMultiplayer.Instance.StartHost("0.0.0.0", defaultPort);
        }
        else if (NetworkManager.Singleton != null)
        {
            GameModeSelection.Select(GameMode.OnlineMultiplayer);
            NetworkManager.Singleton.StartHost();
        }
    }

    private void HandleStartClient()
    {
        string address = addressInputField != null && !string.IsNullOrWhiteSpace(addressInputField.text)
            ? addressInputField.text.Trim()
            : "127.0.0.1";

        if (KitchenGameMultiplayer.Instance != null)
        {
            KitchenGameMultiplayer.Instance.StartClient(address, defaultPort);
        }
        else if (NetworkManager.Singleton != null)
        {
            GameModeSelection.Select(GameMode.OnlineMultiplayer);
            NetworkManager.Singleton.StartClient();
        }
    }

    private void HandleShutdown()
    {
        if (KitchenGameMultiplayer.Instance != null)
            KitchenGameMultiplayer.Instance.ShutdownSession();
        else if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            NetworkManager.Singleton.Shutdown();
    }

    private void RefreshStatus()
    {
        bool isOnline = KitchenGameMultiplayer.IsOnlineSession;
        if (hostButton != null)
            hostButton.interactable = !isOnline;
        if (clientButton != null)
            clientButton.interactable = !isOnline;
        if (shutdownButton != null)
            shutdownButton.interactable = isOnline;

        if (statusText == null)
            return;

        if (!isOnline)
        {
            statusText.text = "联机状态：未连接（单机/待机）";
            return;
        }

        if (NetworkManager.Singleton.IsClient && !NetworkManager.Singleton.IsHost
            && !NetworkManager.Singleton.IsConnectedClient)
        {
            statusText.text = "Connecting...";
            return;
        }

        string role = NetworkManager.Singleton.IsHost
            ? "Host（房主）"
            : NetworkManager.Singleton.IsServer ? "Server" : "Client（客户端）";

        if (NetworkManager.Singleton.IsServer)
        {
            int clientCount = NetworkManager.Singleton.ConnectedClientsIds.Count;
            statusText.text = $"联机状态：{role}｜在线人数：{clientCount}";
        }
        else
        {
            statusText.text = $"联机状态：{role}｜ClientId：{NetworkManager.Singleton.LocalClientId}";
        }
    }
}
