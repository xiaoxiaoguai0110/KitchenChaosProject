
using UnityEngine;

[DisallowMultipleComponent]
public sealed class OakStoveMotion : MonoBehaviour
{
    [SerializeField] private StoveCounter stove;
    [SerializeField] private GameObject originalHeatSignal;
    [SerializeField] private Transform knob;
    [SerializeField] private Transform pan;
    [SerializeField] private LineRenderer heatRing;
    [SerializeField] private SpriteRenderer[] smoke = System.Array.Empty<SpriteRenderer>();

    private Quaternion knobRest;
    private Quaternion panRest;
    private float elapsed;
    private float ignition;
    private bool warning;

    private void Awake()
    {
        if (knob) knobRest = knob.localRotation;
        if (pan) panRest = pan.localRotation;
        ResetVisuals();
    }

    private void OnEnable()
    {
        if (stove) stove.OnFeedback += OnStoveFeedback;
    }

    private void OnDisable()
    {
        if (stove) stove.OnFeedback -= OnStoveFeedback;
        ResetVisuals();
    }

    private void OnStoveFeedback(object sender, StoveCounter.StoveFeedbackEventArgs e)
    {
        // 动画读原灶台的焦糊预警，不另外倒计时，也不参与食材转换。
        warning = e.FeedbackType == StoveCounter.StoveFeedbackType.BurnWarning;
    }

    private void LateUpdate()
    {
        bool hot = originalHeatSignal && originalHeatSignal.activeInHierarchy;
        if (!hot) { warning = false; elapsed = 0f; }
        float dt = GameManager.Instance != null && GameManager.Instance.IsGameSimulationRunning()
            ? Time.deltaTime : 0f;
        if (hot) elapsed += dt;
        ignition = Mathf.MoveTowards(ignition, hot ? 1f : 0f, dt * 5f);
        if (knob) knob.localRotation = knobRest * Quaternion.AngleAxis(-42f * ignition, Vector3.forward);
        if (pan)
        {
            float wobble = hot ? Mathf.Sin(elapsed * 44f) * (warning ? 1.1f : .62f) * ignition : 0f;
            pan.localRotation = panRest * Quaternion.Euler(wobble, 0f, wobble * .5f);
        }
        if (heatRing)
        {
            heatRing.enabled = hot;
            float blink = .48f + .52f * (.5f + .5f * Mathf.Sin(elapsed * 17f));
            heatRing.startColor = heatRing.endColor = warning
                ? new Color(1f, .25f, .085f, blink * ignition)
                : new Color(1f, .54f, .16f, .86f * ignition);
        }

        var camera = Camera.main;
        for (int i = 0; i < smoke.Length; i++)
        {
            var puff = smoke[i];
            if (!puff) continue;
            puff.enabled = hot;
            if (!hot) continue;
            float p = Mathf.Repeat(elapsed * .93f + i * .191f, 1f);
            float side = (i % 2 == 0 ? -1f : 1f) * .087f;
            puff.transform.localPosition = new Vector3(side + .075f * Mathf.Sin(7f * p + i),
                (warning ? .78f : .61f) * p + .08f, .062f * Mathf.Cos(6f * p + i));
            puff.transform.localScale = new Vector3(.17f + .15f * p, .21f + .19f * p, 1f);
            if (camera) puff.transform.rotation = camera.transform.rotation;
            float alpha = Mathf.Sin(p * Mathf.PI) * ignition;
            puff.color = warning ? new Color(.45f, .37f, .34f, .63f * alpha)
                                 : new Color(1f, .96f, .88f, .46f * alpha);
        }
    }

    private void ResetVisuals()
    {
        ignition = elapsed = 0f;
        warning = false;
        if (knob) knob.localRotation = knobRest;
        if (pan) pan.localRotation = panRest;
        if (heatRing) heatRing.enabled = false;
        foreach (var puff in smoke) if (puff) puff.enabled = false;
    }
}

