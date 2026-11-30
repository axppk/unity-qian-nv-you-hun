using UnityEngine;

[CreateAssetMenu(fileName = "Dialogue_", menuName = "对话/双人对话数据")]
public class DialogueData : ScriptableObject
{
    [Header("角色A（玩家）")]
    public string roleAName;
    public Sprite roleAIcon;

    [Header("角色B（NPC）")]
    public string roleBName;
    public Sprite roleBIcon;

    [System.Serializable]
    public class DialogueLine
    {
        [Tooltip("true=角色A发言 | false=角色B发言")]
        public bool isRoleATalk;
        [TextArea] public string content;
    }

    [Header("全部对话列表")]
    public DialogueLine[] dialogueLines;

    [Header("对话规则设置")]
    [Tooltip("首次播放完整对话，重复触发从此索引开始（0=从头播放）")]
    public int repeatStartIndex = 0;
    [Tooltip("对话是否只允许播放一次")]
    public bool isOneTimeDialogue = false;
}
