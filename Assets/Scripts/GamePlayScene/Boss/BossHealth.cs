
using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// BossのHP、ダメージ、死亡処理を管理する。
/// フェーズ判断はBossAIが担当する。
/// </summary>
public class BossHealth : MonoBehaviour, IDamageable
{
    [Header("HP設定")]
    [SerializeField, Min(1)]
    private int maxHP = 500;

    [Header("経験値設定")]
    [SerializeField, Min(0)]
    private int experienceReward = 500;

    [Header("死亡設定")]
    [SerializeField, Min(0f)]
    private float destroyDelay = 2f;

    [SerializeField]
    private GameObject deathEffectPrefab;

    [SerializeField]
    private Vector3 deathEffectOffset =
        new Vector3(0f, 1f, 0f);

    [Header("ダメージポップアップ")]
    [SerializeField]
    private DamageNumberPopup damageNumberPrefab;

    [SerializeField]
    private Vector3 damageNumberOffset =
        new Vector3(0f, 2f, 0f);

    [Header("参照")]
    [SerializeField]
    private PlayerStats playerStats;

    [SerializeField]
    private Collider[] colliders;

    [SerializeField]
    private MonoBehaviour[] disableOnDeath;

    private int currentHP;
    private bool isDead;

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public bool IsDead => isDead;

    /// <summary>死亡してからオブジェクトを削除するまでの秒数。</summary>
    public float DestroyDelay => destroyDelay;

    public float HealthRatio =>
        (float)currentHP / Mathf.Max(1, maxHP);

    public event Action<int, int> OnHealthChanged;
    public event Action<BossHealth> OnDied;

    private void Awake()
    {
        maxHP = Mathf.Max(1, maxHP);
        currentHP = maxHP;

        if (playerStats == null)
        {
            playerStats =
                FindFirstObjectByType<PlayerStats>();
        }

        if (colliders == null || colliders.Length == 0)
        {
            colliders =
                GetComponentsInChildren<Collider>(true);
        }
    }

    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
            return;

        int appliedDamage =
            Mathf.Min(damage, currentHP);

        currentHP -= appliedDamage;

        if (damageNumberPrefab != null)
        {
            DamageNumberPopup popup = Instantiate(
                damageNumberPrefab,
                transform.position + damageNumberOffset,
                Quaternion.identity
            );

            popup.Initialize(appliedDamage);
        }

        OnHealthChanged?.Invoke(currentHP, maxHP);

        if (currentHP <= 0)
        {
            isDead = true;
            Die();
        }
    }

    private void Die()
    {
        // BossAIなどの購読者へ先に死亡を通知する。
        // disableOnDeathより前に呼ぶことで、
        // OnDisableによる購読解除を防ぐ。
        OnDied?.Invoke(this);

        // 死亡後は当たり判定を無効化する。
        foreach (Collider col in colliders)
        {
            if (col != null)
                col.enabled = false;
        }

        // 不要になったコンポーネントを停止する。
        foreach (MonoBehaviour component in disableOnDeath)
        {
            if (component != null && component != this)
                component.enabled = false;
        }

        if (deathEffectPrefab != null)
        {
            Instantiate(
                deathEffectPrefab,
                transform.position + deathEffectOffset,
                Quaternion.identity
            );
        }

        if (experienceReward > 0)
        {
            if (playerStats == null)
            {
                playerStats =
                    FindFirstObjectByType<PlayerStats>();
            }

            if (playerStats != null)
            {
                playerStats.AddExperience(
                    experienceReward
                );
            }
            else
            {
                Debug.LogWarning(
                    "BossHealth: PlayerStatsが見つかりません。",
                    this
                );
            }
        }

        StartCoroutine(DestroyAfterDelay());
    }

    private IEnumerator DestroyAfterDelay()
    {
        if (destroyDelay > 0f)
        {
            yield return new WaitForSeconds(
                destroyDelay
            );
        }

        Destroy(gameObject);
    }
}
