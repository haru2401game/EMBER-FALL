
using UnityEngine;
using UnityEngine.UI;

public class EnemyHealthBar : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Slider healthSlider;
    [SerializeField] private EnemyHealth enemyHealth;

    [Header("表示設定")]
    [SerializeField] private bool faceCamera = true;

    private Camera targetCamera;

    private void Awake()
    {
        // EnemyHealthを自動取得
        if (enemyHealth == null)
        {
            enemyHealth = GetComponentInParent<EnemyHealth>();
        }

        // Sliderを自動取得
        if (healthSlider == null)
        {
            healthSlider = GetComponentInChildren<Slider>(true);
        }

        // MainCameraを自動取得
        targetCamera = Camera.main;

        // HPバーを0～1の範囲で管理
        if (healthSlider != null)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = 1f;
            healthSlider.wholeNumbers = false;
        }
        else
        {
            Debug.LogWarning(
                "EnemyHealthBar: Sliderが見つかりません。",
                this
            );
        }

        if (enemyHealth == null)
        {
            Debug.LogWarning(
                "EnemyHealthBar: EnemyHealthが見つかりません。",
                this
            );
        }

        UpdateHealthBar();
    }

    private void LateUpdate()
    {
        // カメラが未取得なら再取得を試みる
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        // HPバーを更新
        UpdateHealthBar();

        // カメラの方向を向く
        if (faceCamera && targetCamera != null)
        {
            Vector3 direction =
                transform.position - targetCamera.transform.position;

            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }
    }

    private void UpdateHealthBar()
    {
        if (healthSlider == null || enemyHealth == null)
        {
            return;
        }

        if (enemyHealth.MaxHP <= 0)
        {
            healthSlider.value = 0f;
            return;
        }

        healthSlider.value =
            (float)enemyHealth.CurrentHP / enemyHealth.MaxHP;
    }
}
