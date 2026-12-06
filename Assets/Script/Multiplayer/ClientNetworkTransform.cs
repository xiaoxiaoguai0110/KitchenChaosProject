using Unity.Netcode.Components;
using UnityEngine;

/// <summary>
/// 客户端权威的 NetworkTransform。
/// 由拥有者（Owner）客户端直接驱动角色位置与朝向同步，避免本地移动操作产生高延迟手感。
/// </summary>
[DisallowMultipleComponent]
public class ClientNetworkTransform : NetworkTransform
{
    protected override bool OnIsServerAuthoritative()
    {
        return false;
    }
}
