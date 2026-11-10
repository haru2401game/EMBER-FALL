
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PlayerWeaponHitbox : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Collider weaponCollider;
    [SerializeField] private PlayerCombat playerCombat;

    private bool isAttackActive;

    // 1回の攻撃で、すでにダメージを与えた相手を記録する
    private readonly HashSet<IDamageable> hitTargets =
        new HashSet<IDamageable>();

    private void Awake()
    {
        if (weaponCollider == null)
        {
            weaponCollider = GetComponent<Collider>();
        }

        if (playerCombat == null)
        {
            playerCombat = GetComponentInParent<PlayerCombat>();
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
    /// 攻撃開始時に呼び出す。
    /// </summary>
    public void BeginAttack()
    {
        if (weaponCollider == null)
        {
            return;
        }

        hitTargets.Clear();
        isAttackActive = true;
        weaponCollider.enabled = true;
    }

    /// <summary>
    /// 攻撃終了時に呼び出す。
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

        // 自分自身（プレイヤー）のColliderには当てない
        if (other.transform.IsChildOf(transform.root))
        {
            return;
        }

        // 敵の子オブジェクトに接触しても、親にある
        // ダメージを受けられるコンポーネント（雑魚・ボスなど）を取得する
        IDamageable target =
            other.GetComponentInParent<IDamageable>();

        if (!IsValidTarget(target))
        {
            return;
        }

        // 同じ攻撃で同じ相手に複数回ダメージを与えない
        if (!hitTargets.Add(target))
        {
            return;
        }

        if (playerCombat == null)
        {
            playerCombat = GetComponentInParent<PlayerCombat>();
        }

        if (playerCombat == null)
        {
            Debug.LogError(
                "PlayerWeaponHitbox: PlayerCombatが見つかりません。",
                this
            );
            return;
        }

        // 実際のダメージ計算はPlayerCombatに任せる
        playerCombat.ApplyDamage(target);
    }

    /// <summary>
    /// ダメージを与えられる相手か確認する。
    /// インターフェース型の変数では Unity の「破棄済みオブジェクトは null と等しい」
    /// という判定が働かないため、MonoBehaviour として破棄済みかどうかも確認する。
    /// </summary>
    private static bool IsValidTarget(IDamageable target)
    {
        if (target == null)
        {
            return false;
        }

        if (target is Object unityObject && unityObject == null)
        {
            return false;
        }

        return !target.IsDead;
    }

    private void OnDisable()
    {
        isAttackActive = false;
    }
}
