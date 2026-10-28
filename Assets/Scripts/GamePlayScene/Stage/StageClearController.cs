
using System.Collections;
using UnityEngine;

/// <summary>
/// ボス撃破をクリア条件として、クリア演出からリザルト画面への遷移までを管理する。
/// </summary>
public class StageClearController : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private BossAI boss;
    [SerializeField] private PlayRecordTracker recordTracker;
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private GamePlaySceneManager sceneManager;

    [Header("クリア演出")]
    [Tooltip("「STAGE CLEAR」などの表示（任意）")]
    [SerializeField] private GameObject clearBanner;

    [Tooltip("ボス撃破からリザルト画面へ移るまでの秒数")]
    [SerializeField, Min(0f)] private float resultTransitionDelay = 3f;

    private bool isCleared;

    private void Awake()
    {
        if (recordTracker == null)
            recordTracker = FindFirstObjectByType<PlayRecordTracker>();

        if (playerStats == null)
            playerStats = FindFirstObjectByType<PlayerStats>();

        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (sceneManager == null)
            sceneManager = FindFirstObjectByType<GamePlaySceneManager>();

        if (clearBanner != null)
            clearBanner.SetActive(false);
    }

    private void Start()
    {
        // BossAIの初期化（Awake）が済んでから購読する
        if (boss == null || boss.Health == null)
        {
            Debug.LogError("StageClearController: BossAIが設定されていません。", this);
            enabled = false;
            return;
        }

        boss.Health.OnDied += HandleBossDied;
    }

    private void OnDestroy()
    {
        if (boss != null && boss.Health != null)
            boss.Health.OnDied -= HandleBossDied;
    }

    private void HandleBossDied(EnemyHealth _)
    {
        if (isCleared)
            return;

        // 相打ちの場合はゲームオーバーを優先する
        if (playerHealth != null && playerHealth.IsDead)
            return;

        StartCoroutine(ClearSequence());
    }

    private IEnumerator ClearSequence()
    {
        isCleared = true;

        // 演出中に残った攻撃を受けてゲームオーバーにならないようにする
        if (playerHealth != null)
            playerHealth.SetInvincible(true);

        // 撃破した瞬間の記録で結果を確定させる
        float clearTime = 0f;
        int defeated = 0;

        if (recordTracker != null)
        {
            clearTime = recordTracker.PlayTimeSeconds;
            defeated = recordTracker.EnemiesDefeated;
            recordTracker.StopRecording();
        }

        int level = playerStats != null ? playerStats.Level : 1;

        GameResult.Set(clearTime, defeated, level);

        Debug.Log(
            $"ステージクリア！ タイム: {GameResult.FormatTime(clearTime)} / " +
            $"撃破数: {defeated} / Lv.{level}",
            this
        );

        if (clearBanner != null)
            clearBanner.SetActive(true);

        yield return new WaitForSecondsRealtime(resultTransitionDelay);

        // 1周で完結する仕様のため、クリアしたらセーブデータを削除する。
        // 演出中にコインを拾うなどして他のクラスが保存し直す可能性があるため、
        // 撃破した瞬間ではなく、シーンを移る直前に削除する。
        PlayerSaveData.DeleteSaveData();

        if (sceneManager != null)
        {
            sceneManager.LoadResultScene();
        }
        else
        {
            Debug.LogError(
                "StageClearController: GamePlaySceneManagerが見つかりません。",
                this
            );
        }
    }
}
