
using System;
using UnityEngine;

/// <summary>
/// インベントリとセーブデータの連携を担当する。
/// </summary>
public class ItemInventorySaveManager : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private ItemInventory inventory;
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerHealth playerHealth;

    /// <summary>
    /// インベントリの復元が完了したときに通知する。
    /// </summary>
    public event Action OnInventoryLoaded;

    private void Awake()
    {
        if (inventory == null)
            inventory = GetComponent<ItemInventory>();

        if (inventory == null)
            inventory = FindFirstObjectByType<ItemInventory>();

        if (playerStats == null)
            playerStats = FindFirstObjectByType<PlayerStats>();

        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();
    }

    private void OnEnable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged += SaveInventory;
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= SaveInventory;
    }

    private void Start()
    {
        if (inventory == null)
        {
            Debug.LogError("ItemInventoryが見つかりません。", this);
            return;
        }

        LoadInventory();
    }

    /// <summary>
    /// 保存データからインベントリを復元する。
    /// </summary>
    public void LoadInventory()
    {
        if (inventory == null)
        {
            Debug.LogError("ItemInventoryが設定されていません。", this);
            return;
        }

        PlayerSaveData saveData = PlayerSaveData.Load();

        if (saveData != null)
        {
            inventory.LoadFromSaveData(saveData);
            GameLog.Log("アイテム所持数を復元しました。", this);
        }
        else
        {
            GameLog.Log("アイテムの保存データがないため、初期状態にします。", this);
        }

        // セーブデータの有無にかかわらず、復元処理の完了を通知する。
        OnInventoryLoaded?.Invoke();
    }

    /// <summary>
    /// 現在のインベントリを既存のセーブデータに反映して保存する。
    /// </summary>
    public void SaveInventory()
    {
        if (inventory == null)
            return;

        PlayerSaveData saveData = PlayerSaveData.Load();

        if (saveData == null)
            saveData = new PlayerSaveData();

        // 現在のレベル・経験値を反映する。
        if (playerStats != null)
        {
            saveData.level = playerStats.Level;
            saveData.currentExperience = playerStats.CurrentExperience;
            saveData.totalExperience = playerStats.TotalExperience;
        }

        // 現在のHPを反映する。
        if (playerHealth != null)
        {
            saveData.currentHP = playerHealth.CurrentHP;
            saveData.maxHP = playerHealth.MaxHP;
        }

        // アイテム所持数を反映する。
        inventory.WriteToSaveData(saveData);

        saveData.Save();

        GameLog.Log("アイテム所持数を保存しました。", this);
    }
}
