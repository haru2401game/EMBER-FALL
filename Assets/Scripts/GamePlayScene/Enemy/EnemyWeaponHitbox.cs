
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

    // 今回の攻撃で与えるダメージ。攻撃ごとに上書きできる。
    private int activeDamage;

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
        BeginAttack(damage);
    }

    /// <summary>
    /// ダメージ量を指定して攻撃を開始する。
    /// 1つの攻撃判定を、威力の違う複数の攻撃で使い回すときに使う。
    /// </summary>
    public void BeginAttack(int overrideDamage)
    {
        if (weaponCollider == null)
        {
            return;
        }

        activeDamage = Mathf.Max(0, overrideDamage);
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

        playerHealth.TakeDamage(activeDamage);

        GameLog.Log(
            $"敵の攻撃が命中！ ダメージ: {activeDamage}",
            this
        );
    }

    private void OnDisable()
    {
        isAttackActive = false;
    }
}
