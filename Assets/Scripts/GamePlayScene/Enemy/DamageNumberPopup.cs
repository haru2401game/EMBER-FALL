
using System.Collections;
using TMPro;
using UnityEngine;

public class DamageNumberPopup : MonoBehaviour
{
    [Header("表示設定")]
    [SerializeField] private TMP_Text damageText;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("アニメーション設定")]
    [SerializeField, Min(0.01f)] private float duration = 0.8f;
    [SerializeField, Min(0f)] private float riseHeight = 0.8f;

    private Camera mainCamera;
    private Vector3 startPosition;

    private void Awake()
    {
        if (damageText == null)
        {
            damageText = GetComponentInChildren<TMP_Text>();
        }

        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        mainCamera = Camera.main;
    }

    public void Initialize(int damage)
    {
        Initialize(damage.ToString());
    }

    /// <summary>
    /// 数字以外の文字（「EVADE」など）を表示する。
    /// </summary>
    public void Initialize(string text)
    {
        if (damageText == null || canvasGroup == null)
        {
            Debug.LogWarning(
                "DamageNumberPopup の参照が不足しています。",
                this
            );

            Destroy(gameObject);
            return;
        }

        damageText.text = text;
        canvasGroup.alpha = 1f;

        startPosition = transform.position;

        StartCoroutine(PlayAnimation());
    }

    private IEnumerator PlayAnimation()
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            // 上方向へ移動しながら、後半に向けて透明にする
            float easedT = Mathf.SmoothStep(0f, 1f, t);

            transform.position = startPosition
                + Vector3.up * (riseHeight * easedT);

            canvasGroup.alpha = 1f - t;

            FaceCamera();

            yield return null;
        }

        Destroy(gameObject);
    }

    private void LateUpdate()
    {
        FaceCamera();
    }

    private void FaceCamera()
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (mainCamera == null)
        {
            return;
        }

        // 数値の正面をカメラに向ける
        transform.rotation = Quaternion.LookRotation(
            transform.position - mainCamera.transform.position
        );
    }
}
