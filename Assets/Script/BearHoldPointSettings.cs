using UnityEngine;

public sealed class BearHoldPointSettings : ScriptableObject
{
    public const string ResourceName = "BearHoldPoints";

    [Tooltip("白熊端菜挂点，坐标以玩家根节点为准。")]
    [SerializeField] private Vector3 p1LocalPosition = new Vector3(0f, 0.651f, 0.695f);
    [Tooltip("棕熊端菜挂点，坐标以玩家根节点为准。")]
    [SerializeField] private Vector3 p2LocalPosition = new Vector3(0f, 0.61f, 0.674f);

    public Vector3 GetLocalPosition(int slot) => slot == 0 ? p1LocalPosition : p2LocalPosition;
}

