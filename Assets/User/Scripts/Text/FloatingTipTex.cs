using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Text))]
public class FloatingTipText : MonoBehaviour
{
    [Header("动画参数")]
    public float wordInterval = 0.08f;
    public float riseSpeed = 0.8f;
    public float stayTime = 1.5f;
    public float fadeDuration = 0.4f;

    private Text _uiText;
    private string _fullText;
    private int _showIndex;
    private float _timer;
    private float _completeTime;
    private bool _isFadeOut;
    private Color _originColor;
    private Vector3 _startPos;
    private System.Action _onFinishCallback;

    private void Awake()
    {
        _uiText = GetComponent<Text>();
        _originColor = _uiText.color;
        _uiText.text = "";
    }

    /// 带完成回调赋值
    public void SetTextContent(string content, System.Action finishCallback = null)
    {
        _fullText = content;
        _showIndex = 0;
        _timer = 0f;
        _completeTime = 0f;
        _isFadeOut = false;
        _uiText.text = "";
        _uiText.color = _originColor;
        _startPos = transform.localPosition;
        transform.localPosition = _startPos;
        _onFinishCallback = finishCallback;
    }

    private void Update()
    {
        if (!gameObject.activeSelf) return;

        if (_showIndex < _fullText.Length)
        {
            _timer += Time.deltaTime;
            if (_timer >= wordInterval)
            {
                _timer = 0;
                _showIndex++;
                _uiText.text = _fullText.Substring(0, _showIndex);
            }
            transform.Translate(Vector3.up * riseSpeed * Time.deltaTime, Space.World);
        }
        else
        {
            _completeTime += Time.deltaTime;
            transform.Translate(Vector3.up * riseSpeed * Time.deltaTime, Space.World);

            if (_completeTime >= stayTime && !_isFadeOut)
            {
                _isFadeOut = true;
            }

            if (_isFadeOut)
            {
                Color c = _uiText.color;
                c.a -= Time.deltaTime / fadeDuration;
                _uiText.color = c;
                if (c.a <= 0)
                {
                    gameObject.SetActive(false);
                    // 执行下一句回调
                    _onFinishCallback?.Invoke();
                    _onFinishCallback = null;
                }
            }
        }
    }

    private void LateUpdate()
    {
        if (Camera.main != null && gameObject.activeSelf)
        {
            transform.LookAt(Camera.main.transform);
            transform.Rotate(0, 180, 0);
        }
    }
}
