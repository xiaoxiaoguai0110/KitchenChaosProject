using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class LanRoomMenu : MonoBehaviour
{
    private enum ScreenMode { Choose, Create, Join, Waiting }
    private static readonly Color Brown = new Color32(46, 29, 20, 255);
    private static readonly Color Dark = new Color32(73, 45, 26, 255);
    private static readonly Color Cream = new Color32(255, 241, 210, 255);
    private static readonly Color Orange = new Color32(234, 102, 20, 255);
    private static readonly Color Teal = new Color32(5, 105, 89, 255);

    private Button online, primary, secondary, option, back;
    private TextMeshProUGUI title, details, status, code, primaryLabel, secondaryLabel, optionLabel, backLabel;
    private TMP_InputField input;
    private TMP_FontAsset font;
    private GameObject overlay;
    private ScreenMode mode;
    private bool localOnly;

    public void Initialize(Button template, Button settings, Button quit, GameObject singlePlayerPanel)
    {
        var card = (RectTransform)template.transform.parent;
        var templateText = template.GetComponentInChildren<TextMeshProUGUI>(true);
        font = templateText != null ? templateText.font : TMP_Settings.defaultFontAsset;

        card.sizeDelta += new Vector2(0, 105);
        foreach (string name in new[] { "MenuCardBorder", "MenuCardShadow" })
            if (card.parent.Find(name) is RectTransform decoration)
                decoration.sizeDelta += new Vector2(0, 105);
        Shift(settings, -105);
        Shift(quit, -105);

        online = Instantiate(template, card);
        online.name = "OnlineRoomButton";
        online.onClick = new Button.ButtonClickedEvent();
        Shift(online, -110);
        var labels = online.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (labels.Length > 0) { labels[0].font = font; labels[0].text = "在线联机"; }
        if (labels.Length > 1) { labels[1].font = font; labels[1].text = "创建房间或输入房间码"; }
        online.onClick.AddListener(() => Show(ScreenMode.Choose));

        var layer = MakeRect("Online Room Overlay", singlePlayerPanel.transform.parent);
        overlay = layer.gameObject;
        layer.anchorMin = Vector2.zero;
        layer.anchorMax = Vector2.one;
        layer.offsetMin = layer.offsetMax = Vector2.zero;
        layer.SetAsLastSibling();
        layer.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .66f);
        var panel = MakeRect("Room Card", layer, 650, 548);
        panel.gameObject.AddComponent<Image>().color = Brown;
        var strip = MakeRect("Accent", panel, 650, 9, 0, 269);
        strip.gameObject.AddComponent<Image>().color = Orange;
        title = Label(panel, "Title", 52, 560, 72, 192);
        details = Label(panel, "Details", 26, 544, 74, 113);
        details.enableWordWrapping = true;
        status = Label(panel, "Status", 22, 548, 48, -134);
        code = Label(panel, "Room Code", 36, 554, 60, 29);
        primary = MakeButton(panel, "Primary", -18, Orange, out primaryLabel);
        secondary = MakeButton(panel, "Secondary", -97, Teal, out secondaryLabel);
        option = MakeButton(panel, "Option", 53, Dark, out optionLabel);
        back = MakeButton(panel, "Back", -209, Dark, out backLabel);

        var field = MakeRect("Code Input", panel, 520, 59, 0, 53);
        field.gameObject.AddComponent<Image>().color = Dark;
        var viewport = MakeRect("Viewport", field, 486, 52);
        viewport.gameObject.AddComponent<RectMask2D>();
        var value = Label(viewport, "Code Value", 30, 478, 48, 0);
        var placeholder = Label(viewport, "Placeholder", 25, 478, 48, 0);
        placeholder.text = "粘贴房间码";
        placeholder.color = new Color32(193, 167, 139, 255);
        input = field.gameObject.AddComponent<TMP_InputField>();
        input.textViewport = viewport;
        input.textComponent = value;
        input.placeholder = placeholder;
        input.targetGraphic = field.GetComponent<Image>();
        input.characterLimit = 32;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.onSubmit.AddListener(_ => { if (mode == ScreenMode.Join) Begin(false); });

        primary.onClick.AddListener(PrimaryClicked);
        secondary.onClick.AddListener(() => Show(ScreenMode.Join));
        back.onClick.AddListener(GoBack);
        option.onClick.AddListener(() => { localOnly = !localOnly; Render(); });
        overlay.SetActive(false);
    }

    private void Update()
    {
        if (overlay == null || !overlay.activeSelf || mode != ScreenMode.Waiting)
            return;
        var room = LanRoomSession.Current;
        if (room == null)
            return;
        status.text = room.Status;
        primary.interactable = room.IsHostRoom && room.IsWaiting;
    }

    private void PrimaryClicked()
    {
        switch (mode)
        {
            case ScreenMode.Choose: Show(ScreenMode.Create); break;
            case ScreenMode.Create: Begin(true); break;
            case ScreenMode.Join: Begin(false); break;
            case ScreenMode.Waiting:
                if (LanRoomSession.Current != null && LanRoomSession.Current.IsHostRoom)
                {
                    GUIUtility.systemCopyBuffer = LanRoomSession.Current.Code;
                    details.text = "已复制房间码，把它发给另一位玩家。";
                }
                break;
        }
    }

    private void Begin(bool host)
    {
        if (!LanRoomSession.StartRoom(host, localOnly, input.text, out string error))
        {
            status.text = error;
            return;
        }
        Show(ScreenMode.Waiting);
    }

    private void GoBack()
    {
        if (mode == ScreenMode.Waiting)
            LanRoomSession.Current?.Leave(false);
        if (mode == ScreenMode.Choose || mode == ScreenMode.Waiting)
        {
            overlay.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(online.gameObject);
        }
        else
            Show(ScreenMode.Choose);
    }

    private void Show(ScreenMode target)
    {
        mode = target;
        overlay.SetActive(true);
        overlay.transform.SetAsLastSibling();
        Render();
        EventSystem.current?.SetSelectedGameObject(
            mode == ScreenMode.Join ? input.gameObject : (primary.gameObject.activeSelf ? primary.gameObject : back.gameObject));
    }

    private void Render()
    {
        input.gameObject.SetActive(mode == ScreenMode.Join);
        option.gameObject.SetActive(mode == ScreenMode.Create);
        secondary.gameObject.SetActive(mode == ScreenMode.Choose);
        var room = LanRoomSession.Current;
        bool waitingHost = mode == ScreenMode.Waiting && room != null && room.IsHostRoom;
        code.gameObject.SetActive(waitingHost);
        primary.gameObject.SetActive(mode != ScreenMode.Waiting || waitingHost);
        primary.interactable = true;
        status.text = "";
        backLabel.text = mode == ScreenMode.Waiting ? "退出等待" : "返回";
        switch (mode)
        {
            case ScreenMode.Choose:
                title.text = "在线联机";
                details.text = "与另一位厨师组队，两人到齐后自动开局。";
                primaryLabel.text = "创建房间";
                secondaryLabel.text = "加入房间";
                break;
            case ScreenMode.Create:
                title.text = "创建房间";
                details.text = "创建后自动生成房间码。";
                optionLabel.text = localOnly ? "范围：本机双开（点击切换）" : "范围：局域网（点击切换）";
                primaryLabel.text = "创建并等待";
                break;
            case ScreenMode.Join:
                title.text = "加入房间";
                details.text = "输入房主发给你的房间码。";
                primaryLabel.text = "加入并等待";
                break;
            case ScreenMode.Waiting:
                title.text = "等待开局";
                details.text = waitingHost ? "把房间码发给另一位玩家。" : "正在验证房间并等待两位玩家就绪。";
                code.text = waitingHost ? room.Code : "";
                status.text = room != null ? room.Status : "";
                primaryLabel.text = "复制房间码";
                break;
        }
    }

    private static void Shift(Button button, float y) =>
        ((RectTransform)button.transform).anchoredPosition += new Vector2(0, y);

    private static RectTransform MakeRect(string name, Transform parent, float w = 0, float h = 0, float x = 0, float y = 0)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.gameObject.layer = parent.gameObject.layer;
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    private TextMeshProUGUI Label(Transform parent, string name, int size, float w, float h, float y)
    {
        var label = MakeRect(name, parent, w, h, 0, y).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = size;
        label.color = Cream;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private Button MakeButton(Transform parent, string name, float y, Color color, out TextMeshProUGUI label)
    {
        var buttonRect = MakeRect(name, parent, 520, 60, 0, y);
        var image = buttonRect.gameObject.AddComponent<Image>();
        image.color = color;
        var button = buttonRect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        label = Label(buttonRect, name + " Label", 29, 500, 58, 0);
        return button;
    }
}
