
using UnityEngine;

public class DroppedItemPickup : MonoBehaviour
{
    [Header("取得設定")]
    [SerializeField] private string playerTag = "Player";

    [Header("表示設定")]
    [SerializeField] private float rotationSpeed = 90f;
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 2f;

    private Vector3 initialPosition;
    private bool isCollected;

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

        isCollected = true;

        Debug.Log("アイテムを取得しました！", this);

        Destroy(gameObject);
    }
}
