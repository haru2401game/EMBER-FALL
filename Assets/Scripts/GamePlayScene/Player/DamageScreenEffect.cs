
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DamageScreenEffect : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Image damagePanel;

    [Header("演出設定")]
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.3f;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.35f;

    private Coroutine effectCoroutine;

    private void Awake()
    {
        if (damagePanel == null)
        {
            damagePanel = GetComponent<Image>();
        }

        if (damagePanel != null)
        {
            Color color = damagePanel.color;
            color.a = 0f;
            damagePanel.color = color;
            damagePanel.raycastTarget = false;
        }
        else
        {
            Debug.LogError(
                "DamageScreenEffect: DamagePanelのImageが見つかりません。",
                this
            );
        }
    }

    /// <summary>
    /// ダメージを受けたときに画面フラッシュを再生する。
    /// </summary>
    public void Play()
    {
        if (damagePanel == null)
        {
            return;
        }

        if (effectCoroutine != null)
        {
            StopCoroutine(effectCoroutine);
        }

        effectCoroutine = StartCoroutine(PlayEffect());
    }

    private IEnumerator PlayEffect()
    {
        Color color = damagePanel.color;

        // 赤い画面を瞬時に表示
        color.a = maxAlpha;
        damagePanel.color = color;

        float elapsed = 0f;

        // 徐々に透明にする
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / fadeDuration);
            color.a = Mathf.Lerp(maxAlpha, 0f, t);
            damagePanel.color = color;

            yield return null;
        }

        color.a = 0f;
        damagePanel.color = color;
        effectCoroutine = null;
    }
}
