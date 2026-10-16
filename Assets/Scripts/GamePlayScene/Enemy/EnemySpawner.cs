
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
    [SerializeField] private float navMeshSampleRadius = 3f;

    private bool hasSpawned;

    private void Start()
    {
        SpawnEnemy();
    }

    public void SpawnEnemy()
    {
        // 1回だけ出現させる
        if (hasSpawned)
        {
            return;
        }

        if (enemyPrefab == null)
        {
            Debug.LogError(
                "EnemySpawner: Enemy Prefabが設定されていません。",
                this
            );
            return;
        }

        // プレイヤー参照が未設定ならPlayerタグから検索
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
                "EnemySpawner: Playerが見つかりません。"
                + "InspectorでPlayerを設定してください。",
                this
            );
            return;
        }

        // 出現地点が未設定ならSpawner自身の位置を使う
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
                "EnemySpawner: 出現地点の近くにNavMeshがありません。"
                + "NavMeshをBakeし、出現地点を床の上に置いてください。",
                this
            );
            return;
        }

        // 敵を生成
        GameObject spawnedEnemy = Instantiate(
            enemyPrefab,
            hit.position,
            spawnRotation
        );

        // 敵AIにプレイヤーを登録
        EnemyAI enemyAI = spawnedEnemy.GetComponent<EnemyAI>();

        if (enemyAI == null)
        {
            Debug.LogError(
                "EnemySpawner: 敵PrefabにEnemyAIがありません。",
                spawnedEnemy
            );

            Destroy(spawnedEnemy);
            return;
        }

        enemyAI.SetTarget(player);

        hasSpawned = true;

        Debug.Log("敵を1体出現させました。", spawnedEnemy);
    }
}
