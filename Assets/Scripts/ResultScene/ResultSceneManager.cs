
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// リザルト画面。クリアタイム・撃破数・レベルを表示し、タイトルへ戻る。
/// </summary>
public class ResultSceneManager : MonoBehaviour
{
    [Header("シーン設定")]
    [SerializeField] private string titleSceneName = "TitleScene";

    [Header("表示")]
    [SerializeField] private TMP_Text clearTimeText;
    [SerializeField] private TMP_Text enemiesDefeatedText;
    [SerializeField] private TMP_Text levelText;

    [Header("フェード設定")]
    [SerializeField] private Image fadeImage;
    [SerializeField, Min(0f)] private float fadeDuration = 1f;

    private bool isTransitioning;

    private void Start()
    {
        // ゲーム中の状態が残っていても操作できるようにする
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        if (fadeImage != null)
        {
            Color color = fadeImage.color;
            color.a = 0f;
            fadeImage.color = color;
            fadeImage.raycastTarget = false;
        }

        ShowResult();
    }

    private void ShowResult()
    {
        if (!GameResult.HasResult)
        {
            // エディタでリザルトシーンを直接再生した場合など
            SetText(clearTimeText, "--:--");
            SetText(enemiesDefeatedText, "-");
            SetText(levelText, "-");
            return;
        }

        SetText(clearTimeText, GameResult.FormatTime(GameResult.ClearTimeSeconds));
        SetText(enemiesDefeatedText, $"{GameResult.EnemiesDefeated} 体");
        SetText(levelText, $"Lv.{GameResult.PlayerLevel}");
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null)
            text.text = value;
    }

    /// <summary>
    /// 「タイトルへ」ボタンから呼び出す。
    /// </summary>
    public void ReturnToTitle()
    {
        if (isTransitioning)
            return;

        StartCoroutine(TransitionToTitle());
    }

    private IEnumerator TransitionToTitle()
    {
        isTransitioning = true;

        if (fadeImage != null)
        {
            fadeImage.raycastTarget = true;

            Color color = fadeImage.color;
            float elapsed = 0f;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                color.a = fadeDuration > 0f ? Mathf.Clamp01(elapsed / fadeDuration) : 1f;
                fadeImage.color = color;
                yield return null;
            }
        }

        GameResult.Clear();
        SceneManager.LoadScene(titleSceneName);
    }
}
