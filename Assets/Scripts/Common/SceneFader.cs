
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 画面を暗くしてからシーンを切り替える。
/// フェード用の画像が設定されていなければ、画面全体を覆う画像を自動で作る。
/// スキルツリーなどで一時停止（Time.timeScale = 0）していても動くよう、実時間で処理する。
/// </summary>
public class SceneFader : MonoBehaviour
{
    [Header("フェード用の画像")]
    [Tooltip("画面全体を覆う画像。未設定なら自動で作る")]
    [SerializeField] private Image fadeImage;

    [SerializeField] private Color fadeColor = Color.black;

    [Header("フェードアウト")]
    [SerializeField, Min(0f)] private float fadeOutDuration = 1f;

    [Header("フェードイン（シーン開始時）")]
    [Tooltip("シーン開始時に、暗い画面から明るくする")]
    [SerializeField] private bool fadeInOnStart = false;

    [SerializeField, Min(0f)] private float fadeInDuration = 0.5f;

    // 自動で作るフェード用のCanvasの表示順（ほかのUIより手前に出す）
    private const int OverlaySortingOrder = 1000;

    private bool isLoading;

    /// <summary>シーンの切り替えを始めているか。</summary>
    public bool IsLoading => isLoading;

    private void Awake()
    {
        if (fadeImage == null)
            fadeImage = CreateOverlay();

        SetAlpha(fadeInOnStart ? 1f : 0f);

        // 透明なときは、後ろのボタンのクリックを邪魔しない
        fadeImage.raycastTarget = false;
    }

    private void Start()
    {
        if (fadeInOnStart)
            StartCoroutine(FadeRoutine(1f, 0f, fadeInDuration));
    }

    /// <summary>
    /// 画面を暗くしてから、指定したシーンに切り替える。
    /// 切り替えを始めたあとの呼び出しは無視する（ボタンの連打などで二重に遷移しない）。
    /// </summary>
    public void FadeOutAndLoad(string sceneName)
    {
        if (isLoading)
            return;

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("SceneFader: 遷移先のシーン名が設定されていません。", this);
            return;
        }

        isLoading = true;

        // 画面が暗くなるのに合わせて、BGMも小さくして消す。
        // 次のシーンのBGMは、そのシーンの SceneBGM が流し始める
        AudioManager audioManager = AudioManager.Instance;

        if (audioManager != null)
            audioManager.StopBgm(fadeOutDuration);

        StopAllCoroutines();
        StartCoroutine(FadeOutAndLoadRoutine(sceneName));
    }

    private IEnumerator FadeOutAndLoadRoutine(string sceneName)
    {
        // フェード中は、後ろのボタンを押せないようにする
        fadeImage.raycastTarget = true;

        yield return FadeRoutine(GetAlpha(), 1f, fadeOutDuration);

        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator FadeRoutine(float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            SetAlpha(to);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }

        SetAlpha(to);
    }

    private void SetAlpha(float alpha)
    {
        Color color = fadeColor;
        color.a = alpha;
        fadeImage.color = color;
    }

    private float GetAlpha()
    {
        return fadeImage != null ? fadeImage.color.a : 0f;
    }

    /// <summary>
    /// 画面全体を覆うフェード用の画像を作る。
    /// 専用のCanvasをほかのUIより手前に置くので、どのUIの上にも重なる。
    /// </summary>
    private Image CreateOverlay()
    {
        GameObject canvasObject = new GameObject("SceneFadeCanvas");
        canvasObject.transform.SetParent(transform, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = OverlaySortingOrder;

        // フェード中にクリックを止めるために必要
        canvasObject.AddComponent<GraphicRaycaster>();

        GameObject imageObject = new GameObject("FadeImage");
        imageObject.transform.SetParent(canvasObject.transform, false);

        Image image = imageObject.AddComponent<Image>();

        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return image;
    }
}
