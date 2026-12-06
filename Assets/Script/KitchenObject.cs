using Unity.Netcode;
using UnityEngine;

public class KitchenObject : NetworkBehaviour
{
    [SerializeField] private KitchenObjectSO kitchenObjectSO;

    private FollowTransform followTransform;

    private void Awake()
    {
        followTransform = GetComponent<FollowTransform>();
    }

    public KitchenObjectSO GetKitchenObjectSO()
    {
        return kitchenObjectSO;
    }

    /// <summary>
    /// 将物品绑定到容器挂点：联机模式优先使用 FollowTransform 避免跨客户端改父节点，单机保持原 SetParent 行为。
    /// </summary>
    public void AttachToHolder(KitchenObjectHolder holder)
    {
        if (holder == null)
            return;

        Transform holdPoint = holder.GetHoldPoint();
        if (holdPoint == null)
            return;

        if (IsSpawned)
        {
            if (followTransform == null)
                followTransform = GetComponent<FollowTransform>() ?? gameObject.AddComponent<FollowTransform>();
            followTransform.SetTargetTransform(holdPoint);
        }
        else
        {
            transform.SetParent(holdPoint);
            transform.localPosition = Vector3.zero;
        }
    }
}
