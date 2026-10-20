
using System;
using UnityEngine;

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
            {
                return 0;
            }

            return CalculateExperienceRequired(level);
        }
    }

    public event Action OnStatsChanged;
    public event Action<int> OnLevelUp;

    private void Awake()
    {
        maxLevel = Mathf.Max(1, maxLevel);

        if (playerHealth == null)
        {
            playerHealth = GetComponent<PlayerHealth>();
        }

        // セーブデータが存在する場合は読み込む
        PlayerSaveData saveData = PlayerSaveData.Load();

        if (saveData != null)
        {
            level = Mathf.Clamp(saveData.level, 1, maxLevel);
            currentExperience = Mathf.Max(0, saveData.currentExperience);
            totalExperience = Mathf.Max(0, saveData.totalExperience);

            Debug.Log(
                $"プレイヤーデータを復元しました。Lv.{level} / " +
                $"経験値: {currentExperience} / 累計: {totalExperience}",
                this
            );
        }
        else
        {
            // セーブデータがない場合は初期値を使用する
            level = Mathf.Clamp(initialLevel, 1, maxLevel);
            currentExperience = Mathf.Max(0, initialExperience);
            totalExperience = currentExperience;
        }

        // 攻撃力は復元したレベルから再計算する
        attackPower = CalculateAttackPower();
    }

    private void Start()
    {
        // 初期経験値によるレベルアップも処理する
        ProcessLevelUps();
        NotifyStatsChanged();
    }

    /// <summary>
    /// 敵の撃破などで経験値を獲得する。
    /// </summary>
    public void AddExperience(int amount)
    {
        if (amount <= 0 || level >= maxLevel)
        {
            return;
        }

        currentExperience += amount;
        totalExperience += amount;

        Debug.Log(
            $"経験値を {amount} 獲得！ " +
            $"現在の経験値: {currentExperience}/" +
            $"{ExperienceToNextLevel}",
            this
        );

        ProcessLevelUps();

        // 経験値獲得後のステータスを保存する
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
            int requiredExperience =
                CalculateExperienceRequired(level);

            currentExperience -= requiredExperience;

            level++;
            attackPower = CalculateAttackPower();

            Debug.Log(
                $"レベルアップ！ Lv.{level} / " +
                $"攻撃力: {attackPower}",
                this
            );

            OnLevelUp?.Invoke(level);
        }

        if (level >= maxLevel)
        {
            currentExperience = 0;
        }
    }

    /// <summary>
    /// 次のレベルに必要な経験値を計算する。
    /// </summary>
    private int CalculateExperienceRequired(int currentLevel)
    {
        float requiredExperience =
            baseExperienceToNextLevel *
            Mathf.Pow(currentLevel, experienceGrowthRate);

        return Mathf.Max(1, Mathf.CeilToInt(requiredExperience));
    }

    /// <summary>
    /// 現在のレベルに応じた攻撃力を計算する。
    /// </summary>
    private int CalculateAttackPower()
    {
        return initialAttackPower +
               (level - 1) * attackPowerPerLevel;
    }

    /// <summary>
    /// ステータスをPlayerPrefsへ保存する。
    /// HPのデータは既存の保存値を維持する。
    /// </summary>

    private void SaveStats()
    {
        PlayerSaveData saveData = PlayerSaveData.HasSaveData()
            ? PlayerSaveData.Load()
            : new PlayerSaveData();

        if (saveData == null)
            saveData = new PlayerSaveData();

        // レベル・経験値
        saveData.level = level;
        saveData.currentExperience = currentExperience;
        saveData.totalExperience = totalExperience;

        // 現在のHPも最新状態に同期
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

    [ContextMenu("デバッグ/経験値を100追加")]
    private void DebugAddExperience()
    {
        AddExperience(100);
    }
}
