using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// RT 画板 —— 让用户在 RenderTexture 上自由绘画。
///
/// 三种模式（DrawSurface）选择输入检测方式：
///   RawImage (默认) → 针对 UI RawImage 绘画，无需 Collider
///   Collider2D      → 针对 BoxCollider2D 绘画
///   Collider3D      → 针对 3D Mesh Collider 绘画
///
/// 使用方法（RawImage 模式，推荐）：
///   1. 将本脚本挂到场景任意 GameObject 上
///   2. 在 Canvas 下创建一个 RawImage
///   3. 把 RawImage 拖到 Target RawImage 字段
///   4. 运行后会自动把 RT 赋值给 RawImage.texture，直接画上去
/// </summary>
public class DrawCanvas : MonoBehaviour
{
    public enum DrawSurface
    {
        RawImage,       // UI RawImage（无需 Collider，推荐）
        Collider2D,     // 2D BoxCollider2D
        Collider3D,     // 3D Mesh Collider
    }

    [Header("画板")]
    [SerializeField] private DrawSurface surface = DrawSurface.RawImage;
    [SerializeField] private Vector2Int resolution = new Vector2Int(1024, 1024);
    [Tooltip("拖入 Draw/Brush 着色器，Build 后必须序列化引用才能找到")]
    [SerializeField] private Shader brushShader;

    [Header("画笔")]
    [SerializeField] [Range(1f, 128f)] private float brushSize = 16f;
    [SerializeField] private Color brushColor = Color.black;
    [SerializeField] [Range(0f, 1f)] private float brushOpacity = 0.8f;

    [Header("输入")]
    [SerializeField] private KeyCode drawButton = KeyCode.Mouse0;

    [Header("曲面引用")]
    [Tooltip("RawImage 模式：接收绘画操作的 RawImage；运行时会自动赋值 RT")]
    [SerializeField] private RawImage targetRawImage;

    // ===== 运行时 =====
    private RenderTexture rt;
    private Material brushMaterial;
    private Texture2D brushTex;
    private Vector2? prevUV;
    private GraphicRaycaster graphicRaycaster;

    // ===== 公开属性 =====

    /// <summary>当前绘制的 RenderTexture</summary>
    public RenderTexture RenderTexture => rt;

    public Color BrushColor
    {
        get => brushColor;
        set => brushColor = value;
    }

    public float BrushSize
    {
        get => brushSize;
        set => brushSize = Mathf.Clamp(value, 1f, 128f);
    }

    public float BrushOpacity
    {
        get => brushOpacity;
        set => brushOpacity = Mathf.Clamp01(value);
    }

    /// <summary>开始绘画时触发</summary>
    public event System.Action OnDrawStart;

    /// <summary>结束绘画时触发</summary>
    public event System.Action OnDrawEnd;

    // ===== 生命周期 =====

    private void Awake()
    {
        // --- 创建 RT ---
        rt = new RenderTexture(resolution.x, resolution.y, 0, RenderTextureFormat.ARGB32);
        rt.filterMode = FilterMode.Bilinear;
        rt.Create();

        // --- 初始清空 ---
        ClearRT();

        // --- 笔刷 ---
        GenerateBrushTexture();
        brushMaterial = new Material(brushShader != null
            ? brushShader
            : Shader.Find("Draw/Brush"));
        brushMaterial.mainTexture = brushTex;

        // --- RawImage 自动绑定 ---
        if (targetRawImage != null)
            targetRawImage.texture = rt;

        // --- RawImage 材质（确保透明度正确显示） ---
        if (targetRawImage != null)
        {
            var mat = new Material(Shader.Find("UI/Default"));
            mat.mainTexture = rt;
            targetRawImage.material = mat;
        }

        // --- 查找 GraphicRaycaster ---
        if (surface == DrawSurface.RawImage && targetRawImage != null)
            graphicRaycaster = targetRawImage.canvas?.GetComponent<GraphicRaycaster>();
    }

    private void OnDestroy()
    {
        if (rt != null) rt.Release();
        if (brushTex != null) Destroy(brushTex);
        if (brushMaterial != null) Destroy(brushMaterial);
    }

    // ===== 输入 =====

    private void Update()
    {
        // RawImage 模式：先检测是否点中 RawImage（UI 穿透保护）
        if (surface == DrawSurface.RawImage && !PointerOverRawImage())
            return;

        if (Input.GetKeyDown(drawButton))
        {
            prevUV = null;
            OnDrawStart?.Invoke();
        }

        if (Input.GetKey(drawButton))
        {
            Vector2 uv = SampleUV();
            if (IsValidUV(uv))
            {
                DrawLine(prevUV, uv);
                prevUV = uv;
            }
        }

        if (Input.GetKeyUp(drawButton))
        {
            prevUV = null;
            OnDrawEnd?.Invoke();
        }
    }

    // ===== 笔刷纹理 =====

    private void GenerateBrushTexture()
    {
        int texSize = Mathf.Max(8, Mathf.NextPowerOfTwo(Mathf.CeilToInt(brushSize * 2)));
        brushTex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false);
        brushTex.filterMode = FilterMode.Bilinear;

