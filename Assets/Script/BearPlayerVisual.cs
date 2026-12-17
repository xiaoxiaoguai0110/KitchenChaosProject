using UnityEngine;

[DisallowMultipleComponent]
public sealed class BearPlayerVisual : MonoBehaviour
{
    private static readonly int Walking = Animator.StringToHash("Walking");
    [SerializeField] private Player player;
    [SerializeField] private Transform p1;
    [SerializeField] private Transform p2;
    [SerializeField, HideInInspector] private Vector3 p1HoldInPlayer;
    [SerializeField, HideInInspector] private Vector3 p2HoldInPlayer;
    private readonly Animator[] rigs = new Animator[2];
    private readonly bool[] attempted = new bool[2];
    private static BearHoldPointSettings sharedHoldPoints;
    private int selected = -1;
    private float stride;
    private float gait;

    private void OnEnable()
    {
        selected = -1;
        stride = gait = 0f;
        SelectVariant();
    }

    private void Update()
    {
        if (!SelectVariant()) return;
        Animator rig = rigs[selected];
        if (rig != null)
            rig.SetBool(Walking, player.IsWalking && player.MovementSpeedNormalized > .05f);
    }

    private void LateUpdate()
    {
        if (!SelectVariant() || rigs[selected] != null) return;
        Transform skin = selected == 0 ? p1 : p2;
        // 仅在新版资源不可用时，旧外观才保留原来的弹跳；骨骼动画不叠加这层偏移。
        float speed = player.IsWalking ? Mathf.Clamp01(player.MovementSpeedNormalized) : 0f;
        gait = Mathf.MoveTowards(gait, speed, 8f * Time.deltaTime);
        stride = Mathf.Repeat(stride + Time.deltaTime * Mathf.Lerp(10f, 16f, gait), 2f * Mathf.PI);
        float bob = Mathf.Abs(Mathf.Sin(stride)) * 0.038f * gait;
        float breathing = Mathf.Sin(Time.time * 2.7f) * .012f * (1f - gait);
        skin.localPosition = Vector3.up * bob;
        skin.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(stride) * 3.5f * gait);
        skin.localScale = new Vector3(1f - breathing * .35f, 1f + breathing, 1f - breathing * .35f);
    }

    private void LoadRig(int slot, Transform skin)
    {
        if (attempted[slot]) return;
        attempted[slot] = true;
        var prefab = Resources.Load<GameObject>(slot == 0 ? "QBearP1Visual" : "QBearP2Visual");
        if (prefab == null) return;
        var source = prefab.GetComponentInChildren<Animator>(true);
        if (source == null || source.runtimeAnimatorController == null) return;

        // 新骨架仅挂到视觉子节点，角色根节点、碰撞体和端菜挂点仍由原玩法控制。
        var legacy = skin.GetComponentsInChildren<Renderer>(true);
        skin.localPosition = Vector3.zero;
        skin.localRotation = Quaternion.identity;
        skin.localScale = Vector3.one;
        var appearance = Instantiate(prefab, skin, false);
        foreach (Transform part in appearance.GetComponentsInChildren<Transform>(true))
            part.gameObject.layer = skin.gameObject.layer;
        rigs[slot] = appearance.GetComponentInChildren<Animator>(true);
        foreach (Renderer renderer in legacy)
            renderer.enabled = false;
    }

    private bool SelectVariant()
    {
        if (player == null || p1 == null || p2 == null) return false;
        // 不增加网络组件；本地和联机继续沿用原来的角色分配规则。
        int slot = player.IsSpawned ? (int)(player.OwnerClientId % 2UL) : (player.PlayerIndex == 1 ? 1 : 0);
        if (slot == selected) return true;
        selected = slot;
        p1.gameObject.SetActive(slot == 0);
        p2.gameObject.SetActive(slot == 1);
        LoadRig(slot, slot == 0 ? p1 : p2);
        ApplyHoldPosition(slot);
        return true;
    }

    private void ApplyHoldPosition(int slot)
    {
        Transform hold = player.GetHoldPoint();
        if (hold == null) return;

        // 单人和联机读同一个资源；旧场景值只在资源缺失时兜底。
        if (sharedHoldPoints == null)
            sharedHoldPoints = Resources.Load<BearHoldPointSettings>(BearHoldPointSettings.ResourceName);
        Vector3 offset = sharedHoldPoints != null
            ? sharedHoldPoints.GetLocalPosition(slot)
            : (slot == 0 ? p1HoldInPlayer : p2HoldInPlayer);
        hold.position = player.transform.TransformPoint(offset);
    }
}

