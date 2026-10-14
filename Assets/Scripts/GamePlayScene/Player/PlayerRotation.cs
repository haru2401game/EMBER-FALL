
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerRotation : MonoBehaviour
{
    [Header("回転設定")]
    [SerializeField] private float rotationSpeed = 200f;

    private Rigidbody rb;
    private float targetYaw;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // X軸・Z軸の物理回転を禁止
        // Y軸はスクリプトから制御する
        rb.constraints |= RigidbodyConstraints.FreezeRotationX;
        rb.constraints |= RigidbodyConstraints.FreezeRotationZ;

        // 初期回転を保存
        targetYaw = rb.rotation.eulerAngles.y;

        // 回転を滑らかにする
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Update()
    {
        // マウスの左右移動量を取得
        float mouseX = Input.GetAxis("Mouse X");

        // マウス入力から目標Y軸回転を計算
        targetYaw += mouseX * rotationSpeed * Time.deltaTime;
    }

    private void FixedUpdate()
    {
        // Y軸回転を物理更新タイミングで適用
        Quaternion targetRotation = Quaternion.Euler(0f, targetYaw, 0f);
        rb.MoveRotation(targetRotation);
    }
}
