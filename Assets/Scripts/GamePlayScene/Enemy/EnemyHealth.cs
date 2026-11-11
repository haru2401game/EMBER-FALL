
using System;
using System.Collections;
using UnityEngine;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [Header("HP設定")]
    [SerializeField, Min(1)] private int maxHP = 100;

    [Header("経験値設定")]
    [SerializeField, Min(0)] private int experienceReward = 50;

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

    [Header("死亡時のCollider設定")]
    [SerializeField] private Collider[] colliders;

    [Header("参照")]
    [SerializeField] private EnemyAI enemyAI;
    [SerializeField] private EnemyAnimationController animationController;
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private EnemyItemDrop enemyItemDrop;

    private int currentHP;
    private bool isDead;

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public bool IsDead => isDead;
    public int ExperienceReward => experienceReward;

    /// <summary>
    /// HPが変化したときに通知する。（現在HP, 最大HP）
    /// HPバーなどのUIは、毎フレーム確認する代わりにこれを購読する。
    /// </summary>
    public event Action<int, int> OnHealthChanged;

    /// <summary>
    /// この敵が死亡したときに通知する。
    /// </summary>
    public event Action<EnemyHealth> OnDied;

    /// <summary>
    /// どの敵が死亡しても通知する。撃破数の集計などに使う。
    /// staticイベントのため、購読側は必ずOnDisableなどで解除すること。
    /// </summary>
    public static event Action<EnemyHealth> AnyEnemyDied;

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

        if (enemyItemDrop == null)
        {
            enemyItemDrop = GetComponent<EnemyItemDrop>();
        }

        // 敵本体と子オブジェクトのColliderを取得する。
        if (colliders == null || colliders.Length == 0)
        {
            colliders = GetComponentsInChildren<Collider>(true);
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

        OnHealthChanged?.Invoke(currentHP, maxHP);

        // ダメージ数値をポップアップ表示する。
        ShowDamageNumber(damage);

        GameLog.Log(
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
    /// 敵の死亡処理。
    /// 経験値付与とアイテムドロップは一度だけ実行する。
    /// </summary>
    private void Die()
    {
        if (isDead)
        {
            return;
        }

        // 二重実行を防止するため、最初に死亡状態にする。
        isDead = true;

        // 死亡した瞬間にColliderをTriggerに変更する。
        EnableDeathTriggers();

        // 死亡した瞬間にエフェクトを生成する。
        PlayDeathEffect();

        // 敵のAIを停止し、死亡アニメーションを再生する。
        enemyAI?.OnDeath();

        // プレイヤーに経験値を付与する。
        GiveExperienceReward();

        // アイテムドロップ処理を実行する。
        enemyItemDrop?.DropItem();

        GameLog.Log($"{gameObject.name} が死亡しました。", this);

        // 経験値の付与（＝セーブ）が終わってから通知する。
        // 撃破数などの集計を先に更新し、そのあとでクリア判定などの個別処理に通知する。
        AnyEnemyDied?.Invoke(this);
        OnDied?.Invoke(this);

        StartCoroutine(DeathRoutine());
    }

    /// <summary>
    /// 死亡時に、敵に付いているColliderをすべてTriggerにする。
    /// </summary>
    private void EnableDeathTriggers()
    {
        if (colliders == null)
        {
            return;
        }

        foreach (Collider col in colliders)
        {
            if (col == null)
            {
                continue;
            }

            col.isTrigger = true;
        }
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
            GameLog.Log(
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

        GameLog.Log(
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
