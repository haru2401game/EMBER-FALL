
using UnityEngine;

public class EnemyItemDrop : MonoBehaviour
{
    [Header("ドロップ設定")]
    [SerializeField] private GameObject itemPrefab;

    [SerializeField, Range(0f, 1f)]
    private float dropChance = 0.5f;

    [Header("出現位置")]
    [SerializeField] private float dropHeight = 0.5f;

    private bool hasDropped;

    /// <summary>
    /// 敵の死亡時に呼び出す。
    /// 設定した確率でアイテムをドロップする。
    /// </summary>
    public void DropItem()
    {
        // 二重実行を防止
        if (hasDropped)
            return;

        hasDropped = true;

        if (itemPrefab == null)
        {
            Debug.LogWarning(
                "ドロップするアイテムPrefabが設定されていません。",
                this
            );
            return;
        }

        // ドロップ確率を判定
        if (Random.value > dropChance)
            return;

        Vector3 dropPosition =
            transform.position + Vector3.up * dropHeight;

        Instantiate(
            itemPrefab,
            dropPosition,
            Quaternion.identity
        );
    }
}
