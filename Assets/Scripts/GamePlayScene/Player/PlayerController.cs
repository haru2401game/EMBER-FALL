
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class PlayerController : MonoBehaviour
{
    [Header("移動設定")]
    [SerializeField] private float moveSpeed = 5f;

    [Header("ジャンプ設定")]
    [SerializeField] private float jumpForce = 7f;

    [Header("接地判定")]
    [SerializeField] private float groundCheckDistance = 0.15f;

    private Rigidbody rb;
    private CapsuleCollider capsuleCollider;

    private Vector2 moveInput;
    private bool jumpRequested;
    private bool isGrounded;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        capsuleCollider = GetComponent<CapsuleCollider>();

        // 物理演算による不要な回転を防止
        rb.constraints |= RigidbodyConstraints.FreezeRotationX;
        rb.constraints |= RigidbodyConstraints.FreezeRotationZ;

        // 描画時の動きを滑らかにする
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Update()
    {
        // WASD入力を取得
        moveInput = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        );

        // ジャンプ入力を記録
        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpRequested = true;
        }
    }

    private void FixedUpdate()
    {
        CheckGrounded();
        Move();
        Jump();
    }

    private void Move()
    {
        // Player自身の向きを基準に移動方向を決定
        Vector3 moveDirection =
            transform.right * moveInput.x +
            transform.forward * moveInput.y;

        // 斜め移動の速度を均一化
        moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);

        // 水平方向の速度を設定し、落下速度は維持
        Vector3 velocity = rb.linearVelocity;
        velocity.x = moveDirection.x * moveSpeed;
        velocity.z = moveDirection.z * moveSpeed;

        rb.linearVelocity = velocity;
    }

    private void Jump()
    {
        if (jumpRequested && isGrounded)
        {
            // ジャンプ開始時の垂直速度をリセット
            Vector3 velocity = rb.linearVelocity;
            velocity.y = 0f;
            rb.linearVelocity = velocity;

            // 上方向にジャンプ
            rb.AddForce(
                Vector3.up * jumpForce,
                ForceMode.Impulse
            );

            isGrounded = false;
        }

        // 入力を消費
        jumpRequested = false;
    }

    private void CheckGrounded()
    {
        Bounds bounds = capsuleCollider.bounds;

        // Colliderの中心から下方向に接地判定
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

    private void OnDrawGizmosSelected()
    {
        CapsuleCollider col = GetComponent<CapsuleCollider>();

        if (col == null)
        {
            return;
        }

        Bounds bounds = col.bounds;

        // Sceneビューで接地判定を可視化
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(
            bounds.center,
            bounds.center +
            Vector3.down * (bounds.extents.y + groundCheckDistance)
        );
    }
}
