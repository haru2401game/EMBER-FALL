using System.Collections;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    [Header("HP設定")]
    [SerializeField] private int maxHP = 100;

    [Header("死亡設定")]
    [SerializeField] private float deathFallbackDuration = 3f;
    [SerializeField] private float destroyDelay = 0.2f;

    [Header("参照")]
    [SerializeField] private EnemyAI enemyAI;
    [SerializeField] private EnemyAnimationController animationController;

    private int currentHP;
    private bool isDead;

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public bool IsDead => isDead;

    private void Awake()
    {
        currentHP = Mathf.Max(1, maxHP);

        if (enemyAI == null)
        {
            enemyAI = GetComponent<EnemyAI>();
        }

        if (animationController == null)
        {
            animationController =
                GetComponentInChildren<EnemyAnimationController>();
        }
    }

    /// <summary>
    /// 外部から敵にダメージを与える
    /// </summary>
    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
        {
            return;
        }

        currentHP = Mathf.Max(0, currentHP - damage);

        Debug.Log(
            $"{gameObject.name} が {damage} ダメージを受けた。" +
            $" HP: {currentHP}/{maxHP}"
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

    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        enemyAI?.OnDeath();

        Debug.Log($"{gameObject.name} が死亡しました。");

        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        float elapsed = 0f;

        // 死亡アニメーションが終了するまで待つ。
        // ステート名の設定ミスなどで判定できない場合も、
        // 一定時間後には削除する。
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

        yield return new WaitForSeconds(destroyDelay);

        Destroy(gameObject);
    }
}