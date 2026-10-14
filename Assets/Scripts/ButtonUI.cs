
using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("拡大設定")]
    [SerializeField] private float hoverScale = 1.1f;

    [Header("アニメーション設定")]
    [SerializeField] private float animationSpeed = 10f;

    private RectTransform rectTransform;
    private Vector3 originalScale;
    private Vector3 targetScale;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();

        // 初期サイズを保存
        originalScale = rectTransform.localScale;
        targetScale = originalScale;
    }

    private void Update()
    {
        // サイズを滑らかに変更
        rectTransform.localScale = Vector3.Lerp(
            rectTransform.localScale,
            targetScale,
            animationSpeed * Time.unscaledDeltaTime
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // カーソルを合わせたときに拡大
        targetScale = originalScale * hoverScale;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // カーソルを外したときに元のサイズへ戻す
        targetScale = originalScale;
    }
}
