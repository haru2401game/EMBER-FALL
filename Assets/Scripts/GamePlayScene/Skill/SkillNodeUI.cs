
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages skill display and upgrade buttons.
/// </summary>
public class SkillNodeUI : MonoBehaviour
{
    [Header("Skill Settings")]
    [SerializeField] private SkillDefinition skillDefinition;
    [SerializeField] private SkillTreeManager skillTreeManager;

    [Header("UI References")]
    [SerializeField] private TMP_Text skillNameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text buttonText;
    [SerializeField] private Button upgradeButton;

    private void Awake()
    {
        if (skillTreeManager == null)
        {
            skillTreeManager =
                FindFirstObjectByType<SkillTreeManager>();
        }

        if (upgradeButton != null)
        {
            upgradeButton.onClick.AddListener(
                OnUpgradeButtonClicked
            );
        }
    }

    private void Start()
    {
        RefreshUI();
    }

    private void OnDestroy()
    {
        if (upgradeButton != null)
        {
            upgradeButton.onClick.RemoveListener(
                OnUpgradeButtonClicked
            );
        }
    }

    /// <summary>
    /// Refreshes skill information and availability.
    /// </summary>
    public void RefreshUI()
    {
        if (skillDefinition == null || skillTreeManager == null)
        {
            SetUnavailableState("Not set.");
            return;
        }

        if (skillNameText != null)
            skillNameText.text = skillDefinition.DisplayName;

        if (descriptionText != null)
            descriptionText.text = skillDefinition.Description;

        int currentLevel =
            skillTreeManager.GetSkillLevel(skillDefinition);

        int maxLevel = skillDefinition.MaxLevel;

        if (levelText != null)
            levelText.text = $"Lv. {currentLevel} / {maxLevel}";

        if (currentLevel >= maxLevel)
        {
            if (costText != null)
                costText.text = "Cost: —";

            if (buttonText != null)
                buttonText.text = "MAX LEVEL";

            if (statusText != null)
                statusText.text = "Max level.";

            if (upgradeButton != null)
                upgradeButton.interactable = false;

            return;
        }

        int cost = skillDefinition.GetUpgradeCost(currentLevel);

        if (costText != null)
        {
            costText.text = cost >= 0
                ? $"Cost: {cost:N0} G"
                : "Cost: —";
        }

        if (buttonText != null)
        {
            buttonText.text = cost >= 0
                ? $"UPGRADE ({cost})"
                : "UNAVAILABLE";
        }

        bool canUpgrade =
            skillTreeManager.CanUpgradeSkill(
                skillDefinition,
                out string reason
            );

        if (upgradeButton != null)
            upgradeButton.interactable = canUpgrade;

        if (statusText != null)
            statusText.text = canUpgrade ? "Ready!" : ShortenReason(reason);
    }

    /// <summary>
    /// Attempts to purchase one skill level.
    /// </summary>
    private void OnUpgradeButtonClicked()
    {
        if (skillDefinition == null || skillTreeManager == null)
            return;

        if (!skillTreeManager.CanUpgradeSkill(
                skillDefinition,
                out string reason))
        {
            if (statusText != null)
                statusText.text = ShortenReason(reason);

            RefreshUI();
            return;
        }

        bool success =
            skillTreeManager.TryUpgradeSkill(skillDefinition);

        if (!success && statusText != null)
            statusText.text = "Failed.";

        RefreshUI();

        SkillTreeUIController controller =
            FindFirstObjectByType<SkillTreeUIController>();

        if (controller != null)
            controller.RefreshUI();
    }

    /// <summary>
    /// Shortens status messages to fit the UI.
    /// </summary>
    private string ShortenReason(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return "Unavailable.";

        if (reason.Contains("Not enough coins"))
            return "Need more coins.";

        if (reason.Contains("Maximum level"))
            return "Max level.";

        if (reason.Contains("Prerequisite"))
            return "Need prerequisite.";

        if (reason.Contains("Acquire"))
            return "Unlock prerequisite.";

        if (reason.Contains("dead"))
            return "Cannot upgrade.";

        if (reason.Contains("not found"))
            return "Missing reference.";

        if (reason.Contains("not registered"))
            return "Not registered.";

        if (reason.Contains("Invalid"))
            return "Invalid setup.";

        if (reason.Contains("limit"))
            return "Limit reached.";

        return "Unavailable.";
    }

    /// <summary>
    /// Displays a fallback state when references are missing.
    /// </summary>
    private void SetUnavailableState(string message)
    {
        if (skillNameText != null)
            skillNameText.text = "Unknown Skill";

        if (descriptionText != null)
            descriptionText.text = "";

        if (levelText != null)
            levelText.text = "Lv. —";

        if (costText != null)
            costText.text = "Cost: —";

        if (statusText != null)
            statusText.text = message;

        if (buttonText != null)
            buttonText.text = "UNAVAILABLE";

        if (upgradeButton != null)
            upgradeButton.interactable = false;
    }
}
