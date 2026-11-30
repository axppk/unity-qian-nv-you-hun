using UnityEngine;
using UnityEngine.UI;

public class RevivePanelManager : MonoBehaviour
{
    [Header("重生面板根对象")]
    public GameObject revivePanel;

    [Header("重生按钮")]
    public Button reviveBtn;

    private PlayerDebuffState playerDebuff;

    private void Start()
    {
        playerDebuff = FindObjectOfType<PlayerDebuffState>();
        if (playerDebuff == null)
        {
            Debug.LogError("RevivePanelManager: 场景中未找到 PlayerDebuffState！");
            return;
        }

        if (revivePanel != null)
            revivePanel.SetActive(false);

        if (reviveBtn != null)
            reviveBtn.onClick.AddListener(OnReviveClick);

        playerDebuff.onPlayerDied.AddListener(ShowRevivePanel);
        playerDebuff.onPlayerRevived.AddListener(HideRevivePanel);
    }

    private void ShowRevivePanel()
    {
        if (revivePanel != null)
            revivePanel.SetActive(true);
    }

    private void HideRevivePanel()
    {
        if (revivePanel != null)
            revivePanel.SetActive(false);
    }

    private void OnReviveClick()
    {
        if (playerDebuff != null)
            playerDebuff.RevivePlayer();
    }
}
