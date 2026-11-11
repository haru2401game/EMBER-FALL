
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages skill levels, upgrade requirements, coin consumption,
/// saving/loading, and skill effects.
/// </summary>
public class SkillTreeManager : MonoBehaviour
{
    private const string CoinItemId = "Coin";

    [Header("Skill Settings")]
    [Tooltip("Register all skills used by this skill tree.")]
    [SerializeField] private SkillDefinition[] allSkills;

    [Header("References")]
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
            Debug.LogError("ItemInventory was not found.", this);

        InitializeSkills();
        LoadSkillLevels();
    }

    private void Start()
    {
        // Apply saved skill effects after all skills have been loaded.
        ApplyLoadedSkillEffects();
    }

    /// <summary>
    /// Initializes all registered skills.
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
                    "An entry in the skill list is not assigned.",
                    this
                );
                continue;
            }

            if (string.IsNullOrWhiteSpace(skill.SkillId))
            {
                Debug.LogWarning(
                    $"Skill ID is missing for skill '{skill.name}'.",
                    skill
                );
                continue;
            }

            if (skill.MaxLevel <= 0)
            {
                Debug.LogWarning(
                    $"Skill '{skill.DisplayName}' has an invalid maximum level.",
                    skill
                );
                continue;
            }

            if (skillDefinitions.ContainsKey(skill.SkillId))
            {
                Debug.LogError(
                    $"Duplicate skill ID: '{skill.SkillId}'.",
                    skill
                );
                continue;
            }

            skillDefinitions.Add(skill.SkillId, skill);
            skillLevels.Add(skill.SkillId, 0);
        }
    }

    /// <summary>
    /// Gets the current level of a skill.
    /// </summary>
    public int GetSkillLevel(SkillDefinition skill)
    {
        if (skill == null)
            return 0;

        return GetSkillLevel(skill.SkillId);
    }

    /// <summary>
    /// Gets the current level of a skill by ID.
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
    /// Checks whether a skill can be upgraded and returns the reason.
    /// </summary>
    public bool CanUpgradeSkill(
        SkillDefinition skill,
        out string reason)
    {
        reason = string.Empty;

        if (skill == null)
        {
            reason = "No skill.";
            return false;
        }

        if (!skillDefinitions.TryGetValue(
                skill.SkillId,
                out SkillDefinition registeredSkill) ||
            registeredSkill != skill)
        {
            reason = "Not registered";
            return false;
        }

        int currentLevel = GetSkillLevel(skill);

        if (currentLevel >= skill.MaxLevel)
        {
            reason = "Max level.";
            return false;
        }

        // Max HP upgrades require PlayerHealth.
        if (skill.EffectType == SkillEffectType.MaxHPFlat)
        {
            if (playerHealth == null)
            {
                reason = "No health data.";
                return false;
            }

            if (playerHealth.IsDead)
            {
                reason = "Cannot upgrade.";
                return false;
            }

            float effect = skill.EffectPerLevel;

            if (float.IsNaN(effect) || float.IsInfinity(effect))
            {
                reason = "Invalid effect.";
                return false;
            }

            int hpIncrease = Mathf.RoundToInt(effect);

            if (hpIncrease > 0 &&
                playerHealth.MaxHP > int.MaxValue - hpIncrease)
            {
                reason = "HP limit reached.";
                return false;
            }
        }

        // Check whether all prerequisite skills have been acquired.
        SkillDefinition[] prerequisites = skill.GetPrerequisites();

        if (prerequisites != null)
        {
            foreach (SkillDefinition prerequisite in prerequisites)
            {
                if (prerequisite == null)
                {
                    reason = "Invalid prerequisite.";
                    return false;
                }

                if (!skillDefinitions.ContainsKey(prerequisite.SkillId))
                {
                    reason =
                        $"Prerequisite '{prerequisite.DisplayName}' " +
                        "is not registered in the skill list.";
                    return false;
                }

                if (GetSkillLevel(prerequisite) < 1)
                {
                    reason =
                        $"Acquire '{prerequisite.DisplayName}' first.";
                    return false;
                }
            }
        }

        int cost = skill.GetUpgradeCost(currentLevel);

        if (cost < 0)
        {
            reason = "Invalid cost.";
            return false;
        }

        if (inventory == null)
        {
            reason = "No inventory.";
            return false;
        }

        if (inventory.GetItemCount(CoinItemId) < cost)
        {
            reason = $"Need {cost} coins.";
            return false;
        }

        reason = "Ready!";
        return true;
    }

    /// <summary>
    /// Upgrades a skill by one level.
    /// Consumes coins, applies effects, and saves the result.
    /// </summary>
    public bool TryUpgradeSkill(SkillDefinition skill)
    {
        if (!CanUpgradeSkill(skill, out string reason))
        {
            Debug.LogWarning($"Skill upgrade failed: {reason}", this);
            return false;
        }

        int currentLevel = GetSkillLevel(skill);
        int cost = skill.GetUpgradeCost(currentLevel);

        // Consume coins first.
        if (cost > 0 &&
            !inventory.RemoveItem(CoinItemId, cost))
        {
            Debug.LogWarning("Failed to consume coins.", this);
            return false;
        }

        int nextLevel = currentLevel + 1;

        // Increase maximum HP only when purchasing this upgrade.
        if (skill.EffectType == SkillEffectType.MaxHPFlat)
        {
            int hpIncrease = Mathf.RoundToInt(skill.EffectPerLevel);

            if (!playerHealth.TryIncreaseMaxHPFromSkill(hpIncrease))
            {
                // Refund coins if the effect could not be applied.
                if (cost > 0)
                    inventory.AddItem(CoinItemId, cost);

                Debug.LogWarning(
                    "Max HP upgrade failed. Purchase was cancelled and coins were refunded.",
                    this
                );

                return false;
            }
        }

        skillLevels[skill.SkillId] = nextLevel;

        // Recalculate attack power and movement speed.
        ApplyLoadedSkillEffects();

        // Save the updated skill levels.
        SaveSkillLevels();

        GameLog.Log(
            $"Skill upgrade successful: {skill.DisplayName} " +
            $"Lv.{currentLevel} -> Lv.{nextLevel} " +
            $"(Coins spent: {cost})",
            this
        );

        OnSkillLevelsChanged?.Invoke();

        return true;
    }

    /// <summary>
    /// Loads saved skill levels.
    /// Unknown skill IDs are ignored.
    /// The first occurrence of a duplicate skill ID is used.
    /// </summary>
    public void LoadSkillLevels()
    {
        PlayerSaveData saveData = PlayerSaveData.Load();

        // Reset all initialized skills to level zero.
        List<string> ids = new List<string>(skillLevels.Keys);

        foreach (string id in ids)
            skillLevels[id] = 0;

        if (saveData != null && saveData.skillLevels != null)
        {
            HashSet<string> loadedSkillIds = new HashSet<string>();

            foreach (SkillLevelSaveData savedSkill in saveData.skillLevels)
            {
                if (savedSkill == null ||
                    string.IsNullOrWhiteSpace(savedSkill.skillId))
                {
                    continue;
                }

                // Ignore duplicate IDs to prevent order-dependent overwrites.
                if (!loadedSkillIds.Add(savedSkill.skillId))
                {
                    Debug.LogWarning(
                        $"Duplicate skill ID in save data: " +
                        $"'{savedSkill.skillId}'. The later entry was ignored.",
                        this
                    );

                    continue;
                }

                // Ignore skills that are no longer registered.
                if (!skillDefinitions.TryGetValue(
                        savedSkill.skillId,
                        out SkillDefinition definition))
                {
                    Debug.LogWarning(
                        $"Saved skill ID '{savedSkill.skillId}' " +
                        "is not registered. The entry was ignored.",
                        this
                    );

                    continue;
                }

                // Apply the maximum level from the current skill definition.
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
    /// Recalculates attack power and movement speed from saved skills.
    /// Maximum HP is already saved, so it must not be added again.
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
                    // Maximum HP is already saved when purchased.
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
    /// Saves all current skill levels and synchronizes other save data.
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
