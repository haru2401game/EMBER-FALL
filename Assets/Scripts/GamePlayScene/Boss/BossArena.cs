
using UnityEngine;

/// <summary>
/// ボスエリアの入口に置くトリガー。
/// プレイヤーが入るとボス戦を開始し、入口を閉じる。
/// </summary>
[RequireComponent(typeof(Collider))]
public class BossArena : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private BossAI boss;

    [Tooltip("ボス戦中に有効にする壁・柵など（入口を閉じる）")]
    [SerializeField] private GameObject[] gates;

    [Header("判定")]
    [SerializeField] private string playerTag = "Player";

    private bool isBattleStarted;

    private void Awake()
    {
        Collider trigger = GetComponent<Collider>();

        if (!trigger.isTrigger)
        {
            Debug.LogWarning(
                "BossArena: Colliderの Is Trigger をONにしてください。",
                this
            );
        }

        if (boss == null)
            Debug.LogError("BossArena: BossAIが設定されていません。", this);

        // 戦闘前は入口を開けておく
        SetGatesActive(false);
    }

    private void OnEnable()
    {
        if (boss != null && boss.Health != null)
            boss.Health.OnDied += HandleBossDied;
    }

    private void OnDisable()
    {
        if (boss != null && boss.Health != null)
            boss.Health.OnDied -= HandleBossDied;
    }

    private void Start()
    {
        // BossAIのAwakeより先にOnEnableが呼ばれた場合に備えて、ここでも購読する
        if (boss != null && boss.Health != null)
        {
            boss.Health.OnDied -= HandleBossDied;
            boss.Health.OnDied += HandleBossDied;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isBattleStarted || boss == null)
            return;

        // プレイヤーの子オブジェクトのColliderでも反応できるよう、Rigidbody側のタグも見る
        Transform player = GetPlayerTransform(other);

        if (player == null)
            return;

        isBattleStarted = true;

        SetGatesActive(true);
        boss.StartBattle(player);

        Debug.Log("ボス戦を開始しました。", this);
    }

    private Transform GetPlayerTransform(Collider other)
    {
        if (other.CompareTag(playerTag))
            return other.transform;

        Rigidbody body = other.attachedRigidbody;

        if (body != null && body.CompareTag(playerTag))
            return body.transform;

        return null;
    }

    private void HandleBossDied(EnemyHealth _)
    {
        // 撃破後は入口を開ける
        SetGatesActive(false);
    }

    private void SetGatesActive(bool active)
    {
        if (gates == null)
            return;

        foreach (GameObject gate in gates)
        {
            if (gate != null)
                gate.SetActive(active);
        }
    }
}