        Vector2 center = new Vector2(texSize * 0.5f, texSize * 0.5f);
        float radius = texSize * 0.5f;

        for (int y = 0; y < texSize; y++)
        {
            for (int x = 0; x < texSize; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float t = 1f - Mathf.Clamp01(dist / radius);
                t = SmoothStep(t);
                brushTex.SetPixel(x, y, new Color(1f, 1f, 1f, t));
            }
        }
        brushTex.Apply();
    }

    private static float SmoothStep(float t) => t * t * (3f - 2f * t);

    // ===== 获取 UV =====

    private Vector2 SampleUV()
    {
        switch (surface)
        {
            case DrawSurface.RawImage:   return SampleUV_RawImage();
            case DrawSurface.Collider2D: return SampleUV_Collider2D();
            case DrawSurface.Collider3D: return SampleUV_Collider3D();
            default: return new Vector2(-1f, -1f);
        }
    }

    /// RawImage：RectTransformUtility 转局部坐标 → UV
    private Vector2 SampleUV_RawImage()
    {
        if (targetRawImage == null) return new Vector2(-1f, -1f);

        RectTransform rt = targetRawImage.rectTransform;
        Vector2 localPoint;

        // Screen Space - Overlay 画布用 null 即可；其他模式传对应的相机
        Camera cam = targetRawImage.canvas?.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : targetRawImage.canvas?.worldCamera;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rt, Input.mousePosition, cam, out localPoint))
            return new Vector2(-1f, -1f);

        Rect rect = rt.rect;
        return new Vector2(
            (localPoint.x - rect.x) / rect.width,
            (localPoint.y - rect.y) / rect.height
        );
    }

    /// 2D Collider：Physics2D.Raycast + BoxCollider2D 边界算 UV
    private Vector2 SampleUV_Collider2D()
    {
        Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        RaycastHit2D hit = Physics2D.Raycast(mousePos, Vector2.zero);
        if (!hit) return new Vector2(-1f, -1f);

        BoxCollider2D box = hit.collider as BoxCollider2D;
        if (box == null)
        {
            Debug.LogWarning("Collider2D 模式需要 BoxCollider2D，当前碰撞体类型不支持。");
            return new Vector2(-1f, -1f);
        }

        Vector2 localPos = box.transform.InverseTransformPoint(hit.point);
        return (localPos - box.offset + box.size * 0.5f) / box.size;
    }

    /// 3D Collider：Physics.Raycast → hit.textureCoord
    private Vector2 SampleUV_Collider3D()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
            return hit.textureCoord;
        return new Vector2(-1f, -1f);
    }

    /// RawImage 模式：检测鼠标是否真的在 RawImage 上（UI 穿透保护）
    private bool PointerOverRawImage()
    {
        if (graphicRaycaster == null || targetRawImage == null)
            return true;

        var data = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition
        };

        var results = new System.Collections.Generic.List<RaycastResult>();
        graphicRaycaster.Raycast(data, results);

        foreach (var r in results)
        {
            if (r.gameObject == targetRawImage.gameObject)
                return true;
        }
        return false;
    }

    private static bool IsValidUV(Vector2 uv) =>
        uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f;

    // ===== 核心绘制 =====

    private void DrawLine(Vector2? from, Vector2 to)
    {
        if (from == null)
        {
            Stamp(to);
            return;
        }

        Vector2 start = from.Value;
        float dist = Vector2.Distance(start, to);
        int steps = Mathf.Max(1, Mathf.CeilToInt(dist * resolution.x * 0.3f));
        steps = Mathf.Clamp(steps, 1, 200);

        for (int i = 0; i <= steps; i++)
            Stamp(Vector2.Lerp(start, to, (float)i / steps));
    }

    private void Stamp(Vector2 uv)
    {
        if (!IsValidUV(uv)) return;

        RenderTexture prevRT = RenderTexture.active;
        RenderTexture.active = rt;

        brushMaterial.color = new Color(brushColor.r, brushColor.g, brushColor.b, brushOpacity);

        float half = brushSize * 0.5f;
        float px = uv.x * resolution.x - half;
        float py = uv.y * resolution.y - half;

        GL.PushMatrix();
        GL.LoadPixelMatrix(0, resolution.x, 0, resolution.y);
        Graphics.DrawTexture(new Rect(px, py, brushSize, brushSize), brushTex, brushMaterial);
        GL.PopMatrix();

        RenderTexture.active = prevRT;
    }

    // ===== 公开方法 =====

    /// <summary>直接清空 RT（不依赖相机）</summary>
    private void ClearRT()
    {
        RenderTexture prevRT = RenderTexture.active;
        RenderTexture.active = rt;
        GL.Clear(true, true, Color.clear);
        RenderTexture.active = prevRT;
    }

    /// <summary>清空画板</summary>
    public void Clear()
    {
        ClearRT();
        prevUV = null;
    }

    /// <summary>导出当前画布内容为 Texture2D</summary>
    public Texture2D Capture()
    {
        RenderTexture prevRT = RenderTexture.active;
        RenderTexture.active = rt;

        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0f, 0f, rt.width, rt.height), 0, 0);
        tex.Apply();

        RenderTexture.active = prevRT;
        return tex;
    }
}
