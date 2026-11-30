using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class FollowOrFlee : MonoBehaviour
{
    [Header("玩家设置")]
    public Transform player;
    public float detectRange = 8f;

    [Header("速度设置")]
    public float chaseSpeed = 5f;
    public float fleeSpeed = 4f;
    public float fleeDistance = 3f;
    // 玩家移动判定阈值（大于该值判定为正在移动）
    public float playerMoveThreshold = 0.1f;

    [Header("地图边界")]
    public PolygonCollider2D mapBoundary;

    private Rigidbody2D _rb;
    private Rigidbody2D _playerRb;

    private void Start()
    {
        _rb = GetComponent<Rigidbody2D>();
        // 获取玩家刚体，用速度判断是否移动，比位置差值更稳定
        if (player != null)
            _playerRb = player.GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        if (player == null || _playerRb == null)
        {
            _rb.velocity = Vector2.zero;
            return;
        }

        float distance = Vector2.Distance(transform.position, player.position);
        // 超出检测范围 停止移动
        if (distance > detectRange)
        {
            _rb.velocity = Vector2.zero;
            return;
        }

        // 通过玩家刚体速度判断是否在移动（精准稳定）
        bool playerIsMoving = _playerRb.velocity.magnitude > playerMoveThreshold;

        if (playerIsMoving)
        {
            ChasePlayer();
        }
        else
        {
            FleeFromPlayer();
        }
    }

    // 追击玩家
    private void ChasePlayer()
    {
        Vector2 dir = (player.position - transform.position).normalized;
        _rb.velocity = dir * chaseSpeed;
    }

    // 远离玩家
    private void FleeFromPlayer()
    {
        Vector2 fleeDir = (transform.position - player.position).normalized;
        Vector2 targetPos = (Vector2)transform.position + fleeDir * fleeDistance;

        // 边界检测，越界则停止
        if (mapBoundary != null && !mapBoundary.OverlapPoint(targetPos))
        {
            _rb.velocity = Vector2.zero;
            return;
        }

        Vector2 dir = (targetPos - (Vector2)transform.position).normalized;
        _rb.velocity = dir * fleeSpeed;
    }

    private void OnDrawGizmosSelected()
    {
        // 绘制检测范围
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, detectRange);

        // 绘制地图边界
        if (mapBoundary != null)
        {
            Gizmos.color = Color.green;
            Vector2[] points = mapBoundary.points;
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 p1 = mapBoundary.transform.TransformPoint(points[i]);
                Vector2 p2 = mapBoundary.transform.TransformPoint(points[(i + 1) % points.Length]);
                Gizmos.DrawLine(p1, p2);
            }
        }
    }
}
