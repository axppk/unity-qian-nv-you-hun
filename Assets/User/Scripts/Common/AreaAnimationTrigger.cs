using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

[RequireComponent(typeof(BoxCollider2D))]
public class AreaAnimationTrigger : MonoBehaviour
{
    [Header("视频显示面板（RawImage 所在对象）")]
    public GameObject videoPanel;

    [Header("目标场景")]
    public string targetSceneName = "StartScene";

    [Header("禁用角色")]
    public GameObject playerObj;

    private bool isTriggered;
    private VideoPlayer videoPlayer;
    private BoxCollider2D boxCollider;

    private void Awake()
    {
        boxCollider = GetComponent<BoxCollider2D>();
        boxCollider.isTrigger = true;

        // 从视频面板对象上获取 VideoPlayer（而非碰撞体自身）
        if (videoPanel != null)
        {
            videoPlayer = videoPanel.GetComponent<VideoPlayer>();
            if (videoPlayer != null)
            {
                videoPlayer.loopPointReached += OnVideoEnd;
                videoPlayer.isLooping = false;
            }
            videoPanel.SetActive(false);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isTriggered) return;
        if (!other.CompareTag("Player")) return;

        isTriggered = true;

        // 禁用玩家移动
        if (playerObj != null)
        {
            var controller = playerObj.GetComponent<PlayerController2D>();
            if (controller != null)
                controller.enabled = false;
        }

        // 显示视频面板（RawImage）
        if (videoPanel != null)
            videoPanel.SetActive(true);

        // 播放视频
        if (videoPlayer != null)
            videoPlayer.Play();
    }

    private void OnVideoEnd(VideoPlayer vp)
    {
        EndAndJump();
    }

    private void Update()
    {
        if (!isTriggered) return;

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
        {
            EndAndJump();
        }
    }

    void EndAndJump()
    {
        if (!isTriggered) return;
        isTriggered = false;

        videoPlayer.Stop();

        if (videoPanel != null)
            videoPanel.SetActive(false);

        if (!string.IsNullOrEmpty(targetSceneName))
        {
            SceneManager.LoadScene(targetSceneName);
        }
    }

    private void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoEnd;
        }
    }
}
