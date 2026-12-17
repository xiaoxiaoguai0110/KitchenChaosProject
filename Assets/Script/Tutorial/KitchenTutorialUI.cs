using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 这里只管显示，按钮把玩家意图交回教学控制器；界面不直接改时间、食材或关卡状态。
public sealed class KitchenTutorialUI : MonoBehaviour
{
    public Action OnStart, OnPause, OnResume, OnExit, OnReplay, OnPlay;
    static readonly string[] Steps = { "移动", "取料", "切配", "煎熟", "装盘", "交单" };
    static readonly Color Cream = RGB("#FFF4DC"), Cocoa = RGB("#442C21"), Warm = RGB("#795844"),
        Line = RGB("#D7B586"), Sage = RGB("#466644"), Leaf = RGB("#719964"),
        Pale = RGB("#F4E2BE"), Gold = RGB("#FFD478"), Brick = RGB("#A94A38"), Paper = RGB("#FFFAEE");

    Font font;
    bool ownsFont;
    Sprite round;
    Texture2D mask;
    Canvas canvas;
    RectTransform hud, dialog, targetBadge, note, progressArea;
    Text taskName, taskHint, stepLabel, noticeLabel, targetText, keyText, progressText;
    Text modalTag, modalTitle, modalMessage, primaryText, secondaryText, tertiaryText;
    Image progressFill;
    Button primary, secondary, tertiary;
    Action primaryAction, secondaryAction, tertiaryAction;
    readonly Text[] names = new Text[6], numbers = new Text[6], labels = new Text[3];
    readonly Image[] pills = new Image[6], dots = new Image[6], tags = new Image[3];
    readonly RectTransform[] brackets = new RectTransform[4];
    readonly RectTransform[] checks = new RectTransform[6];
    int currentStep = -1;
    Camera sceneCamera;
    Transform focus;
    Collider focusCollider;
    bool ready;

    static Color RGB(string html)
    {
        ColorUtility.TryParseHtmlString(html, out Color result);
        return result;
    }

    // 生成一张圆角九宫格，面板再宽也只拉伸中间，不拉扁四角。
    void MakeMask()
    {
        const int size = 64;
        mask = new Texture2D(size, size, TextureFormat.RGBA32, false) {
            name = "Tutorial rounded mask", wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0, Mathf.Abs(x - 31.5f) - 2);
                float dy = Mathf.Max(0, Mathf.Abs(y - 31.5f) - 2);
                byte alpha = (byte)(255 * Mathf.Clamp01(29.8f - Mathf.Sqrt(dx * dx + dy * dy)));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        mask.SetPixels32(pixels);
        mask.Apply(false, true);
        round = Sprite.Create(mask, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
            100, 0, SpriteMeshType.FullRect, new Vector4(31, 31, 31, 31));
        round.name = "Tutorial rounded slice";
    }

