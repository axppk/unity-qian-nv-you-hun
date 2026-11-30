using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    [Header("===== 场景名称配置（Inspector赋值，不再硬编码） =====")]
    public string mainMenuSceneName = "StartScene";
    public string firstGameSceneName = "FirstScene";

    [Header("===== 主菜单根物体（包含背景+所有菜单按钮） =====")]
    public GameObject mainMenuRoot;

    [Header("===== 主菜单按钮 =====")]
    public Button startGameBtn;
    public Button openSettingBtn;
    public Button quitGameBtn;

    [Header("===== 设置面板UI =====")]
    public GameObject settingPanel;
    public Slider volumeSlider;
    public Button backMainBtn;

    [Header("===== 音频 =====")]
    public AudioSource bgmAudio;

    // 音量存档Key
    private const string VolumeSaveKey = "BgmVolume";

    // 单例，全局唯一、切场景不销毁
    public static MenuManager Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // 监听场景加载完成事件
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        // 绑定主菜单按钮事件
        if (startGameBtn != null) startGameBtn.onClick.AddListener(StartNewGame);
        if (openSettingBtn != null) openSettingBtn.onClick.AddListener(OpenSettingPanel);
        if (quitGameBtn != null) quitGameBtn.onClick.AddListener(QuitGame);

        // 绑定设置面板按钮事件（已移除保存按钮、退出按钮）
        if (backMainBtn != null) backMainBtn.onClick.AddListener(BackToMainMenu);

        // 读取保存的音量
        float savedVol = PlayerPrefs.GetFloat(VolumeSaveKey, 0.5f);
        if (volumeSlider != null)
        {
            volumeSlider.value = savedVol;
            // 拖动滑块实时修改音量 + 自动存入本地
            volumeSlider.onValueChanged.AddListener(ChangeVolumeAutoSave);
        }
        if (bgmAudio != null) bgmAudio.volume = savedVol;

        // 设置面板初始隐藏
        if (settingPanel != null) settingPanel.SetActive(false);

        // 初始化判断当前场景，控制主菜单显隐
        RefreshMainMenuVisibility(SceneManager.GetActiveScene().name);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && settingPanel != null)
        {
            ToggleSettingPanel();
        }
    }

    // 场景加载完成回调
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshMainMenuVisibility(scene.name);
    }

    // 根据当前场景控制 Main 根物体显示/隐藏
    void RefreshMainMenuVisibility(string sceneName)
    {
        if (mainMenuRoot == null) return;

        if (sceneName == mainMenuSceneName)
        {
            // 在主菜单场景：显示菜单
            mainMenuRoot.SetActive(true);
        }
        else
        {
            // 进入游戏场景：自动隐藏菜单背景和按钮
            mainMenuRoot.SetActive(false);
        }
    }

    #region 主菜单功能
    void StartNewGame()
    {
        SceneManager.LoadScene(firstGameSceneName);
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void BackToMainMenu()
    {
        if (settingPanel != null)
            settingPanel.SetActive(false);

        SceneManager.LoadScene(mainMenuSceneName);
    }
    #endregion

    #region 设置面板控制
    void OpenSettingPanel()
    {
        if (settingPanel != null)
            settingPanel.SetActive(true);
    }

    void CloseSettingPanel()
    {
        if (settingPanel != null)
            settingPanel.SetActive(false);
    }

    void ToggleSettingPanel()
    {
        if (settingPanel != null)
            settingPanel.SetActive(!settingPanel.activeSelf);
    }

    /// <summary>
    /// 拖动音量滑块实时改音量 + 自动保存，不再需要保存按钮
    /// </summary>
    void ChangeVolumeAutoSave(float value)
    {
        if (bgmAudio != null)
            bgmAudio.volume = value;

        // 自动写入本地
        PlayerPrefs.SetFloat(VolumeSaveKey, value);
        PlayerPrefs.Save();
    }
    #endregion

    // 防止重复订阅内存泄漏
    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}
