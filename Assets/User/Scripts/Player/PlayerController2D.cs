using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class PlayerController2D : MonoBehaviour
{
    [Header("移动设置")]
    public float moveSpeed = 8f;
    public float jumpForce = 16f;

    [Header("地面检测")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;
    public LayerMask groundLayer;

    [Header("动画")]
    public Animator anim; // 拖入角色动画器

    // 组件引用
    private Rigidbody2D rb;
    private bool isGrounded;

    // 动画专用：记录上一帧的朝向（Y 变量来源）
    private float lastMoveDir = 1; // 默认朝右

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        // 如果没手动拖入动画器，自动获取子物体的动画器
        if (anim == null)
            anim = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        // 地面检测
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        // 跳跃
        if (Input.GetButtonDown("Jump") && isGrounded)
        {
            Jump();
        }

        // 动画更新（每帧都更新）
        UpdateAnimations();
    }

    void FixedUpdate()
    {
        Move();
    }

    void Move()
    {
        float horizontalInput = Input.GetAxisRaw("Horizontal");
        rb.velocity = new Vector2(horizontalInput * moveSpeed, rb.velocity.y);
    }

    void Jump()
    {
        rb.velocity = new Vector2(rb.velocity.x, 0);
        rb.AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse);
    }

    #region 动画逻辑（你要的混合树核心）
    void UpdateAnimations()
    {
        // 1. 获取当前移动输入 X（混合树 X 变量）
        float moveX = Input.GetAxisRaw("Horizontal");

        // 2. 记录上一帧方向（混合树 Y 变量）
        // 只有在玩家真正移动时，才更新朝向
        if (Mathf.Abs(moveX) > 0.1f)
        {
            lastMoveDir = moveX;
        }

        // 3. 传给动画器
        anim.SetFloat("X", moveX);
        anim.SetFloat("Y", lastMoveDir);
    }
    #endregion

    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
