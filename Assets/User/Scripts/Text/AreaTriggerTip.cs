using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class AreaTriggerTip2D : MonoBehaviour
{
    [Header("触发设置")]
    public Text targetTipText;
    [Tooltip("多句提示，按顺序依次播放")]
    public List<string> tipTextList = new List<string>();
    public bool showOnlyOnce = true;
    public string playerTag = "Player";

    private bool _triggered = false;
    private FloatingTipText _tipAnim;
    private int _currentSentenceIndex;
    private bool _isPlayingSequence;

    private void Awake()
    {
        if (targetTipText != null)
        {
            targetTipText.gameObject.SetActive(false);
            _tipAnim = targetTipText.GetComponent<FloatingTipText>();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (showOnlyOnce && _triggered) return;
        if (_isPlayingSequence) return;

        if (other.CompareTag(playerTag))
        {
            _triggered = true;
            StartPlayAllTips();
        }
    }

    /// 从头开始逐条播放所有文字
    void StartPlayAllTips()
    {
        if (tipTextList == null || tipTextList.Count == 0 || _tipAnim == null) return;

        _isPlayingSequence = true;
        _currentSentenceIndex = 0;
        PlaySingleSentence();
    }

    /// 播放单句，播放结束回调下一句
    void PlaySingleSentence()
    {
        string content = tipTextList[_currentSentenceIndex];
        targetTipText.gameObject.SetActive(true);
        _tipAnim.SetTextContent(content, OnOneSentenceFinished);
    }

    /// 单句动画结束回调
    void OnOneSentenceFinished()
    {
        _currentSentenceIndex++;
        if (_currentSentenceIndex < tipTextList.Count)
        {
            // 还有下一句，继续播放
            PlaySingleSentence();
        }
        else
        {
            // 全部播放完毕
            _isPlayingSequence = false;
        }
    }

    // 外部重置
    public void ResetTrigger()
    {
        _triggered = false;
        _isPlayingSequence = false;
        _currentSentenceIndex = 0;
        if (targetTipText != null)
            targetTipText.gameObject.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col != null)
        {
            Vector2 size = col.size * transform.localScale;
            Gizmos.DrawWireCube(transform.position, size);
        }
    }
}
