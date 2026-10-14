
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TitleSceneManager : MonoBehaviour
{
    [Header("シーン設定")]
    [SerializeField] private string gameSceneName = "GamePlayScene";

    [Header("フェード設定")]
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeDuration = 1f;

    private bool isTransitioning;

    private void Start()
    {
        // タイトル画面開始時は透明にする
        if (fadeImage != null)
        {
            Color color = fadeImage.color;
            color.a = 0f;
            fadeImage.color = color;
        }
    }

    /// <summary>
    /// ゲームスタートボタンから呼び出す
    /// </summary>
    public void StartGame()
    {
        if (isTransitioning)
        {
            return;
        }

        StartCoroutine(TransitionToGameScene());
    }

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

                color.a = Mathf.Clamp01(elapsedTime / fadeDuration);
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
