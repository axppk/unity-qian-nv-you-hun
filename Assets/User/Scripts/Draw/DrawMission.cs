using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 绘图任务 —— 玩家照着参考图在 DrawCanvas 上描画，达到匹配度即完成任务。
///
/// 使用步骤：
///   1. 场景中已有 DrawCanvas（挂载在某 GameObject 上，关联了 RawImage）
///   2. 把 drawCanvas 和 rawImage 拖进本脚本的引用
///   3. 在场景中放一个 RawImage 作为描红参考图，拖入 overlayImage
///   4. 调用 StartMission() 开始任务
///   5. 订阅 OnMissionComplete 获取结果
///
/// 判定方式：
///   - 自动：每次抬笔时检查匹配度（autoJudgeOnDrawEnd = true）
///   - 手动：按 Enter 键随时提交判定
///   匹配度结果会输出到 Console。
///
/// 注意：匹配用的目标图案取自 overlayImage 当前显示的纹理，
///       与玩家在场景中看到的参考图完全一致。
/// </summary>
public class DrawMission : MonoBehaviour
{
    [Header("引用")]
    [SerializeField] private DrawCanvas drawCanvas;
    [SerializeField] private RawImage rawImage;

    [Header("参考图（描红）")]
    [Tooltip("场景中已摆好位置/透明度的 RawImage，既是参考图也是判定用的目标图案")]
    [SerializeField] private RawImage overlayImage;
    [Tooltip("任务开始时自动显示参考图，完成任务后自动隐藏")]
    [SerializeField] private bool autoToggleOverlay = true;

    [Header("判定设置")]
    [SerializeField] [Range(0f, 1f)] private float passThreshold = 0.85f;
    [Tooltip("自动判定：每次抬笔时检查匹配度")]
    [SerializeField] private bool autoJudgeOnDrawEnd = true;

    // ===== 运行时 =====
    private bool missionActive;
    private bool missionComplete;
    private Texture2D readableTarget; // overlayImage.texture 的运行时可读副本

    // ===== 事件 =====

    /// <summary>任务完成时触发，参数为最终匹配度 0~1</summary>
    public event System.Action<float> OnMissionComplete;

    // ===== 公开属性 =====

    public bool IsMissionActive => missionActive;
    public bool IsComplete => missionComplete;
    public float PassThreshold
    {
        get => passThreshold;
        set => passThreshold = Mathf.Clamp01(value);
    }

    // ===== 生命周期 =====

