
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameOverSceneManager : MonoBehaviour
{
    [Header("シーン設定")]
    [SerializeField] private string gameSceneName = "GamePlayScene";

    [Header("フェード設定")]
    [SerializeField] private Image fadeImage;
    [SerializeField, Min(0f)] private float fadeDuration = 1f;

    private bool isTransitioning;

    private void Start()
    {
        // カーソルを表示し、自由に動かせる状態にする
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // シーン開始時はフェード画像を透明にする
        if (fadeImage != null)
        {
            Color color = fadeImage.color;
            color.a = 0f;
            fadeImage.color = color;
            fadeImage.raycastTarget = false;
        }
    }

    /// </summary>
    /// <summary>
    /// リスタートボタンから呼び出す。
    /// HPを全回復してからゲームシーンへ遷移する。
    /// </summary>
    public void RestartGame()
    {
        if (isTransitioning)
            return;

        // 保存済みの成長状況を維持し、HPだけ全回復する
        PlayerSaveData.RestoreHPForRestart();

        StartCoroutine(TransitionToGameScene());
    }

    /// <summary>
    /// フェードアウトしてゲームシーンへ遷移する。
    /// </summary>
    private IEnumerator TransitionToGameScene()
    {
        isTransitioning = true;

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

        // ゲーム本編を再読み込み
        SceneManager.LoadScene(gameSceneName);
    }
}
