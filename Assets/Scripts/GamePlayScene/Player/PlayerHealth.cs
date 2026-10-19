
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("HP設定")]
    [SerializeField, Min(1)] private int maxHP = 100;

    [Header("レベルアップ時のHP成長")]
    [SerializeField, Min(0)] private int maxHPIncreasePerLevel = 20;

    [Header("ダメージポップアップ")]
    [SerializeField] private DamageNumberPopup damageNumberPrefab;
    [SerializeField]
    private Vector3 damageNumberOffset =
        new Vector3(0f, 2f, 0f);

    [Header("参照")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerStateController stateController;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Rigidbody rb;

    [Header("ダメージ演出")]
    [SerializeField] private DamageScreenEffect damageScreenEffect;

    private int currentHP;
    private bool isDead;

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public bool IsDead => isDead;

    private void Awake()
    {
        maxHP = Mathf.Max(1, maxHP);
        currentHP = maxHP;

        if (playerStats == null)
        {
            playerStats = GetComponent<PlayerStats>();
        }

        if (playerStats == null)
        {
            playerStats = FindFirstObjectByType<PlayerStats>();
        }

        if (stateController == null)
        {
            stateController = GetComponent<PlayerStateController>();
        }

        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }

        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }
    }

    private void OnEnable()
    {
        SubscribeToPlayerStats();
    }

    private void OnDisable()
    {
        if (playerStats != null)
        {
            playerStats.OnLevelUp -= HandleLevelUp;
        }
    }

    /// <summary>
    /// PlayerStatsのレベルアップイベントを購読する。
    /// </summary>
    private void SubscribeToPlayerStats()
    {
        if (playerStats == null)
        {
            playerStats = GetComponent<PlayerStats>();
        }

        if (playerStats == null)
        {
            playerStats = FindFirstObjectByType<PlayerStats>();
        }

        if (playerStats != null)
        {
            playerStats.OnLevelUp -= HandleLevelUp;
            playerStats.OnLevelUp += HandleLevelUp;
        }
        else
        {
            Debug.LogWarning(
                "PlayerStatsが見つかりません。レベルアップ時のHP成長は無効です。",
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
        {
            return;
        }

        maxHP += maxHPIncreasePerLevel;
        currentHP = maxHP;

        Debug.Log(
            $"レベルアップ！ Lv.{newLevel} / " +
            $"最大HPが {maxHP} になりました。HPを全回復しました。",
            this
        );
    }

    /// <summary>
    /// 外部からプレイヤーにダメージを与える。
    /// </summary>
    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
        {
            return;
        }

        currentHP = Mathf.Max(0, currentHP - damage);

        // 画面のダメージ演出
        damageScreenEffect?.Play();

        // ダメージ数値を表示
        ShowDamageNumber(damage);

        Debug.Log(
            $"プレイヤーが {damage} ダメージを受けた。 " +
            $"HP: {currentHP}/{maxHP}",
            this
        );

        if (currentHP <= 0)
        {
            Die();
        }
        else
        {
            stateController?.PlayHurtAnimation();
        }
    }

    /// <summary>
    /// ダメージポップアップを生成する。
    /// </summary>
    private void ShowDamageNumber(int damage)
    {
        if (damageNumberPrefab == null)
        {
            return;
        }

        Vector3 spawnPosition = transform.position + damageNumberOffset;

        DamageNumberPopup popup = Instantiate(
            damageNumberPrefab,
            spawnPosition,
            Quaternion.identity
        );

        popup.Initialize(damage);
    }

    /// <summary>
    /// プレイヤーの死亡処理。
    /// </summary>
    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;

        // 移動を停止
        if (playerController != null)
        {
            playerController.enabled = false;
        }

        // 物理的な移動を停止
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
        }

        // 死亡アニメーションを再生
        stateController?.Die();

        Debug.Log("プレイヤーが死亡しました。", this);
    }
}
