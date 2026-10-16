
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PlayerWeaponHitbox : MonoBehaviour
{
    [Header("攻撃設定")]
    [SerializeField] private int damage = 25;

    [Header("参照")]
    [SerializeField] private Collider weaponCollider;

    private bool isAttackActive;

    // 1回の攻撃で、すでにダメージを与えた敵を記録する
    private readonly HashSet<EnemyHealth> hitEnemies =
        new HashSet<EnemyHealth>();

    private void Awake()
    {
        if (weaponCollider == null)
        {
            weaponCollider = GetComponent<Collider>();
        }

        if (weaponCollider != null && !weaponCollider.isTrigger)
        {
            Debug.LogWarning(
                "武器のColliderは Is Trigger をONにしてください。",
                this
            );
        }

        // ゲーム開始時は攻撃判定を無効にする
        EndAttack();
    }

    /// <summary>
    /// 攻撃開始時に呼び出す
    /// </summary>
    public void BeginAttack()
    {
        if (weaponCollider == null)
        {
            return;
        }

        hitEnemies.Clear();
        isAttackActive = true;
        weaponCollider.enabled = true;
    }

    /// <summary>
    /// 攻撃終了時に呼び出す
    /// </summary>
    public void EndAttack()
    {
        isAttackActive = false;

        if (weaponCollider != null)
        {
            weaponCollider.enabled = false;
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (!isAttackActive)
        {
            return;
        }

        // 敵の子オブジェクトに接触しても、
        // 親にあるEnemyHealthを取得する
        EnemyHealth enemyHealth =
            other.GetComponentInParent<EnemyHealth>();

        if (enemyHealth == null || enemyHealth.IsDead)
        {
            return;
        }

        // 同じ攻撃で同じ敵に複数回ダメージを与えない
        if (!hitEnemies.Add(enemyHealth))
        {
            return;
        }

        enemyHealth.TakeDamage(damage);

        Debug.Log(
            $"武器が {other.name} に命中！ ダメージ: {damage}",
            this
        );
    }

    private void OnDisable()
    {
        isAttackActive = false;
    }
}
