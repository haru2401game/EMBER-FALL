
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
    }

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

    private void Jump()
    {
        if (jumpRequested && isGrounded)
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
