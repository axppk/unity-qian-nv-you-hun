using UnityEngine;
using UnityEngine.Video;

[RequireComponent(typeof(VideoPlayer))]
public class VideoOpening : MonoBehaviour
{
    [Header("是否播放开场视频")]
    public bool playVideo = true;
    [Header("玩家物体")]
    public GameObject playerObj;

    private VideoPlayer _videoPlayer;
    private bool _isPlaying;

    private void Awake()
    {
        _videoPlayer = GetComponent<VideoPlayer>();
        _videoPlayer.loopPointReached += OnVideoEnd;
        _videoPlayer.isLooping = false;
    }

    private void Start()
    {
        if (!playVideo)
        {
            gameObject.SetActive(false);
            return;
        }

        _isPlaying = true;
        _videoPlayer.Play();
        if (playerObj != null)
            playerObj.SetActive(false);
    }

    private void Update()
    {
        if (!_isPlaying) return;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
        {
            EndVideo();
        }
    }

    private void OnVideoEnd(VideoPlayer vp)
    {
        EndVideo();
    }

    void EndVideo()
    {
        if (!_isPlaying) return;
        _isPlaying = false;
        _videoPlayer.Stop();

        if (playerObj != null)
            playerObj.SetActive(true);

        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        // 先判空+判断对象是否真的存活，避免销毁中SetActive报错
        if (_videoPlayer != null)
        {
            _videoPlayer.loopPointReached -= OnVideoEnd;
        }

        // 关键修复：使用 "if (playerObj)" 检测僵尸对象，仅存活时才激活
        if (playerObj != null && playerObj)
        {
            playerObj.SetActive(true);
        }
    }
}
