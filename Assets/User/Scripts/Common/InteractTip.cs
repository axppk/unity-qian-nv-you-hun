using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class InteractTip : MonoBehaviour
{
    [Header("交互设置")]
    public GameObject tipPanel;
    public GameObject playerObj;
    public KeyCode interactKey = KeyCode.E;

    [Header("提示文字设置（直接在这里编辑内容）")]
    [TextArea(3, 8)]
    public string tipContent = "按E进行交互";

    [Header("文字组件二选一赋值")]
    public TMP_Text tipTmpText;
    public Text tipUiText;

    private bool _inRange = false;
    private bool _panelOpen = false;
    private Rigidbody2D _playerRb;
    private PlayerController2D _playerCtrl;

    private void Start()
    {
        if (tipPanel != null)
            tipPanel.SetActive(false);

        if (playerObj != null)
        {
            _playerRb = playerObj.GetComponent<Rigidbody2D>();
            _playerCtrl = playerObj.GetComponent<PlayerController2D>();
        }
    }

    private void Update()
    {
        // 仅在范围内 且 交互物体自身激活时 响应按键
        if (!_inRange || !gameObject.activeSelf) return;

        if (Input.GetKeyDown(interactKey))
        {
            TogglePanel();
        }
    }

    private void FixedUpdate()
    {
        // 面板开启时冻结刚体（备用，Time.timeScale已经暂停）
        if (_panelOpen && _playerRb != null)
        {
            _playerRb.velocity = Vector2.zero;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            _inRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            _inRange = false;
            // 离开范围自动关闭面板
            if (_panelOpen)
                TogglePanel();
        }
    }

    void TogglePanel()
    {
        // 切换面板状态
        _panelOpen = !_panelOpen;

        if (tipPanel != null)
            tipPanel.SetActive(_panelOpen);

        // 打开面板：暂停游戏时间；关闭：恢复正常时间
        if (_panelOpen)
        {
            Time.timeScale = 0;
            RefreshTipText();
        }
        else
        {
            Time.timeScale = 1;
        }

        // 切换玩家脚本启用状态
        if (_playerCtrl != null)
            _playerCtrl.enabled = !_panelOpen;

        // 清空刚体速度，防止惯性
        if (_playerRb != null)
            _playerRb.velocity = Vector2.zero;

        // 面板关闭后，禁用当前交互物体，永久失效
        if (!_panelOpen)
        {
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 刷新提示文本内容，自动赋值给TMP或UGUI文字
    /// </summary>
    private void RefreshTipText()
    {
        if (tipTmpText != null)
        {
            tipTmpText.text = tipContent;
        }
        else if (tipUiText != null)
        {
            tipUiText.text = tipContent;
        }
    }

    // 碰撞范围可视化
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        CircleCollider2D circleCol = GetComponent<CircleCollider2D>();
        if (circleCol != null)
        {
            Gizmos.DrawWireSphere(transform.position, circleCol.radius);
            return;
        }

        BoxCollider2D boxCol = GetComponent<BoxCollider2D>();
        if (boxCol != null)
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(boxCol.offset, boxCol.size);
        }
    }

    // 防止场景销毁时时间卡死
    private void OnDestroy()
    {
        Time.timeScale = 1;
    }
}