    static RectTransform RectAt(Transform parent, string id, float x, float y, float w, float h)
    {
        var rt = new GameObject(id, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    static void Pin(RectTransform rt, float anchorX, float anchorY, float x, float y)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(anchorX, anchorY);
        rt.anchoredPosition = new Vector2(x, y);
    }

    Image Shape(Transform parent, string id, float x, float y, float w, float h, Color c, float radius)
    {
        var image = RectAt(parent, id, x, y, w, h).gameObject.AddComponent<Image>();
        if (radius > 0)
        {
            image.sprite = round;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 30f / radius;
        }
        image.color = c;
        image.raycastTarget = false;
        return image;
    }

    RectTransform Panel(Transform parent, string id, float x, float y, float w, float h, float r)
    {
        RectTransform rt = RectAt(parent, id, x, y, w, h);
        Shape(rt, "Shadow", 0, 5, w, h, new Color(.16f, .07f, .02f, .24f), r);
        Shape(rt, "Edge", 0, 0, w, h, Line, r);
        Shape(rt, "Surface", 0, 0, w - 4, h - 4, Cream, r - 2);
        return rt;
    }

    Text Label(Transform parent, string value, float x, float y, float w, float h, int size,
               Color color, bool bold = false, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        var txt = RectAt(parent, "Label", x, y, w, h).gameObject.AddComponent<Text>();
        txt.font = font;
        txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        txt.fontSize = size;
        txt.color = color;
        txt.alignment = alignment;
        txt.supportRichText = false;
        txt.raycastTarget = false;
        txt.resizeTextForBestFit = true;
        txt.resizeTextMinSize = Mathf.Min(16, size);
        txt.resizeTextMaxSize = size;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Truncate;
        txt.text = value;
        return txt;
    }

    Button Click(Transform parent, string id, float x, float y, float w, float h,
                 bool filled, Action action, out Text caption)
    {
        var holder = RectAt(parent, id, x, y, w, h);
        Shape(holder, "Edge", 0, 2, w, h, filled ? RGB("#355033") : Line, 17);
        var face = Shape(holder, "Face", 0, 0, w - 4, h - 4, filled ? Sage : Paper, 15);
        face.raycastTarget = true;
        var button = holder.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        var cols = button.colors;
        cols.highlightedColor = new Color(1, .94f, .83f);
        cols.selectedColor = new Color(1, .96f, .87f);
        cols.pressedColor = new Color(.86f, .79f, .72f);
        cols.fadeDuration = .08f;
        button.colors = cols;
        button.onClick.AddListener(() => action?.Invoke());
        caption = Label(holder, "", 0, -1, w - 18, h - 8, h >= 58 ? 24 : 20,
            filled ? Cream : Cocoa, true);
        return button;
    }

    void Awake() { EnsureUI(); }

    void EnsureUI()
    {
        if (ready) return;
        ready = true;
        font = Font.CreateDynamicFontFromOSFont(new [] {
            "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC", "Arial Unicode MS"
        }, 32);
        ownsFont = font != null;
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        MakeMask();
        var go = new GameObject("Kitchen tutorial", typeof(RectTransform), typeof(Canvas),
                                typeof(CanvasScaler), typeof(GraphicRaycaster));
        // 教学界面使用独立画布，避免跟着场景里厨房模型的缩放一起变化。
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        hud = RectAt(canvas.transform, "Practice HUD", 0, 0, 0, 0);
        hud.anchorMin = Vector2.zero; hud.anchorMax = Vector2.one;
        MakeMarker();
        MakeHeader();
        MakeFooter();
        MakePopup();
        hud.gameObject.SetActive(false);
        dialog.gameObject.SetActive(false);
    }

    void MakeHeader()
    {
        var status = Panel(hud, "Practice", 0, 0, 237, 57, 28);
        Pin(status, 0, 1, 151, -57);
        Label(status, "新手练习 · 不计时", 0, 0, 216, 41, 21, Sage, true);
        var header = Panel(hud, "Steps", 0, 0, 754, 66, 29);
        Pin(header, .5f, 1, 0, -59);
        for (int i = 0; i < 6; i++)
        {
            float x = -305 + 122 * i;
            pills[i] = Shape(header, Steps[i], x, 0, 113, 46, Sage, 20);
            dots[i] = Shape(header, "Circle", x - 31, 0, 27, 27, Pale, 13);
            numbers[i] = Label(dots[i].transform, (i+1).ToString(), 0, 0, 26, 27, 16, Cocoa, true);
            checks[i] = RectAt(dots[i].transform, "Checked", 0, 0, 24, 24);
            Shape(checks[i], "A", -4, 2, 9, 3, Sage, 1).rectTransform.localRotation = Quaternion.Euler(0, 0, -42);
            Shape(checks[i], "B", 3, 0, 15, 3, Sage, 1).rectTransform.localRotation = Quaternion.Euler(0, 0, 48);
            names[i] = Label(header, Steps[i], x + 13, 0, 72, 40, 21, Cocoa, true);
        }
        var btn = Click(hud, "Pause", 0, 0, 236, 55, false, () => OnPause?.Invoke(), out Text pauseLabel);
        pauseLabel.text = "Esc    暂停 / 退出";
        Pin((RectTransform)btn.transform, 1, 1, -151, -57);
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    void MakeFooter()
    {
        var footer = Panel(hud, "Instruction", 0, 0, 1288, 134, 25);
        Pin(footer, .5f, 0, 0, 94);
        Shape(footer, "Step badge", -546, -25, 137, 43, Brick, 21);
        stepLabel = Label(footer, "", -546, -25, 125, 39, 19, Cream, true);
        taskName = Label(footer, "", -56, -24, 804, 52, 33, Cocoa, true, TextAnchor.MiddleLeft);
        taskHint = Label(footer, "", -137, 27, 946, 56, 23, Warm, false, TextAnchor.MiddleLeft);
        Shape(footer, "Key border", 485, 0, 251, 60, Line, 15);
        Shape(footer, "Keycap", 485, -2, 247, 54, Paper, 14);
        keyText = Label(footer, "", 485, -2, 226, 52, 26, Sage, true);
        progressArea = RectAt(footer, "Action progress", 25, -24, 620, 40);
        Shape(progressArea, "Track", 177, -1, 179, 13, Pale, 6);
        progressFill = Shape(progressArea, "Value", 0, -1, 179, 13, Leaf, 6);
        progressFill.rectTransform.pivot = new Vector2(0, .5f);
        progressFill.rectTransform.anchoredPosition = new Vector2(87.5f, 1);
        progressText = Label(progressArea, "", 306, -1, 74, 36, 18, Warm, true);
        note = Panel(hud, "Feedback", 0, 0, 730, 55, 22);
        noticeLabel = Label(note, "", 0, 0, 690, 43, 21, Brick, true);
    }

    void MakeMarker()
    {
        for (int i = 0; i < 4; i++)
        {
            var rt = RectAt(hud, "Target corner", 0, 0, 0, 0);
            brackets[i] = rt;
            rt.localScale = new Vector3(i % 2 == 0 ? 1 : -1, i < 2 ? 1 : -1, 1);
            Shape(rt, "Outer", 11, 1, 30, 10, Cocoa, 4);
            Shape(rt, "Outer", 1, 11, 10, 30, Cocoa, 4);
            Shape(rt, "Inner", 11, 1, 26, 6, Gold, 3);
            Shape(rt, "Inner", 1, 11, 6, 26, Gold, 3);
        }
        targetBadge = Panel(hud, "Target badge", 0, 0, 172, 46, 18);
        targetText = Label(targetBadge, "", 0, 0, 157, 41, 21, Cocoa, true);
    }

    // 几种弹窗共用一组按钮。切换弹窗时只换回调，避免每次暂停都多注册一次。
    void MakePopup()
    {
        dialog = RectAt(canvas.transform, "Dialog", 0, 0, 0, 0);
        dialog.anchorMin = Vector2.zero; dialog.anchorMax = Vector2.one;
        var shade = Shape(dialog, "Shade", 0, 0, 0, 0, new Color(.11f, .055f, .021f, .57f), 0);
        shade.rectTransform.anchorMin = Vector2.zero; shade.rectTransform.anchorMax = Vector2.one;
        shade.raycastTarget = true;
        var box = Panel(dialog, "Lesson card", 0, 0, 808, 573, 39);
        Shape(box, "Thin border", 0, 0, 783, 548, RGB("#E7CDA3"), 30);
        Shape(box, "Inset", 0, 0, 779, 544, Cream, 28);
        var badge = Shape(box, "Chef seal", 0, -197, 95, 95, Pale, 47);
        for (int i=0; i<3; i++)
        {
            float y = i == 1 ? -14 : -4;
            Shape(badge.transform, "Toque", (i-1)*17, y, 33, 33, Cocoa, 16);
        }
        Shape(badge.transform, "Base", 0, 10, 43, 34, Cocoa, 6);
        for (int i=0; i<3; i++) Shape(badge.transform, "Toque", (i-1)*17, i==1 ? -14 : -4, 28, 28, Paper, 14);
        Shape(badge.transform, "Base", 0, 5, 38, 36, Paper, 4);
        Shape(badge.transform, "Band", 0, 15, 37, 6, Brick, 2);
        modalTag = Label(box, "", 0, -116, 640, 45, 23, Sage, true);
        modalTitle = Label(box, "", 0, -57, 731, 82, 48, Cocoa, true);
        modalMessage = Label(box, "", 0, 14, 721, 65, 24, Warm);
        for (int i=0; i<3; i++)
        {
            tags[i] = Shape(box, "Tag", (i-1)*171, 87, 157, 39, Pale, 19);
            labels[i] = Label(tags[i].transform, "", 0, 0, 145, 37, 18, Warm, true);
        }
        secondary = Click(box, "Secondary", -168, 178, 309, 62, false, () => secondaryAction?.Invoke(), out secondaryText);
        primary = Click(box, "Primary", 166, 178, 329, 62, true, () => primaryAction?.Invoke(), out primaryText);
        tertiary = Click(box, "Back", 0, 237, 183, 36, false, () => tertiaryAction?.Invoke(), out tertiaryText);
    }

    public void ShowStep(int step, string title, string detail, string key, Transform target,
                         string targetLabel, float progress = -1f, string notice = null)
    {
        EnsureUI();
        if (dialog.gameObject.activeSelf && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        dialog.gameObject.SetActive(false);
        hud.gameObject.SetActive(true);
        currentStep = Mathf.Clamp(step, 0, 5);
        for (int i=0; i<6; i++)
        {
            bool done = i < currentStep, current = i == currentStep;
            pills[i].color = current ? Sage : Color.clear;
            dots[i].color = done ? RGB("#DBE8CA") : Pale;
            names[i].color = current ? Cream : done ? Sage : Warm;
            numbers[i].enabled = !done;
            checks[i].gameObject.SetActive(done);
        }
        taskName.text = title;
        taskHint.text = detail;
        keyText.text = key;
        stepLabel.text = "第 " + (currentStep + 1) + " / 6 步";
        note.gameObject.SetActive(!string.IsNullOrWhiteSpace(notice));
        // 取料时底部柜台正是目标，别让纠错信息压住它。
        Pin(note, .5f, 1, 0, -134);
        noticeLabel.text = notice ?? "";
        progressArea.gameObject.SetActive(progress >= 0);
        if (progress >= 0)
        {
            float v = Mathf.Clamp01(progress);
            progressFill.rectTransform.sizeDelta = new Vector2(179*v, 13);
            progressText.text = Mathf.RoundToInt(v*100) + "%";
        }
        taskName.rectTransform.sizeDelta = new Vector2(progress >= 0 ? 554 : 804, 52);
        taskName.rectTransform.anchoredPosition = new Vector2(progress >= 0 ? -181 : -56, 24);
        focus = target;
        focusCollider = focus != null && currentStep > 0 ? focus.GetComponent<Collider>() : null;
        if (focus != null && currentStep > 0 && focusCollider == null)
            focusCollider = focus.GetComponentInChildren<Collider>();
        targetText.text = string.IsNullOrWhiteSpace(targetLabel) ? Steps[currentStep] : targetLabel;
        SetVisibleMarker(target != null);
    }

    public void ShowWelcome()
    {
        Popup("厨房练习 · 不计时", "小熊厨房第一课", "跟着高亮柜台，做出你的第一份汉堡。",
            "自由练习", "可随时暂停", "错误可重试", "开始练习", () => OnStart?.Invoke(), "返回主菜单", () => OnExit?.Invoke());
    }

    public void ShowPause()
    {
        Popup("练习已暂停", "歇一会儿吧", "继续后从当前步骤接着做，退出则结束本次练习。",
            "当前步骤", Steps[Mathf.Clamp(currentStep, 0, 5)], "进度已暂停",
            "继续练习", () => OnResume?.Invoke(), "退出练习", ConfirmExit);
    }

    void ConfirmExit()
    {
        Popup("结束本次练习", "确定要离开吗？", "回到主菜单后，再次进入将从第一步开始。",
            "已完成", Mathf.Max(0, currentStep) + " / 6 步", "不会影响正式局",
            "继续练习", () => OnResume?.Invoke(), "确认退出", () => OnExit?.Invoke());
    }

    public void ShowComplete()
    {
        Popup("练习完成 · 第一份订单", "第一份汉堡出餐啦！", "你已经学会取料、切配、烹饪、装盘和交单。",
            "取料与切配", "烹饪与装盘", "完成交单", "进入游戏", () => OnPlay?.Invoke(), "再练一次", () => OnReplay?.Invoke(),
            "返回主菜单", () => OnExit?.Invoke());
    }

    void Popup(string headline, string title, string description, string a, string b, string c,
               string main, Action mainAction, string third, Action thirdAction,
               string extra = null, Action extraAction = null)
    {
        EnsureUI();
        hud.gameObject.SetActive(false);
        dialog.gameObject.SetActive(true);
        modalTag.text = headline;
        modalTitle.text = title;
        modalMessage.text = description;
        labels[0].text = a; labels[1].text = b; labels[2].text = c;
        primaryText.text = main; primaryAction = mainAction;
        secondaryText.text = third; secondaryAction = thirdAction;
        tertiaryText.text = extra ?? ""; tertiaryAction = extraAction;
        tertiary.gameObject.SetActive(extraAction != null);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(primary.gameObject);
    }

    void SetVisibleMarker(bool visible)
    {
        if (targetBadge.gameObject.activeSelf == visible) return;
        targetBadge.gameObject.SetActive(visible);
        foreach (var corner in brackets) corner.gameObject.SetActive(visible);
    }

    void LateUpdate()
    {
        if (!ready || !hud.gameObject.activeInHierarchy) return;
        if (sceneCamera == null) sceneCamera = Camera.main;
        if (focus == null || sceneCamera == null || !focus.gameObject.activeInHierarchy)
        {
            SetVisibleMarker(false); return;
        }
        Vector3 center = focus.position;
        float halfX = .49f, halfZ = .49f;
        if (focusCollider != null)
        {
            var bounds = focusCollider.bounds;
            center = bounds.center;
            center.y = bounds.max.y;
            halfX = Mathf.Clamp(bounds.extents.x, .3f, 1.1f);
            halfZ = Mathf.Clamp(bounds.extents.z, .3f, 1.1f);
        }
        // 摄像机移动结束后再定位；屏幕像素需除以 Canvas 的缩放系数。
        float l = float.MaxValue, r = float.MinValue, bottom = float.MaxValue, top = float.MinValue;
        float scale = Mathf.Max(.001f, canvas.scaleFactor);
        for (int k=0; k<4; k++)
        {
            var world = center + new Vector3(k%2==0 ? -halfX : halfX, 0, k<2 ? -halfZ : halfZ);
            Vector3 px = sceneCamera.WorldToScreenPoint(world);
            if (px.z <= 0) { SetVisibleMarker(false); return; }
            float x = (px.x - Screen.width * .5f) / scale;
            float y = (px.y - Screen.height * .5f) / scale;
            l = Mathf.Min(l,x); r = Mathf.Max(r,x);
            bottom = Mathf.Min(bottom,y); top = Mathf.Max(top,y);
        }
        SetVisibleMarker(true);
        // 提示条放在目标反方向，保留可操作区域。
        if (note.gameObject.activeSelf)
        {
            bool lowTarget = top + bottom < 0;
            Pin(note, .5f, lowTarget ? 1 : 0, 0, lowTarget ? -134 : 200);
        }
        float p = 6 + 2.5f * Mathf.Sin(Time.unscaledTime*4.3f);
        brackets[0].anchoredPosition = new Vector2(l-p,top+p);
        brackets[1].anchoredPosition = new Vector2(r+p,top+p);
        brackets[2].anchoredPosition = new Vector2(l-p,bottom-p);
        brackets[3].anchoredPosition = new Vector2(r+p,bottom-p);
        float halfHeight = Screen.height * .5f / scale;
        float halfWidth = Screen.width * .5f / scale;
        // 给切菜台和炉灶原有的世界空间进度条留白。
        float badgeY = top + p + ((currentStep == 2 || currentStep == 3) ? 78 : 32);
        if (badgeY > halfHeight-123) badgeY = bottom-p-32;
        targetBadge.anchoredPosition = new Vector2(Mathf.Clamp((l+r)*.5f,-halfWidth+96,halfWidth-96),badgeY);
    }

    void OnEnable()
    {
        if (canvas != null) canvas.gameObject.SetActive(true);
    }

    void OnDisable()
    {
        if (canvas != null) canvas.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
        if (round != null) Destroy(round);
        if (mask != null) Destroy(mask);
        if (font != null && ownsFont) Destroy(font);
    }
}
