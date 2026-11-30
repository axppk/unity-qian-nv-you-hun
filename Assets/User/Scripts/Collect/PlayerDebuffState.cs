using UnityEngine;
using UnityEngine.Events;

public class PlayerDebuffState : MonoBehaviour
{
    [Header("������ֵ����")]
    public float baseSlowRate = 0.7f;
    public float addSlowPerItem = 0.1f;
    public float minSpeedRate = 0.5f;
    [Tooltip("����ƽ���ָ��ٶ�")]
    public float speedRecoverLerpSpeed = 3f;

    [Header("Debuff��Ч��������")]
    [Tooltip("Strength=1 ����Ч��Strength=0 ��ȫ����")]
    public Material debuffMat;
    public float safeStrength = 1f;
    public float fullDebuffStrength = 0f;
    public Color safeColor = Color.clear;
    public Color fullDebuffColor = Color.red;

    [Header("���ཥ���ٶȣ������ɵ���")]
    [Tooltip("����debuff������Ч�������ֵ��ٶ�")]
    public float normalLerpSpeed = 2f;
    [Tooltip("����Out���������Ч��ȥ��ʧ���ٶȣ���Ҫ�����ɵ���")]
    public float clearFadeLerpSpeed = 2.5f;
    [Tooltip("�������������������Ч�ٶ�")]
    public float deadLerpSpeed = 12f;

    [Header("Shader �ֶ������ϸ��Ӧ���ʣ�")]
    public string strengthPropName = "_Strength";
    public string colorPropName = "_Color";

    [Header("�����ж�")]
    public float deathStrengthThreshold = 0f;
    public bool isDead { get; private set; }

    [Header("死亡/复活事件")]
    public UnityEvent onPlayerDied;
    public UnityEvent onPlayerRevived;

    // �ٶ�����
    public float OriginMoveSpeed { get; private set; }
    public float CurrentSpeedRate { get; private set; } = 1f;
    private float targetSpeedRate;

    public bool InDebuffArea { get; private set; }
    public int CollectItemCount { get; private set; } = 0;

    // ���ʲ�ֵ
    private float currentMatStrength;
    private Color currentMatColor;
    private float targetMatStrength;
    private Color targetMatColor;

    // ��ǰ����ʹ�õĲ��ʲ�ֵ�ٶ�
    private float currentMatLerpSpeed;
    // ��ǣ��������뿪debuff����δ���������ʱ�������
    private bool stopMaterialLerp = false;

    private PlayerController2D playerMove;
    private Vector3 spawnPosition;

    private void Awake()
    {
        playerMove = GetComponent<PlayerController2D>();
        spawnPosition = transform.position;
        OriginMoveSpeed = playerMove.moveSpeed;
        CurrentSpeedRate = 1f;
        targetSpeedRate = 1f;

        currentMatStrength = safeStrength;
        currentMatColor = safeColor;
        targetMatStrength = safeStrength;
        targetMatColor = safeColor;
        currentMatLerpSpeed = normalLerpSpeed;
        isDead = false;
        stopMaterialLerp = false;

        UpdateMaterialProperties();
    }

    private void Update()
    {
        // δ�����ִ�в��ʽ���
        if (!stopMaterialLerp)
        {
            LerpMaterialValue();
        }

        // ����ƽ����ֵ
        CurrentSpeedRate = Mathf.Lerp(CurrentSpeedRate, targetSpeedRate, Time.deltaTime * speedRecoverLerpSpeed);
        playerMove.moveSpeed = OriginMoveSpeed * CurrentSpeedRate;

        if (!isDead)
            CheckPlayerDeath();
    }

    /// <summary>
    /// �������Debuff����
    /// </summary>
    public void EnterDebuffArea()
    {
        if (InDebuffArea || isDead) return;

        InDebuffArea = true;
        CollectItemCount = 0;
        stopMaterialLerp = false;
        currentMatLerpSpeed = normalLerpSpeed;
        targetSpeedRate = baseSlowRate;

        targetMatStrength = fullDebuffStrength;
        targetMatColor = fullDebuffColor;
        Debug.Log("����Debuff������Ч��������");
    }

