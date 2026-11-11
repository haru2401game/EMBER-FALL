
using UnityEngine;

/// <summary>
/// プレイ時間と敵の撃破数を記録し、セーブデータに保存する。
/// プレイ時間はスケールされた時間で数えるため、スキルツリーを開いて
/// 一時停止している間は加算されない。
/// </summary>
public class PlayRecordTracker : MonoBehaviour
{
    [Header("保存設定")]
    [Tooltip("プレイ時間を自動保存する間隔（秒）")]
    [SerializeField, Min(1f)] private float autoSaveInterval = 30f;

    private float playTimeSeconds;
    private int enemiesDefeated;
    private bool isRecording = true;
    private float nextAutoSaveTime;

    public float PlayTimeSeconds => playTimeSeconds;
    public int EnemiesDefeated => enemiesDefeated;

    private void Awake()
    {
        // 「つづきから」の場合は、これまでの記録から再開する
        PlayerSaveData saveData = PlayerSaveData.Load();

        if (saveData != null)
        {
            playTimeSeconds = saveData.playTimeSeconds;
            enemiesDefeated = saveData.enemiesDefeated;
        }
    }

    private void OnEnable()
    {
        EnemyHealth.AnyEnemyDied += HandleEnemyDied;
        nextAutoSaveTime = Time.unscaledTime + autoSaveInterval;
    }

    private void OnDisable()
    {
        // staticイベントは解除しないと、シーンを読み直したあとも呼ばれ続ける
        EnemyHealth.AnyEnemyDied -= HandleEnemyDied;

        // シーン遷移（ゲームオーバーなど）の前に記録を残す
        SaveRecord();
    }

    private void Update()
    {
        if (!isRecording)
            return;

        playTimeSeconds += Time.deltaTime;

        if (Time.unscaledTime >= nextAutoSaveTime)
        {
            SaveRecord();
            nextAutoSaveTime = Time.unscaledTime + autoSaveInterval;
        }
    }

    private void OnApplicationPause(bool paused)
    {
        // スマホでアプリが裏に回ったときなどに保存する
        if (paused)
            SaveRecord();
    }

    private void OnApplicationQuit()
    {
        SaveRecord();
    }

    private void HandleEnemyDied(EnemyHealth enemy)
    {
        if (!isRecording)
            return;

        enemiesDefeated++;
        SaveRecord();
    }

    /// <summary>
    /// 記録を止める。クリア後にセーブデータを削除したあと、
    /// このクラスが保存し直してしまわないようにするために使う。
    /// </summary>
    public void StopRecording()
    {
        isRecording = false;
    }

    private void SaveRecord()
    {
        if (!isRecording)
            return;

        // セーブデータがまだない場合は作らない。
        // ここで新規作成すると、レベルやHPが初期値のデータになってしまうため。
        // （レベル・HPは経験値の獲得や被ダメージのたびに、各クラスが先に保存している）
        PlayerSaveData saveData = PlayerSaveData.Load();

        if (saveData == null)
            return;

        saveData.playTimeSeconds = playTimeSeconds;
        saveData.enemiesDefeated = enemiesDefeated;
        saveData.Save();
    }
}
