
using System.Collections;
using UnityEngine;

/// <summary>
/// ボス撃破をクリア条件として、クリア演出からリザルト画面への遷移までを管理する。
/// BossHealthの死亡イベントを受けて動き、ボスの処理には関わらない。
/// </summary>
public class StageClearController : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private PlayRecordTracker recordTracker;
    [SerializeField] private PlayerStats playerStats;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private GamePlaySceneManager sceneManager;

    [Header("クリア演出")]
    [Tooltip("「STAGE CLEAR」などの表示（任意）。クリアしたときに表示する")]
    [SerializeField] private GameObject clearBanner;

    [Tooltip("ボス撃破からリザルト画面へ移るまでの秒数。ボスが沈む演出が見える長さにする")]
    [SerializeField, Min(0f)] private float resultTransitionDelay = 4f;

    private bool isCleared;
    private bool isSubscribed;

    private void Awake()
    {
        if (bossHealth == null)
            bossHealth = FindFirstObjectByType<BossHealth>();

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
        if (bossHealth == null)
        {
            Debug.LogError("StageClearController: BossHealthが見つかりません。", this);
            enabled = false;
            return;
        }

        bossHealth.OnDied += HandleBossDied;
        isSubscribed = true;
    }

    private void OnDestroy()
    {
        // ボスが先に削除されている場合もあるため、Unityのnull判定で確認する
        if (isSubscribed && bossHealth != null)
            bossHealth.OnDied -= HandleBossDied;

        isSubscribed = false;
    }

    private void HandleBossDied(BossHealth _)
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

        // 演出中に残った攻撃や雑魚の攻撃を受けて、ゲームオーバーにならないようにする
        if (playerHealth != null)
            playerHealth.SetInvincible(true);

        if (clearBanner != null)
            clearBanner.SetActive(true);

        // BossHealthは死亡を通知したあとに経験値を付与する。
        // ボスの経験値によるレベルアップを結果に含めるため、1フレーム待ってから記録する。
        yield return null;

        float clearTime = 0f;
        int defeated = 0;

        if (recordTracker != null)
        {
            clearTime = recordTracker.PlayTimeSeconds;
            defeated = recordTracker.EnemiesDefeated;
            recordTracker.StopRecording();
        }

        // 記録しているのは雑魚の撃破数なので、ボスの分を足す
        defeated += 1;

        int level = playerStats != null ? playerStats.Level : 1;

        GameResult.Set(clearTime, defeated, level);

        Debug.Log(
            $"ステージクリア！ タイム: {GameResult.FormatTime(clearTime)} / " +
            $"撃破数: {defeated} / Lv.{level}",
            this
        );

        // 演出はスキルツリーの一時停止などに影響されないよう、実時間で待つ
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
