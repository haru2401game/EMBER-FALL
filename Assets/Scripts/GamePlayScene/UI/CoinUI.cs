
using TMPro;
using UnityEngine;

/// <summary>
/// Coinの所持数をUIに表示する。
/// 所持数の管理や保存処理は担当しない。
/// </summary>
public class CoinUI : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private ItemInventory inventory;
    [SerializeField] private TMP_Text coinCountText;

    [Header("表示設定")]
    [SerializeField] private string prefix = "Coin: ";

    private void Awake()
    {
        if (coinCountText == null)
        {
            Debug.LogError(
                "CoinUI：表示用のTMP_Textが設定されていません。",
                this
            );
        }
    }

    private void Start()
    {
        if (inventory == null)
        {
            inventory = FindFirstObjectByType<ItemInventory>();
        }

        if (inventory == null)
        {
            Debug.LogError(
                "CoinUI：ItemInventoryが見つかりません。",
                this
            );
            return;
        }

        // 起動時に現在の所持数を表示する
        UpdateCoinCount();

        // 所持数が変更されたら表示を更新する
        inventory.OnInventoryChanged += UpdateCoinCount;
    }

    private void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.OnInventoryChanged -= UpdateCoinCount;
        }
    }

    /// <summary>
    /// Coinの所持数をUIに反映する。
    /// </summary>
    private void UpdateCoinCount()
    {
        if (inventory == null || coinCountText == null)
            return;

        int count = inventory.GetItemCount("Coin");
        coinCountText.text = $"{prefix}{count:N0}";
    }
}
