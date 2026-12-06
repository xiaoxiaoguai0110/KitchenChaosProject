using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 全局食材配置索引表。
/// NGO 的 RPC 无法直接序列化 ScriptableObject 引用，因此统一通过该列表的下标进行网络传输。
/// </summary>
[CreateAssetMenu(fileName = "KitchenObjectListSO", menuName = "KitchenChaos/KitchenObjectListSO")]
public class KitchenObjectListSO : ScriptableObject
{
    public List<KitchenObjectSO> kitchenObjectSOList = new List<KitchenObjectSO>();
}
