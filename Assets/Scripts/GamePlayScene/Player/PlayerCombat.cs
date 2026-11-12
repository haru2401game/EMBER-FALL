
using System;
using UnityEngine;

public class PlayerCombat : MonoBehaviour
{
    /// <summary>
    /// 攻撃が当たったときに通知する。（当たった相手, その攻撃で倒したか）
    /// ヒットストップなどの演出に使う。
    /// </summary>
    public event Action<IDamageable, bool> OnHitTarget;

    [Header("参照")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerWeaponHitbox weaponHitbox;

    private void Awake()
    {
        if (playerStats == null)
        {
            playerStats = GetComponent<PlayerStats>();
        }

        if (playerStats == null)
        {
            playerStats = FindFirstObjectByType<PlayerStats>();
        }

        if (weaponHitbox == null)
        {
            weaponHitbox =
                GetComponentInChildren<PlayerWeaponHitbox>(true);
        }

        if (playerStats == null)
        {
            Debug.LogError(
                "PlayerCombat: PlayerStatsが見つかりません。",
                this
            );
        }

        if (weaponHitbox == null)
        {
            Debug.LogError(
                "PlayerCombat: PlayerWeaponHitboxが見つかりません。",
                this
            );
        }
    }

    /// <summary>
    /// 攻撃を開始し、武器の攻撃判定を有効にする。
    /// </summary>
    public void BeginAttack()
    {
        if (weaponHitbox == null)
        {
            return;
        }

        weaponHitbox.BeginAttack();
    }

    /// <summary>
    /// 攻撃を終了し、武器の攻撃判定を無効にする。
    /// </summary>
    public void EndAttack()
    {
        if (weaponHitbox == null)
        {
            return;
        }

        weaponHitbox.EndAttack();
    }

    /// <summary>
    /// 現在の攻撃力で相手にダメージを与える。
    /// 相手が雑魚かボスかは区別せず、IDamageable として扱う。
    /// </summary>
    public void ApplyDamage(IDamageable target)
    {
        if (target == null || target.IsDead)
        {
            return;
        }

        if (playerStats == null)
        {
            Debug.LogError(
                "PlayerCombat: PlayerStatsが設定されていません。",
                this
            );
            return;
        }

        int damage = playerStats.AttackPower;

        target.TakeDamage(damage);

        OnHitTarget?.Invoke(target, target.IsDead);

        GameLog.Log(
            $"敵に {damage} ダメージを与えた！ " +
            $"現在の攻撃力: {playerStats.AttackPower}",
            this
        );
    }
}
