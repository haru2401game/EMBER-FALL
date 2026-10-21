
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// スキルレベルの管理、購入条件の判定、コイン消費、
/// セーブ・ロード、スキル効果の反映を担当する。
/// </summary>
public class SkillTreeManager : MonoBehaviour
{
    private const string CoinItemId = "Coin";

    [Header("スキル設定")]
    [Tooltip("このスキルツリーで使用する全スキルを登録する")]
    [SerializeField] private SkillDefinition[] allSkills;

    [Header("参照")]
    [SerializeField] private ItemInventory inventory;
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerController playerController;

    private readonly Dictionary<string, int> skillLevels =
        new Dictionary<string, int>();

    private readonly Dictionary<string, SkillDefinition> skillDefinitions =
        new Dictionary<string, SkillDefinition>();

    public event Action OnSkillLevelsChanged;

    private void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<ItemInventory>();

        if (inventory == null)
            inventory = FindFirstObjectByType<ItemInventory>();

        if (playerStats == null)
            playerStats = FindFirstObjectByType<PlayerStats>();

        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController>();

        if (inventory == null)
            Debug.LogError("ItemInventoryが見つかりません。", this);

        InitializeSkills();
        LoadSkillLevels();
    }

    private void Start()
    {
        // Awakeで全スキルの読み込みが済んだ後に能力値へ反映する。
        ApplyLoadedSkillEffects();
    }

    /// <summary>
    /// 登録されたスキルを初期化する。
    /// </summary>
    private void InitializeSkills()
    {
        skillLevels.Clear();
        skillDefinitions.Clear();

        if (allSkills == null)
            return;

        foreach (SkillDefinition skill in allSkills)
        {
            if (skill == null)
            {
                Debug.LogWarning(
                    "スキル一覧に未設定の要素があります。",
                    this
                );
                continue;
            }

            if (string.IsNullOrWhiteSpace(skill.SkillId))
            {
                Debug.LogWarning(
                    $"スキル「{skill.name}」のSkill IDが未設定です。",
                    skill
                );
                continue;
            }

            if (skill.MaxLevel <= 0)
            {
                Debug.LogWarning(
                    $"スキル「{skill.DisplayName}」の強化コストがありません。",
                    skill
                );
                continue;
            }

            if (skillDefinitions.ContainsKey(skill.SkillId))
            {
                Debug.LogError(
                    $"スキルID「{skill.SkillId}」が重複しています。",
                    skill
                );
                continue;
            }

            skillDefinitions.Add(skill.SkillId, skill);
            skillLevels.Add(skill.SkillId, 0);
        }
    }

    /// <summary>
    /// スキルの現在レベルを取得する。
    /// </summary>
    public int GetSkillLevel(SkillDefinition skill)
    {
        if (skill == null)
            return 0;

        return GetSkillLevel(skill.SkillId);
    }

    /// <summary>
    /// スキルIDから現在レベルを取得する。
    /// </summary>
    public int GetSkillLevel(string skillId)
    {
        if (string.IsNullOrWhiteSpace(skillId))
            return 0;

        return skillLevels.TryGetValue(skillId, out int level)
            ? level
            : 0;
    }

    /// <summary>
    /// スキルが強化可能か判定し、理由を返す。
    /// </summary>
    public bool CanUpgradeSkill(
        SkillDefinition skill,
        out string reason)
    {
        reason = string.Empty;

        if (skill == null)
        {
            reason = "スキルが設定されていません。";
            return false;
        }

        if (!skillDefinitions.TryGetValue(
                skill.SkillId,
                out SkillDefinition registeredSkill) ||
            registeredSkill != skill)
        {
            reason = "このスキルは登録されていません。";
            return false;
        }

        int currentLevel = GetSkillLevel(skill);

        if (currentLevel >= skill.MaxLevel)
        {
            reason = "このスキルは最大レベルです。";
            return false;
        }

        // 最大HPスキルを適用するにはPlayerHealthが必要。
        if (skill.EffectType == SkillEffectType.MaxHPFlat)
        {
            if (playerHealth == null)
            {
                reason = "PlayerHealthが見つかりません。";
                return false;
            }

            if (playerHealth.IsDead)
            {
                reason = "死亡中はスキルを強化できません。";
                return false;
            }

            float effect = skill.EffectPerLevel;

            if (float.IsNaN(effect) || float.IsInfinity(effect))
            {
                reason = "スキル効果量が不正です。";
                return false;
            }

            int hpIncrease = Mathf.RoundToInt(effect);

            if (hpIncrease > 0 &&
                playerHealth.MaxHP > int.MaxValue - hpIncrease)
            {
                reason = "最大HPが上限に達しています。";
                return false;
            }
        }

        // 前提スキルをすべて取得しているか確認する。
        SkillDefinition[] prerequisites = skill.GetPrerequisites();

        if (prerequisites != null)
        {
            foreach (SkillDefinition prerequisite in prerequisites)
            {
                if (prerequisite == null)
                {
                    reason = "前提スキルの設定に不備があります。";
                    return false;
                }

                if (!skillDefinitions.ContainsKey(prerequisite.SkillId))
                {
                    reason =
                        $"前提スキル「{prerequisite.DisplayName}」が" +
                        "スキル一覧に登録されていません。";
                    return false;
                }

                if (GetSkillLevel(prerequisite) < 1)
                {
                    reason =
                        $"先に「{prerequisite.DisplayName}」を取得してください。";
                    return false;
                }
            }
        }

        int cost = skill.GetUpgradeCost(currentLevel);

        if (cost < 0)
        {
            reason = "強化コストの設定に不備があります。";
            return false;
        }

        if (inventory == null)
        {
            reason = "ItemInventoryが見つかりません。";
            return false;
        }

        if (inventory.GetItemCount(CoinItemId) < cost)
        {
            reason = $"コインが不足しています。必要数：{cost}";
            return false;
        }

        reason = "強化可能です。";
        return true;
    }

    /// <summary>
    /// スキルを1レベル強化する。
    /// コイン消費、効果反映、保存まで行う。
    /// </summary>
    public bool TryUpgradeSkill(SkillDefinition skill)
    {
        if (!CanUpgradeSkill(skill, out string reason))
        {
            Debug.LogWarning($"スキル強化失敗：{reason}", this);
            return false;
        }

        int currentLevel = GetSkillLevel(skill);
        int cost = skill.GetUpgradeCost(currentLevel);

        // 先にコインを消費する。
        if (cost > 0 &&
            !inventory.RemoveItem(CoinItemId, cost))
        {
            Debug.LogWarning("コインの消費に失敗しました。", this);
            return false;
        }

        int nextLevel = currentLevel + 1;

        // 最大HPスキルは購入時だけ最大HPに加算する。
        if (skill.EffectType == SkillEffectType.MaxHPFlat)
        {
            int hpIncrease = Mathf.RoundToInt(skill.EffectPerLevel);

            if (!playerHealth.TryIncreaseMaxHPFromSkill(hpIncrease))
            {
                // 効果反映に失敗した場合、コインを返す。
                if (cost > 0)
                    inventory.AddItem(CoinItemId, cost);

                Debug.LogWarning(
                    "最大HPスキルを適用できなかったため、購入を取り消しました。",
                    this
                );

                return false;
            }
        }

        skillLevels[skill.SkillId] = nextLevel;

        // 攻撃力と移動速度を再計算する。
        ApplyLoadedSkillEffects();

        // 最新のスキルレベルを保存する。
        SaveSkillLevels();

        Debug.Log(
            $"スキル強化成功：{skill.DisplayName} " +
            $"Lv.{currentLevel} → Lv.{nextLevel} " +
            $"（消費コイン：{cost}）",
            this
        );

        OnSkillLevelsChanged?.Invoke();

        return true;
    }

    /// <summary>
    /// 保存済みのスキルレベルを読み込む。
    /// </summary>
    public void LoadSkillLevels()
    {
        PlayerSaveData saveData = PlayerSaveData.Load();

        // 初期化済みの全スキルをレベル0に戻す。
        List<string> ids = new List<string>(skillLevels.Keys);

        foreach (string id in ids)
            skillLevels[id] = 0;

        if (saveData != null && saveData.skillLevels != null)
        {
            foreach (SkillLevelSaveData savedSkill in saveData.skillLevels)
            {
                if (savedSkill == null ||
                    string.IsNullOrWhiteSpace(savedSkill.skillId))
                {
                    continue;
                }

                if (!skillDefinitions.TryGetValue(
                        savedSkill.skillId,
                        out SkillDefinition definition))
                {
                    continue;
                }

                skillLevels[savedSkill.skillId] = Mathf.Clamp(
                    savedSkill.level,
                    0,
                    definition.MaxLevel
                );
            }
        }

        OnSkillLevelsChanged?.Invoke();
    }

    /// <summary>
    /// 保存済みスキルから攻撃力と移動速度を再計算する。
    /// 最大HPは保存値に反映済みなので再加算しない。
    /// </summary>
    private void ApplyLoadedSkillEffects()
    {
        float attackBonus = 0f;
        float moveSpeedBonus = 0f;

        foreach (SkillDefinition skill in allSkills)
        {
            if (skill == null)
                continue;

            int level = GetSkillLevel(skill);

            if (level <= 0)
                continue;

            float totalEffect = skill.EffectPerLevel * level;

            switch (skill.EffectType)
            {
                case SkillEffectType.AttackPowerPercent:
                    attackBonus += totalEffect;
                    break;

                case SkillEffectType.MoveSpeedPercent:
                    moveSpeedBonus += totalEffect;
                    break;

                case SkillEffectType.MaxHPFlat:
                    // 最大HPは購入時に保存済み。
                    break;
            }
        }

        if (playerStats != null)
            playerStats.SetSkillAttackBonus(attackBonus);

        if (playerController != null)
        {
            playerController.SetSkillMoveSpeedMultiplier(
                1f + moveSpeedBonus
            );
        }
    }

    /// <summary>
    /// 現在のスキルレベル一覧を保存する。
    /// 既存のセーブ項目も可能な限り最新状態に同期する。
    /// </summary>
    public void SaveSkillLevels()
    {
        PlayerSaveData saveData = PlayerSaveData.Load();

        if (saveData == null)
            saveData = new PlayerSaveData();

        saveData.skillLevels = new List<SkillLevelSaveData>();

        foreach (KeyValuePair<string, int> entry in skillLevels)
        {
            if (entry.Value <= 0)
                continue;

            saveData.skillLevels.Add(new SkillLevelSaveData
            {
                skillId = entry.Key,
                level = entry.Value
            });
        }

        if (inventory != null)
            inventory.WriteToSaveData(saveData);

        if (playerStats != null)
        {
            saveData.level = playerStats.Level;
            saveData.currentExperience = playerStats.CurrentExperience;
            saveData.totalExperience = playerStats.TotalExperience;
        }

        if (playerHealth != null)
        {
            saveData.currentHP = playerHealth.CurrentHP;
            saveData.maxHP = playerHealth.MaxHP;
        }

        saveData.Save();
    }
}
