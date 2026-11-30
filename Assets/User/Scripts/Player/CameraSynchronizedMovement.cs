using UnityEngine;

/// <summary>
/// 相机与角色保持固定的相对偏移，实现完美同步位移（无漂移、无抖动）
/// </summary>
public class CameraFollowFixedOffset : MonoBehaviour
{
    [Header("跟随目标")]
    [Tooltip("要跟随的角色（带有 PlayerController2D）")]
    public Transform target;
    private Transform Lasttarget;

    [Header("跟随轴向")]
    [Tooltip("是否在X轴上跟随")]
    public bool followX = true;
    [Tooltip("是否在Y轴上跟随")]
    public bool followY = true;
    [Tooltip("是否在Z轴上跟随（2D游戏通常不需要）")]
    public bool followZ = false;

    private Vector3 offset;        // 相机相对于角色的初始偏移

    private void Start()
    {
        Lasttarget = target;
    }

    void LateUpdate()
    {
        offset = Lasttarget.position - target.position;

        // 计算理论上的相机位置（角色位置 + 初始偏移）
        Vector3 desiredPos = target.position + offset;
        desiredPos.z = -10;

        // 按轴向屏蔽
        Vector3 currentPos = transform.position;
        if (!followX) desiredPos.x = currentPos.x + offset.x;


        // 直接设置相机位置（无增量，无累积）
        transform.position = desiredPos;

        Debug.Log(desiredPos);

        Lasttarget = target;
    }
    
}