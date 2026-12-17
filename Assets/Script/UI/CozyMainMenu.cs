using System.Collections.Generic;

using TMPro;

using UnityEngine;

using UnityEngine.EventSystems;

using UnityEngine.UI;



[DisallowMultipleComponent]

internal sealed class CozyMainMenu : MonoBehaviour

{

    private static readonly Color Cream = new Color32(255, 244, 221, 255);

    private static readonly Color WarmWhite = new Color32(255, 223, 181, 255);

    private static readonly Color Sage = new Color32(76, 110, 82, 255);

    private static readonly Color Cocoa = new Color32(66, 42, 34, 255);

    private static readonly Color Muted = new Color32(121, 87, 69, 255);

    private static readonly Color Gold = new Color32(221, 192, 156, 255);

    [SerializeField] private GameObject screen;

    [SerializeField] private GameObject authoredPicker;

    private GameObject singlePanel, settingsPanel, onlinePanel;

    private TMP_FontAsset font;

    private Sprite rounded;

    private Texture2D shapeTexture, gradientTexture;

    private Button focus;

    [SerializeField] private RectTransform safeArea, canonical;

    [SerializeField] private List<Button> buttons = new List<Button>();

    private bool suspended;

    private bool generatedRuntime;



    private void ComposeSceneMenu(Button sample)

    {

        Initialize(sample, sample, sample, sample, sample, sample, null, null, null);

        if (canonical != null) canonical.localScale = Vector3.one;

    }



    private void BindSavedMenu(Button single, Button local, Button online, Button tutorial, Button settings, Button quit,
        Button solo, Button ai)
    {
        if (buttons.Count != 5)
        {
            Debug.LogError("The authored main menu has lost a button binding.");
            return;
        }

        authoredPicker.SetActive(false); // Legacy editor fixture; no center picker in the authored player menu.
        screen.SetActive(true);
        var titles = new TMP_Text[3];
        var subtitles = new TMP_Text[3];
        var icons = new TMP_Text[3];
        var homeTitles = new string[3];
        var homeDetails = new string[3];
        var homeIcons = new string[3];
        for (int i = 0; i < 3; i++)
        {
            titles[i] = buttons[i].transform.Find("Button Title").GetComponent<TMP_Text>();
            subtitles[i] = buttons[i].transform.Find("Button Detail").GetComponent<TMP_Text>();
            icons[i] = buttons[i].transform.Find("Icon")?.GetComponent<TMP_Text>();
            homeTitles[i] = titles[i].text;
            homeDetails[i] = subtitles[i].text;
            homeIcons[i] = icons[i] == null ? "" : icons[i].text;
        }
        void SetRow(int i, string name, string detail, string icon, UnityEngine.Events.UnityAction press)
        {
            titles[i].text = name;
            subtitles[i].text = detail;
            if (icons[i] != null) icons[i].text = icon;
            var b = buttons[i];
            b.onClick.RemoveAllListeners();
            b.onClick.AddListener(() => { focus = b; press(); });
        }
        void Select(int i)
        {
            focus = buttons[i];
            EventSystem.current?.SetSelectedGameObject(focus.gameObject);
        }
        void Home(int position)
        {
            SetRow(0, homeTitles[0], homeDetails[0], homeIcons[0], () => Single());
            SetRow(1, homeTitles[1], homeDetails[1], homeIcons[1], () => Double());
            SetRow(2, homeTitles[2], homeDetails[2], homeIcons[2], () => tutorial.onClick.Invoke());
            Select(position);
        }
        void Single()
        {
            if (solo == null || ai == null) { single.onClick.Invoke(); return; }
            SetRow(0, "独自游玩", "一个人掌勺，按自己的节奏开餐", "", () => solo.onClick.Invoke());
            SetRow(1, "AI 搭档", "请一只小熊来帮忙", "AI", () => ai.onClick.Invoke());
            SetRow(2, "返回", "回到主菜单", "<", () => Home(0));
            Select(0);
        }
        void Double()
        {
            SetRow(0, "同屏双人", "在同一台电脑上一起下厨", "", () => local.onClick.Invoke());
            SetRow(1, "局域网房间", "在同一网络中邀请朋友", "2", () => online.onClick.Invoke());
            SetRow(2, "返回", "回到主菜单", "<", () => Home(1));
            Select(0);
        }
        BindSource(buttons[3], settings);
        BindSource(buttons[4], quit);
        ScaleContent();
        Home(0);
    }

