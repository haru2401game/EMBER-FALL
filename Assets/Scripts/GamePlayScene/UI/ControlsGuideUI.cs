
using UnityEngine;

/// <summary>
/// 操作説明のパネルを、キーで表示・非表示に切り替える。
/// パネル自体を非表示（SetActive(false)）にするとこのスクリプトも止まり、再表示できなくなるため、
/// CanvasGroupの透明度で見た目だけを切り替える。
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class ControlsGuideUI : MonoBehaviour
{
    [Header("操作設定")]
    [SerializeField] private KeyCode toggleKey = KeyCode.H;

    [Header("表示設定")]
    [Tooltip("ゲーム開始時に表示しておくか")]
    [SerializeField] private bool visibleOnStart = true;

    private CanvasGroup canvasGroup;
    private bool isVisible;

    public bool IsVisible => isVisible;

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();

        // 操作説明は見るだけのUIなので、クリックを受け取らないようにする。
        // （透明な背景が、後ろにあるスキルツリーのボタンなどのクリックを邪魔しないようにするため）
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        SetVisible(visibleOnStart);
    }

    private void Update()
    {
        // スキルツリーで一時停止していても、キー入力は受け付ける
        if (Input.GetKeyDown(toggleKey))
            SetVisible(!isVisible);
    }

    /// <summary>
    /// 操作説明の表示・非表示を切り替える。
    /// </summary>
    public void SetVisible(bool visible)
    {
        isVisible = visible;
        canvasGroup.alpha = visible ? 1f : 0f;
    }
}
