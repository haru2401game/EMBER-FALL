
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour
{
    [Header("移動設定")]
    [SerializeField, Min(0f)] private float moveSpeed = 5f;

    [Header("ジャンプ設定")]
    [SerializeField, Min(0f)] private float jumpForce = 7f;

    [Header("接地判定")]
    [SerializeField, Min(0f)] private float groundCheckDistance = 0.15f;

    [Header("参照")]
    [Tooltip("移動・ジャンプを許可するかの判断に使う。未設定なら同じオブジェクトから取得する。")]
    [SerializeField] private PlayerStateController stateController;

    private Rigidbody rb;
    private CapsuleCollider capsuleCollider;

    private Vector2 moveInput;
    private bool jumpRequested;
    private bool isGrounded;

    // スキルによる移動速度倍率。1.15なら15%増加。
    private float skillMoveSpeedMultiplier = 1f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsuleCollider = GetComponent<CapsuleCollider>();

        rb.constraints |= RigidbodyConstraints.FreezeRotationX;
        rb.constraints |= RigidbodyConstraints.FreezeRotationZ;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        if (stateController == null)
            stateController = GetComponent<PlayerStateController>();

        if (stateController == null)
        {
            Debug.LogWarning(
                "PlayerController: PlayerStateControllerが見つかりません。" +
                "状態による移動制限は無効になります。",
                this
            );
        }
    }

    // 状態管理がない場合は、従来どおり常に移動・ジャンプできる。
    private bool CanMove => stateController == null || stateController.CanMove;
    private bool CanJump => stateController == null || stateController.CanJump;

    private void Update()
    {
        moveInput = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        );

        if (Input.GetKeyDown(KeyCode.Space))
            jumpRequested = true;
    }

    private void FixedUpdate()
    {
        CheckGrounded();
        Move();
        Jump();
    }

    private void Move()
    {
        // 攻撃中・被ダメージ中は入力を反映しない。
        if (!CanMove)
        {
            StopHorizontalMovement();
            return;
        }

        Vector3 moveDirection =
            transform.right * moveInput.x +
            transform.forward * moveInput.y;

        moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);

        float effectiveMoveSpeed =
            moveSpeed * skillMoveSpeedMultiplier;

        Vector3 velocity = rb.linearVelocity;
        velocity.x = moveDirection.x * effectiveMoveSpeed;
        velocity.z = moveDirection.z * effectiveMoveSpeed;

        rb.linearVelocity = velocity;
    }

    /// <summary>
    /// 移動できない状態のときの水平速度を処理する。
    /// 接地中は滑らないよう水平速度を0にする。
    /// 空中では慣性を残し、空中攻撃で急停止して見えないようにする。
    /// Y方向（重力・落下）の速度は変更しない。
    /// </summary>
    private void StopHorizontalMovement()
    {
        if (!isGrounded)
            return;

        Vector3 velocity = rb.linearVelocity;
        velocity.x = 0f;
        velocity.z = 0f;
        rb.linearVelocity = velocity;
    }

    private void Jump()
    {
        // ジャンプできない状態で押された入力は破棄する。
        // （jumpRequestedは下で必ずfalseに戻るため、被ダメージ後に
        //   遅れて勝手にジャンプすることはない）
        if (jumpRequested && isGrounded && CanJump)
        {
            Vector3 velocity = rb.linearVelocity;
            velocity.y = 0f;
            rb.linearVelocity = velocity;

            rb.AddForce(
                Vector3.up * jumpForce,
                ForceMode.Impulse
            );

            isGrounded = false;
        }

        jumpRequested = false;
    }

    private void CheckGrounded()
    {
        Bounds bounds = capsuleCollider.bounds;
        Vector3 origin = bounds.center;
        float rayDistance = bounds.extents.y + groundCheckDistance;

        isGrounded = Physics.Raycast(
            origin,
            Vector3.down,
            rayDistance,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore
        );
    }

    /// <summary>
    /// スキルツリーから移動速度倍率を設定する。
    /// </summary>
    public void SetSkillMoveSpeedMultiplier(float multiplier)
    {
        skillMoveSpeedMultiplier =
            float.IsNaN(multiplier) || float.IsInfinity(multiplier)
                ? 1f
                : Mathf.Max(0f, multiplier);
    }

    private void OnDrawGizmosSelected()
    {
        CapsuleCollider col = GetComponent<CapsuleCollider>();

        if (col == null)
            return;

        Bounds bounds = col.bounds;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(
            bounds.center,
            bounds.center +
            Vector3.down * (bounds.extents.y + groundCheckDistance)
        );
    }
}