    private void BindSource(Button authored, Button source)

    {

        authored.onClick.AddListener(() => { focus = authored; source.onClick.Invoke(); });

    }



    internal void Initialize(Button single, Button local, Button online, Button tutorial, Button settings, Button quit,

        GameObject singlePanel, GameObject settingsPanel, GameObject onlinePanel, Button solo = null, Button ai = null)

    {

        var source = single.GetComponentInChildren<TMP_Text>(true);

        font = source != null ? source.font : TMP_Settings.defaultFontAsset;

        var sourceCanvas = single.GetComponentInParent<Canvas>();

        if (sourceCanvas == null || online == null || tutorial == null || font == null)

        {

            Destroy(this);

            return; // Legacy controls remain usable if a prefab/scene variant lacks a binding.

        }



        this.singlePanel = singlePanel;

        this.settingsPanel = settingsPanel;

        this.onlinePanel = onlinePanel;

        if (screen != null && authoredPicker != null)

        {

            BindSavedMenu(single, local, online, tutorial, settings, quit, solo, ai);

            return;

        }

        generatedRuntime = Application.isPlaying;

        screen = new GameObject("午后开餐 / Main Menu", typeof(RectTransform), typeof(Canvas),

            typeof(CanvasScaler), typeof(GraphicRaycaster));

        // Keep this overlay a root canvas so size and sorting are independent.

        var canvas = screen.GetComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        canvas.sortingOrder = sourceCanvas.rootCanvas.sortingOrder + 20;

        var scaler = screen.GetComponent<CanvasScaler>();

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution = new Vector2(1600f, 900f);

        scaler.matchWidthOrHeight = .5f;



        var root = (RectTransform)screen.transform;

        var backdrop = MakeRect(root, "Backdrop", 0, 0, 0, 0);

        Stretch(backdrop);

        var basePanel = backdrop.gameObject.AddComponent<Image>();

        basePanel.color = new Color32(73, 46, 32, 255);

        var hero = Resources.Load<Texture2D>("CozyMenuHero");

        if (hero != null)

        {

            var picture = MakeRect(root, "Textless Kitchen Art", 0, 0, 0, 0);

            var image = picture.gameObject.AddComponent<RawImage>();

            image.texture = hero;

            image.raycastTarget = false;

            var fitter = picture.gameObject.AddComponent<AspectRatioFitter>();

            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

            fitter.aspectRatio = (float)hero.width / hero.height;

        }

        var dim = MakeRect(root, "Warm Menu Scrim", 0, 0, 0, 0);

        Stretch(dim);

        gradientTexture = new Texture2D(128, 1, TextureFormat.RGBA32, false);

        gradientTexture.name = "Cozy Menu Scrim";

        gradientTexture.wrapMode = TextureWrapMode.Clamp;

        var shade = new Color32[gradientTexture.width];

        for (int i = 0; i < shade.Length; i++)

        {

            float x = (float)i / (shade.Length - 1);

            shade[i] = new Color32(48, 28, 20,

                (byte)(225 * Mathf.Clamp01(1 - Mathf.Pow(x / .66f, 1.48f))));

        }

        gradientTexture.SetPixels32(shade);

        gradientTexture.Apply(false, true);

        var scrim = dim.gameObject.AddComponent<RawImage>();

        scrim.texture = gradientTexture;

        scrim.raycastTarget = false;

        rounded = MakeRoundedSprite();



        var layout = MakeRect(root, "Menu safe area", 0, 0, 1600, 900);

        var safe = layout.gameObject.AddComponent<AspectRatioFitter>();

        safe.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

        safe.aspectRatio = 16f / 9f;

        safeArea = layout;

        canonical = MakeRect(layout, "Menu design at 1600x900", 0, 0, 1600, 900);

        Canvas.ForceUpdateCanvases();

        ScaleContent();

        var brandFrame = Fill(canonical, "Brand Border", -566, 331, 284, 54, Gold);

        Fill(brandFrame.rectTransform, "Brand Fill", 0, 0, 280, 50, new Color32(112, 75, 53, 255));

        Label(canonical, "Brand", "KITCHEN CHAOS", -570, 330, 240, 36, 22, Cream, true, TextAlignmentOptions.Center);

        Label(canonical, "Title", "小熊厨房", -470, 221, 492, 123, 91, Cream, true);

        Label(canonical, "Subtitle", "阳光刚好，今天做点好吃的。", -470, 132, 477, 48, 28, WarmWhite);

        var divider = MakeRect(canonical, "Divider", -490, 70, 420, 2).gameObject.AddComponent<Image>();

        divider.color = new Color32(171, 128, 93, 255);

        divider.raycastTarget = false;



        focus = Row(canonical, single, "单人开餐", "和 AI 搭档，慢慢熟悉厨房", "Play", -12, true);

        var duo = Row(canonical, online, "双人厨房", "与朋友一起分工做菜", "2", -115, false);

        var duoLayer = MakeMultiplayerPicker(canonical, local, online, duo);

        authoredPicker = duoLayer;

        duo.onClick.RemoveAllListeners();

        duo.onClick.AddListener(() =>

        {

            focus = duo;

            duoLayer.SetActive(true);

            var first = duoLayer.GetComponentInChildren<Button>();

            if (first != null) EventSystem.current?.SetSelectedGameObject(first.gameObject);

        });

        Row(canonical, tutorial, "新手练习", "从第一份汉堡开始", "1", -218, false);

        var settingsLink = Footer(canonical, settings, "设置", -661);

        var quitLink = Footer(canonical, quit, "退出", -572);

        buttons.Add(settingsLink);

        buttons.Add(quitLink);

        var previous = focus;

        for (int i = 0; i < 3; i++)

        {

            var nav = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = i == 0 ? quitLink : buttons[i - 1],

                selectOnDown = i == 2 ? settingsLink : buttons[i + 1] };

            buttons[i].navigation = nav;

        }

