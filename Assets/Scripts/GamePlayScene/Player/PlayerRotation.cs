
using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(Rigidbody))]
public class PlayerRotation : MonoBehaviour
{
    [Header("回転設定")]
    [FormerlySerializedAs("rotationSpeed")]
    [SerializeField] private float mouseSensitivity = 3.3f;

    private Rigidbody rb;
    private PlayerHealth playerHealth;
    private float targetYaw;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        playerHealth = GetComponent<PlayerHealth>();

        rb.constraints |= RigidbodyConstraints.FreezeRotationX;
        rb.constraints |= RigidbodyConstraints.FreezeRotationZ;

        targetYaw = rb.rotation.eulerAngles.y;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Update()
    {
        // Pause, unlocked cursor, or death: ignore mouse input.
        if (Time.timeScale <= 0f)
            return;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        if (playerHealth != null && playerHealth.IsDead)
            return;

        float mouseX = Input.GetAxis("Mouse X");

        targetYaw = Mathf.Repeat(
            targetYaw + mouseX * mouseSensitivity,
            360f
        );
    }

    private void FixedUpdate()
    {
        // Do not apply a pending rotation while paused or dead.
        if (Time.timeScale <= 0f)
            return;

        if (playerHealth != null && playerHealth.IsDead)
            return;

        Quaternion targetRotation = Quaternion.Euler(0f, targetYaw, 0f);
        rb.MoveRotation(targetRotation);
    }
}
