
using UnityEngine;

/// <summary>
/// リザルト画面。各ボタンから呼び出し、フェードアウトしてからシーンを切り替える。
/// ・TITLE：タイトルへ戻る
/// ・CONTINUE：HPを全回復して、ゲームを続ける（レベル・コイン・スキルは引き継ぐ）
/// </summary>
public class ResultSceneManager : MonoBehaviour
{
    [Header("シーン設定")]
    [SerializeField] private string titleSceneName = "TitleScene";
    [SerializeField] private string gameSceneName = "GamePlayScene";

    [Header("参照")]
    [Tooltip("未設定なら同じシーンから探し、なければ自動で追加する")]
    [SerializeField] private SceneFader sceneFader;

    private void Awake()
    {
        if (sceneFader == null)
            sceneFader = FindFirstObjectByType<SceneFader>();

        if (sceneFader == null)
            sceneFader = gameObject.AddComponent<SceneFader>();
    }

    private void Start()
    {
        // ゲーム中の一時停止やカーソルのロックが残っていても、操作できるようにする
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    /// <summary>
    /// 「TITLE」ボタンから呼び出す。
    /// </summary>
    public void ReturnToTitle()
    {
        if (sceneFader.IsLoading)
            return;

        sceneFader.FadeOutAndLoad(titleSceneName);
    }

    /// <summary>
    /// 「CONTINUE」ボタンから呼び出す。
    /// ゲームオーバーからのリスタートと同じく、HPを全回復してからゲームに戻る。
    /// ボスは倒した状態を保存していないため、復活する。
    /// </summary>
    public void ContinuePlaying()
    {
        if (sceneFader.IsLoading)
            return;

        PlayerSaveData.RestoreHPForRestart();
        sceneFader.FadeOutAndLoad(gameSceneName);
    }
}
