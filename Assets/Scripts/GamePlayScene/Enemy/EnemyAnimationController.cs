using UnityEngine;

public class EnemyAnimationController : MonoBehaviour
{
    private enum AnimationMode
    {
        Idle,
        Move,
        Attack,
        Hurt,
        Death
    }

    [Header("Animator")]
    [SerializeField] private Animator animator;

    [Header("アニメーション名")]
    [SerializeField] private string idleStateName = "Idle";
    [SerializeField] private string moveStateName = "MoveForward";
    [SerializeField] private string attackStateName = "Attack";
    [SerializeField] private string hurtStateName = "Hurt";
    [SerializeField] private string deathStateName = "Death";

    [Header("遷移設定")]
    [SerializeField] private float transitionDuration = 0.1f;

    private AnimationMode currentMode;

    private void Awake()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    public void PlayIdle()
    {
        PlayState(AnimationMode.Idle, idleStateName);
    }

    public void PlayMove()
    {
        PlayState(AnimationMode.Move, moveStateName);
    }

    public void PlayAttack()
    {
        PlayState(AnimationMode.Attack, attackStateName);
    }

    public void PlayHurt()
    {
        // 被ダメージ時は、同じ状態でもアニメーションを再生し直す
        currentMode = AnimationMode.Hurt;
        CrossFade(hurtStateName);
    }

    public void PlayDeath()
    {
        currentMode = AnimationMode.Death;
        CrossFade(deathStateName);
    }

    private void PlayState(AnimationMode mode, string stateName)
    {
        // 死亡後は通常アニメーションに切り替えない
        if (currentMode == AnimationMode.Death)
        {
            return;
        }

        // 被ダメージ中は、通常アニメーションへの切り替えを禁止
        if (currentMode == AnimationMode.Hurt)
        {
            return;
        }

        if (currentMode == mode)
        {
            return;
        }

        currentMode = mode;
        CrossFade(stateName);
    }

    public void EndHurt()
    {
        if (currentMode != AnimationMode.Hurt)
        {
            return;
        }

        // 内部の状態だけでなく、アニメーションも待機に戻す。
        // 戻さないと、次に攻撃か移動をするまで怯みの最後のポーズで止まってしまう。
        // （このあと同じフレームで攻撃などを始めた場合は、そちらのCrossFadeが優先される）
        currentMode = AnimationMode.Idle;
        CrossFade(idleStateName);
    }

    private void CrossFade(string stateName)
    {
        if (animator == null || string.IsNullOrEmpty(stateName))
        {
            return;
        }

        animator.CrossFadeInFixedTime(
            stateName,
            transitionDuration,
            0
        );
    }

    public bool IsHurtAnimationFinished()
    {
        return IsAnimationFinished(hurtStateName);
    }

    public bool IsDeathAnimationFinished()
    {
        return IsAnimationFinished(deathStateName);
    }

    public bool IsAttackAnimationFinished()
    {
        return IsAnimationFinished(attackStateName);
    }

    private bool IsAnimationFinished(string stateName)
    {
        if (animator == null || animator.IsInTransition(0))
        {
            return false;
        }

        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);

        if (!stateInfo.IsName(stateName))
        {
            return false;
        }

        return stateInfo.normalizedTime >= 1f;
    }
}