    private void Start()
    {
        Debug.Log($"[DrawMission] 启动检查 — drawCanvas={(drawCanvas != null ? "OK" : "NULL")}, " +
                  $"rawImage={(rawImage != null ? "OK" : "NULL")}, " +
                  $"overlayImage={(overlayImage != null ? "OK" : "NULL")}, " +
                  $"missionActive={missionActive}");
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            Debug.Log($"[DrawMission] Enter pressed — missionActive={missionActive}, missionComplete={missionComplete}");
            if (missionActive && !missionComplete)
                Judge();
        }
    }

    private void OnDestroy()
    {
        if (drawCanvas != null)
            drawCanvas.OnDrawEnd -= OnDrawEndJudge;
        if (readableTarget != null)
            Destroy(readableTarget);
    }

    // ===== 公开方法 =====

    /// <summary>开始任务：清空画板、显示参考图、激活判定</summary>
    public void StartMission()
    {
        if (drawCanvas == null) { Debug.LogError("DrawMission: drawCanvas 未赋值"); return; }
        if (overlayImage == null) { Debug.LogError("DrawMission: overlayImage 未赋值"); return; }

        // 从 overlayImage 获取目标纹理，保证判断用的图就是玩家看到的图
        Texture overlayTex = overlayImage.texture;
        if (overlayTex == null) { Debug.LogError("DrawMission: overlayImage.texture 为空"); return; }
        if (!(overlayTex is Texture2D tex2d))
        {
            Debug.LogError("DrawMission: overlayImage.texture 不是 Texture2D（可能是 RenderTexture），暂不支持");
            return;
        }

        EnsureReadableTarget(tex2d);

        Debug.Log("[DrawMission] StartMission() 被调用，准备开始任务");

        drawCanvas.Clear();
        drawCanvas.enabled = true;
        missionActive = true;
        missionComplete = false;

        if (autoJudgeOnDrawEnd)
        {
            drawCanvas.OnDrawEnd += OnDrawEndJudge;
            Debug.Log("[DrawMission] 已注册 OnDrawEnd 自动判定");
        }

        if (autoToggleOverlay && overlayImage != null)
            overlayImage.gameObject.SetActive(true);

        Debug.Log("DrawMission: 任务开始");
    }

    /// <summary>停止任务（不触发完成事件）</summary>
    public void StopMission()
    {
        missionActive = false;
        drawCanvas.OnDrawEnd -= OnDrawEndJudge;

        if (autoToggleOverlay && overlayImage != null)
            overlayImage.gameObject.SetActive(false);
    }

    /// <summary>重置任务进度（清空画板、隐藏参考图、重置状态，可再次 StartMission）</summary>
    public void ResetMission()
    {
        missionActive = false;
        missionComplete = false;

        drawCanvas.OnDrawEnd -= OnDrawEndJudge;
        drawCanvas.Clear();
        drawCanvas.enabled = true;

        // 清理运行时副本，下次 StartMission 重新生成
        if (readableTarget != null && readableTarget != overlayImage?.texture)
            Destroy(readableTarget);
        readableTarget = null;

        if (autoToggleOverlay && overlayImage != null)
            overlayImage.gameObject.SetActive(false);

        Debug.Log("DrawMission: 任务已重置");
    }

    /// <summary>手动判定当前画布与目标图案的匹配度</summary>
    public void Judge()
    {
        if (!missionActive || missionComplete)
        {
            Debug.Log($"[DrawMission] Judge 跳过 — missionActive={missionActive}, missionComplete={missionComplete}");
            return;
        }

        if (readableTarget == null)
        {
            Debug.LogError("[DrawMission] readableTarget 为空，无法判定");
            return;
        }

        Texture2D captured;
        try { captured = drawCanvas.Capture(); }
        catch (System.Exception e)
        {
            Debug.LogError($"[DrawMission] Capture() 异常: {e.Message}\n{e.StackTrace}");
            return;
        }

        if (captured == null)
        {
            Debug.LogError("[DrawMission] Capture() 返回了 null");
            return;
        }

        Debug.Log($"[DrawMission] 捕获成功: {captured.width}x{captured.height}");

        float score;
        try { score = CalculateMatch(captured, readableTarget); }
        catch (System.Exception e)
        {
            Debug.LogError($"[DrawMission] CalculateMatch() 异常: {e.Message}\n{e.StackTrace}");
            Destroy(captured);
            return;
        }

        Debug.Log($"DrawMission: 匹配度 {score:P2}");
        Destroy(captured);

        if (score >= passThreshold)
            CompleteMission(score);
    }

    // ===== 匹配计算 =====

    /// <summary>
    /// 比较玩家绘图与目标图的像素 alpha 匹配度。
    /// 基于覆盖率（目标笔触被覆盖的比例）+ 精密度惩罚（画出界会扣分）。
    /// </summary>
    public static float CalculateMatch(Texture2D drawn, Texture2D target)
    {
        int w = target.width;
        int h = target.height;

        Debug.Log($"[DrawMission] CalculateMatch — target={w}x{h}, drawn={drawn.width}x{drawn.height}");

        Color[] targetPixels = target.GetPixels();
        Color[] drawnPixels = (drawn.width == w && drawn.height == h)
            ? drawn.GetPixels()
            : ScaleTexture(drawn, w, h).GetPixels();

        const float inkThreshold = 0.1f;
        int targetInkPixels = 0;
        int coveredPixels = 0;
        int extraPixels = 0;

        for (int i = 0; i < targetPixels.Length; i++)
        {
            bool hasTargetInk = targetPixels[i].a > inkThreshold;
            bool hasPlayerInk = drawnPixels[i].a > inkThreshold;

            if (hasTargetInk)
            {
                targetInkPixels++;
                if (hasPlayerInk) coveredPixels++;
            }
            else if (hasPlayerInk)
            {
                extraPixels++;
            }
        }

        if (targetInkPixels == 0)
        {
            Debug.LogWarning("[DrawMatch] 目标图案全透明，无法判定");
            return 0f;
        }

        float coverage = (float)coveredPixels / targetInkPixels;
        float totalPlayerInk = coveredPixels + extraPixels;
        float precision = totalPlayerInk > 0f
            ? (float)coveredPixels / totalPlayerInk
            : 0f;

        float score = coverage * 0.8f + precision * 0.2f;

        Debug.Log($"[DrawMatch] 目标笔触={targetInkPixels}, 覆盖={coveredPixels}, 出界={extraPixels}, " +
                  $"覆盖率={coverage:P2}, 精密度={precision:P2}, 综合={score:P2}");
        return score;
    }

    private static Texture2D ScaleTexture(Texture2D source, int targetW, int targetH)
    {
        var result = new Texture2D(targetW, targetH, TextureFormat.RGBA32, false);
        float ratioX = (float)source.width / targetW;
        float ratioY = (float)source.height / targetH;

        for (int y = 0; y < targetH; y++)
            for (int x = 0; x < targetW; x++)
                result.SetPixel(x, y, source.GetPixel(
                    Mathf.FloorToInt(x * ratioX),
                    Mathf.FloorToInt(y * ratioY)));

        result.Apply();
        return result;
    }

    // ===== 可读纹理 =====

    private void EnsureReadableTarget(Texture2D source)
    {
        if (source.isReadable)
        {
            readableTarget = source;
            return;
        }

        Debug.Log($"[DrawMission] overlayImage.texture '{source.name}' 不可读，创建运行时副本...");

        RenderTexture tmp = RenderTexture.GetTemporary(
            source.width, source.height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(source, tmp);

        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = tmp;

        readableTarget = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
        readableTarget.ReadPixels(new Rect(0, 0, tmp.width, tmp.height), 0, 0);
        readableTarget.Apply();

        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(tmp);

        Debug.Log($"[DrawMission] 运行时副本创建成功: {readableTarget.width}x{readableTarget.height}");
    }

    // ===== 内部 =====

    private void OnDrawEndJudge()
    {
        Debug.Log("[DrawMission] OnDrawEnd 触发 -> 自动判定");
        Judge();
    }

    private void CompleteMission(float score)
    {
        missionComplete = true;
        missionActive = false;

        drawCanvas.OnDrawEnd -= OnDrawEndJudge;

        if (autoToggleOverlay && overlayImage != null)
            overlayImage.gameObject.SetActive(false);

        Debug.Log($"DrawMission: 任务完成！匹配度 {score:P2}");
        OnMissionComplete?.Invoke(score);
    }
}
