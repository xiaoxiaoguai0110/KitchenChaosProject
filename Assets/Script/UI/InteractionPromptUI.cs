using TMPro;
using UnityEngine;

public class InteractionPromptUI : MonoBehaviour
{
    private const float FeedbackDuration = 1.35f;

    [SerializeField] private int playerIndex;
    [SerializeField] private GameObject promptPanel;
    [SerializeField] private TextMeshProUGUI promptText;
    [SerializeField] private GameObject feedbackPanel;
    [SerializeField] private TextMeshProUGUI feedbackText;
    [SerializeField] private CanvasGroup feedbackCanvasGroup;

    private Player player;
    private GameInput subscribedInput;
    private UIFeedbackPulse feedbackPulse;
    private float feedbackTimer;
    private bool cozy;
    private float nextPromptRefresh;

    private void Awake()
    {
        if (feedbackPanel == null)
            return;

        feedbackPulse = feedbackPanel.GetComponent<UIFeedbackPulse>();
        if (feedbackPulse == null)
            feedbackPulse = feedbackPanel.AddComponent<UIFeedbackPulse>();
    }

    private void Start()
    {
        cozy = CozyGameplayHudStyle.Applies(this);
        if (cozy) CozyGameplayHudStyle.Prompts(playerIndex, promptPanel, promptText, feedbackPanel, feedbackText);
        TryBindPlayer();
        HideAll();
        RefreshPrompt();
    }

    private void OnEnable()
    {
        TryBindPlayer();
        TryBindInput();
    }

    private void OnDisable()
    {
        UnbindPlayer();
        UnbindInput();
    }

    private void Update()
    {
        if (player == null)
        {
            TryBindPlayer();
            return;
        }

        if (subscribedInput == null)
            TryBindInput();

        bool simulationRunning = GameManager.Instance != null
            && GameManager.Instance.IsGameSimulationRunning();
        if (!simulationRunning)
        {
            promptPanel.SetActive(false);
            feedbackPanel.SetActive(false);
            return;
        }

        // Counter availability can change without a selected-counter event (e.g. a plate spawns).
        if (cozy && Time.unscaledTime >= nextPromptRefresh)
        {
            nextPromptRefresh = Time.unscaledTime + .15f;
            RefreshPrompt();
        }

        if (feedbackTimer <= 0f)
            return;

        feedbackTimer -= Time.unscaledDeltaTime;
        float fadeStart = FeedbackDuration * 0.35f;
        feedbackCanvasGroup.alpha = feedbackTimer < fadeStart
            ? feedbackTimer / fadeStart
            : 1f;

        if (feedbackTimer <= 0f)
            feedbackPanel.SetActive(false);
    }

    private void TryBindPlayer()
    {
        Player resolvedPlayer = Player.GetInstance(playerIndex);
        if (resolvedPlayer == null || resolvedPlayer == player)
            return;

        UnbindPlayer();
        player = resolvedPlayer;
        player.OnSelectedCounterChanged += Player_OnSelectedCounterChanged;
        player.OnInteractionFeedback += Player_OnInteractionFeedback;
        RefreshPrompt();
    }

    private void UnbindPlayer()
    {
        if (player == null)
            return;

        player.OnSelectedCounterChanged -= Player_OnSelectedCounterChanged;
        player.OnInteractionFeedback -= Player_OnInteractionFeedback;
        player = null;
    }

    private void TryBindInput()
    {
        if (subscribedInput != null || GameInput.Instance == null)
            return;

        subscribedInput = GameInput.Instance;
        subscribedInput.OnBindingDisplayChanged += GameInput_OnBindingDisplayChanged;
    }

    private void UnbindInput()
    {
        if (subscribedInput == null)
            return;

        subscribedInput.OnBindingDisplayChanged -= GameInput_OnBindingDisplayChanged;
        subscribedInput = null;
    }

    private void GameInput_OnBindingDisplayChanged(
        object sender,
        GameInput.PlayerActionEventArgs e)
    {
        if (e.PlayerIndex == playerIndex)
            RefreshPrompt();
    }

    private void Player_OnSelectedCounterChanged(
        object sender,
        Player.SelectedCounterChangedEventArgs e)
    {
        RefreshPrompt();
    }

    private void Player_OnInteractionFeedback(
        object sender,
        Player.InteractionFeedbackEventArgs e)
    {
        feedbackText.text = e.Message;
        feedbackCanvasGroup.alpha = 1f;
        feedbackTimer = FeedbackDuration;
        feedbackPanel.SetActive(true);
        feedbackPulse?.PlayError();
    }

    private void RefreshPrompt()
    {
        BaseCounter counter = player != null ? player.GetSelectedCounter() : null;
        if (counter == null || GameInput.Instance == null)
        {
            promptPanel.SetActive(false);
            return;
        }

        if (cozy)
        {
            RefreshCozyPrompt(counter);
            return;
        }

        string interactKey = GameInput.Instance.GetBindingDisplayString(
            GameInput.BindingType.Interact,
            playerIndex);
        string message = $"[{interactKey}] 交互";

        if (counter.SupportsOperate())
        {
            string operateKey = GameInput.Instance.GetBindingDisplayString(
                GameInput.BindingType.Operate,
                playerIndex);
            message += $"    [{operateKey}] 操作";
        }

        promptText.text = message;
        promptPanel.SetActive(true);
    }

    private void RefreshCozyPrompt(BaseCounter counter)
    {
        bool canInteract = counter.CanInteract(player, out _);
        bool canOperate = counter.SupportsOperate() && counter.CanOperate(player, out _);
        bool show = (canInteract || canOperate) && GameManager.Instance != null
            && GameManager.Instance.IsGameSimulationRunning();
        if (!show)
        {
            promptPanel.SetActive(false);
            return;
        }

        var input = GameInput.Instance;
        string message = "";
        string prefix = GameModeSelection.Current == GameMode.LocalMultiplayer
            ? (playerIndex == 0 ? "<color=#AC5140>P1</color>  " : "<color=#4C6E52>P2</color>  ")
            : "";
        if (canInteract)
        {
            string key = CozyGameplayHudStyle.ShortKey(input.GetBindingDisplayString(GameInput.BindingType.Interact, playerIndex));
            string action;
            if (counter is PlatesCounter) action = "取一个盘子";
            else if (counter is ContainerCounter bin && bin.KitchenObjectSO != null)
                action = "取" + bin.KitchenObjectSO.objectName;
            else if (counter is DeliveryCounter) action = "出餐";
            else if (counter is TrashCounter) action = "丢掉";
            else action = player.IsHaveKitchenObject() ? "放置" : "拿取";
            message = "<color=#4C6E52>[" + key + "]</color> " + action;
        }
        if (canOperate)
        {
            string key = CozyGameplayHudStyle.ShortKey(input.GetBindingDisplayString(GameInput.BindingType.Operate, playerIndex));
            if (message.Length != 0) message += "   ";
            message += "<color=#4C6E52>[" + key + "]</color> 切配";
        }
        message = prefix + message;
        if (promptText.text != message) promptText.text = message;
        if (!promptPanel.activeSelf) promptPanel.SetActive(true);
    }

    private void HideAll()
    {
        promptPanel.SetActive(false);
        feedbackPanel.SetActive(false);
    }
}
