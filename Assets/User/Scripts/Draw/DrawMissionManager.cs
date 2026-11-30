using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 绘图任务管理器 —— 监听所有 DrawMissionTrigger 的完成事件，
/// 当全部任务完成后执行场景跳转。
///
/// 使用步骤：
///   1. 在场景中放一个空 GameObject，挂上此脚本
///   2. 把所有 DrawMissionTrigger 拖入 triggers 数组
///   3. 设置 totalMissions 和下一场景名
/// </summary>
public class DrawMissionManager : MonoBehaviour
{
    [Header("任务设置")]
    [SerializeField] private DrawMissionTrigger[] triggers;
    [SerializeField] private string nextSceneName = "NextScene";

    // ===== 运行时 =====
    private int completedCount;

    // ===== 公开属性 =====

    /// <summary>当前已完成的任务数</summary>
    public int CompletedCount => completedCount;

    /// <summary>总任务数</summary>
    public int TotalCount => triggers.Length;

    /// <summary>全部完成时触发，参数为场景名</summary>
    public event System.Action<string> OnAllMissionsComplete;

    // ===== 生命周期 =====

    private void Start()
    {
        foreach (var trigger in triggers)
        {
            if (trigger != null)
                trigger.OnMissionComplete += OnMissionComplete;
        }
    }

    private void OnDestroy()
    {
        foreach (var trigger in triggers)
        {
            if (trigger != null)
                trigger.OnMissionComplete -= OnMissionComplete;
        }
    }

    // ===== 内部 =====

    private void OnMissionComplete(float score)
    {
        completedCount++;
        Debug.Log($"DrawMissionManager: 任务完成 {completedCount}/{triggers.Length}");

        if (completedCount >= triggers.Length)
        {
            Debug.Log($"DrawMissionManager: 全部任务完成！跳转场景: {nextSceneName}");
            OnAllMissionsComplete?.Invoke(nextSceneName);
            SceneManager.LoadScene(nextSceneName);
        }
    }
}
