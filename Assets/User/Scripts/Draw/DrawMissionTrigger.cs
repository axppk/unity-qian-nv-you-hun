using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 绘图任务触发器 —— 玩家走进 Collider2D 区域按 E 打开任务画板，
/// 再次按 E 关闭并重置，任务完成时自动关闭并永久锁定。
/// </summary>
public class DrawMissionTrigger : MonoBehaviour
{
    [Header("引用")]
    [SerializeField] private DrawMission drawMission;
    [SerializeField] private Canvas missionCanvas;

    [Header("任务标志")]
    [Tooltip("带有燃烧溶解 Shader 的 Image，完成任务后 DissolveAmount 从 0→1")]
    [SerializeField] private Image missionIndicator;
    [Tooltip("溶解 Shader 的 Float 参数名，默认 _DissolveAmount")]
    [SerializeField] private string dissolveParam = "_DissolveAmount";
    [SerializeField] private float dissolveDuration = 1.5f;

    [Header("设置")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    // ===== 运行时 =====
    private bool playerInRange;
    private bool canvasOpen;
    private bool missionCompleted;

    // ===== 事件 =====

    /// <summary>任务完成时触发，参数为匹配度</summary>
    public event System.Action<float> OnMissionComplete;

    // ===== 生命周期 =====

    private void Start()
    {
        if (missionCanvas != null)
            missionCanvas.gameObject.SetActive(false);

        // 创建独立材质实例，防止多个标志共用同一材质导致溶解互相影响
        if (missionIndicator != null && missionIndicator.material != null)
            missionIndicator.material = Instantiate(missionIndicator.material);

        if (drawMission != null)
            drawMission.OnMissionComplete += HandleMissionComplete;
    }

    private void OnDestroy()
    {
        if (drawMission != null)
            drawMission.OnMissionComplete -= HandleMissionComplete;
    }

    private void Update()
    {
        // 任务已永久完成 → 不能再次交互
        if (!playerInRange || missionCompleted) return;

        if (Input.GetKeyDown(interactKey))
        {
            if (canvasOpen)
                CloseCanvas();
            else
                OpenCanvas();
        }
    }

    // ===== Collider2D =====

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        playerInRange = false;

        if (canvasOpen)
            CloseCanvas();
    }

    // ===== 内部 =====

    private void OpenCanvas()
    {
        if (drawMission == null || missionCanvas == null) return;

        canvasOpen = true;
        missionCanvas.gameObject.SetActive(true);
        drawMission.StartMission();

        Debug.Log("DrawMissionTrigger: 画板已打开");
    }

    private void CloseCanvas()
    {
        if (missionCanvas == null) return;

        canvasOpen = false;
        missionCanvas.gameObject.SetActive(false);

        if (drawMission != null)
            drawMission.ResetMission();

        Debug.Log("DrawMissionTrigger: 画板已关闭并重置");
    }

    private void HandleMissionComplete(float score)
    {
        Debug.Log($"DrawMissionTrigger: 任务完成，匹配度 {score:P2}");

        missionCompleted = true;
        OnMissionComplete?.Invoke(score);

        // 关闭画板
        if (missionCanvas != null)
            missionCanvas.gameObject.SetActive(false);
        canvasOpen = false;

        // 播放标志溶解动画
        if (missionIndicator != null && missionIndicator.material != null)
            StartCoroutine(DissolveIndicator());
    }

    private System.Collections.IEnumerator DissolveIndicator()
    {
        Material mat = missionIndicator.material;
        float elapsed = 0f;

        while (elapsed < dissolveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / dissolveDuration);
            mat.SetFloat(dissolveParam, t);
            yield return null;
        }

        mat.SetFloat(dissolveParam, 1f);
        missionIndicator.gameObject.SetActive(false);
    }
}
