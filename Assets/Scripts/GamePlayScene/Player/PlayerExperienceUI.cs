
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerExperienceUI : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private Slider experienceSlider;
    [SerializeField] private TMP_Text experienceText;
    [SerializeField] private TMP_Text levelText;

    private void Awake()
    {
        if (playerStats == null)
        {
            playerStats = FindFirstObjectByType<PlayerStats>();
        }

        if (experienceSlider != null)
        {
            experienceSlider.minValue = 0f;
            experienceSlider.maxValue = 1f;
            experienceSlider.wholeNumbers = false;
        }
        else
        {
            Debug.LogError(
                "PlayerExperienceUI: Experience Sliderが設定されていません。",
                this
            );
        }
    }

    private void OnEnable()
    {
        if (playerStats != null)
        {
            playerStats.OnStatsChanged += UpdateUI;
            playerStats.OnLevelUp += HandleLevelUp;
        }

        UpdateUI();
    }

    private void OnDisable()
    {
        if (playerStats != null)
        {
            playerStats.OnStatsChanged -= UpdateUI;
            playerStats.OnLevelUp -= HandleLevelUp;
        }
    }

    private void UpdateUI()
    {
        if (playerStats == null)
        {
            playerStats = FindFirstObjectByType<PlayerStats>();
        }

        if (playerStats == null)
        {
            return;
        }

        bool isMaxLevel = playerStats.Level >= playerStats.MaxLevel;

        if (experienceSlider != null)
        {
            if (isMaxLevel)
            {
                experienceSlider.value = 1f;
            }
            else
            {
                int required = playerStats.ExperienceToNextLevel;

                experienceSlider.value = required > 0
                    ? Mathf.Clamp01(
                        (float)playerStats.CurrentExperience / required
                    )
                    : 0f;
            }
        }

        if (experienceText != null)
        {
            experienceText.text = isMaxLevel
                ? "MAX"
                : $"{playerStats.CurrentExperience} / " +
                  $"{playerStats.ExperienceToNextLevel} EXP";
        }

        if (levelText != null)
        {
            levelText.text = $"Lv. {playerStats.Level}";
        }
    }

    private void HandleLevelUp(int newLevel)
    {
        GameLog.Log($"プレイヤーがレベル {newLevel} になりました！", this);
        UpdateUI();
    }
}
