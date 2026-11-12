
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// ボタンの見た目の反応。
/// ・カーソルを合わせる／キー操作で選ぶ：少し大きくなる
/// ・押している間：少し縮む
/// 押せない状態のボタン（セーブデータがないときのCONTINUEや、演出中で押せないとき）は反応しない。
/// </summary>
public class ButtonUI : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    [Header("拡大設定")]
    [SerializeField] private float hoverScale = 1.1f;

    [Tooltip("押している間の大きさ（元の大きさに対する倍率）")]
    [SerializeField] private float pressedScale = 0.95f;

    [Header("アニメーション設定")]
    [SerializeField] private float animationSpeed = 10f;

    private RectTransform rectTransform;
    private Selectable selectable;
    private Vector3 originalScale;

    private bool isHovered;
    private bool isSelected;
    private bool isPressed;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        selectable = GetComponent<Selectable>();

        // 初期サイズを保存
        originalScale = rectTransform.localScale;
    }

    private void OnDisable()
    {
        // 非表示になったときに、大きいまま残らないようにする
        isHovered = false;
        isSelected = false;
        isPressed = false;

        if (rectTransform != null)
            rectTransform.localScale = originalScale;
    }

    private void Update()
    {
        // サイズを滑らかに変更
        rectTransform.localScale = Vector3.Lerp(
            rectTransform.localScale,
            GetTargetScale(),
            animationSpeed * Time.unscaledDeltaTime
        );
    }

    private Vector3 GetTargetScale()
    {
        // 押せないボタンは反応しない（CanvasGroupで押せなくしている場合も含む）
        if (selectable != null && !selectable.IsInteractable())
            return originalScale;

        if (isPressed)
            return originalScale * pressedScale;

        if (isHovered || isSelected)
            return originalScale * hoverScale;

        return originalScale;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
    }

    public void OnSelect(BaseEventData eventData)
    {
        // クリックで選ばれた場合は数えない。
        // 数えると、クリックしたあとカーソルを離しても大きいまま残ってしまう。
        // キーやゲームパッドで選んだときだけ大きくする。
        isSelected = !(eventData is PointerEventData);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
    }
}
