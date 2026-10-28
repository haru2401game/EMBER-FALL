
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerStateController : MonoBehaviour
{
    public enum PlayerState
    {
        Idle,

        // 8方向の移動
        MoveForward,
        MoveBackward,
        MoveLeft,
        MoveRight,
        MoveForwardLeft,
        MoveForwardRight,
        MoveBackLeft,
        MoveBackRight,

        // 空中
        Jump,
        Fall,

        // アクション
        Attack,
        Dodge,
        Hurt,
        Dead
    }

    [Header("参照設定")]
    [SerializeField] private Animator animator;

    [Header("戦闘処理")]
    [SerializeField] private PlayerCombat playerCombat;

    [Header("接地判定")]
    [SerializeField] private float groundCheckDistance = 0.15f;

    [Header("State判定")]
    [SerializeField] private float verticalVelocityThreshold = 0.1f;

    [Header("アニメーション設定")]
    [SerializeField] private float transitionDuration = 0.15f;

    [Header("安全策（アニメーション終了を検知できなかった場合）")]
    [Tooltip("攻撃状態をこの秒数で強制的に解除する。攻撃アニメより長くすること。")]
    [SerializeField, Min(0.1f)] private float attackFallbackDuration = 3f;
    [Tooltip("被ダメージ状態をこの秒数で強制的に解除する。被ダメージアニメより長くすること。")]
    [SerializeField, Min(0.1f)] private float hurtFallbackDuration = 2.5f;

    [Header("Animator State名")]
    [SerializeField] private string idleStateName = "Idle";

    [Header("移動アニメーション名")]
    [SerializeField] private string moveForwardStateName = "MoveForward";
    [SerializeField] private string moveBackwardStateName = "MoveBackward";
    [SerializeField] private string moveLeftStateName = "MoveLeft";
    [SerializeField] private string moveRightStateName = "MoveRight";
    [SerializeField] private string moveForwardLeftStateName = "MoveForwardLeft";
    [SerializeField] private string moveForwardRightStateName = "MoveForwardRight";
    [SerializeField] private string moveBackLeftStateName = "MoveBackLeft";
    [SerializeField] private string moveBackRightStateName = "MoveBackRight";

    [Header("空中アニメーション名")]
    [SerializeField] private string jumpStateName = "Jump";
    [SerializeField] private string fallStateName = "Fall";

    [Header("アクションアニメーション名")]
    [SerializeField] private string attackStateName = "Attack";
    [SerializeField] private string dodgeStateName = "Dodge";
    [SerializeField] private string hurtStateName = "Hurt";
    [SerializeField] private string deadStateName = "Dead";

    private Rigidbody rb;
    private CapsuleCollider capsuleCollider;

    private PlayerState currentState;
    private bool isInitialized;
    private bool isGrounded;
    private bool isAttacking;
    private bool isTakingDamage;

    private Vector2 moveInput;

    // 攻撃アニメーションのState判定用
    private int attackStateHash;

    // 安全策用の開始時刻
    private float attackStartTime;
    private float hurtStartTime;

    public PlayerState CurrentState => currentState;
    public bool IsGrounded => isGrounded;
    public Vector2 MoveInput => moveInput;
    public bool IsAttacking => isAttacking;

    /// <summary>
    /// 移動入力を受け付けられる状態か。
    /// 攻撃中・被ダメージ中・死亡中は移動できない。
    /// 回避（Dodge）などの行動を追加するときは、ここに条件を足す。
    /// </summary>
    public bool CanMove =>
        !isAttacking &&
        !isTakingDamage &&
        currentState != PlayerState.Dead;

    /// <summary>
    /// ジャンプ入力を受け付けられる状態か。
    /// 現在は移動と同じ条件だが、将来「攻撃をジャンプでキャンセル」
    /// などを入れる場合に、移動とは別に変更できるよう分けている。
    /// </summary>
    public bool CanJump => CanMove;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsuleCollider = GetComponent<CapsuleCollider>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator == null)
        {
            Debug.LogError(
                "PlayerStateController: Animatorが見つかりません。",
                this
            );

            enabled = false;
            return;
        }

        animator.applyRootMotion = false;

        attackStateHash = Animator.StringToHash(attackStateName);

        if (playerCombat == null)
        {
            playerCombat = GetComponent<PlayerCombat>();
        }

        if (playerCombat == null)
        {
            Debug.LogError(
                "PlayerStateController: PlayerCombatが見つかりません。",
                this
            );

            enabled = false;
            return;
        }

        playerCombat.EndAttack();
    }

    private void Update()
    {
        ReadMoveInput();
        CheckGrounded();
        ReadAttackInput();

        CheckAttackAnimationEnd();
        CheckHurtAnimationEnd();

        UpdateState();
    }

    /// <summary>
    /// WASDの入力を取得する。
    /// </summary>
    private void ReadMoveInput()
    {
        moveInput = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        );

        moveInput = Vector2.ClampMagnitude(moveInput, 1f);
    }

    /// <summary>
    /// 左クリックで攻撃を開始する。
    /// </summary>
    private void ReadAttackInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            StartAttack();
        }
    }

    /// <summary>
    /// 攻撃を開始する。
    /// </summary>
    public void StartAttack()
    {
        if (isAttacking || isTakingDamage)
        {
            return;
        }

        if (currentState == PlayerState.Dead)
        {
            return;
        }

        isAttacking = true;
        attackStartTime = Time.time;

        playerCombat?.BeginAttack();

        ChangeState(PlayerState.Attack);
    }

    /// <summary>
    /// 攻撃アニメーションの終了を監視する。
    /// </summary>
    private void CheckAttackAnimationEnd()
    {
        if (!isAttacking || animator == null)
        {
            return;
        }

        // 終了を検知できない場合でも、移動不能のまま固まらないようにする
        if (Time.time - attackStartTime >= attackFallbackDuration)
        {
            EndAttack();
            return;
        }

        if (animator.IsInTransition(0))
        {
            return;
        }

        AnimatorStateInfo stateInfo =
            animator.GetCurrentAnimatorStateInfo(0);

        if (stateInfo.fullPathHash != attackStateHash &&
            !stateInfo.IsName(attackStateName))
        {
            return;
        }

        if (stateInfo.normalizedTime >= 1f)
        {
            EndAttack();
        }
    }

    /// <summary>
    /// 攻撃を終了する。
    /// </summary>
    public void EndAttack()
    {
        if (!isAttacking)
        {
            return;
        }

        isAttacking = false;

        playerCombat?.EndAttack();
    }

    /// <summary>
    /// 入力と物理状態からStateを判定する。
    /// </summary>
    private void UpdateState()
    {
        if (currentState == PlayerState.Dead)
        {
            return;
        }

        if (isTakingDamage)
        {
            return;
        }

        if (isAttacking)
        {
            return;
        }

        if (!isGrounded)
        {
            if (rb.linearVelocity.y > verticalVelocityThreshold)
            {
                ChangeState(PlayerState.Jump);
            }
            else
            {
                ChangeState(PlayerState.Fall);
            }

            return;
        }

        if (moveInput.sqrMagnitude <= 0f)
        {
            ChangeState(PlayerState.Idle);
            return;
        }

        ChangeState(GetMoveState(moveInput));
    }

    /// <summary>
    /// 入力方向から8方向のStateを取得する。
    /// </summary>
    private PlayerState GetMoveState(Vector2 input)
    {
        bool movingLeft = input.x < 0f;
        bool movingRight = input.x > 0f;
        bool movingForward = input.y > 0f;
        bool movingBackward = input.y < 0f;

        if (movingForward && movingLeft)
        {
            return PlayerState.MoveForwardLeft;
        }

        if (movingForward && movingRight)
        {
            return PlayerState.MoveForwardRight;
        }

        if (movingBackward && movingLeft)
        {
            return PlayerState.MoveBackLeft;
        }

        if (movingBackward && movingRight)
        {
            return PlayerState.MoveBackRight;
        }

        if (movingForward)
        {
            return PlayerState.MoveForward;
        }

        if (movingBackward)
        {
            return PlayerState.MoveBackward;
        }

        if (movingLeft)
        {
            return PlayerState.MoveLeft;
        }

        if (movingRight)
        {
            return PlayerState.MoveRight;
        }

        return PlayerState.Idle;
    }

    /// <summary>
    /// 接地状態を確認する。
    /// </summary>
    private void CheckGrounded()
    {
        Bounds bounds = capsuleCollider.bounds;

        Vector3 origin = bounds.center;
        float rayDistance =
            bounds.extents.y + groundCheckDistance;

        isGrounded = Physics.Raycast(
            origin,
            Vector3.down,
            rayDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );
    }

    /// <summary>
    /// Stateを変更してアニメーションを再生する。
    /// </summary>
    private void ChangeState(PlayerState newState)
    {
        if (isInitialized && currentState == newState)
        {
            return;
        }

        currentState = newState;
        isInitialized = true;

        string stateName = GetAnimationStateName(newState);

        if (string.IsNullOrEmpty(stateName))
        {
            Debug.LogWarning(
                $"PlayerStateController: {newState}のアニメーション名が未設定です。",
                this
            );

            return;
        }

        animator.CrossFadeInFixedTime(
            stateName,
            transitionDuration
        );
    }

    /// <summary>
    /// Stateに対応するAnimator State名を取得する。
    /// </summary>
    private string GetAnimationStateName(PlayerState state)
    {
        switch (state)
        {
            case PlayerState.Idle:
                return idleStateName;

            case PlayerState.MoveForward:
                return moveForwardStateName;

            case PlayerState.MoveBackward:
                return moveBackwardStateName;

            case PlayerState.MoveLeft:
                return moveLeftStateName;

            case PlayerState.MoveRight:
                return moveRightStateName;

            case PlayerState.MoveForwardLeft:
                return moveForwardLeftStateName;

            case PlayerState.MoveForwardRight:
                return moveForwardRightStateName;

            case PlayerState.MoveBackLeft:
                return moveBackLeftStateName;

            case PlayerState.MoveBackRight:
                return moveBackRightStateName;

            case PlayerState.Jump:
                return jumpStateName;

            case PlayerState.Fall:
                return fallStateName;

            case PlayerState.Attack:
                return attackStateName;

            case PlayerState.Dodge:
                return dodgeStateName;

            case PlayerState.Hurt:
                return hurtStateName;

            case PlayerState.Dead:
                return deadStateName;

            default:
                return idleStateName;
        }
    }

    /// <summary>
    /// 外部クラスからStateを変更する。
    /// </summary>
    public void SetState(PlayerState newState)
    {
        if (currentState == PlayerState.Dead)
        {
            return;
        }

        if (isAttacking && newState != PlayerState.Attack)
        {
            return;
        }

        if (isTakingDamage && newState != PlayerState.Dead)
        {
            return;
        }

        if (newState == PlayerState.Attack)
        {
            StartAttack();
            return;
        }

        if (newState == PlayerState.Dead)
        {
            Die();
            return;
        }

        ChangeState(newState);
    }

    /// <summary>
    /// 被ダメージアニメーションを再生する。
    /// </summary>
    public void PlayHurtAnimation()
    {
        if (currentState == PlayerState.Dead || isTakingDamage)
        {
            return;
        }

        isTakingDamage = true;
        hurtStartTime = Time.time;

        isAttacking = false;

        playerCombat?.EndAttack();

        ChangeState(PlayerState.Hurt);
    }

    /// <summary>
    /// 被ダメージアニメーションの終了を確認する。
    /// </summary>
    private void CheckHurtAnimationEnd()
    {
        if (!isTakingDamage || animator == null)
        {
            return;
        }

        // 終了を検知できない場合でも、移動不能のまま固まらないようにする
        if (Time.time - hurtStartTime >= hurtFallbackDuration)
        {
            isTakingDamage = false;
            return;
        }

        if (animator.IsInTransition(0))
        {
            return;
        }

        AnimatorStateInfo stateInfo =
            animator.GetCurrentAnimatorStateInfo(0);

        if (!stateInfo.IsName(hurtStateName))
        {
            return;
        }

        if (stateInfo.normalizedTime >= 1f)
        {
            isTakingDamage = false;
        }
    }

    /// <summary>
    /// 死亡状態にする。
    /// </summary>
    public void Die()
    {
        if (currentState == PlayerState.Dead)
        {
            return;
        }

        isTakingDamage = false;
        isAttacking = false;

        playerCombat?.EndAttack();

        ChangeState(PlayerState.Dead);
    }

    /// <summary>
    /// 接地判定用のGizmosを表示する。
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        CapsuleCollider col = GetComponent<CapsuleCollider>();

        if (col == null)
        {
            return;
        }

        Bounds bounds = col.bounds;

        Gizmos.color = isGrounded ? Color.green : Color.red;

        Gizmos.DrawLine(
            bounds.center,
            bounds.center +
            Vector3.down * (bounds.extents.y + groundCheckDistance)
        );
    }
}
