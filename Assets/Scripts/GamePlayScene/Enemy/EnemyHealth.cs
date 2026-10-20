
using System.Collections;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [Header("HP設定")]
    [SerializeField, Min(1)] private int maxHP = 100;

    [Header("経験値設定")]
    [SerializeField, Min(0)] private int experienceReward = 50;

    [Header("アイテムドロップ設定")]
    [SerializeField] private GameObject itemPrefab;

    [SerializeField, Range(0f, 1f)]
    private float dropChance = 0.5f;

    [SerializeField, Min(0f)]
    private float dropHeight = 0.5f;

    [Header("死亡設定")]
    [SerializeField, Min(0f)] private float deathFallbackDuration = 3f;
    [SerializeField, Min(0f)] private float destroyDelay = 0.2f;

    [Header("死亡エフェクト")]
    [SerializeField] private GameObject deathEffectPrefab;

    [SerializeField]
    private Vector3 deathEffectOffset =
        new Vector3(0f, 1f, 0f);

    [Header("ダメージポップアップ")]
    [SerializeField] private DamageNumberPopup damageNumberPrefab;

    [SerializeField]
    private Vector3 damageNumberOffset =
        new Vector3(0f, 2f, 0f);

    [Header("参照")]
    [SerializeField] private EnemyAI enemyAI;
    [SerializeField] private EnemyAnimationController animationController;
    [SerializeField] private PlayerStats playerStats;

    private int currentHP;
    private bool isDead;

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public bool IsDead => isDead;
    public int ExperienceReward => experienceReward;

    private void Awake()
    {
        maxHP = Mathf.Max(1, maxHP);
        currentHP = maxHP;

        if (enemyAI == null)
        {
            enemyAI = GetComponent<EnemyAI>();
        }

        if (animationController == null)
        {
            animationController =
                GetComponentInChildren<EnemyAnimationController>(true);
        }

        if (playerStats == null)
        {
            playerStats = FindFirstObjectByType<PlayerStats>();
        }
    }

    /// <summary>
    /// 外部から敵にダメージを与える。
    /// </summary>
    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
        {
            return;
        }

        currentHP = Mathf.Max(0, currentHP - damage);

        // ダメージ数値をポップアップ表示する。
        ShowDamageNumber(damage);

        Debug.Log(
            $"{gameObject.name} が {damage} ダメージを受けた。" +
            $" HP: {currentHP}/{maxHP}",
            this
        );

        if (currentHP <= 0)
        {
            Die();
        }
        else
        {
            enemyAI?.OnDamaged();
        }
    }

    /// <summary>
    /// ダメージ数値のポップアップを生成する。
    /// </summary>
    private void ShowDamageNumber(int damage)
    {
        if (damageNumberPrefab == null)
        {
            return;
        }

        Vector3 spawnPosition =
            transform.position + damageNumberOffset;

        DamageNumberPopup popup = Instantiate(
            damageNumberPrefab,
            spawnPosition,
            Quaternion.identity
        );

        popup.Initialize(damage);
    }

    /// <summary>
    /// 敵の死亡処理。経験値付与とアイテムドロップは一度だけ実行する。
    /// </summary>
    private void Die()
    {
        if (isDead)
        {
            return;
        }

        // 二重実行を防止するため、最初に死亡状態にする。
        isDead = true;

        // 死亡した瞬間にエフェクトを生成する。
        PlayDeathEffect();

        // 敵のAIを停止し、死亡アニメーションを再生する。
        enemyAI?.OnDeath();

        // プレイヤーに経験値を付与する。
        GiveExperienceReward();

        // 死亡した敵からアイテムをドロップさせる。
        DropItem();

        Debug.Log($"{gameObject.name} が死亡しました。", this);

        StartCoroutine(DeathRoutine());
    }

    /// <summary>
    /// 設定された確率でアイテムをドロップする。
    /// </summary>
    private void DropItem()
    {
        if (itemPrefab == null)
        {
            return;
        }

        // 0～1の乱数でドロップ判定を行う。
        if (Random.value > dropChance)
        {
            Debug.Log(
                $"{gameObject.name} はアイテムをドロップしませんでした。",
                this
            );
            return;
        }

        Vector3 dropPosition =
            transform.position + Vector3.up * dropHeight;

        Instantiate(
            itemPrefab,
            dropPosition,
            Quaternion.identity
        );

        Debug.Log(
            $"{gameObject.name} がアイテムをドロップしました！",
            this
        );
    }

    /// <summary>
    /// 死亡時の血しぶきエフェクトを再生する。
    /// </summary>
    private void PlayDeathEffect()
    {
        if (deathEffectPrefab == null)
        {
            return;
        }

        Vector3 effectPosition =
            transform.position + deathEffectOffset;

        Instantiate(
            deathEffectPrefab,
            effectPosition,
            Quaternion.identity
        );
    }

    /// <summary>
    /// プレイヤーに経験値を付与する。
    /// </summary>
    private void GiveExperienceReward()
    {
        if (experienceReward <= 0)
        {
            Debug.Log(
                $"{gameObject.name} の獲得経験値は0です。",
                this
            );
            return;
        }

        if (playerStats == null)
        {
            playerStats = FindFirstObjectByType<PlayerStats>();
        }

        if (playerStats == null)
        {
            Debug.LogWarning(
                "PlayerStatsが見つからないため、経験値を付与できません。",
                this
            );
            return;
        }

        playerStats.AddExperience(experienceReward);

        Debug.Log(
            $"{gameObject.name} を倒した！ " +
            $"経験値 {experienceReward} を獲得。",
            this
        );
    }

    /// <summary>
    /// 死亡アニメーション終了後に敵を削除する。
    /// </summary>
    private IEnumerator DeathRoutine()
    {
        float elapsed = 0f;

        while (elapsed < deathFallbackDuration)
        {
            if (animationController != null &&
                animationController.IsDeathAnimationFinished())
            {
                break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (destroyDelay > 0f)
        {
            yield return new WaitForSeconds(destroyDelay);
        }

        Destroy(gameObject);
    }
}
