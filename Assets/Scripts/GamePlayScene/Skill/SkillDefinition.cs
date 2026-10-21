
using UnityEngine;

/// <summary>
/// スキルが与える効果の種類。
/// </summary>
public enum SkillEffectType
{
    AttackPowerPercent, // 攻撃力の割合強化
    MaxHPFlat,          // 最大HPの固定値強化
    MoveSpeedPercent    // 移動速度の割合強化
}

/// <summary>
/// スキル1種類分の設定データ。
/// スキルの効果や強化条件を定義する。
/// 購入処理やセーブ処理は担当しない。
/// </summary>
[CreateAssetMenu(
    fileName = "NewSkillDefinition",
    menuName = "EMBERFALL/Skill Definition"
)]
public class SkillDefinition : ScriptableObject
{
    [Header("基本情報")]
    [SerializeField] private string skillId;
    [SerializeField] private string displayName;
    [TextArea(2, 4)]
    [SerializeField] private string description;

    [Header("スキル効果")]
    [SerializeField] private SkillEffectType effectType;

    [Tooltip(
        "1レベルごとの効果量。" +
        "割合強化は0.1で10%、最大HP強化は20でHP+20。"
    )]
    [SerializeField, Min(0f)] private float effectPerLevel = 0.1f;

    [Header("強化設定")]
    [Tooltip("レベル1、2、3にするためのコイン消費量")]
    [SerializeField] private int[] upgradeCosts = { 20, 40, 70 };

    [Tooltip("購入するためにレベル1以上が必要なスキル")]
    [SerializeField] private SkillDefinition[] prerequisites;

    public string SkillId => skillId;
    public string DisplayName => displayName;
    public string Description => description;
    public SkillEffectType EffectType => effectType;
    public float EffectPerLevel => effectPerLevel;

    /// <summary>
    /// 最大スキルレベル。
    /// 強化コストの設定数を最大レベルとして扱う。
    /// </summary>
    public int MaxLevel =>
        upgradeCosts != null ? upgradeCosts.Length : 0;

    /// <summary>
    /// 次のレベルに必要なコイン数を取得する。
    /// 現在レベル0ならレベル1へのコストを返す。
    /// </summary>
    public int GetUpgradeCost(int currentLevel)
    {
        if (upgradeCosts == null ||
            currentLevel < 0 ||
            currentLevel >= upgradeCosts.Length)
        {
            return -1;
        }

        return Mathf.Max(0, upgradeCosts[currentLevel]);
    }

    /// <summary>
    /// 前提スキル一覧を取得する。
    /// </summary>
    public SkillDefinition[] GetPrerequisites()
    {
        return prerequisites;
    }

    private void OnValidate()
    {
        if (upgradeCosts == null)
        {
            upgradeCosts = new int[] { 20, 40, 70 };
        }

        if (prerequisites == null)
        {
            prerequisites = new SkillDefinition[0];
        }

        for (int i = 0; i < upgradeCosts.Length; i++)
        {
            upgradeCosts[i] = Mathf.Max(0, upgradeCosts[i]);
        }

        effectPerLevel = Mathf.Max(0f, effectPerLevel);
    }
}
