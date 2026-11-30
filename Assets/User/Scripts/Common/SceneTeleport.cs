using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTeleport2D : MonoBehaviour
{
    [Header("Ŀ�곡������")]
    public string targetSceneName;

    [Header("�Ի���������")]
    [Tooltip("�Ƿ���Ҫ���ָ���Ի����ܽ�������")]
    public bool needDialogueUnlock;
    [Tooltip("��������������ɵĶԻ���Դ")]
    public DialogueData unlockDialogue;

    private bool isPlayerInZone;

    private void Update()
    {
        if (isPlayerInZone && Input.GetKeyDown(KeyCode.W))
        {
            // �ж��Ƿ���Ҫ�Ի�����
            if (needDialogueUnlock)
            {
                // �Ի�Ϊ�� �� �Ի�δ��ɣ���ֹ����
                if (unlockDialogue == null || !DialogueManager.Instance.dialoguePlayedDict.ContainsKey(unlockDialogue) || !DialogueManager.Instance.dialoguePlayedDict[unlockDialogue])
                {
                    Debug.Log("�ô�������Ҫ����ɶ�ӦNPC�Ի�����ͨ��");
                    return;
                }
            }

            LoadTargetScene();
        }
    }

    // 2D����������
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInZone = true;
        }
    }

    // 2D�������뿪
    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerInZone = false;
        }
    }

    void LoadTargetScene()
    {
        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogError("����дĿ�곡�����ƣ�");
            return;
        }
        SceneManager.LoadScene(targetSceneName);
    }
}
