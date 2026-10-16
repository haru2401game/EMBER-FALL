
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class EnemyWeaponHitbox : MonoBehaviour
{
    [Header("攻撃設定")]
    [SerializeField] private int damage = 10;

    [Header("参照")]
    [SerializeField] private Collider weaponCollider;

    private bool isAttackActive;

    private readonly HashSet<PlayerHealth> hitPlayers =
        new HashSet<PlayerHealth>();

    private void Awake()
    {
        if (weaponCollider == null)
        {
            weaponCollider = GetComponent<Collider>();
        }

        if (weaponCollider != null)
        {
            weaponCollider.isTrigger = true;
            weaponCollider.enabled = false;
        }

        isAttackActive = false;
    }

    public void BeginAttack()
    {
        if (weaponCollider == null)
        {
            return;
        }

        hitPlayers.Clear();
        isAttackActive = true;
        weaponCollider.enabled = true;
    }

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

        PlayerHealth playerHealth =
            other.GetComponentInParent<PlayerHealth>();

        if (playerHealth == null || playerHealth.IsDead)
        {
            return;
        }

        // 同じ攻撃中に同じプレイヤーへ複数回ダメージを与えない
        if (!hitPlayers.Add(playerHealth))
        {
            return;
        }

        playerHealth.TakeDamage(damage);

        Debug.Log(
            $"敵の攻撃が命中！ ダメージ: {damage}",
            this
        );
    }

    private void OnDisable()
    {
        isAttackActive = false;
    }
}
