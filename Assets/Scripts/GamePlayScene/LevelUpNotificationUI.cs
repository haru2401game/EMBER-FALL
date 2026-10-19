
using System.Collections;
using TMPro;
using UnityEngine;

public class LevelUpNotificationUI : MonoBehaviour
{
    [Header("UI設定")]
    [SerializeField] private TMP_Text levelUpText;

    [Header("表示位置")]
    [SerializeField] private float hiddenY = 1920f;
    [SerializeField] private float visibleY = 1500f;

    [Header("アニメーション設定")]
    [SerializeField, Min(0.01f)] private float slideDuration = 0.4f;
    [SerializeField, Min(0f)] private float displayDuration = 2f;

    [Header("参照")]
    [SerializeField] private PlayerStats playerStats;

    private RectTransform rectTransform;
    private Coroutine animationCoroutine;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();

        if (levelUpText == null)
        {
            levelUpText = GetComponent<TMP_Text>();
        }

        if (playerStats == null)
        {
            playerStats = FindFirstObjectByType<PlayerStats>();
        }

        // 初期位置を画面上部に設定
        SetY(hiddenY);

        if (levelUpText != null)
        {
            levelUpText.text = "";
        }
    }

    private void OnEnable()
    {
        if (playerStats == null)
        {
            playerStats = FindFirstObjectByType<PlayerStats>();
        }

        if (playerStats != null)
        {
            playerStats.OnLevelUp -= HandleLevelUp;
            playerStats.OnLevelUp += HandleLevelUp;
        }
        else
        {
            Debug.LogWarning(
                "PlayerStats が見つかりません。",
                this
            );
        }
    }

    private void OnDisable()
    {
        if (playerStats != null)
        {
            playerStats.OnLevelUp -= HandleLevelUp;
        }

        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
            animationCoroutine = null;
        }
    }

    private void HandleLevelUp(int newLevel)
    {
        if (levelUpText == null || rectTransform == null)
        {
            Debug.LogWarning(
                "レベルアップ通知UIの参照が設定されていません。",
                this
            );
            return;
        }

        // 表示中に再度レベルアップした場合は演出を再スタート
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }

        levelUpText.text = $"LEVEL UP!\nLv. {newLevel}";

        animationCoroutine = StartCoroutine(PlayAnimation());
    }

    private IEnumerator PlayAnimation()
    {
        // 画面上部から表示位置まで降りてくる
        yield return MoveY(hiddenY, visibleY, slideDuration);

        // 表示位置で一定時間待機
        yield return new WaitForSeconds(displayDuration);

        // 表示位置から画面上部へ戻る
        yield return MoveY(visibleY, hiddenY, slideDuration);

        levelUpText.text = "";
        animationCoroutine = null;
    }

    private IEnumerator MoveY(
        float startY,
        float endY,
        float duration
    )
    {
        float elapsed = 0f;

        SetY(startY);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            // 動き始めと終わりを滑らかにする
            t = Mathf.SmoothStep(0f, 1f, t);

            float currentY = Mathf.Lerp(startY, endY, t);

            SetY(currentY);

            yield return null;
        }

        SetY(endY);
    }

    private void SetY(float y)
    {
        if (rectTransform == null)
        {
            return;
        }

        Vector2 position = rectTransform.anchoredPosition;
        position.y = y;
        rectTransform.anchoredPosition = position;
    }
}
