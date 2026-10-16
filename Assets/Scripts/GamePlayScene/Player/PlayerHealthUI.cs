using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHealthUI : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private TMP_Text healthText;

    private void Awake()
    {
        // PlayerHealthを自動取得
        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        // Sliderを自動取得
        if (healthSlider == null)
        {
            healthSlider = GetComponentInChildren<Slider>(true);
        }

        // HPテキストを自動取得
        if (healthText == null)
        {
            healthText = GetComponentInChildren<TMP_Text>(true);
        }

        // Sliderを0～1の範囲で管理
        if (healthSlider != null)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = 1f;
            healthSlider.wholeNumbers = false;
        }
        else
        {
            Debug.LogError(
                "PlayerHealthUI: Sliderが見つかりません。",
                this
            );
        }

        if (healthText == null)
        {
            Debug.LogError(
                "PlayerHealthUI: HPテキストが見つかりません。",
                this
            );
        }
    }

    private void LateUpdate()
    {
        // プレイヤーが後から生成された場合にも対応
        if (playerHealth == null)
        {
            playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        UpdateHealthBar();
    }

    private void UpdateHealthBar()
    {
        if (playerHealth == null)
        {
            return;
        }

        int currentHP = playerHealth.CurrentHP;
        int maxHP = playerHealth.MaxHP;

        // HPバーを更新
        if (healthSlider != null)
        {
            healthSlider.value = maxHP > 0
                ? (float)currentHP / maxHP
                : 0f;
        }

        // HPテキストを更新
        if (healthText != null)
        {
            healthText.text = $"{currentHP} / {maxHP}";
        }
    }
}