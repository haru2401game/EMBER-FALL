
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// プレイヤーのアイテム所持数を管理する。
/// 保存処理は担当しない。
/// </summary>
public class ItemInventory : MonoBehaviour
{
    private readonly Dictionary<string, int> itemCounts =
        new Dictionary<string, int>();

    /// <summary>
    /// アイテム所持数が変更されたときに通知する。
    /// </summary>
    public event Action OnInventoryChanged;

    public int GetItemCount(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            return 0;

        return itemCounts.TryGetValue(itemId, out int count)
            ? count
            : 0;
    }

    public bool AddItem(string itemId, int amount = 1)
    {
        if (string.IsNullOrWhiteSpace(itemId) || amount <= 0)
        {
            Debug.LogWarning("アイテムIDまたは追加数が不正です。", this);
            return false;
        }

        int currentCount = GetItemCount(itemId);

        if (currentCount > int.MaxValue - amount)
        {
            Debug.LogWarning($"アイテム「{itemId}」の所持数が上限です。", this);
            return false;
        }

        itemCounts[itemId] = currentCount + amount;

        GameLog.Log(
            $"アイテム追加：{itemId} x{amount}（所持数：{itemCounts[itemId]}）",
            this
        );

        OnInventoryChanged?.Invoke();
        return true;
    }

    public bool RemoveItem(string itemId, int amount = 1)
    {
        if (string.IsNullOrWhiteSpace(itemId) || amount <= 0)
        {
            Debug.LogWarning("アイテムIDまたは消費数が不正です。", this);
            return false;
        }

        int currentCount = GetItemCount(itemId);

        if (currentCount < amount)
            return false;

        int remaining = currentCount - amount;

        if (remaining == 0)
            itemCounts.Remove(itemId);
        else
            itemCounts[itemId] = remaining;

        GameLog.Log($"アイテム消費：{itemId} x{amount}", this);

        OnInventoryChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// セーブデータへ所持数を書き出す。
    /// </summary>
    public void WriteToSaveData(PlayerSaveData saveData)
    {
        if (saveData == null)
        {
            Debug.LogWarning("保存データがnullです。", this);
            return;
        }

        saveData.itemCounts = new List<ItemCountSaveData>();

        foreach (KeyValuePair<string, int> item in itemCounts)
        {
            saveData.itemCounts.Add(new ItemCountSaveData
            {
                itemId = item.Key,
                count = item.Value
            });
        }
    }

    /// <summary>
    /// セーブデータから所持数を復元する。
    /// 復元時には保存イベントを発生させない。
    /// </summary>
    public void LoadFromSaveData(PlayerSaveData saveData)
    {
        itemCounts.Clear();

        if (saveData == null || saveData.itemCounts == null)
            return;

        foreach (ItemCountSaveData item in saveData.itemCounts)
        {
            if (item == null ||
                string.IsNullOrWhiteSpace(item.itemId) ||
                item.count <= 0)
            {
                continue;
            }

            int currentCount = GetItemCount(item.itemId);

            int remainingCapacity = int.MaxValue - currentCount;
            int amountToAdd = Mathf.Min(item.count, remainingCapacity);

            itemCounts[item.itemId] = currentCount + amountToAdd;
        }
    }
}
