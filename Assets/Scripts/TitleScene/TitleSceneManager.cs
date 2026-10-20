
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TitleSceneManager : MonoBehaviour
{
    [Header("シーン設定")]
    [SerializeField] private string gameSceneName = "GamePlayScene";

    [Header("ボタン設定")]
    [SerializeField] private Button continueButton;

    [Header("フェード設定")]
    [SerializeField] private Image fadeImage;
    [SerializeField, Min(0f)] private float fadeDuration = 1f;

    private bool isTransitioning;

    private void Start()
    {
        // タイトル画面開始時は透明にする
        if (fadeImage != null)
        {
            Color color = fadeImage.color;
            color.a = 0f;
            fadeImage.color = color;
            fadeImage.raycastTarget = false;
        }

        // セーブデータがある場合のみ「つづきから」を有効にする
        UpdateContinueButton();
    }

    /// <summary>
    /// 「はじめから」ボタンから呼び出す。
    /// 既存のセーブデータを削除して新規ゲームを開始する。
    /// </summary>
    public void StartNewGame()
    {
        if (isTransitioning)
            return;

        // 以前の進行状況を削除
        PlayerSaveData.DeleteSaveData();

        StartCoroutine(TransitionToGameScene());
    }

    /// <summary>
    /// 「つづきから」ボタンから呼び出す。
    /// セーブデータがある場合のみゲームを開始する。
    /// </summary>
    public void ContinueGame()
    {
        if (isTransitioning)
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

        StartCoroutine(TransitionToGameScene());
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

    /// <summary>
    /// フェードアウトしてゲームシーンへ遷移する。
    /// </summary>
    private IEnumerator TransitionToGameScene()
    {
        isTransitioning = true;

        // フェード画像が設定されている場合はフェードアウト
        if (fadeImage != null)
        {
            fadeImage.raycastTarget = true;

            Color color = fadeImage.color;
            float elapsedTime = 0f;

            while (elapsedTime < fadeDuration)
            {
                elapsedTime += Time.unscaledDeltaTime;

                color.a = fadeDuration > 0f
                    ? Mathf.Clamp01(elapsedTime / fadeDuration)
                    : 1f;

                fadeImage.color = color;

                yield return null;
            }

            color.a = 1f;
            fadeImage.color = color;
        }

        // フェード完了後にゲームシーンへ遷移
        SceneManager.LoadScene(gameSceneName);
    }
}
