
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// スキルツリー全体のUIを管理する。
/// パネルの開閉、一時停止、所持コイン表示を担当する。
/// スキルの購入処理はSkillTreeManagerに委譲する。
/// </summary>
public class SkillTreeUIController : MonoBehaviour
{
    [Header("UI参照")]
    [SerializeField] private GameObject skillTreePanel;
    [SerializeField] private TMP_Text coinText;
    [SerializeField]
    private List<SkillNodeUI> skillNodes =
        new List<SkillNodeUI>();

    [Header("ゲームシステム")]
    [SerializeField] private SkillTreeManager skillTreeManager;
    [SerializeField] private ItemInventory inventory;

    [Header("操作設定")]
    [SerializeField] private KeyCode toggleKey = KeyCode.Q;
    [SerializeField] private KeyCode closeKey = KeyCode.Escape;
    [SerializeField] private bool pauseGameWhileOpen = true;

    private bool isOpen;
    private float previousTimeScale = 1f;
    private CursorLockMode previousCursorLockMode;
    private bool previousCursorVisible;

    public bool IsOpen => isOpen;

    private void Awake()
    {
        if (skillTreePanel == null)
        {
            Debug.LogError(
                "[SkillTreeUIController] Skill Tree Panelが設定されていません。",
                this
            );

            enabled = false;
            return;
        }

        if (skillTreeManager == null)
        {
            skillTreeManager = FindFirstObjectByType<SkillTreeManager>();
        }

        if (inventory == null)
        {
            inventory = FindFirstObjectByType<ItemInventory>();
        }

        if (skillTreeManager == null)
        {
            Debug.LogError(
                "[SkillTreeUIController] SkillTreeManagerが見つかりません。",
                this
            );

            enabled = false;
            return;
        }

        if (inventory == null)
        {
            Debug.LogError(
                "[SkillTreeUIController] ItemInventoryが見つかりません。",
                this
            );

            enabled = false;
            return;
        }

        // 起動時は閉じた状態にする。
        skillTreePanel.SetActive(false);
        isOpen = false;
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            if (isOpen)
            {
                CloseSkillTree();
            }
            else
            {
                OpenSkillTree();
            }
        }

        if (isOpen && Input.GetKeyDown(closeKey))
        {
            CloseSkillTree();
        }

        // 表示中のみ更新する。
        if (isOpen)
        {
            RefreshUI();
        }
    }

    /// <summary>
    /// スキルツリーを開く。
    /// </summary>
    public void OpenSkillTree()
    {
        if (isOpen)
        {
            return;
        }

        previousTimeScale = Time.timeScale;
        previousCursorLockMode = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        isOpen = true;
        skillTreePanel.SetActive(true);

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 0f;
        }

        // UI操作ができるようにカーソルを表示する。
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        RefreshUI();
    }

    /// <summary>
    /// スキルツリーを閉じる。
    /// </summary>
    public void CloseSkillTree()
    {
        if (!isOpen)
        {
            return;
        }

        isOpen = false;
        skillTreePanel.SetActive(false);

        if (pauseGameWhileOpen)
        {
            Time.timeScale = previousTimeScale;
        }

        // 開く前のカーソル状態に戻す。
        Cursor.lockState = previousCursorLockMode;
        Cursor.visible = previousCursorVisible;
    }

    /// <summary>
    /// 所持コインと各スキルの表示を更新する。
    /// </summary>
    public void RefreshUI()
    {
        if (inventory == null)
        {
            return;
        }

        if (coinText != null)
        {
            int coins = inventory.GetItemCount("Coin");
            coinText.text = $"{coins:N0} G";
        }

        for (int i = 0; i < skillNodes.Count; i++)
        {
            if (skillNodes[i] != null)
            {
                skillNodes[i].RefreshUI();
            }
        }
    }

    private void OnDestroy()
    {
        // シーン遷移などで破棄された場合も停止状態を残さない。
        if (isOpen)
        {
            if (pauseGameWhileOpen)
            {
                Time.timeScale = previousTimeScale;
            }

            Cursor.lockState = previousCursorLockMode;
            Cursor.visible = previousCursorVisible;
        }
    }
}
