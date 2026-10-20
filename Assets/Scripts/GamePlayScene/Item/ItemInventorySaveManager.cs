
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
        PlayerSaveData saveData = PlayerSaveData.Load();

        if (saveData == null)
        {
            Debug.Log("アイテムの保存データがないため、初期状態にします。", this);
            return;
        }

        inventory.LoadFromSaveData(saveData);

        Debug.Log("アイテム所持数を復元しました。", this);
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

        // 実行中のステータスを反映し、古い値による上書きを防ぐ。
        if (playerStats != null)
        {
            saveData.level = playerStats.Level;
            saveData.currentExperience = playerStats.CurrentExperience;
            saveData.totalExperience = playerStats.TotalExperience;
        }

        if (playerHealth != null)
        {
            saveData.currentHP = playerHealth.CurrentHP;
            saveData.maxHP = playerHealth.MaxHP;
        }

        // アイテム所持数を保存データへ反映する。
        inventory.WriteToSaveData(saveData);

        saveData.Save();

        Debug.Log("アイテム所持数を保存しました。", this);
    }
}
