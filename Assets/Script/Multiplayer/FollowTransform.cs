using UnityEngine;

/// <summary>
/// 轻量级目标跟随组件。
/// NGO 不建议在运行时频繁跨客户端修改 NetworkObject 的 Transform 父子层级，
/// 因此联机状态下由该组件在 LateUpdate 中将食材贴合到角色或柜台的 holdPoint。
/// </summary>
public class FollowTransform : MonoBehaviour
{
    private Transform targetTransform;

    public void SetTargetTransform(Transform target)
    {
        targetTransform = target;
        SyncImmediately();
    }

    public Transform GetTargetTransform()
    {
        return targetTransform;
    }

    private void LateUpdate()
    {
        SyncImmediately();
    }

    private void SyncImmediately()
    {
        if (targetTransform == null)
            return;

        transform.position = targetTransform.position;
        transform.rotation = targetTransform.rotation;
    }
}
