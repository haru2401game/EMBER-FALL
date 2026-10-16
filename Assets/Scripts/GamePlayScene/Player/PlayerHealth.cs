using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("HP設定")]
    [SerializeField] private int maxHP = 100;

    [Header("参照")]
    [SerializeField] private PlayerStateController stateController;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private Rigidbody rb;

    private int currentHP;
    private bool isDead;

    public int CurrentHP => currentHP;
    public int MaxHP => maxHP;
    public bool IsDead => isDead;

    private void Awake()
    {
        currentHP = Mathf.Max(1, maxHP);

        if (stateController == null)
        {
            stateController = GetComponent<PlayerStateController>();
        }

        if (playerController == null)
        {
            playerController = GetComponent<PlayerController>();
        }

        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }
    }

    /// <summary>
    /// 外部からプレイヤーにダメージを与える
    /// </summary>
    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
        {
            return;
        }

        currentHP = Mathf.Max(0, currentHP - damage);

        Debug.Log(
            $"プレイヤーが {damage} ダメージを受けた。" +
            $" HP: {currentHP}/{maxHP}"
        );

        if (currentHP <= 0)
        {
            Die();
        }
        else
        {
            stateController?.PlayHurtAnimation();
        }
    }

    /// <summary>
    /// プレイヤーの死亡処理
    /// </summary>
    private void Die()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;

        // 移動を停止
        if (playerController != null)
        {
            playerController.enabled = false;
        }

        // 物理的な移動を停止
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
        }

        // 攻撃・移動アニメーションから死亡アニメーションへ
        stateController?.Die();

        Debug.Log("プレイヤーが死亡しました。");
    }
}