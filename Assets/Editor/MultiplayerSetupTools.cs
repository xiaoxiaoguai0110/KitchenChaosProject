using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// NGO 联机 Stage 1 一键配置工具。
/// 打开 2-GameScene 后执行菜单命令，即可自动完成 KitchenObjectListSO、预制体 NetworkObject、
/// NetworkPlayer 预制体、NetworkManager、KitchenGameMultiplayer 及测试 UI 的装配。
/// </summary>
public static class MultiplayerSetupTools
{
    private const string KitchenObjectSoFolder = "Assets/Scenes/ScriptObjects/KitchenObjectSO";
    private const string KitchenObjectListAssetPath = "Assets/Scenes/ScriptObjects/KitchenObjectListSO.asset";
    private const string KitchenObjectPrefabsFolder = "Assets/Prefabs/KitchenObjects";
    private const string NetworkPlayerPrefabPath = "Assets/Prefabs/NetworkPlayer.prefab";
    private const string DefaultNetworkPrefabsPath = "Assets/Prefabs/DefaultNetworkPrefabs.asset";

    [MenuItem("Tools/KitchenChaos/Multiplayer/一键配置当前场景与预制体（Stage 1）")]
    public static void SetupStageOneMultiplayer()
    {
        KitchenObjectListSO listAsset = CreateOrUpdateKitchenObjectListAsset();
        List<GameObject> networkPrefabs = ConfigureKitchenObjectPrefabs();
        GameObject networkPlayerPrefab = CreateOrUpdateNetworkPlayerPrefab();

        ConfigureSceneCounters();
        ConfigureNetworkManager(networkPlayerPrefab, networkPrefabs);
        ConfigureMultiplayerManager(listAsset);
        CreateOrUpdateTestUI();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[MultiplayerSetup] Stage 1 联机配置完成！请按 Ctrl+S 保存当前场景，即可开始双开测试。");
    }

    [MenuItem("Tools/KitchenChaos/Multiplayer/仅刷新 KitchenObjectListSO 资产")]
    public static KitchenObjectListSO CreateOrUpdateKitchenObjectListAsset()
    {
        KitchenObjectListSO asset = AssetDatabase.LoadAssetAtPath<KitchenObjectListSO>(KitchenObjectListAssetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<KitchenObjectListSO>();
            AssetDatabase.CreateAsset(asset, KitchenObjectListAssetPath);
        }

        asset.kitchenObjectSOList.Clear();
        string[] guids = AssetDatabase.FindAssets("t:KitchenObjectSO", new[] { KitchenObjectSoFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            KitchenObjectSO item = AssetDatabase.LoadAssetAtPath<KitchenObjectSO>(path);
            if (item != null)
                asset.kitchenObjectSOList.Add(item);
        }

        EditorUtility.SetDirty(asset);
        Debug.Log($"[MultiplayerSetup] 已更新 {KitchenObjectListAssetPath}，共收录 {asset.kitchenObjectSOList.Count} 种食材。");
        return asset;
    }

    private static List<GameObject> ConfigureKitchenObjectPrefabs()
    {
        List<GameObject> configured = new List<GameObject>();
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { KitchenObjectPrefabsFolder });

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == "BaseKitchenObject")
                continue;

            GameObject prefabContents = PrefabUtility.LoadPrefabContents(path);
            bool modified = false;

            if (prefabContents.GetComponent<NetworkObject>() == null)
            {
                prefabContents.AddComponent<NetworkObject>();
                modified = true;
            }

            if (prefabContents.GetComponent<FollowTransform>() == null)
            {
                prefabContents.AddComponent<FollowTransform>();
                modified = true;
            }

            if (modified)
                PrefabUtility.SaveAsPrefabAsset(prefabContents, path);

            PrefabUtility.UnloadPrefabContents(prefabContents);

