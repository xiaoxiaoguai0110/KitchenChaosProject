using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// 温馨暖木烘焙风一键美术升级工具（地板 + 暖奶油墙面 + 午后暖光 + URP 后处理）。
/// 专为 Q 版白熊/棕熊厨房配色调优：地板明度卡在白熊与棕熊之间，确保双角色轮廓清晰。
/// </summary>
public static class CozyBakeryThemeTools
{
    private const string FloorTexFolder = "Assets/_Assets/Textures/Floor";
    private const string FloorAlbedoPath = FloorTexFolder + "/CozyWarmWood_Albedo.png";
    private const string FloorNormalPath = FloorTexFolder + "/CozyWarmWood_Normal.png";
    private const string WallAlbedoPath = FloorTexFolder + "/CozyCreamWall_Albedo.png";
    private const string FloorMatPath = "Assets/_Assets/Materials/Floor.mat";
    private const string WallMatPath = "Assets/_Assets/Materials/Wall.mat";
    private const string VolumeProfilePath = "Assets/Settings/CozyBakeryVolumeProfile.asset";

    private const string BakingRoomFolder = "Assets/_Assets/Environment/BakingRoom";
    private const string OrchardTexPath = BakingRoomFolder + "/OrchardBeyondGlass.png";
    private const string SunPatchTexPath = BakingRoomFolder + "/WindowSunPatch.png";
    private const string CozySkyboxMatPath = BakingRoomFolder + "/CozyHealingSkybox.mat";

    [MenuItem("Tools/KitchenChaos/Art/3. 一键治愈系背景精修（BakingRoom 通透暖阳+树影+地面柔影）")]
    public static void ApplyHealingBakingRoomUpgrade()
    {
        if (!Directory.Exists(Path.Combine(Directory.GetCurrentDirectory(), BakingRoomFolder)))
        {
            Debug.LogWarning($"[CozyBakeryTheme] 未找到 {BakingRoomFolder} 目录，请确认场景已导入 BakingRoom 资源。");
            return;
        }

        GenerateHealingOrchardWindowTexture();
        GenerateSoftWindowSunbeamTexture();
        AssetDatabase.Refresh();

        ConfigureBakingRoomTextureImporters();
        UpgradeBakingRoomMaterials();
        UpgradeWallsPrefabAndSceneShadows();
        ApplyHealingSunlightAndWarmSky();
        ApplyHealingPostProcessing();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[CozyBakeryTheme] 治愈系烘焙背景精修完成！请切换到 Game 视图查看效果（在 Scene 视图可收起右下角 AI Navigation 隐藏蓝色寻路网格），并按 Ctrl+S 保存场景。");
    }

    [MenuItem("Tools/KitchenChaos/Art/1. 一键应用温馨暖木烘焙风格（地板+墙面+光照）")]
    public static void ApplyCozyBakeryTheme()
    {
        EnsureFolderExists(FloorTexFolder);

        GenerateWarmWoodFloorTextures();
        GenerateCreamWallTexture();
        AssetDatabase.Refresh();

        ConfigureTextureImporters();
        ApplyFloorMaterial();
        ApplyWallMaterial();
        ApplyWarmLightingAndCamera();
        ApplyCozyPostProcessing();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[CozyBakeryTheme] 已应用温馨暖木烘焙风格！请按 Ctrl+S 保存当前场景，可在 Floor.mat 中微调 Tiling。");
    }

    [MenuItem("Tools/KitchenChaos/Art/2. 仅重新生成暖木地板与墙面贴图")]
    public static void RegenerateTexturesOnly()
    {
        EnsureFolderExists(FloorTexFolder);
        GenerateWarmWoodFloorTextures();
        GenerateCreamWallTexture();
        AssetDatabase.Refresh();
        ConfigureTextureImporters();
        ApplyFloorMaterial();
        ApplyWallMaterial();
        AssetDatabase.SaveAssets();
        Debug.Log("[CozyBakeryTheme] 已重新生成暖木地板与奶油墙面贴图。");
    }

