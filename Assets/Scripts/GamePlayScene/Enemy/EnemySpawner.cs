using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class EnemySpawner : MonoBehaviour
{
    [Header("敵の設定")]
    [SerializeField] private GameObject enemyPrefab;
    [SerializeField] private Transform spawnPoint;

    [Header("プレイヤー設定")]
    [SerializeField] private Transform player;

    [Header("出現位置の補正")]
    [SerializeField, Min(0.1f)]
    private float navMeshSampleRadius = 3f;

    [Header("再出現設定")]
    [SerializeField, Min(0f)]
    private float respawnDelay = 5f;

    // このスポナーが生成した敵だけを保持する
    private GameObject currentEnemy;
    private EnemyHealth currentEnemyHealth;

    // 同じスポナーで複数の生成処理が走るのを防ぐ
    private bool isSpawning;

    private void Start()
    {
        StartCoroutine(SpawnLoop());
    }

    /// <summary>
    /// このスポナー専用の敵生成ループ。
    /// </summary>
    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            // 自分の敵が存在しない場合に生成する
            if (currentEnemy == null)
            {
                if (!TrySpawnEnemy())
                {
                    // 生成失敗時は少し待って再試行する
                    yield return new WaitForSeconds(1f);
                    continue;
                }
            }

            // 自分が生成した敵の死亡を監視する
            while (currentEnemy != null &&
                   currentEnemyHealth != null &&
                   !currentEnemyHealth.IsDead)
            {
                yield return null;
            }

            // 死亡した敵の破棄を待つ
            while (currentEnemy != null)
            {
                yield return null;
            }

            // 次の敵を生成するまで待機する
            GameLog.Log(
                $"[{gameObject.name}] 担当する敵が死亡しました。" +
                $"{respawnDelay}秒後に再出現します。",
                this
            );

            yield return new WaitForSeconds(respawnDelay);
        }
    }

    /// <summary>
    /// 外部から呼び出す場合の生成メソッド。
    /// すでに敵が存在する場合は生成しない。
    /// </summary>
    public void SpawnEnemy()
    {
        if (isSpawning || currentEnemy != null)
        {
            return;
        }

        TrySpawnEnemy();
    }

    /// <summary>
    /// このスポナーの担当する敵を生成する。
    /// </summary>
    private bool TrySpawnEnemy()
    {
        if (isSpawning || currentEnemy != null)
        {
            return false;
        }

        isSpawning = true;

        try
        {
            if (enemyPrefab == null)
            {
                Debug.LogError(
                    $"[{gameObject.name}] Enemy Prefabが未設定です。",
                    this
                );

                return false;
            }

            // プレイヤーを取得
            if (player == null)
            {
                GameObject playerObject =
                    GameObject.FindGameObjectWithTag("Player");

                if (playerObject != null)
                {
                    player = playerObject.transform;
                }
            }

            if (player == null)
            {
                Debug.LogError(
                    $"[{gameObject.name}] Playerが見つかりません。",
                    this
                );

                return false;
            }

            // 出現位置を決定
            Vector3 requestedPosition = spawnPoint != null
                ? spawnPoint.position
                : transform.position;

            Quaternion spawnRotation = spawnPoint != null
                ? spawnPoint.rotation
                : transform.rotation;

            // NavMesh上の出現位置を取得
            if (!NavMesh.SamplePosition(
                    requestedPosition,
                    out NavMeshHit hit,
                    navMeshSampleRadius,
                    NavMesh.AllAreas))
            {
                Debug.LogError(
                    $"[{gameObject.name}] 出現地点の近くにNavMeshがありません。",
                    this
                );

                return false;
            }

            // 敵を生成
            GameObject spawnedEnemy = Instantiate(
                enemyPrefab,
                hit.position,
                spawnRotation
            );

            // 必要なコンポーネントを取得
            EnemyAI enemyAI = spawnedEnemy.GetComponent<EnemyAI>();
            EnemyHealth enemyHealth =
                spawnedEnemy.GetComponent<EnemyHealth>();

            if (enemyAI == null || enemyHealth == null)
            {
                Debug.LogError(
                    $"[{gameObject.name}] Enemy Prefabに" +
                    "EnemyAIまたはEnemyHealthがありません。",
                    spawnedEnemy
                );

                Destroy(spawnedEnemy);
                return false;
            }

            // プレイヤーを追跡対象に設定
            enemyAI.SetTarget(player);

            // このスポナー自身の担当敵として登録
            currentEnemy = spawnedEnemy;
            currentEnemyHealth = enemyHealth;

            GameLog.Log(
                $"[{gameObject.name}] 敵を1体生成しました。",
                spawnedEnemy
            );

            return true;
        }
        finally
        {
            isSpawning = false;
        }
    }
}