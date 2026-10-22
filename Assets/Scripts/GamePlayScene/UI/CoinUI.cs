
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Coinアイコンと所持数を表示するHUD。
/// アイテムの管理・保存は担当しない。
/// </summary>
public class CoinUI : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private ItemInventory inventory;
    [SerializeField] private ItemInventorySaveManager saveManager;
    [SerializeField] private Image coinIcon;
    [SerializeField] private TMP_Text coinCountText;

    [Header("表示設定")]
    [SerializeField] private string itemId = "Coin";
    [SerializeField] private string numberFormat = "N0";

    private void Awake()
    {
        if (inventory == null)
            inventory = FindFirstObjectByType<ItemInventory>();

        if (saveManager == null)
            saveManager = FindFirstObjectByType<ItemInventorySaveManager>();

        if (coinIcon == null)
            Debug.LogWarning("CoinUI：CoinIconが設定されていません。", this);

        if (coinCountText == null)
            Debug.LogError("CoinUI：CoinCountTextが設定されていません。", this);
    }

    private void OnEnable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged += UpdateCoinCount;

        if (saveManager != null)
            saveManager.OnInventoryLoaded += UpdateCoinCount;
    }

    private void Start()
    {
        // 初期表示。復元完了時にも改めて更新する。
        UpdateCoinCount();
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.OnInventoryChanged -= UpdateCoinCount;

        if (saveManager != null)
            saveManager.OnInventoryLoaded -= UpdateCoinCount;
    }

    private void UpdateCoinCount()
    {
        if (inventory == null || coinCountText == null)
            return;

        int count = inventory.GetItemCount(itemId);
        coinCountText.text = count.ToString(numberFormat) + "G";
    }
}