    private static void EnsureFolderExists(string assetFolder)
    {
        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetFolder);
        if (!Directory.Exists(fullPath))
            Directory.CreateDirectory(fullPath);
    }

    /// <summary>
    /// 生成 1024x1024 无缝平铺的低饱和暖奶茶色哑光拼砖 Albedo 与柔和微圆角凹缝 Normal 贴图。
    /// 精准还原概念图右下角“柔和暖米砖 + 细腻磨砂手绘质感”，明度显著低于白熊、高于深棕熊。
    /// </summary>
    private static void GenerateWarmWoodFloorTextures()
    {
        const int size = 1024;
        const int tileRows = 6;
        const int tileCols = 4;

        Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Texture2D normal = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Color[] albedoPixels = new Color[size * size];
        Color[] normalPixels = new Color[size * size];

        // 低饱和暖奶茶/浅陶土主色（不发黄、不过曝，衬托奶油白熊与焦糖棕熊）
        Color tileLight = new Color(0.790f, 0.675f, 0.555f); // #C9AC8D
        Color tileDark = new Color(0.735f, 0.618f, 0.498f);  // #BB9E7F
        Color groutColor = new Color(0.585f, 0.475f, 0.375f);// #957960

        int rowHeight = size / tileRows;
        int colWidth = size / tileCols;

        for (int y = 0; y < size; y++)
        {
            int row = y / rowHeight;
            int localY = y % rowHeight;
            // 轻微错缝（半格错位），比死板正方网格更温馨自然
            int xOffset = (row % 2 == 1) ? (colWidth / 2) : 0;

            for (int x = 0; x < size; x++)
            {
                int shiftedX = (x + xOffset) % size;
                int col = shiftedX / colWidth;
                int localX = shiftedX % colWidth;

                // 每块砖自然柔和的色差
                float tileHash = Hash2D(row * 29 + col * 19, row * 11 + col * 7);
                Color baseColor = Color.Lerp(tileDark, tileLight, tileHash);

                // 细腻手绘磨砂肌理 + 极淡中心暖亮过渡（避免纯色塑料感）
                float u = (float)localX / colWidth;
                float v = (float)localY / rowHeight;
                float centerSoftGlow = Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI) * 0.024f;

                float softBrush =
                    Mathf.Sin(((float)x / size * 12f + tileHash * 6.28f) * Mathf.PI) *
                    Mathf.Cos(((float)y / size * 12f + tileHash * 3.14f) * Mathf.PI) * 0.008f;
                float fineGrain = (Hash2D(x / 3, y / 3) - 0.5f) * 0.018f;

                Color pixelColor = new Color(
                    Mathf.Clamp01(baseColor.r + centerSoftGlow + softBrush + fineGrain),
                    Mathf.Clamp01(baseColor.g + centerSoftGlow * 0.94f + softBrush + fineGrain * 0.95f),
                    Mathf.Clamp01(baseColor.b + centerSoftGlow * 0.88f + softBrush + fineGrain * 0.90f),
                    1f);

                // 柔和微圆角砖缝（宽约 5px，平缓过渡不生硬）
                int distEdgeY = Mathf.Min(localY, rowHeight - 1 - localY);
                int distEdgeX = Mathf.Min(localX, colWidth - 1 - localX);
                float seamY = 1f - Mathf.Clamp01(distEdgeY / 5.5f);
                float seamX = 1f - Mathf.Clamp01(distEdgeX / 5.5f);
                float seamFactor = Mathf.Max(seamY, seamX);
                seamFactor = seamFactor * seamFactor * 0.62f;

                pixelColor = Color.Lerp(pixelColor, groutColor, seamFactor);

                // 法线贴图：仅在砖缝边缘做柔和微圆角凹陷
                float nx = 0f;
                float ny = 0f;
                if (localY < 6)
                    ny = Mathf.Lerp(-0.42f, 0f, localY / 6f);
                else if (localY > rowHeight - 7)
                    ny = Mathf.Lerp(0f, 0.42f, (localY - (rowHeight - 7)) / 6f);

                if (localX < 6)
                    nx = Mathf.Lerp(-0.42f, 0f, localX / 6f);
                else if (localX > colWidth - 7)
                    nx = Mathf.Lerp(0f, 0.42f, (localX - (colWidth - 7)) / 6f);

                Vector3 n = new Vector3(nx, ny, 1f).normalized;
                Color normalColor = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);

                int idx = y * size + x;
                albedoPixels[idx] = pixelColor;
                normalPixels[idx] = normalColor;
            }
        }

        albedo.SetPixels(albedoPixels);
        albedo.Apply();
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), FloorAlbedoPath), albedo.EncodeToPNG());

        normal.SetPixels(normalPixels);
        normal.Apply();
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), FloorNormalPath), normal.EncodeToPNG());

        Object.DestroyImmediate(albedo);
        Object.DestroyImmediate(normal);
    }

    /// <summary>
    /// 生成 512x512 沉稳浅核桃暖咖墙面贴图，压住四周墙顶亮度，不抢中心小熊视线。
    /// </summary>
    private static void GenerateCreamWallTexture()
    {
        const int size = 512;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];

        Color wallTop = new Color(0.625f, 0.495f, 0.380f);    // #9F7E61 暖浅核桃木色
        Color wallBottom = new Color(0.535f, 0.410f, 0.305f); // #88694E 暖深木底部

        for (int y = 0; y < size; y++)
        {
            float v = (float)y / size;
            Color rowColor = Color.Lerp(wallBottom, wallTop, Mathf.SmoothStep(0.15f, 0.70f, v));

            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size;
                float panelWave = Mathf.Sin(u * Mathf.PI * 16f) * 0.009f;
                float microNoise = (Hash2D(x / 2, y / 2) - 0.5f) * 0.015f;

                pixels[y * size + x] = new Color(
                    Mathf.Clamp01(rowColor.r + panelWave + microNoise),
                    Mathf.Clamp01(rowColor.g + panelWave + microNoise),
                    Mathf.Clamp01(rowColor.b + panelWave * 0.85f + microNoise),
                    1f);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), WallAlbedoPath), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void ConfigureTextureImporters()
    {
        if (AssetImporter.GetAtPath(FloorAlbedoPath) is TextureImporter floorAlbedoImp)
        {
            floorAlbedoImp.textureType = TextureImporterType.Default;
            floorAlbedoImp.wrapMode = TextureWrapMode.Repeat;
            floorAlbedoImp.filterMode = FilterMode.Trilinear;
            floorAlbedoImp.anisoLevel = 4;
            floorAlbedoImp.SaveAndReimport();
        }

        if (AssetImporter.GetAtPath(FloorNormalPath) is TextureImporter floorNormalImp)
        {
            floorNormalImp.textureType = TextureImporterType.NormalMap;
            floorNormalImp.wrapMode = TextureWrapMode.Repeat;
            floorNormalImp.filterMode = FilterMode.Trilinear;
            floorNormalImp.anisoLevel = 4;
            floorNormalImp.SaveAndReimport();
        }

        if (AssetImporter.GetAtPath(WallAlbedoPath) is TextureImporter wallImp)
        {
            wallImp.textureType = TextureImporterType.Default;
            wallImp.wrapMode = TextureWrapMode.Repeat;
            wallImp.filterMode = FilterMode.Bilinear;
            wallImp.SaveAndReimport();
        }
    }

    private static void ApplyFloorMaterial()
    {
        Material floorMat = AssetDatabase.LoadAssetAtPath<Material>(FloorMatPath);
        if (floorMat == null)
        {
            Debug.LogWarning($"[CozyBakeryTheme] 未找到地板材质：{FloorMatPath}");
            return;
        }

        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(FloorAlbedoPath);
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(FloorNormalPath);

        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit != null && floorMat.shader != urpLit)
            floorMat.shader = urpLit;

        floorMat.SetColor("_BaseColor", Color.white);
        floorMat.SetTexture("_BaseMap", albedo);
        floorMat.SetTextureScale("_BaseMap", new Vector2(2.6f, 2.6f));

        if (normal != null)
        {
            floorMat.SetTexture("_BumpMap", normal);
            floorMat.SetFloat("_BumpScale", 0.28f);
            floorMat.EnableKeyword("_NORMALMAP");
        }

        floorMat.SetFloat("_Metallic", 0f);
        floorMat.SetFloat("_Smoothness", 0.12f);
        EditorUtility.SetDirty(floorMat);
    }

    private static void ApplyWallMaterial()
    {
        Material wallMat = AssetDatabase.LoadAssetAtPath<Material>(WallMatPath);
        if (wallMat == null)
        {
            Debug.LogWarning($"[CozyBakeryTheme] 未找到墙面材质：{WallMatPath}");
            return;
        }

        Texture2D wallTex = AssetDatabase.LoadAssetAtPath<Texture2D>(WallAlbedoPath);
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit != null && wallMat.shader != urpLit)
            wallMat.shader = urpLit;

        wallMat.SetColor("_BaseColor", Color.white);
        wallMat.SetTexture("_BaseMap", wallTex);
        wallMat.SetTextureScale("_BaseMap", new Vector2(2f, 1f));
        wallMat.SetFloat("_Metallic", 0f);
        wallMat.SetFloat("_Smoothness", 0.08f);
        EditorUtility.SetDirty(wallMat);
    }

    private static void ApplyWarmLightingAndCamera()
    {
        Light[] lights = Object.FindObjectsOfType<Light>(true);
        foreach (Light light in lights)
        {
            if (light.type == LightType.Directional)
            {
                light.color = new Color(1.0f, 0.955f, 0.895f); // 柔和暖白光，避免发黄过曝
                light.intensity = 0.92f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.48f;
                EditorUtility.SetDirty(light);
                break;
            }
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.76f, 0.70f, 0.63f);
        RenderSettings.ambientEquatorColor = new Color(0.64f, 0.56f, 0.48f);
        RenderSettings.ambientGroundColor = new Color(0.45f, 0.36f, 0.29f);

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.24f, 0.17f, 0.13f, 1f); // 暖可可棕，消除死黑边缘
            UniversalAdditionalCameraData camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
            if (camData != null)
                camData.renderPostProcessing = true;
            EditorUtility.SetDirty(mainCam);
        }
    }

    private static void ApplyCozyPostProcessing()
    {
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);
        }

        if (!profile.TryGet(out Bloom bloom))
            bloom = profile.Add<Bloom>(true);
        bloom.active = true;
        bloom.threshold.Override(1.15f);
        bloom.intensity.Override(0.08f);
        bloom.scatter.Override(0.60f);
        bloom.tint.Override(new Color(1f, 0.96f, 0.90f));

        if (!profile.TryGet(out WhiteBalance whiteBalance))
            whiteBalance = profile.Add<WhiteBalance>(true);
        whiteBalance.active = true;
        whiteBalance.temperature.Override(5f);
        whiteBalance.tint.Override(1f);

        if (!profile.TryGet(out ColorAdjustments colorAdj))
            colorAdj = profile.Add<ColorAdjustments>(true);
        colorAdj.active = true;
        colorAdj.postExposure.Override(-0.08f);
        colorAdj.contrast.Override(4f);
        colorAdj.saturation.Override(-5f);

        if (!profile.TryGet(out Vignette vignette))
            vignette = profile.Add<Vignette>(true);
        vignette.active = true;
        vignette.color.Override(new Color(0.28f, 0.17f, 0.10f));
        vignette.intensity.Override(0.15f);
        vignette.smoothness.Override(0.55f);

        EditorUtility.SetDirty(profile);

        Volume globalVolume = null;
        foreach (Volume v in Object.FindObjectsOfType<Volume>(true))
        {
            if (v.isGlobal)
            {
                globalVolume = v;
                break;
            }
        }

        if (globalVolume == null)
        {
            GameObject volObj = new GameObject("CozyBakeryGlobalVolume");
            globalVolume = volObj.AddComponent<Volume>();
            globalVolume.isGlobal = true;
            globalVolume.priority = 10f;
        }

        globalVolume.sharedProfile = profile;
        EditorUtility.SetDirty(globalVolume);
    }

    private static float Hash2D(int x, int y)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ (h >> 13)) * 1274126177u;
        h ^= h >> 16;
        return (h & 0x00FFFFFFu) / 16777215f;
    }

    /// <summary>
    /// 重绘窗外治愈系阳光绿叶背景贴图（去掉旧贴图的灰黑空心圈，改为通透暖金逆光 + 柔焦清新树冠 + 实心暖阳散景光斑）。
    /// </summary>
    private static void GenerateHealingOrchardWindowTexture()
    {
        const int width = 512;
        const int height = 384;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];

        Color sunBottom = new Color(1.00f, 0.965f, 0.855f); // #FFF6DA 明亮奶油暖阳
        Color sunMid = new Color(1.00f, 0.915f, 0.700f);    // #FFE9B2 午后暖金光
        Color sunTop = new Color(0.96f, 0.885f, 0.645f);    // #F5E2A4 柔和金绿天光

        Color leafDeep = new Color(0.42f, 0.67f, 0.28f);    // 清新森林嫩绿
        Color leafMid = new Color(0.57f, 0.79f, 0.35f);     // 治愈苹果暖绿
        Color leafRim = new Color(0.82f, 0.91f, 0.52f);     // 逆光金绿叶缘
        Color bokehGold = new Color(1.00f, 0.98f, 0.88f);   // 纯净实心散景柔光

        // 预定义柔焦树叶团簇（主要分布在窗户上沿与左右上角，营造树冠垂落感）
        Vector4[] foliageClusters =
        {
            new Vector4(0.08f, 0.92f, 0.26f, 0.85f),
            new Vector4(0.24f, 0.96f, 0.24f, 0.78f),
            new Vector4(0.45f, 0.95f, 0.22f, 0.65f),
            new Vector4(0.68f, 0.94f, 0.25f, 0.80f),
            new Vector4(0.90f, 0.90f, 0.28f, 0.88f),
            new Vector4(0.04f, 0.68f, 0.20f, 0.72f),
            new Vector4(0.95f, 0.66f, 0.21f, 0.74f),
            new Vector4(0.16f, 0.80f, 0.18f, 0.62f),
            new Vector4(0.82f, 0.79f, 0.19f, 0.64f),
        };

        // 柔和实心阳光散景光斑（无黑边！）
        Vector3[] bokehSpots =
        {
            new Vector3(0.32f, 0.62f, 0.11f),
            new Vector3(0.54f, 0.70f, 0.13f),
            new Vector3(0.64f, 0.48f, 0.09f),
            new Vector3(0.22f, 0.44f, 0.08f),
            new Vector3(0.76f, 0.58f, 0.10f),
            new Vector3(0.44f, 0.36f, 0.12f),
        };

        for (int y = 0; y < height; y++)
        {
            float v = (float)y / (height - 1);
            Color skyGrad = v < 0.55f
                ? Color.Lerp(sunBottom, sunMid, v / 0.55f)
                : Color.Lerp(sunMid, sunTop, (v - 0.55f) / 0.45f);

            for (int x = 0; x < width; x++)
            {
                float u = (float)x / (width - 1);

                // 中心偏右上的柔和太阳逆光晕染
                float sunDist = Vector2.Distance(new Vector2(u, v), new Vector2(0.52f, 0.42f));
                float sunGlow = Mathf.Exp(-sunDist * sunDist * 4.2f) * 0.14f;
                Color col = new Color(
                    Mathf.Clamp01(skyGrad.r + sunGlow),
                    Mathf.Clamp01(skyGrad.g + sunGlow * 0.95f),
                    Mathf.Clamp01(skyGrad.b + sunGlow * 0.80f),
                    1f);

                // 叠加柔焦翠绿树冠
                float leafMask = 0f;
                float rimMask = 0f;
                for (int i = 0; i < foliageClusters.Length; i++)
                {
                    Vector4 c = foliageClusters[i];
                    float dx = (u - c.x) * 1.15f;
                    float dy = (v - c.y);
                    float wobble = Mathf.Sin(u * 18f + i * 2.1f) * 0.025f + Mathf.Cos(v * 15f + i * 1.7f) * 0.020f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) + wobble;
                    float m = Mathf.SmoothStep(c.z, c.z * 0.25f, d) * c.w;
                    float rim = Mathf.SmoothStep(c.z * 1.12f, c.z * 0.65f, d) * (1f - m * 0.7f) * 0.55f;
                    leafMask = Mathf.Max(leafMask, m);
                    rimMask = Mathf.Max(rimMask, rim);
                }

                col = Color.Lerp(col, leafRim, Mathf.Clamp01(rimMask));
                Color targetLeaf = Color.Lerp(leafMid, leafDeep, Mathf.Clamp01((v - 0.65f) * 2.2f));
                col = Color.Lerp(col, targetLeaf, Mathf.Clamp01(leafMask * 0.86f));

                // 叠加纯净实心暖金散景光斑
                for (int i = 0; i < bokehSpots.Length; i++)
                {
                    Vector3 b = bokehSpots[i];
                    float d = Vector2.Distance(new Vector2(u, v * 0.85f), new Vector2(b.x, b.y * 0.85f));
                    float spot = Mathf.SmoothStep(b.z, b.z * 0.15f, d) * 0.28f;
                    col = Color.Lerp(col, bokehGold, spot);
                }

                pixels[y * width + x] = col;
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), OrchardTexPath), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    /// <summary>
    /// 生成窗格斜射暖阳光斑贴图（投在窗下地板上的四格柔和暖阳光影）。
    /// </summary>
    private static void GenerateSoftWindowSunbeamTexture()
    {
        const int size = 512;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            float v = (float)y / (size - 1);
            // 越远离窗户越柔和消散
            float distanceFade = Mathf.SmoothStep(0.02f, 0.22f, v) * Mathf.SmoothStep(0.98f, 0.35f, v);

            for (int x = 0; x < size; x++)
            {
                float u = (float)x / (size - 1);
                // 轻微斜切模拟午后斜阳角度
                float slantedU = u + (v - 0.5f) * 0.14f;

                float leftPane = SmoothBox(slantedU, 0.10f, 0.46f, 0.06f);
                float rightPane = SmoothBox(slantedU, 0.54f, 0.90f, 0.06f);
                float topPane = SmoothBox(v, 0.10f, 0.46f, 0.07f);
                float bottomPane = SmoothBox(v, 0.54f, 0.90f, 0.07f);

                float mullionMask = Mathf.Max(leftPane, rightPane) * Mathf.Max(topPane, bottomPane);
                float alpha = mullionMask * distanceFade * 0.36f;

                pixels[y * size + x] = new Color(1.0f, 0.94f, 0.76f, Mathf.Clamp01(alpha));
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), SunPatchTexPath), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static float SmoothBox(float val, float min, float max, float feather)
    {
        float a = Mathf.SmoothStep(min - feather, min + feather, val);
        float b = Mathf.SmoothStep(max + feather, max - feather, val);
        return a * b;
    }

    private static void ConfigureBakingRoomTextureImporters()
    {
        if (AssetImporter.GetAtPath(OrchardTexPath) is TextureImporter orchardImp)
        {
            orchardImp.textureType = TextureImporterType.Default;
            orchardImp.sRGBTexture = true;
            orchardImp.wrapMode = TextureWrapMode.Clamp;
            orchardImp.filterMode = FilterMode.Bilinear;
            orchardImp.SaveAndReimport();
        }

        if (AssetImporter.GetAtPath(SunPatchTexPath) is TextureImporter sunImp)
        {
            sunImp.textureType = TextureImporterType.Default;
            sunImp.sRGBTexture = true;
            sunImp.alphaIsTransparency = true;
            sunImp.wrapMode = TextureWrapMode.Clamp;
            sunImp.filterMode = FilterMode.Bilinear;
            sunImp.SaveAndReimport();
        }
    }

    private static void UpgradeBakingRoomMaterials()
    {
        // 1. 窗外阳光绿叶材质：开启柔和 HDR 暖金自发光，激活治愈透光感
        Material glassMat = AssetDatabase.LoadAssetAtPath<Material>(BakingRoomFolder + "/SoftOrchardBeyondGlass.mat");
        Texture2D orchardTex = AssetDatabase.LoadAssetAtPath<Texture2D>(OrchardTexPath);
        if (glassMat != null)
        {
            if (orchardTex != null)
            {
                glassMat.SetTexture("_BaseMap", orchardTex);
                glassMat.SetTexture("_EmissionMap", orchardTex);
            }
            glassMat.SetColor("_BaseColor", new Color(1.0f, 0.98f, 0.92f, 1f));
            glassMat.EnableKeyword("_EMISSION");
            glassMat.SetColor("_EmissionColor", new Color(1.36f, 1.22f, 0.88f, 1f));
            glassMat.SetFloat("_Smoothness", 0.08f);
            EditorUtility.SetDirty(glassMat);
        }

        // 2. 地面窗格阳光光斑材质
        Material sunMat = AssetDatabase.LoadAssetAtPath<Material>(BakingRoomFolder + "/SoftWindowSun.mat");
        Texture2D sunTex = AssetDatabase.LoadAssetAtPath<Texture2D>(SunPatchTexPath);
        if (sunMat != null)
        {
            if (sunTex != null)
                sunMat.SetTexture("_BaseMap", sunTex);
            sunMat.SetColor("_BaseColor", new Color(1.0f, 0.95f, 0.80f, 0.88f));
            EditorUtility.SetDirty(sunMat);
        }

        // 3. 修复 FloorApricot 地板不接收阴影的 Bug（去掉 _RECEIVE_SHADOWS_OFF）
        Material floorApricot = AssetDatabase.LoadAssetAtPath<Material>(BakingRoomFolder + "/FloorApricot.mat");
        if (floorApricot != null)
        {
            floorApricot.DisableKeyword("_RECEIVE_SHADOWS_OFF");
            floorApricot.SetFloat("_ReceiveShadows", 1f);
            floorApricot.SetFloat("_Smoothness", 0.10f);
            floorApricot.SetColor("_BaseColor", new Color(1.0f, 0.965f, 0.925f, 1f));
            EditorUtility.SetDirty(floorApricot);
        }

        // 4. 去除木头材质的“焦橘火气”，拉开奶油浅木台面与温润胡桃木窗框的治愈层次
        TintMaterial(BakingRoomFolder + "/HoneyOak.mat", new Color(0.91f, 0.77f, 0.61f, 1f), 0.12f);
        TintMaterial(BakingRoomFolder + "/WarmCap.mat", new Color(0.86f, 0.71f, 0.55f, 1f), 0.12f);
        TintMaterial(BakingRoomFolder + "/WalnutFrame.mat", new Color(0.68f, 0.51f, 0.36f, 1f), 0.12f);
        TintMaterial(BakingRoomFolder + "/WarmWallBacking.mat", new Color(0.95f, 0.88f, 0.77f, 1f), 0.08f);

        for (int i = 0; i <= 3; i++)
            TintMaterial($"{BakingRoomFolder}/CounterHoney_{i}.mat", new Color(1.0f, 0.95f, 0.89f, 1f), 0.12f);

        // 5. 提亮盆栽绿叶，告别暗沉橄榄灰，呈现清新治愈嫩绿
        TintMaterial(BakingRoomFolder + "/GoldenGreenLeaves.mat", new Color(0.62f, 0.80f, 0.36f, 1f), 0.14f);
        TintMaterial(BakingRoomFolder + "/SageLeaves.mat", new Color(0.49f, 0.70f, 0.34f, 1f), 0.14f);

        // 6. 将外围黑底材质（若场景外框引用了 Black.mat）柔化为深暖木棕，避免刺眼死黑边
        TintMaterial("Assets/_Assets/Materials/Black.mat", new Color(0.30f, 0.22f, 0.16f, 1f), 0.05f);
    }

    private static void TintMaterial(string matPath, Color baseColor, float smoothness)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
            return;

        mat.DisableKeyword("_RECEIVE_SHADOWS_OFF");
        if (mat.HasProperty("_ReceiveShadows"))
            mat.SetFloat("_ReceiveShadows", 1f);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", baseColor);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", baseColor);
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", smoothness);

        EditorUtility.SetDirty(mat);
    }

    /// <summary>
    /// 开启围墙、窗棂与花盆的投影（保持玻璃与地面阳光片不挡光），让午后窗格光影真实洒落在地板与柜台上。
    /// </summary>
    private static void UpgradeWallsPrefabAndSceneShadows()
    {
        string prefabPath = BakingRoomFolder + "/CozyKitchenWalls.prefab";
        if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), prefabPath)))
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            ConfigureWallRenderersShadowMode(prefabRoot);
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }

        foreach (MeshRenderer mr in Object.FindObjectsOfType<MeshRenderer>(true))
        {
            Material shared = mr.sharedMaterial;
            if (shared == null)
                continue;

            string matName = shared.name;
            if (matName.Contains("SoftOrchardBeyondGlass") || matName.Contains("SoftWindowSun"))
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            else if (matName.Contains("HoneyOak") || matName.Contains("WalnutFrame")
                     || matName.Contains("WarmCap") || matName.Contains("ClayPot")
                     || matName.Contains("Leaves"))
            {
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }
        }
    }

    private static void ConfigureWallRenderersShadowMode(GameObject root)
    {
        foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            string objName = mr.gameObject.name;
            if (objName.Contains("OrchardBeyondGlass") || objName.Contains("SoftWindowSun") || objName.Contains("WindowGold"))
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            else
            {
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }
        }
    }

    /// <summary>
    /// 设置从后右方窗户斜射入室内的午后暖阳，并生成温暖治愈系程序化天空盒（消除 Scene/Game 视图墙外灰蓝荒野感）。
    /// </summary>
    private static void ApplyHealingSunlightAndWarmSky()
    {
        Light[] lights = Object.FindObjectsOfType<Light>(true);
        foreach (Light light in lights)
        {
            if (light.type == LightType.Directional)
            {
                // 从右后窗（+Z, +X）向左前方（-Z, -X）斜射入厨房，与参考图窗格光斑方向完全一致
                light.transform.rotation = Quaternion.Euler(42f, -152f, 0f);
                light.color = new Color(1.0f, 0.945f, 0.84f);
                light.intensity = 1.08f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.42f;
                light.shadowBias = 0.03f;
                EditorUtility.SetDirty(light);
                break;
            }
        }

        // 创建温暖奶油午后天空盒，彻底告别冷灰地平线
        Shader skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(CozySkyboxMatPath);
            if (skyMat == null)
            {
                skyMat = new Material(skyShader);
                AssetDatabase.CreateAsset(skyMat, CozySkyboxMatPath);
            }
            else
            {
                skyMat.shader = skyShader;
            }

            skyMat.SetFloat("_SunSize", 0.06f);
            skyMat.SetFloat("_SunSizeConvergence", 5f);
            skyMat.SetFloat("_AtmosphereThickness", 0.92f);
            skyMat.SetColor("_SkyTint", new Color(1.0f, 0.90f, 0.72f));
            skyMat.SetColor("_GroundColor", new Color(0.82f, 0.69f, 0.55f));
            skyMat.SetFloat("_Exposure", 1.10f);
            EditorUtility.SetDirty(skyMat);

            RenderSettings.skybox = skyMat;
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.92f, 0.84f, 0.72f);
        RenderSettings.ambientEquatorColor = new Color(0.80f, 0.69f, 0.57f);
        RenderSettings.ambientGroundColor = new Color(0.56f, 0.44f, 0.34f);

        Camera mainCam = Camera.main;
        if (mainCam != null)
        {
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.32f, 0.23f, 0.17f, 1f);
            UniversalAdditionalCameraData camData = mainCam.GetComponent<UniversalAdditionalCameraData>();
            if (camData != null)
                camData.renderPostProcessing = true;
            EditorUtility.SetDirty(mainCam);
        }
    }

    private static void ApplyHealingPostProcessing()
    {
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);
        }

        if (!profile.TryGet(out Bloom bloom))
            bloom = profile.Add<Bloom>(true);
        bloom.active = true;
        bloom.threshold.Override(1.02f);
        bloom.intensity.Override(0.22f);
        bloom.scatter.Override(0.72f);
        bloom.tint.Override(new Color(1f, 0.95f, 0.84f));

        if (!profile.TryGet(out WhiteBalance whiteBalance))
            whiteBalance = profile.Add<WhiteBalance>(true);
        whiteBalance.active = true;
        whiteBalance.temperature.Override(8f);
        whiteBalance.tint.Override(2f);

        if (!profile.TryGet(out ColorAdjustments colorAdj))
            colorAdj = profile.Add<ColorAdjustments>(true);
        colorAdj.active = true;
        colorAdj.postExposure.Override(0.02f);
        colorAdj.contrast.Override(5f);
        colorAdj.saturation.Override(-2f);

        if (!profile.TryGet(out Vignette vignette))
            vignette = profile.Add<Vignette>(true);
        vignette.active = true;
        vignette.color.Override(new Color(0.30f, 0.19f, 0.11f));
        vignette.intensity.Override(0.14f);
        vignette.smoothness.Override(0.60f);

        EditorUtility.SetDirty(profile);

        Volume globalVolume = null;
        foreach (Volume v in Object.FindObjectsOfType<Volume>(true))
        {
            if (v.isGlobal)
            {
                globalVolume = v;
                break;
            }
        }

        if (globalVolume == null)
        {
            GameObject volObj = new GameObject("CozyBakeryGlobalVolume");
            globalVolume = volObj.AddComponent<Volume>();
            globalVolume.isGlobal = true;
            globalVolume.priority = 10f;
        }

        globalVolume.sharedProfile = profile;
        EditorUtility.SetDirty(globalVolume);
    }
}
