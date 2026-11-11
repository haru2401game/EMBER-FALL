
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

    [Tooltip("カーソルの表示を依頼する相手。未設定ならシーンから探す")]
    [SerializeField] private GamePlaySceneManager sceneManager;

    [Header("操作設定")]
    [SerializeField] private KeyCode toggleKey = KeyCode.Q;
    [SerializeField] private KeyCode closeKey = KeyCode.Escape;
    [SerializeField] private bool pauseGameWhileOpen = true;

    private bool isOpen;
    private float previousTimeScale = 1f;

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

        if (sceneManager == null)
        {
            sceneManager = FindFirstObjectByType<GamePlaySceneManager>();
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

        isOpen = true;
        skillTreePanel.SetActive(true);

        if (pauseGameWhileOpen)
        {
            Time.timeScale = 0f;
        }

        // UI操作ができるよう、マネージャーにカーソルの表示を依頼する。
        if (sceneManager != null)
        {
            sceneManager.RequestCursorVisible(this);
        }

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

        // カーソルの表示の依頼を取り消す。
        if (sceneManager != null)
        {
            sceneManager.CancelCursorVisible(this);
        }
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

            // シーン遷移でマネージャーが先に破棄されている場合もあるため、Unityのnull判定で確認する
            if (sceneManager != null)
            {
                sceneManager.CancelCursorVisible(this);
            }
        }
    }
}
