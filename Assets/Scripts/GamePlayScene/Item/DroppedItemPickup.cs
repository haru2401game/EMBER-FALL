
using UnityEngine;

/// <summary>
/// ドロップアイテムの表示・取得演出を担当する。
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

    [Header("取得エフェクト")]
    [SerializeField] private ParticleSystem pickupEffectPrefab;
    [SerializeField] private Vector3 effectOffset = new Vector3(0f, 0.5f, 0f);

    [Header("取得SE")]
    [SerializeField] private AudioClip pickupSE;
    [SerializeField, Range(0f, 1f)] private float seVolume = 1f;

    [Header("参照")]
    [SerializeField] private ItemInventory inventory;
    [SerializeField] private AudioSource audioSource;

    private Vector3 initialPosition;
    private bool isCollected;

    private void Awake()
    {
        if (inventory == null)
            inventory = FindFirstObjectByType<ItemInventory>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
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

        // 所持数の加算に成功した場合のみ取得演出を再生する
        if (!inventory.AddItem(itemId, amount))
            return;

        isCollected = true;

        PlayPickupEffect();
        PlayPickupSE();

        GameLog.Log(
            $"アイテムを取得しました！ {itemId} x{amount}",
            this
        );

        // 演出の再生を妨げないよう、アイテム本体のみ削除する
        Destroy(gameObject);
    }

    /// <summary>
    /// 取得時のパーティクルエフェクトを生成する。
    /// </summary>
    private void PlayPickupEffect()
    {
        if (pickupEffectPrefab == null)
            return;

        Vector3 effectPosition = transform.position + effectOffset;

        ParticleSystem effect = Instantiate(
            pickupEffectPrefab,
            effectPosition,
            Quaternion.identity
        );

        // Prefab側で自動破棄が設定されていない場合にも対応する
        effect.Play();

        float duration =
            effect.main.duration + effect.main.startLifetime.constantMax;

        Destroy(effect.gameObject, duration + 0.5f);
    }

    /// <summary>
    /// 取得時のSEを再生する。
    /// </summary>
    private void PlayPickupSE()
    {
        if (pickupSE == null)
            return;

        if (audioSource != null)
        {
            audioSource.PlayOneShot(pickupSE, seVolume);
        }
        else
        {
            // AudioSourceがない場合もSEを再生できるようにする
            AudioSource.PlayClipAtPoint(
                pickupSE,
                transform.position,
                seVolume
            );
        }
    }
}
