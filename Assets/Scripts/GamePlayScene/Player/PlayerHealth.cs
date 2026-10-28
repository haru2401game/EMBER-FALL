
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// プレイヤーのHP、ダメージ、死亡処理を管理する。
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Header("HP設定")]
    [SerializeField, Min(1)] private int maxHP = 100;

    [Header("レベルアップ時のHP成長")]
    [SerializeField, Min(0)] private int maxHPIncreasePerLevel = 20;

    [Header("ダメージポップアップ")]
    [SerializeField] private DamageNumberPopup damageNumberPrefab;
    [SerializeField]
    private Vector3 damageNumberOffset = new Vector3(0f, 2f, 0f);

    [Header("参照")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerStateController stateController;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Rigidbody rb;

    [Header("ダメージ演出")]
    [SerializeField] private DamageScreenEffect damageScreenEffect;

    [Header("ゲームオーバー設定")]
    [SerializeField] private string gameOverSceneName = "GameOverScene";

    [Tooltip("死亡アニメーションを再生してから遷移するまでの秒数")]
    [SerializeField, Min(0f)] private float gameOverTransitionDelay = 1.5f;

    private int currentHP;
    private bool isDead;
    private bool isInvincible;

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public bool IsDead => isDead;
    public bool IsInvincible => isInvincible;

    private void Awake()
    {
        maxHP = Mathf.Max(1, maxHP);

        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>();

        if (playerStats == null)
            playerStats = FindFirstObjectByType<PlayerStats>();

        if (stateController == null)
            stateController = GetComponent<PlayerStateController>();

        if (playerController == null)
            playerController = GetComponent<PlayerController>();

        if (rb == null)
            rb = GetComponent<Rigidbody>();

        LoadHealth();
    }

    private void Start()
    {
        if (currentHP <= 0)
            Die();
    }

    private void OnEnable()
    {
        SubscribeToPlayerStats();
    }

    private void OnDisable()
    {
        if (playerStats != null)
            playerStats.OnLevelUp -= HandleLevelUp;
    }

    /// <summary>
    /// 保存データからHPを復元する。
    /// 保存済みの最大HPには、購入済みのHPスキル効果も含まれる。
    /// </summary>
    private void LoadHealth()
    {
        PlayerSaveData saveData = PlayerSaveData.Load();

        if (saveData != null)
        {
            maxHP = Mathf.Max(1, saveData.maxHP);
            currentHP = Mathf.Clamp(saveData.currentHP, 0, maxHP);

            Debug.Log(
                $"HPデータを復元しました。HP: {currentHP}/{maxHP}",
                this
            );
        }
        else
        {
            currentHP = maxHP;

            Debug.Log(
                $"初期HPを設定しました。HP: {currentHP}/{maxHP}",
                this
            );
        }
    }

    /// <summary>
    /// PlayerStatsのレベルアップイベントを購読する。
    /// </summary>
    private void SubscribeToPlayerStats()
    {
        if (playerStats == null)
            playerStats = GetComponent<PlayerStats>();

        if (playerStats == null)
            playerStats = FindFirstObjectByType<PlayerStats>();

        if (playerStats != null)
        {
            playerStats.OnLevelUp -= HandleLevelUp;
            playerStats.OnLevelUp += HandleLevelUp;
        }
        else
        {
            Debug.LogWarning(
                "PlayerStatsが見つかりません。"
                + "レベルアップ時のHP成長は無効です。",
                this
            );
        }
    }

    /// <summary>
    /// レベルアップ時に最大HPを増やして全回復する。
    /// </summary>
    private void HandleLevelUp(int newLevel)
    {
        if (isDead)
            return;

        int increase = Mathf.Max(0, maxHPIncreasePerLevel);

        if (maxHP > int.MaxValue - increase)
            maxHP = int.MaxValue;
        else
            maxHP += increase;

        currentHP = maxHP;

        SaveHealth();

        Debug.Log(
            $"レベルアップ！ Lv.{newLevel} / "
            + $"最大HPが {maxHP} になりました。HPを全回復しました。",
            this
        );
    }

    /// <summary>
    /// スキル購入によって最大HPを増加させる。
    /// 現在HPは回復しない。
    /// </summary>
    public bool TryIncreaseMaxHPFromSkill(int amount)
    {
        if (isDead || amount < 0)
            return false;

        if (amount == 0)
            return true;

        if (maxHP > int.MaxValue - amount)
        {
            Debug.LogWarning(
                "最大HPが上限に達しているため、強化できません。",
                this
            );
            return false;
        }

        maxHP += amount;

        // 現在HPは変更せず、最大HPだけ保存する。
        SaveHealth();

        Debug.Log(
            $"スキル効果：最大HPが {amount} 増加しました。"
            + $" HP: {currentHP}/{maxHP}",
            this
        );

        return true;
    }

    /// <summary>
    /// 外部クラスからプレイヤーにダメージを与える。
    /// </summary>
    public void TakeDamage(int damage)
    {
        if (isDead || isInvincible || damage <= 0)
            return;

        currentHP = Mathf.Max(0, currentHP - damage);

        damageScreenEffect?.Play();
        ShowDamageNumber(damage);
        SaveHealth();

        Debug.Log(
            $"プレイヤーが {damage} ダメージを受けた。 "
            + $"HP: {currentHP}/{maxHP}",
            this
        );

        if (currentHP <= 0)
            Die();
        else
            stateController?.PlayHurtAnimation();
    }

    /// <summary>
    /// 無敵状態を切り替える。
    /// クリア演出中や、回避の無敵時間などに使う。
    /// </summary>
    public void SetInvincible(bool invincible)
    {
        isInvincible = invincible;
    }

    /// <summary>
    /// ダメージポップアップを生成する。
    /// </summary>
    private void ShowDamageNumber(int damage)
    {
        if (damageNumberPrefab == null)
            return;

        Vector3 spawnPosition = transform.position + damageNumberOffset;

        DamageNumberPopup popup = Instantiate(
            damageNumberPrefab,
            spawnPosition,
            Quaternion.identity
        );

        popup.Initialize(damage);
    }

    /// <summary>
    /// HP・レベル・経験値を保存する。
    /// ほかのセーブ項目は既存データを維持する。
    /// </summary>
    private void SaveHealth()
    {
        PlayerSaveData saveData = PlayerSaveData.Load();

        if (saveData == null)
            saveData = new PlayerSaveData();

        if (playerStats != null)
        {
            saveData.level = playerStats.Level;
            saveData.currentExperience = playerStats.CurrentExperience;
            saveData.totalExperience = playerStats.TotalExperience;
        }

        saveData.currentHP = currentHP;
        saveData.maxHP = maxHP;

        saveData.Save();
    }

    /// <summary>
    /// プレイヤーの死亡処理とゲームオーバー遷移。
    /// </summary>
    private void Die()
    {
        if (isDead)
            return;

        isDead = true;
        currentHP = 0;

        SaveHealth();

        if (playerController != null)
            playerController.enabled = false;

        if (rb != null)
            rb.linearVelocity = Vector3.zero;

        stateController?.Die();

        Debug.Log("プレイヤーが死亡しました。", this);

        StartCoroutine(TransitionToGameOverScene());
    }

    /// <summary>
    /// 指定時間待機してGameOverSceneへ遷移する。
    /// </summary>
    private IEnumerator TransitionToGameOverScene()
    {
        yield return new WaitForSecondsRealtime(
            gameOverTransitionDelay
        );

        if (string.IsNullOrWhiteSpace(gameOverSceneName))
        {
            Debug.LogError(
                "ゲームオーバーシーン名が設定されていません。",
                this
            );
            yield break;
        }

        SceneManager.LoadScene(gameOverSceneName);
    }
}
