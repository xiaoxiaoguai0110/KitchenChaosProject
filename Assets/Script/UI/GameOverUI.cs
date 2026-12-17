using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameOverUI : MonoBehaviour
{
    [SerializeField] private GameObject uiParent;
    [SerializeField] private TextMeshProUGUI numberText;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private UIPopupAnimator popupAnimator;
    private GameManager subscribedGameManager;
    private TextMeshProUGUI scoreText, deliveredText, missedText, captionText;

    private void Awake()
    {
        var s = CozyRoundOverlay.Make(uiParent,numberText,"CozyResultPanel",966,663);
        if (s == null)
        {
            ConfigureSummaryText();
            return;
        }
        CozyRoundOverlay.Stamp(s.Panel,"CloseOfDay",241,true);
        CozyRoundOverlay.Label(s,s.Panel,"ResultTitle","今天的厨房收工啦",0,145,846,91,63,CozyRoundOverlay.Ink,true);
        captionText = CozyRoundOverlay.Label(s,s.Panel,"ResultCaption","辛苦啦，下次再来做点好吃的。",0,64,846,45,28,CozyRoundOverlay.Quiet);
        scoreText = CozyRoundOverlay.Stat(s,"本局得分",-257);
        deliveredText = CozyRoundOverlay.Stat(s,"成功出餐",0);
        missedText = CozyRoundOverlay.Stat(s,"失败订单",257);
        menuButton = CozyRoundOverlay.Choice(s,s.Panel,"GameOverMenuButton","返回主菜单",-197,-215,362,74,false);
        restartButton = CozyRoundOverlay.Choice(s,s.Panel,"GameOverRestartButton","再开一局",197,-215,362,74,true);
        CozyRoundOverlay.PairNav(menuButton,restartButton);
    }

    private void Start()
    {
        Hide();
        SubscribeToGameManager();
    }

    private void OnEnable()
    {
        SubscribeToGameManager();
        restartButton?.onClick.AddListener(RestartGame);
        menuButton?.onClick.AddListener(ReturnToMenu);
    }

    private void OnDisable()
    {
        UnsubscribeFromGameManager();
        restartButton?.onClick.RemoveListener(RestartGame);
        menuButton?.onClick.RemoveListener(ReturnToMenu);
    }

    private void SubscribeToGameManager()
    {
        if (subscribedGameManager != null || GameManager.Instance == null)
            return;
        subscribedGameManager = GameManager.Instance;
        subscribedGameManager.OnStateChanged += GameManager_OnStateChanged;
    }

    private void UnsubscribeFromGameManager()
    {
        if (subscribedGameManager == null)
            return;
        subscribedGameManager.OnStateChanged -= GameManager_OnStateChanged;
        subscribedGameManager = null;
    }

    private void GameManager_OnStateChanged(object sender, System.EventArgs e)
    {
        if (GameManager.Instance.IsGameOverState()) Show();
    }

    private void Show()
    {
        var orderManager = OrderManager.Instance;
        if (orderManager != null)
        {
            int delivered = orderManager.GetSuccessDeliveryCount();
            int failed = orderManager.GetFinalFailedOrderCount();
            int score = orderManager.GetFinalScore();
            if (scoreText != null)
            {
                scoreText.text = score.ToString();
                deliveredText.text = delivered.ToString();
                missedText.text = failed.ToString();
                captionText.text = delivered > 0
                    ? "谢谢你们，把热腾腾的料理端上桌。"
                    : "辛苦啦，下次再来做点好吃的。";
            }
            else if (numberText != null)
                numberText.text = $"成功出餐  {delivered}\n失败订单  {failed}\n最终分数  {score}";
        }
        uiParent.SetActive(true);
        popupAnimator?.PlayShow();
        restartButton?.Select();
    }

    private void Hide() { uiParent.SetActive(false); }
    private void RestartGame() { Loader.Load(Loader.Scene.GameScene); }
    private void ReturnToMenu() { Loader.Load(Loader.Scene.GameMenuScene); }

    private void ConfigureSummaryText()
    {
        if (numberText == null)
            return;
        numberText.fontSize = 38f;
        numberText.enableWordWrapping = false;
        numberText.alignment = TextAlignmentOptions.Center;
        numberText.rectTransform.sizeDelta = new Vector2(480f,170f);
        if (uiParent == null) return;
        foreach (TextMeshProUGUI text in uiParent.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (text.gameObject.name != "LabelText") continue;
            text.text = "结算统计";
            break;
        }
    }
}

