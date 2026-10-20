
using UnityEngine;

/// <summary>
/// ドロップアイテムの表示と取得を担当する。
/// 所持数の管理はItemInventoryに委譲する。
/// </summary>
public class DroppedItemPickup : MonoBehaviour
{
    [Header("アイテム設定")]
    [SerializeField] private string itemId = "Coin";
    [SerializeField, Min(1)] private int amount = 1;

    [Header("取得設定")]
    [SerializeField] private string playerTag = "Player";

    [Header("表示設定")]
    [SerializeField] private float rotationSpeed = 90f;
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 2f;

    private Vector3 initialPosition;
    private bool isCollected;
    private ItemInventory inventory;

    private void Awake()
    {
        inventory = FindFirstObjectByType<ItemInventory>();
    }

    private void Start()
    {
        initialPosition = transform.position;
    }

    private void Update()
    {
        // アイテムをゆっくり回転させる
        transform.Rotate(
            Vector3.up,
            rotationSpeed * Time.deltaTime,
            Space.World
        );

        // アイテムを上下に動かす
        float offset =
            Mathf.Sin(Time.time * bobSpeed) * bobHeight;

        transform.position =
            initialPosition + Vector3.up * offset;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isCollected)
            return;

        // Playerタグのオブジェクトだけが取得できる
        if (!other.CompareTag(playerTag))
            return;

        if (inventory == null)
        {
            Debug.LogWarning(
                "ItemInventoryが見つかりません。アイテムを取得できません。",
                this
            );
            return;
        }

        // 所持数の加算に成功した場合のみアイテムを消す
        if (!inventory.AddItem(itemId, amount))
            return;

        isCollected = true;

        Debug.Log(
            $"アイテムを取得しました！ {itemId} x{amount}",
            this
        );

        Destroy(gameObject);
    }
}