    /// <summary>
    /// ����Out����������debuff�����ʰ������ٶ������ָ�Ĭ��
    /// </summary>
    public void ExitDebuffArea()
    {
        if (!InDebuffArea || isDead) return;

        // ���debuff״̬
        InDebuffArea = false;
        CollectItemCount = 0;
        targetSpeedRate = 1f;

        // �ⶳ���ʣ�ʹ�ö��������ٶ�
        stopMaterialLerp = false;
        currentMatLerpSpeed = clearFadeLerpSpeed;
        targetMatStrength = safeStrength;
        targetMatColor = safeColor;

        Debug.Log("�����������Debuff��������ʻ����ָ������������ٶȣ�" + clearFadeLerpSpeed);
    }

    /// <summary>
    /// �����߳�debuff��Χ��û���������������ʲ���
    /// </summary>
    public void LeaveDebuffRangeOnly()
    {
        if (!InDebuffArea || isDead) return;

        InDebuffArea = false;
        CollectItemCount = 0;
        targetSpeedRate = 1f;

        // ������ʣ����ֵ�ǰ����Ч������
        stopMaterialLerp = true;
        Debug.Log("�����뿪debuff��Χ�����ʶ�������");
    }

    /// <summary>
    /// ʰȡ���߽����ؼ��٣����ʲ���
    /// </summary>
    public void OnCollectItemWhileDebuff()
    {
        if (!InDebuffArea || isDead) return;

        CollectItemCount++;
        float newRate = CurrentSpeedRate - addSlowPerItem;
        targetSpeedRate = Mathf.Max(newRate, minSpeedRate);
    }

    private void LerpMaterialValue()
    {
        // �������ȼ���ߣ����������ٶ�
        float lerpSpeed = isDead ? deadLerpSpeed : currentMatLerpSpeed;
        currentMatStrength = Mathf.Lerp(currentMatStrength, targetMatStrength, Time.deltaTime * lerpSpeed);
        currentMatColor = Color.Lerp(currentMatColor, targetMatColor, Time.deltaTime * lerpSpeed);
        UpdateMaterialProperties();
    }

    private void UpdateMaterialProperties()
    {
        if (debuffMat == null)
        {
            Debug.LogWarning("Debuff����δ��ֵ��");
            return;
        }
        debuffMat.SetFloat(strengthPropName, currentMatStrength);
        debuffMat.SetColor(colorPropName, currentMatColor);
    }

    private void CheckPlayerDeath()
    {
        if (Mathf.Abs(currentMatStrength - deathStrengthThreshold) < 0.001f)
        {
            PlayerDead();
        }
    }

    private void PlayerDead()
    {
        isDead = true;
        InDebuffArea = false;
        stopMaterialLerp = false;
        targetSpeedRate = 0;
        targetMatStrength = fullDebuffStrength;
        targetMatColor = fullDebuffColor;
        Debug.Log("�����������Ч����ȫ������");
        onPlayerDied?.Invoke();
    }

    public void RevivePlayer()
    {
        isDead = false;
        CurrentSpeedRate = 1f;
        targetSpeedRate = 1f;
        playerMove.moveSpeed = OriginMoveSpeed;
        transform.position = spawnPosition;
        InDebuffArea = false;
        CollectItemCount = 0;
        stopMaterialLerp = false;
        currentMatLerpSpeed = normalLerpSpeed;

        targetMatStrength = safeStrength;
        targetMatColor = safeColor;
        // 直接重置材质值，防止下一帧 CheckPlayerDeath 再次判定死亡
        currentMatStrength = safeStrength;
        currentMatColor = safeColor;
        UpdateMaterialProperties();
        onPlayerRevived?.Invoke();
    }
}
