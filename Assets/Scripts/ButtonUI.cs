
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// ボタンの見た目の反応。
/// ・カーソルを合わせる／キー操作で選ぶ：少し大きくなる
/// ・押している間：少し縮む
/// ・効果音：カーソルを合わせたとき・選んだときと、押したときに鳴らす
/// 押せない状態のボタン（セーブデータがないときのCONTINUEや、演出中で押せないとき）は反応しない。
/// </summary>
public class ButtonUI : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler,
    IPointerClickHandler, ISubmitHandler
{
    [Header("拡大設定")]
    [SerializeField] private float hoverScale = 1.1f;

    [Tooltip("押している間の大きさ（元の大きさに対する倍率）")]
    [SerializeField] private float pressedScale = 0.95f;

    [Header("アニメーション設定")]
    [SerializeField] private float animationSpeed = 10f;

    [Header("効果音")]
    [SerializeField] private bool playSound = true;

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

        if (IsInteractable())
            PlaySe(SeId.UISelect);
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

        if (isSelected && IsInteractable())
            PlaySe(SeId.UISelect);
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            PlayDecideSound();
    }

    public void OnSubmit(BaseEventData eventData)
    {
        PlayDecideSound();
    }

    /// <summary>
    /// 決定音を鳴らす。
    /// 押した直後に、ボタンの処理（Button.onClick）で画面全体が押せない状態に変わることがあるため、
    /// ここではボタン自体が押せる設定か（Selectable.interactable）だけを確認する。
    /// 演出中などで画面全体が押せないときは、そもそもクリックが届かない。
    /// </summary>
    private void PlayDecideSound()
    {
        if (selectable != null && !selectable.interactable)
            return;

        PlaySe(SeId.UIDecide);
    }

    private bool IsInteractable()
    {
        return selectable == null || selectable.IsInteractable();
    }

    private void PlaySe(SeId id)
    {
        if (!playSound)
            return;

        AudioManager audioManager = AudioManager.Instance;

        if (audioManager != null)
            audioManager.PlaySe(id);
    }
}
