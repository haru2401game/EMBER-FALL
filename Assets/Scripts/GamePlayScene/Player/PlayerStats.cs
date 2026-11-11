
using System;
using UnityEngine;

/// <summary>
/// プレイヤーのレベル、経験値、攻撃力を管理する。
/// </summary>
public class PlayerStats : MonoBehaviour
{
    [Header("レベル設定")]
    [SerializeField, Min(1)] private int initialLevel = 1;
    [SerializeField, Min(0)] private int initialExperience = 0;
    [SerializeField, Min(1)] private int maxLevel = 99;

    [Header("経験値設定")]
    [SerializeField, Min(1)] private int baseExperienceToNextLevel = 100;
    [SerializeField, Min(1f)] private float experienceGrowthRate = 1.5f;

    [Header("攻撃力設定")]
    [SerializeField, Min(1)] private int initialAttackPower = 25;
    [SerializeField, Min(0)] private int attackPowerPerLevel = 5;

    [Header("セーブ連携")]
    [SerializeField] private PlayerHealth playerHealth;

    private int level;
    private int currentExperience;
    private int totalExperience;
    private int attackPower;

    // スキルによる攻撃力の増加率。0.2なら20%増加。
    private float skillAttackBonusPercent;

    public int Level => level;
    public int CurrentExperience => currentExperience;
    public int TotalExperience => totalExperience;
    public int AttackPower => attackPower;
    public int MaxLevel => maxLevel;

    public int ExperienceToNextLevel
    {
        get
        {
            if (level >= maxLevel)
                return 0;

            return CalculateExperienceRequired(level);
        }
    }

    public event Action OnStatsChanged;
    public event Action<int> OnLevelUp;

    private void Awake()
    {
        maxLevel = Mathf.Max(1, maxLevel);

        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        PlayerSaveData saveData = PlayerSaveData.Load();

        if (saveData != null)
        {
            level = Mathf.Clamp(saveData.level, 1, maxLevel);
            currentExperience = Mathf.Max(0, saveData.currentExperience);
            totalExperience = Mathf.Max(0, saveData.totalExperience);

            GameLog.Log(
                $"プレイヤーデータを復元しました。Lv.{level} / " +
                $"経験値: {currentExperience} / 累計: {totalExperience}",
                this
            );
        }
        else
        {
            level = Mathf.Clamp(initialLevel, 1, maxLevel);
            currentExperience = Mathf.Max(0, initialExperience);
            totalExperience = currentExperience;
        }

        attackPower = CalculateAttackPower();
    }

    private void Start()
    {
        ProcessLevelUps();
        NotifyStatsChanged();
    }

    /// <summary>
    /// 敵の撃破などで経験値を獲得する。
    /// </summary>
    public void AddExperience(int amount)
    {
        if (amount <= 0 || level >= maxLevel)
            return;

        // intの上限を超えないようにする。
        currentExperience = (int)Math.Min(
            (long)currentExperience + amount,
            int.MaxValue
        );

        totalExperience = (int)Math.Min(
            (long)totalExperience + amount,
            int.MaxValue
        );

        GameLog.Log(
            $"経験値を {amount} 獲得！ " +
            $"現在の経験値: {currentExperience}/{ExperienceToNextLevel}",
            this
        );

        ProcessLevelUps();
        SaveStats();
        NotifyStatsChanged();
    }

    /// <summary>
    /// 必要経験値を満たしている間、レベルアップを処理する。
    /// </summary>
    private void ProcessLevelUps()
    {
        while (level < maxLevel &&
               currentExperience >= CalculateExperienceRequired(level))
        {
            int requiredExperience = CalculateExperienceRequired(level);

            currentExperience -= requiredExperience;
            level++;

            attackPower = CalculateAttackPower();

            GameLog.Log(
                $"レベルアップ！ Lv.{level} / 攻撃力: {attackPower}",
                this
            );

            OnLevelUp?.Invoke(level);
        }

        if (level >= maxLevel)
            currentExperience = 0;
    }

    /// <summary>
    /// 次のレベルに必要な経験値を計算する。
    /// </summary>
    private int CalculateExperienceRequired(int currentLevel)
    {
        double requiredExperience =
            baseExperienceToNextLevel *
            Math.Pow(currentLevel, experienceGrowthRate);

        if (double.IsNaN(requiredExperience) ||
            double.IsInfinity(requiredExperience) ||
            requiredExperience >= int.MaxValue)
        {
            return int.MaxValue;
        }

        return Mathf.Max(1, (int)Math.Ceiling(requiredExperience));
    }

    /// <summary>
    /// 通常のレベル成長とスキル倍率から攻撃力を計算する。
    /// </summary>
    private int CalculateAttackPower()
    {
        long basePower =
            (long)initialAttackPower +
            (long)(level - 1) * attackPowerPerLevel;

        double result = basePower * (1.0 + skillAttackBonusPercent);

        if (double.IsNaN(result) || result >= int.MaxValue)
            return int.MaxValue;

        return Mathf.Max(1, (int)Math.Round(result));
    }

    /// <summary>
    /// スキルツリーから攻撃力の増加率を設定する。
    /// 0.2なら攻撃力を20%増加させる。
    /// </summary>
    public void SetSkillAttackBonus(float bonusPercent)
    {
        skillAttackBonusPercent = float.IsNaN(bonusPercent) ||
                                  float.IsInfinity(bonusPercent)
            ? 0f
            : Mathf.Max(0f, bonusPercent);

        attackPower = CalculateAttackPower();

        NotifyStatsChanged();

        GameLog.Log(
            $"スキル効果を反映しました。攻撃力: {attackPower}",
            this
        );
    }

    /// <summary>
    /// ステータスをPlayerPrefsへ保存する。
    /// ほかのセーブ項目は既存データを維持する。
    /// </summary>
    private void SaveStats()
    {
        PlayerSaveData saveData = PlayerSaveData.Load();

        if (saveData == null)
            saveData = new PlayerSaveData();

        saveData.level = level;
        saveData.currentExperience = currentExperience;
        saveData.totalExperience = totalExperience;

        if (playerHealth != null)
        {
            saveData.currentHP = playerHealth.CurrentHP;
            saveData.maxHP = playerHealth.MaxHP;
        }

        saveData.Save();
    }

    private void NotifyStatsChanged()
    {
        OnStatsChanged?.Invoke();
    }

#if UNITY_EDITOR
    // デバッグ用：Inspectorの右クリックメニューから経験値を追加する（エディタでのみコンパイルされる）
    [ContextMenu("デバッグ/経験値を100追加")]
    private void DebugAddExperience()
    {
        AddExperience(100);
    }
#endif
}
