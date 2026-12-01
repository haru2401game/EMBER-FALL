
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// タイトル画面。各ボタンから呼び出し、フェードアウトしてからゲームシーンへ切り替える。
/// ・NEW GAME：セーブデータを削除して、はじめから始める
/// ・CONTINUE：セーブデータがある場合だけ、つづきから始める
/// フェードとシーンの切り替えは SceneFader に任せる。
/// </summary>
public class TitleSceneManager : MonoBehaviour
{
    [Header("シーン設定")]
    [SerializeField] private string gameSceneName = "GamePlayScene";

    [Header("ボタン設定")]
    [SerializeField] private Button continueButton;

    [Header("フェード")]
    [Tooltip("未設定なら同じオブジェクトから探し、なければシーンから探す。どちらにもなければ自動で追加する")]
    [SerializeField] private SceneFader sceneFader;

    [Header("演出")]
    [Tooltip("タイトルの演出。ボタンが押されたら、ロゴとボタンを消す演出を始めてもらう（任意）")]
    [SerializeField] private TitleIntroSequence titleIntro;

    private void Awake()
    {
        if (sceneFader == null)
            sceneFader = GetComponent<SceneFader>();

        if (sceneFader == null)
            sceneFader = FindFirstObjectByType<SceneFader>();

        if (sceneFader == null)
            sceneFader = gameObject.AddComponent<SceneFader>();
    }

    private void Start()
    {
        // セーブデータがある場合のみ「つづきから」を有効にする
        UpdateContinueButton();
    }

    /// <summary>
    /// 「はじめから」ボタンから呼び出す。
    /// 既存のセーブデータを削除して新規ゲームを開始する。
    /// </summary>
    public void StartNewGame()
    {
        // フェード中に押された場合は、セーブデータを消さずに無視する
        if (sceneFader.IsLoading)
            return;

        // 以前の進行状況を削除
        PlayerSaveData.DeleteSaveData();

        // データを消したので、ランキングの最大レベルも1に戻す
        UnityroomRanking.ReportMaxLevel(1);

        LoadGameScene();
    }

    /// <summary>
    /// 「つづきから」ボタンから呼び出す。
    /// セーブデータがある場合のみゲームを開始する。
    /// </summary>
    public void ContinueGame()
    {
        if (sceneFader.IsLoading)
            return;

        if (!PlayerSaveData.HasSaveData())
        {
            Debug.LogWarning(
                "セーブデータがありません。「つづきから」は開始できません。",
                this
            );

            UpdateContinueButton();
            return;
        }

        LoadGameScene();
    }

    /// <summary>
    /// ロゴとボタンを消す演出と、画面を暗くするフェードを同時に始めて、ゲームシーンへ切り替える。
    /// </summary>
    private void LoadGameScene()
    {
        // UnityのObjectは ?. だと未設定を正しく判定できないため、!= null で確認する
        if (titleIntro != null)
            titleIntro.PlayExit();

        sceneFader.FadeOutAndLoad(gameSceneName);
    }

    /// <summary>
    /// セーブデータの有無に応じてボタンを更新する。
    /// </summary>
    private void UpdateContinueButton()
    {
        if (continueButton == null)
        {
            Debug.LogWarning(
                "Continue Buttonが設定されていません。",
                this
            );
            return;
        }

        continueButton.interactable = PlayerSaveData.HasSaveData();
    }
}
