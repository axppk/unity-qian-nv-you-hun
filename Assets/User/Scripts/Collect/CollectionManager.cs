using UnityEngine;
using UnityEngine.SceneManagement;

public class CollectionManager : MonoBehaviour
{
    public static CollectionManager Instance { get; private set; }

    [Header("收集 & 场景跳转")]
    public int needTotalCount = 3;
    public string targetSceneName;
    public int currentCount { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void AddCollectCount()
    {
        currentCount++;
        Debug.Log($"已收集{currentCount}/{needTotalCount}");
        if (currentCount >= needTotalCount)
        {
            JumpToScene();
        }
    }

    void JumpToScene()
    {
        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogError("请填写跳转场景名称！");
            return;
        }
        SceneManager.LoadScene(targetSceneName);
    }

    public void ResetCount()
    {
        currentCount = 0;
    }
}
