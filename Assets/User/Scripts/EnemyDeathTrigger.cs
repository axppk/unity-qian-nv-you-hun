using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

[RequireComponent(typeof(Collider2D))]
public class EnemyDeathTrigger : MonoBehaviour
{
    [Header("玩家对象")]
    public GameObject playerObj;

    [Header("死亡视频面板（RawImage 所在对象，视频播放器将自动从此对象上查找）")]
    public GameObject deathVideoPanel;

    [Header("复活面板")]
    public GameObject revivePanel;

    [Header("复活按钮")]
    public Button reviveBtn;

    private bool isTriggered;
    private PlayerController2D playerController;
    private VideoPlayer deathVideoPlayer;
    private Vector3 playerSpawnPosition;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;

        // 自动从视频面板上获取 VideoPlayer 组件
        if (deathVideoPanel != null)
        {
            deathVideoPlayer = deathVideoPanel.GetComponent<VideoPlayer>();
            deathVideoPanel.SetActive(false);
        }

        if (revivePanel != null)
            revivePanel.SetActive(false);
    }

    private void Start()
    {
        // 记录玩家初始位置作为复活点
        if (playerObj != null)
            playerSpawnPosition = playerObj.transform.position;

        // 注册复活按钮
        if (reviveBtn != null)
            reviveBtn.onClick.AddListener(OnReviveClick);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isTriggered) return;
        if (!other.CompareTag("Player")) return;

        isTriggered = true;

        // 获取玩家组件
        if (playerObj == null)
            playerObj = other.gameObject;
        playerController = playerObj.GetComponent<PlayerController2D>();

        // 禁用玩家移动
        if (playerController != null)
            playerController.enabled = false;

        // 显示死亡视频面板
        if (deathVideoPanel != null)
            deathVideoPanel.SetActive(true);

        // 播放死亡视频
        if (deathVideoPlayer != null)
        {
            deathVideoPlayer.isLooping = false;
            deathVideoPlayer.loopPointReached += OnDeathVideoEnd;
            deathVideoPlayer.Play();
        }
    }

    private void OnDeathVideoEnd(VideoPlayer vp)
    {
        vp.loopPointReached -= OnDeathVideoEnd;
        FinishDeath();
    }

    private void Update()
    {
        if (!isTriggered) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
        {
            FinishDeath();
        }
    }

    private void FinishDeath()
    {
        if (!isTriggered) return;
        isTriggered = false;

        // 关闭死亡视频面板
        if (deathVideoPanel != null)
            deathVideoPanel.SetActive(false);

        if (deathVideoPlayer != null && deathVideoPlayer.isPlaying)
            deathVideoPlayer.Stop();

        // 弹出复活面板
        if (revivePanel != null)
            revivePanel.SetActive(true);
    }

    private void OnReviveClick()
    {
        // 隐藏复活面板
        if (revivePanel != null)
            revivePanel.SetActive(false);

        // 玩家回到初始位置
        if (playerObj != null)
        {
            playerObj.transform.position = playerSpawnPosition;

            // 重置 Rigidbody2D 速度，防止惯性飘动
            var rb = playerObj.GetComponent<Rigidbody2D>();
            if (rb != null)
                rb.velocity = Vector2.zero;

            // 恢复玩家移动
            if (playerController != null)
                playerController.enabled = true;
        }
    }

    private void OnDestroy()
    {
        if (deathVideoPlayer != null)
            deathVideoPlayer.loopPointReached -= OnDeathVideoEnd;

        if (reviveBtn != null)
            reviveBtn.onClick.RemoveListener(OnReviveClick);
    }
}
