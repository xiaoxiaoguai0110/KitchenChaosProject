using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class BakingHudReadout : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private Image roundFill;
    [SerializeField] private CanvasGroup scorePanel;
    private int shownScore = -1;

    private void Awake()
    {
        if (CozyGameplayHudStyle.Applies(this) && scoreText != null && scorePanel != null
            && scorePanel.transform is RectTransform rect)
            CozyGameplayHudStyle.Score(rect, scoreText);
    }

    private void LateUpdate()
    {
        var game = GameManager.Instance;
        // 订单未设置独立过期时间；绿条显示现有的整局剩余时间，不新增玩法规则。
        if (roundFill != null && game != null)
            roundFill.fillAmount = game.IsGamePlayingState()
                ? Mathf.Clamp01(game.GetGamePlayingTimerNormalized()) : 1f;
        if (scoreText == null || scorePanel == null) return;
        bool playing = game != null && game.IsGamePlayingState();
        scorePanel.alpha = playing ? 1f : 0f;
        if (!playing || OrderManager.Instance == null) return;
        int score = OrderManager.Instance.GetLiveScore();
        if (shownScore == score) return;
        shownScore = score;
        scoreText.SetText("{0:0}", score);
    }
}

