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
        Dead
    }

    [Header("参照設定")]
    [SerializeField] private Animator animator;

    [Header("接地判定")]
    [SerializeField] private float groundCheckDistance = 0.15f;

    [Header("State判定")]
    [SerializeField] private float verticalVelocityThreshold = 0.1f;

    [Header("アニメーション設定")]
    [SerializeField] private float transitionDuration = 0.15f;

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
    [SerializeField] private string deadStateName = "Dead";

    private Rigidbody rb;
    private CapsuleCollider capsuleCollider;

    private PlayerState currentState;
    private bool isInitialized;
    private bool isGrounded;
    private bool isAttacking;

    private Vector2 moveInput;

    // 攻撃アニメーション終了判定用
    private int attackStateHash;
    private bool attackStateStarted;

    public PlayerState CurrentState => currentState;
    public bool IsGrounded => isGrounded;
    public Vector2 MoveInput => moveInput;
    public bool IsAttacking => isAttacking;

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

        // Animator State名からハッシュを取得
        attackStateHash = Animator.StringToHash(attackStateName);
    }

    private void Update()
    {
        ReadMoveInput();
        CheckGrounded();
        ReadAttackInput();

        // 攻撃アニメーションの終了を確認
        CheckAttackAnimationEnd();

        // 現在の入力と物理状態からStateを更新
        UpdateState();
    }

    /// <summary>
    /// WASDの入力を取得する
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
    /// 左クリックで攻撃を開始する
    /// </summary>
    private void ReadAttackInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            StartAttack();
        }
    }

    /// <summary>
    /// 攻撃を開始する
    /// </summary>
    public void StartAttack()
    {
        // 攻撃中は再度攻撃を開始しない
        if (isAttacking)
        {
            return;
        }

        // 死亡中は攻撃できない
        if (currentState == PlayerState.Dead)
        {
            return;
        }

        isAttacking = true;
        attackStateStarted = false;

        ChangeState(PlayerState.Attack);
    }

    /// <summary>
    /// 攻撃アニメーションの終了を監視する
    /// </summary>
    private void CheckAttackAnimationEnd()
    {
        if (!isAttacking || animator == null)
        {
            return;
        }

        // 攻撃アニメーションへの遷移中は待機
        if (animator.IsInTransition(0))
        {
            return;
        }

        AnimatorStateInfo stateInfo =
            animator.GetCurrentAnimatorStateInfo(0);

        // 攻撃Stateに入るまでは終了判定しない
        if (stateInfo.fullPathHash != attackStateHash &&
            !stateInfo.IsName(attackStateName))
        {
            return;
        }

        // 攻撃Stateに入ったことを記録
        attackStateStarted = true;

        // normalizedTimeが1以上なら1周分の再生が終了
        if (stateInfo.normalizedTime >= 1f)
        {
            EndAttack();
        }
    }

    /// <summary>
    /// 攻撃を終了し、通常のState判定に戻す
    /// </summary>
    public void EndAttack()
    {
        if (!isAttacking)
        {
            return;
        }

        isAttacking = false;
        attackStateStarted = false;

        // 次のUpdateでIdle・Move・Jump・Fallを再判定する
    }

    /// <summary>
    /// 入力と物理状態からStateを判定する
    /// </summary>
    private void UpdateState()
    {
        // 死亡Stateを最優先に維持する
        if (currentState == PlayerState.Dead)
        {
            return;
        }

        // 攻撃中はほかのStateに切り替えない
        if (isAttacking)
        {
            return;
        }

        // 空中状態を判定する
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

        // 入力がなければIdle
        if (moveInput.sqrMagnitude <= 0f)
        {
            ChangeState(PlayerState.Idle);
            return;
        }

        // 入力方向から8方向のStateを取得
        ChangeState(GetMoveState(moveInput));
    }

    /// <summary>
    /// WASDの入力方向に応じてStateを取得する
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
    /// 接地状態を確認する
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
    /// Stateを変更し、対応するアニメーションを再生する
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
    /// Stateに対応するAnimator State名を取得する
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

            case PlayerState.Dead:
                return deadStateName;

            default:
                return idleStateName;
        }
    }

    /// <summary>
    /// 外部クラスからStateを変更する
    /// </summary>
    public void SetState(PlayerState newState)
    {
        // 死亡中はほかのStateに変更できない
        if (currentState == PlayerState.Dead)
        {
            return;
        }

        // 攻撃中は攻撃以外のStateに変更できない
        if (isAttacking && newState != PlayerState.Attack)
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
            isAttacking = false;
            attackStateStarted = false;
        }

        ChangeState(newState);
    }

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