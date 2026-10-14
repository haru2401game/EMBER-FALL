
using UnityEngine;

public class CameraController : MonoBehaviour
{
    [Header("追従ターゲット")]
    [SerializeField] private Transform target;

    [Header("カメラ位置設定")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 3f, -5f);

    [Header("追従設定")]
    [SerializeField] private float positionSmoothSpeed = 10f;
    [SerializeField] private float rotationSmoothSpeed = 10f;

    [Header("注視点設定")]
    [SerializeField] private float lookAtHeight = 1.5f;

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        // ターゲットの向きを基準にカメラの目標位置を計算
        Vector3 desiredPosition =
            target.position + target.rotation * offset;

        // カメラを滑らかに追従させる
        transform.position = Vector3.Lerp(
            transform.position,
            desiredPosition,
            positionSmoothSpeed * Time.deltaTime
        );

        // プレイヤーの少し上を注視する
        Vector3 lookAtPosition =
            target.position + Vector3.up * lookAtHeight;

        Vector3 direction = lookAtPosition - transform.position;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion desiredRotation =
                Quaternion.LookRotation(direction);

            // カメラの向きを滑らかに調整
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                desiredRotation,
                rotationSmoothSpeed * Time.deltaTime
            );
        }
    }
}
