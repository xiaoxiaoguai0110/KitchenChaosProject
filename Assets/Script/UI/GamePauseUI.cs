using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GamePauseUI : MonoBehaviour
{
    [SerializeField] private GameObject uiParent;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private Button settingButton;
    [SerializeField] private UIPopupAnimator popupAnimator;
    private GameManager subscribedGameManager;
    private Button cancelButton;
    private Button confirmButton;
    private GameObject regular, confirmation;
    private TextMeshProUGUI title, caption, keyTip, confirmTitle, confirmDescription, confirmCaption;
    private bool pendingRestart;

    private void Awake()
    {
        var fontSample = resumeButton != null ? resumeButton.GetComponentInChildren<TextMeshProUGUI>(true) : null;
        var s = CozyRoundOverlay.Make(uiParent, fontSample, "CozyPausePanel", 730, 702);
        if (s == null)
        {
            EnsureLegacyRestartButton();
            return;
        }
        var body = CozyRoundOverlay.Rect(s.Panel,"PauseActions",0,0,730,702);
        regular = body.gameObject;
        CozyRoundOverlay.Stamp(body,"PauseClock",254,false);
        title = CozyRoundOverlay.Label(s,body,"PauseTitle","先歇一会儿",0,149,620,93,61,CozyRoundOverlay.Ink,true);
        caption = CozyRoundOverlay.Label(s,body,"PauseCaption","厨房暂停了，回来再接着做。",0,84,620,42,26,CozyRoundOverlay.Quiet);
        resumeButton = CozyRoundOverlay.Choice(s,body,"ResumeButton","继续游戏",0,12,522,64,true);
        settingButton = CozyRoundOverlay.Choice(s,body,"SettingsButton","设置",0,-68,522,64,false);
        restartButton = CozyRoundOverlay.Choice(s,body,"RestartButton","重新开始",0,-148,522,64,false);
        menuButton = CozyRoundOverlay.Choice(s,body,"ReturnButton","返回主菜单",0,-228,522,64,false);
        keyTip = CozyRoundOverlay.Label(s,body,"ResumeBinding","",0,-298,580,30,20,CozyRoundOverlay.Quiet,true);
        CozyRoundOverlay.VerticalNav(new[] { resumeButton,settingButton,restartButton,menuButton });

        var confirm = CozyRoundOverlay.Rect(s.Panel,"PauseConfirmation",0,0,730,702);
        confirmation = confirm.gameObject;
        CozyRoundOverlay.Stamp(confirm,"ConfirmClock",165,false);
        confirmTitle = CozyRoundOverlay.Label(s,confirm,"ConfirmationTitle","",0,53,640,86,49,CozyRoundOverlay.Ink,true);
        confirmDescription = CozyRoundOverlay.Label(s,confirm,"ConfirmationDescription","本局进度不会保留。",0,-28,640,44,27,CozyRoundOverlay.Quiet);
        cancelButton = CozyRoundOverlay.Choice(s,confirm,"CancelConfirmation","继续这局",-148,-147,270,66,true);
        confirmButton = CozyRoundOverlay.Choice(s,confirm,"AcceptConfirmation","确认",148,-147,270,66,false);
        confirmCaption = confirmButton.GetComponentInChildren<TextMeshProUGUI>(true);
        CozyRoundOverlay.PairNav(cancelButton,confirmButton);
        confirmation.SetActive(false);
    }

    private void Start()
    {
        Hide();
        SubscribeToGameManager();
    }

    private void OnEnable()
    {
        SubscribeToGameManager();
        resumeButton?.onClick.AddListener(ResumeGame);
        restartButton?.onClick.AddListener(RequestRestart);
        menuButton?.onClick.AddListener(RequestReturnToMenu);
        settingButton?.onClick.AddListener(OpenSettings);
        cancelButton?.onClick.AddListener(CancelConfirmation);
        confirmButton?.onClick.AddListener(AcceptConfirmation);
    }

    private void OnDisable()
    {
        UnsubscribeFromGameManager();
        resumeButton?.onClick.RemoveListener(ResumeGame);
        restartButton?.onClick.RemoveListener(RequestRestart);
        menuButton?.onClick.RemoveListener(RequestReturnToMenu);
        settingButton?.onClick.RemoveListener(OpenSettings);
        cancelButton?.onClick.RemoveListener(CancelConfirmation);
        confirmButton?.onClick.RemoveListener(AcceptConfirmation);
    }

    private void LateUpdate()
    {
        if (regular == null || uiParent == null || !uiParent.activeInHierarchy || EventSystem.current == null)
            return;
        var selected = EventSystem.current.currentSelectedGameObject;
        if (selected == null || !selected.activeInHierarchy)
        {
            if (confirmation.activeSelf) cancelButton.Select();
            else resumeButton.Select();
        }
    }

    private void SubscribeToGameManager()
    {
        if (subscribedGameManager != null || GameManager.Instance == null)
            return;
        subscribedGameManager = GameManager.Instance;
        subscribedGameManager.OnGamePaused += GameManager_OnGamePaused;
        subscribedGameManager.OnGameUnpaused += GameManager_OnGameUnpaused;
    }

    private void UnsubscribeFromGameManager()
    {
        if (subscribedGameManager == null)
            return;
        subscribedGameManager.OnGamePaused -= GameManager_OnGamePaused;
        subscribedGameManager.OnGameUnpaused -= GameManager_OnGameUnpaused;
        subscribedGameManager = null;
    }

    private void GameManager_OnGameUnpaused(object sender, System.EventArgs e) { Hide(); }
    private void GameManager_OnGamePaused(object sender, System.EventArgs e) { Show(); }

    private void Show()
    {
        if (regular != null)
        {
            regular.SetActive(true);
            confirmation.SetActive(false);
            bool online = GameModeSelection.Current == GameMode.OnlineMultiplayer;
            title.text = online ? "游戏菜单" : "先歇一会儿";
            caption.text = online ? "你正处于联机模式。队友仍可操作。" : "厨房暂停了，回来再接着做。";
            var binding = GameInput.Instance != null
                ? CozyGameplayHudStyle.ShortKey(GameInput.Instance.GetBindingDisplayString(GameInput.BindingType.Pause)) : null;
            keyTip.text = string.IsNullOrEmpty(binding) || binding == "--" ? "" : binding + "   返回游戏";
        }
        uiParent.SetActive(true);
        popupAnimator?.PlayShow();
        resumeButton?.Select();
    }

    private void Hide() { uiParent.SetActive(false); }
    private void ResumeGame() { GameManager.Instance.ToggleGame(); }
    private void OpenSettings() { if (SettingsUI.Instance != null) SettingsUI.Instance.Show(); }

    private void RequestRestart()
    {
        if (confirmation == null) Loader.Load(Loader.Scene.GameScene);
        else AskConfirmation(true);
    }

    private void RequestReturnToMenu()
    {
        if (confirmation == null) Loader.Load(Loader.Scene.GameMenuScene);
        else AskConfirmation(false);
    }

    private void AskConfirmation(bool restart)
    {
        pendingRestart = restart;
        confirmTitle.text = restart ? "重新开始这一局？" : "返回主菜单？";
        confirmDescription.text = GameModeSelection.Current == GameMode.OnlineMultiplayer
            ? "你将退出当前对局，确认后不可撤销。" : "本局进度不会保留。";
        confirmCaption.text = restart ? "重新开始" : "返回主菜单";
        regular.SetActive(false);
        confirmation.SetActive(true);
        cancelButton.Select();
    }

    private void CancelConfirmation()
    {
        confirmation.SetActive(false);
        regular.SetActive(true);
        if (pendingRestart) restartButton.Select(); else menuButton.Select();
    }

    private void AcceptConfirmation()
    {
        Loader.Load(pendingRestart ? Loader.Scene.GameScene : Loader.Scene.GameMenuScene);
    }

    private void EnsureLegacyRestartButton()
    {
        if (restartButton != null || menuButton == null)
            return;
        restartButton = Instantiate(menuButton, menuButton.transform.parent);
        restartButton.name = "RestartButton";
        restartButton.onClick = new Button.ButtonClickedEvent();
        TextMeshProUGUI label = restartButton.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null) label.text = "重新开始";
        if (resumeButton != null && resumeButton.transform is RectTransform a) a.anchoredPosition = new Vector2(0f,95f);
        if (restartButton.transform is RectTransform b) b.anchoredPosition = Vector2.zero;
        if (settingButton != null && settingButton.transform is RectTransform c) c.anchoredPosition = new Vector2(0f,-95f);
        if (menuButton.transform is RectTransform d) d.anchoredPosition = new Vector2(0f,-190f);
    }
}

