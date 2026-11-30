using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("对话面板")]
    public GameObject dialoguePanel;

    [Header("角色A UI（玩家）")]
    public Text roleANameText;
    public Image roleAIconImg;

    [Header("角色B UI（NPC）")]
    public Text roleBNameText;
    public Image roleBIconImg;

    [Header("对话内容文本")]
    public Text contentText;

    private DialogueData currentDialogue;
    private int curLineIndex;
    public bool isDialogueActive { get; private set; }

    // 记录每个对话源是否已播放完毕，用于一次性对话判断
    public Dictionary<DialogueData, bool> dialoguePlayedDict = new Dictionary<DialogueData, bool>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void StartDialogue(DialogueData data)
    {
        if (data == null) return;

        // 一次性对话 && 已播放过则直接终止
        if (data.isOneTimeDialogue && dialoguePlayedDict.ContainsKey(data) && dialoguePlayedDict[data])
        {
            return;
        }

        isDialogueActive = true;
        dialoguePanel.SetActive(true);
        currentDialogue = data;

        // 初始化双方名字、头像
        roleANameText.text = data.roleAName;
        roleAIconImg.sprite = data.roleAIcon;
        roleBNameText.text = data.roleBName;
        roleBIconImg.sprite = data.roleBIcon;

        // 判断起始行：首次从头开始，重复则从指定起始行
        if (!dialoguePlayedDict.ContainsKey(data) || !dialoguePlayedDict[data])
        {
            curLineIndex = 0;
        }
        else
        {
            curLineIndex = data.repeatStartIndex;
        }

        ShowCurrentLine();
    }

    void ShowCurrentLine()
    {
        if (curLineIndex >= currentDialogue.dialogueLines.Length)
        {
            // 标记该对话完毕
            if (!dialoguePlayedDict.ContainsKey(currentDialogue))
                dialoguePlayedDict.Add(currentDialogue, true);
            else
                dialoguePlayedDict[currentDialogue] = true;

            EndDialogue();
            return;
        }

        var line = currentDialogue.dialogueLines[curLineIndex];
        contentText.text = line.content;

        // 同步启用/禁用 头像 + 名字
        if (line.isRoleATalk)
        {
            roleAIconImg.enabled = true;
            roleANameText.enabled = true;

            roleBIconImg.enabled = false;
            roleBNameText.enabled = false;
        }
        else
        {
            roleAIconImg.enabled = false;
            roleANameText.enabled = false;

            roleBIconImg.enabled = true;
            roleBNameText.enabled = true;
        }
    }

    public void NextLine()
    {
        curLineIndex++;
        ShowCurrentLine();
    }

    public void EndDialogue()
    {
        isDialogueActive = false;
        dialoguePanel.SetActive(false);
        currentDialogue = null;

        // 恢复双方UI显示（避免某一边永久关闭）
        roleAIconImg.enabled = true;
        roleANameText.enabled = true;
        roleBIconImg.enabled = true;
        roleBNameText.enabled = true;
    }
}