            GameObject savedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (savedPrefab != null)
                configured.Add(savedPrefab);
        }

        Debug.Log($"[MultiplayerSetup] 已为 {configured.Count} 个食材预制体配置 NetworkObject + FollowTransform。");
        return configured;
    }

    private static GameObject CreateOrUpdateNetworkPlayerPrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(NetworkPlayerPrefabPath);
        if (existing != null)
        {
            GameObject prefabContents = PrefabUtility.LoadPrefabContents(NetworkPlayerPrefabPath);
            EnsurePlayerNetworkComponents(prefabContents);
            PrefabUtility.SaveAsPrefabAsset(prefabContents, NetworkPlayerPrefabPath);
            PrefabUtility.UnloadPrefabContents(prefabContents);
            return AssetDatabase.LoadAssetAtPath<GameObject>(NetworkPlayerPrefabPath);
        }

        Player[] players = Object.FindObjectsOfType<Player>(true);
        Player sourcePlayer = null;
        foreach (Player candidate in players)
        {
            if (candidate.PlayerIndex == 0 && candidate.GetComponent<AIPlayer>() == null)
            {
                sourcePlayer = candidate;
                break;
            }
        }

        if (sourcePlayer == null && players.Length > 0)
            sourcePlayer = players[0];

        if (sourcePlayer == null)
        {
            Debug.LogWarning("[MultiplayerSetup] 当前场景未找到 Player 对象，请打开 2-GameScene.unity 后再执行一键配置。");
            return null;
        }

        GameObject clone = Object.Instantiate(sourcePlayer.gameObject);
        clone.name = "NetworkPlayer";
        clone.SetActive(true);
        EnsurePlayerNetworkComponents(clone);

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(clone, NetworkPlayerPrefabPath);
        Object.DestroyImmediate(clone);

        Debug.Log($"[MultiplayerSetup] 已生成联机玩家预制体：{NetworkPlayerPrefabPath}");
        return savedPrefab;
    }

    private static void EnsurePlayerNetworkComponents(GameObject playerObject)
    {
        AIPlayer ai = playerObject.GetComponent<AIPlayer>();
        if (ai != null)
            Object.DestroyImmediate(ai);

        if (playerObject.GetComponent<NetworkObject>() == null)
            playerObject.AddComponent<NetworkObject>();

        if (playerObject.GetComponent<ClientNetworkTransform>() == null)
            playerObject.AddComponent<ClientNetworkTransform>();
    }

    private static void ConfigureSceneCounters()
    {
        BaseCounter[] counters = Object.FindObjectsOfType<BaseCounter>(true);
        int addedCount = 0;
        foreach (BaseCounter counter in counters)
        {
            if (counter.GetComponent<NetworkObject>() == null)
            {
                counter.gameObject.AddComponent<NetworkObject>();
                addedCount++;
            }
        }

        if (addedCount > 0)
            Debug.Log($"[MultiplayerSetup] 已为场景中的 {addedCount} 个柜台添加 NetworkObject。");
    }

    private static void ConfigureNetworkManager(GameObject playerPrefab, List<GameObject> kitchenObjectPrefabs)
    {
        NetworkManager networkManager = Object.FindObjectOfType<NetworkManager>(true);
        if (networkManager == null)
        {
            GameObject go = new GameObject("NetworkManager");
            networkManager = go.AddComponent<NetworkManager>();
        }

        UnityTransport transport = networkManager.GetComponent<UnityTransport>();
        if (transport == null)
            transport = networkManager.gameObject.AddComponent<UnityTransport>();

        networkManager.NetworkConfig ??= new NetworkConfig();
        networkManager.NetworkConfig.NetworkTransport = transport;
        if (playerPrefab != null)
            networkManager.NetworkConfig.PlayerPrefab = playerPrefab;

        NetworkPrefabsList prefabsList = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(DefaultNetworkPrefabsPath);
        if (prefabsList == null)
        {
            prefabsList = ScriptableObject.CreateInstance<NetworkPrefabsList>();
            AssetDatabase.CreateAsset(prefabsList, DefaultNetworkPrefabsPath);
        }

        if (playerPrefab != null && !prefabsList.Contains(playerPrefab))
            prefabsList.Add(new NetworkPrefab { Prefab = playerPrefab });

        foreach (GameObject prefab in kitchenObjectPrefabs)
        {
            if (prefab != null && !prefabsList.Contains(prefab))
                prefabsList.Add(new NetworkPrefab { Prefab = prefab });
        }

        EditorUtility.SetDirty(prefabsList);

        networkManager.NetworkConfig.Prefabs.NetworkPrefabsLists.Clear();
        networkManager.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(prefabsList);
        EditorUtility.SetDirty(networkManager);
    }

    private static void ConfigureMultiplayerManager(KitchenObjectListSO listAsset)
    {
        KitchenGameMultiplayer manager = Object.FindObjectOfType<KitchenGameMultiplayer>(true);
        if (manager == null)
        {
            GameObject go = new GameObject("KitchenGameMultiplayer");
            go.AddComponent<NetworkObject>();
            manager = go.AddComponent<KitchenGameMultiplayer>();
        }
        else if (manager.GetComponent<NetworkObject>() == null)
        {
            manager.gameObject.AddComponent<NetworkObject>();
        }

        SerializedObject so = new SerializedObject(manager);
        so.FindProperty("kitchenObjectListSO").objectReferenceValue = listAsset;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(manager);
    }

    private static void CreateOrUpdateTestUI()
    {
        if (Object.FindObjectOfType<NetworkTestUI>(true) != null)
            return;

        GameObject canvasObj = new GameObject("NetworkTestCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(canvasObj.transform, false);
        Image panelImg = panel.AddComponent<Image>();
        panelImg.color = new Color(0.08f, 0.1f, 0.14f, 0.85f);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 1f);
        panelRect.anchorMax = new Vector2(0f, 1f);
        panelRect.pivot = new Vector2(0f, 1f);
        panelRect.anchoredPosition = new Vector2(20f, -20f);
        panelRect.sizeDelta = new Vector2(360f, 150f);

        TextMeshProUGUI statusText = CreateLabel(panel.transform, "StatusText", "联机状态：未连接", new Vector2(16, -14), new Vector2(328, 30));
        Button hostBtn = CreateButton(panel.transform, "HostButton", "启动 Host", new Vector2(16, -54), new Vector2(102, 36));
        Button clientBtn = CreateButton(panel.transform, "ClientButton", "加入 Client", new Vector2(129, -54), new Vector2(102, 36));
        Button shutdownBtn = CreateButton(panel.transform, "ShutdownButton", "断开连接", new Vector2(242, -54), new Vector2(102, 36));

        NetworkTestUI testUI = panel.AddComponent<NetworkTestUI>();
        SerializedObject so = new SerializedObject(testUI);
        so.FindProperty("hostButton").objectReferenceValue = hostBtn;
        so.FindProperty("clientButton").objectReferenceValue = clientBtn;
        so.FindProperty("shutdownButton").objectReferenceValue = shutdownBtn;
        so.FindProperty("statusText").objectReferenceValue = statusText;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static TextMeshProUGUI CreateLabel(Transform parent, string name, string text, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = 18;
        label.color = Color.white;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        return label;
    }

    private static Button CreateButton(Transform parent, string name, string text, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.color = new Color(0.2f, 0.45f, 0.78f, 1f);
        Button button = go.AddComponent<Button>();

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(go.transform, false);
        TextMeshProUGUI label = txtObj.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = 16;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        RectTransform txtRect = txtObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.offsetMin = Vector2.zero;
        txtRect.offsetMax = Vector2.zero;

        return button;
    }
}
