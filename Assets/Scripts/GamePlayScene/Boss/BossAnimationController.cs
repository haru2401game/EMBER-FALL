
using UnityEngine;

/// <summary>
/// BossのIdle、Run、Attackアニメーションを管理する。
/// Animation Eventは使用しない。
/// </summary>
public class BossAnimationController : MonoBehaviour
{
    private enum AnimationMode
    {
        Idle,
        Move,
        Attack
    }

    [Header("Animator")]
    [SerializeField] private Animator animator;

    [Header("ステート名")]
    [SerializeField] private string idleStateName = "Idle";
    [SerializeField] private string moveStateName = "Run";
    [SerializeField] private string attackStateName = "Attack";

    [Header("遷移時間")]
    [SerializeField, Min(0f)]
    private float transitionDuration = 0.1f;

    private AnimationMode currentMode;
    private bool isInitialized;
    private bool isDead;

    private float lastAttackNormalizedTime;

    public bool IsAttacking =>
        isInitialized &&
        currentMode == AnimationMode.Attack &&
        !isDead;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator == null)
        {
            Debug.LogError(
                "BossAnimationController: Animatorが見つかりません。",
                this
            );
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
        if (isDead || animator == null)
            return;

        currentMode = AnimationMode.Attack;
        isInitialized = true;

        lastAttackNormalizedTime = 0f;

        animator.CrossFadeInFixedTime(
            attackStateName,
            transitionDuration,
            0,
            0f
        );
    }

    private void PlayState(AnimationMode mode, string stateName)
    {
        if (isDead || animator == null || IsAttacking)
            return;

        if (isInitialized && currentMode == mode)
            return;

        currentMode = mode;
        isInitialized = true;

        animator.CrossFadeInFixedTime(
            stateName,
            transitionDuration,
            0,
            0f
        );
    }

    /// <summary>
    /// Attackアニメーションの進行率を取得する。
    /// 遷移中もAttackステートを優先して参照する。
    /// </summary>
    public float GetAttackNormalizedTime()
    {
        if (!IsAttacking || animator == null)
            return 0f;

        AnimatorStateInfo current =
            animator.GetCurrentAnimatorStateInfo(0);

        AnimatorStateInfo next =
            animator.GetNextAnimatorStateInfo(0);

        float normalizedTime = lastAttackNormalizedTime;

        // 現在のステートがAttackの場合
        if (current.IsName(attackStateName))
        {
            normalizedTime = current.normalizedTime;
        }
        // Attackへ遷移している場合
        else if (animator.IsInTransition(0) &&
                 next.IsName(attackStateName))
        {
            normalizedTime = next.normalizedTime;
        }

        // 遷移による進行率の巻き戻りを防止
        lastAttackNormalizedTime = Mathf.Max(
            lastAttackNormalizedTime,
            Mathf.Clamp01(normalizedTime)
        );

        return lastAttackNormalizedTime;
    }

    public bool IsAttackAnimationFinished()
    {
        if (!IsAttacking)
            return false;

        return GetAttackNormalizedTime() >= 1f;
    }

    public void EndAttack()
    {
        if (!IsAttacking)
            return;

        currentMode = AnimationMode.Idle;
        isInitialized = false;

        lastAttackNormalizedTime = 0f;

        PlayIdle();
    }

    public void StopAnimation()
    {
        isDead = true;

        if (animator != null)
            animator.enabled = false;
    }
}