        settingsLink.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = buttons[2],

            selectOnRight = quitLink, selectOnDown = focus };

        quitLink.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = buttons[2],

            selectOnLeft = settingsLink, selectOnDown = focus };

        if (Application.isPlaying) EventSystem.current?.SetSelectedGameObject(previous.gameObject);

    }



    private void LateUpdate()

    {

        if (screen == null) return;

        ScaleContent();

        bool modal = IsShowing(singlePanel) || IsShowing(settingsPanel) || IsShowing(onlinePanel);

        if (modal == suspended) return;

        suspended = modal;

        screen.SetActive(!modal);

        if (!modal && focus != null) EventSystem.current?.SetSelectedGameObject(focus.gameObject);

    }



    private static bool IsShowing(GameObject g) => g != null && g.activeInHierarchy;

    private Button Row(RectTransform p, Button source, string title, string subtitle, string icon, float y, bool primary)

    {

        const float x = -467;

        var shadow = Fill(p, title + " Shadow", x, y - 4, 484, 87, new Color32(48, 26, 17, 170));

        var outline = Fill(p, title + " Border", x, y, 483, 87, primary ? new Color32(141, 164, 129, 255) : Gold);

        shadow.raycastTarget = false;

        outline.raycastTarget = false;

        var image = Fill(outline.rectTransform, title + " Button", 0, 0, 478, 82,

            primary ? new Color32(220, 230, 201, 255) : Cream);

        var button = image.gameObject.AddComponent<Button>();

        image.raycastTarget = true;

        button.targetGraphic = image;

        var colors = button.colors;

        colors.normalColor = Color.white;

        colors.highlightedColor = new Color32(255, 237, 200, 255);

        colors.selectedColor = new Color32(255, 240, 203, 255);

        colors.pressedColor = new Color32(220, 198, 161, 255);

        button.colors = colors;

        var local = image.rectTransform;

        Fill(local, "Icon Medallion", -186, 0, 55, 55, primary ? Sage : new Color32(239, 220, 183, 255));

        if (icon == "Play")

        {

            var mark = MakeRect(local, "Play Icon", -185, 0, 18, 21).gameObject.AddComponent<CozyPlayTriangle>();

            mark.color = Cream;

            mark.raycastTarget = false;

        }

        else Label(local, "Icon", icon, -186, 1, 46, 40, 21, primary ? Cream : Cocoa, true, TextAlignmentOptions.Center);

        Label(local, "Button Title", title, -10, 13, 294, 36, 30, Cocoa, true);

        Label(local, "Button Detail", subtitle, -10, -20, 294, 26, 17, Muted);

        Label(local, "Arrow", "›", 212, 1, 26, 41, 34, Sage, true, TextAlignmentOptions.Center);

        button.onClick.AddListener(() => { focus = button; source.onClick.Invoke(); });

        buttons.Add(button);

        return button;

    }



    private GameObject MakeMultiplayerPicker(RectTransform parent, Button local, Button online, Button opener)

    {

        var panel = MakeRect(parent, "双人厨房选项", 0, 0, 1600, 900);

        panel.gameObject.AddComponent<Image>().color = new Color32(43, 27, 20, 160);

        var frame = Fill(panel, "Choice Card Border", 0, 0, 603, 447, Gold);

        Fill(frame.rectTransform, "Choice Card", 0, 0, 595, 439, Cream);

        Label(panel, "Heading", "双人厨房", 0, 154, 500, 68, 48, Cocoa, true, TextAlignmentOptions.Center);

        Label(panel, "Prompt", "选一种方式，一起做菜。", 0, 96, 490, 40, 24, Muted, false, TextAlignmentOptions.Center);

        var couch = PickerButton(panel, "同屏双人", 24, Sage, Cream);

        var lan = PickerButton(panel, "局域网房间", -52, new Color32(236, 222, 191, 255), Cocoa);

        var back = PickerButton(panel, "返回", -128, new Color32(236, 222, 191, 255), Cocoa);

        couch.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = back, selectOnDown = lan };

        lan.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = couch, selectOnDown = back };

        back.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = lan, selectOnDown = couch };

        couch.onClick.AddListener(() => { panel.gameObject.SetActive(false); local.onClick.Invoke(); });

        lan.onClick.AddListener(() => { panel.gameObject.SetActive(false); online.onClick.Invoke(); });

        back.onClick.AddListener(() =>

        {

            panel.gameObject.SetActive(false);

            EventSystem.current?.SetSelectedGameObject(opener.gameObject);

        });

        panel.gameObject.SetActive(false);

        return panel.gameObject;

    }



    private Button PickerButton(RectTransform panel, string label, int y, Color bg, Color ink)

    {

        var graphic = Fill(panel, label, 0, y, 427, 62, bg);

        graphic.raycastTarget = true;

        Label(graphic.rectTransform, "Label", label, 0, 0, 395, 56, 26, ink, true, TextAlignmentOptions.Center);

        var button = graphic.gameObject.AddComponent<Button>();

        button.targetGraphic = graphic;

        var colors = button.colors;

        colors.highlightedColor = new Color32(255, 241, 211, 255);

        colors.selectedColor = colors.highlightedColor;

        button.colors = colors;

        return button;

    }



    private Button Footer(RectTransform p, Button source, string text, float x)

    {

        var hit = MakeRect(p, text + " Button", x, -336, 80, 47);

        hit.gameObject.AddComponent<Image>().color = new Color(1, 1, 1, 0);

        var label = Label(hit, "Label", text, 0, 0, 80, 47, 22, Cream, true, TextAlignmentOptions.Center);

        var b = hit.gameObject.AddComponent<Button>();

        b.targetGraphic = label;

        var colors = b.colors;

        colors.highlightedColor = new Color32(245, 191, 97, 255);

        colors.selectedColor = colors.highlightedColor;

        b.colors = colors;

        b.onClick.AddListener(() => { focus = b; source.onClick.Invoke(); });

        return b;

    }



    private TextMeshProUGUI Label(RectTransform p, string name, string value, float x, float y,

        float w, float h, float size, Color c, bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.Left)

    {

        var rt = MakeRect(p, name, x, y, w, h);

        var text = rt.gameObject.AddComponent<TextMeshProUGUI>();

        text.font = font;

        text.text = value;

        text.fontSize = size;

        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;

        text.alignment = alignment;

        text.color = c;

        text.raycastTarget = false;

        text.enableWordWrapping = false;

        text.overflowMode = TextOverflowModes.Overflow;

        return text;

    }



    private Image Fill(RectTransform parent, string name, float x, float y, float w, float h, Color color)

    {

        var image = MakeRect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();

        image.sprite = rounded;

        image.type = Image.Type.Sliced;

        image.color = color;

        image.raycastTarget = false;

        return image;

    }

    private Sprite MakeRoundedSprite()

    {

        const int size = 64;

        const float radius = 22;

        shapeTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);

        shapeTexture.wrapMode = TextureWrapMode.Clamp;

        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)

            for (int x = 0; x < size; x++)

            {

                float dx = Mathf.Max(0, Mathf.Abs(x + .5f - size / 2f) - (size / 2f - radius));

                float dy = Mathf.Max(0, Mathf.Abs(y + .5f - size / 2f) - (size / 2f - radius));

                byte a = (byte)(255 * Mathf.Clamp01(radius + .25f - Mathf.Sqrt(dx * dx + dy * dy)));

                pixels[y * size + x] = new Color32(255, 255, 255, a);

            }

        shapeTexture.SetPixels32(pixels); shapeTexture.Apply(false, true);

        return Sprite.Create(shapeTexture, new Rect(0, 0, size, size), new Vector2(.5f, .5f),

            100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));

    }

    private static RectTransform MakeRect(RectTransform parent, string name, float x, float y, float w, float h)

    {

        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;

        rt.SetParent(parent, false);

        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);

        rt.anchoredPosition = new Vector2(x, y);

        rt.sizeDelta = new Vector2(w, h);

        return rt;

    }

    private static void Stretch(RectTransform x)

    {

        x.anchorMin = Vector2.zero; x.anchorMax = Vector2.one;

        x.offsetMin = x.offsetMax = Vector2.zero;

    }

    private void OnDestroy()

    {

        if (generatedRuntime && screen != null) Destroy(screen);

        if (generatedRuntime && rounded != null) Destroy(rounded);

        if (generatedRuntime && gradientTexture != null) Destroy(gradientTexture);

        if (generatedRuntime && shapeTexture != null) Destroy(shapeTexture);

    }



    private void ScaleContent()

    {

        if (safeArea != null && canonical != null)

            canonical.localScale = Vector3.one * Mathf.Min(safeArea.rect.width / 1600f, safeArea.rect.height / 900f);

    }

}





internal sealed class CozyPlayTriangle : MaskableGraphic

{

    protected override void OnPopulateMesh(VertexHelper vh)

    {

        vh.Clear();

        var r=GetPixelAdjustedRect();

        vh.AddVert(new Vector3(r.xMin,r.yMin),color,Vector2.zero);

        vh.AddVert(new Vector3(r.xMin,r.yMax),color,Vector2.zero);

        vh.AddVert(new Vector3(r.xMax,r.center.y),color,Vector2.zero);

        vh.AddTriangle(0,1,2);

    }

}