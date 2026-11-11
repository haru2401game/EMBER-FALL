
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// GamePlaySceneの「出入口」とカーソルを管理する。
/// ・シーン遷移：リザルト・ゲームオーバーへの切り替えを、フェードしてから行う
/// ・カーソル：普段は画面中央に固定し、UIなどから依頼があったときだけ表示する
/// ほかのクラスはシーン名やカーソルを直接扱わず、このクラスに依頼する。
/// </summary>
public class GamePlaySceneManager : MonoBehaviour
{
    [Header("シーン設定")]
    [SerializeField] private string resultSceneName = "ResultScene";
    [SerializeField] private string gameOverSceneName = "GameOverScene";

    [Header("ゲームオーバー")]
    [Tooltip("ゲームオーバーを依頼されてから、フェードを始めるまでの秒数（死亡アニメーションを見せる時間）")]
    [SerializeField, Min(0f)] private float gameOverDelay = 1.5f;

    [Header("フェード")]
    [Tooltip("未設定なら同じオブジェクトから探し、なければ自動で追加する")]
    [SerializeField] private SceneFader sceneFader;

    [Header("カーソル")]
    [Tooltip("カーソルの固定が外れたとき（ブラウザでEscキーを押したときなど）、" +
             "画面をクリックすると再び固定する")]
    [SerializeField] private bool relockCursorOnClick = true;

    // カーソルの表示を依頼しているもの（スキルツリーなど）
    private readonly HashSet<object> cursorRequesters = new HashSet<object>();

    // シーン遷移を受け付けたか（リザルトとゲームオーバーが重ならないようにする）
    private bool hasRequestedTransition;

    // フェードを始めたか
    private bool isFadingOut;

    /// <summary>シーン遷移を受け付けているか。</summary>
    public bool IsTransitioning => hasRequestedTransition;

    private void Awake()
    {
        if (sceneFader == null)
            sceneFader = GetComponent<SceneFader>();

        if (sceneFader == null)
            sceneFader = FindFirstObjectByType<SceneFader>();

        if (sceneFader == null)
            sceneFader = gameObject.AddComponent<SceneFader>();
    }

    private void Start()
    {
        ApplyCursorState();
    }

    private void Update()
    {
        RelockCursorIfNeeded();
    }

    // ========================================
    // シーン遷移
    // ========================================

    /// <summary>
    /// リザルトシーンへ切り替える（ボス撃破時など）。
    /// </summary>
    public void LoadResultScene()
    {
        if (hasRequestedTransition)
            return;

        hasRequestedTransition = true;
        BeginFadeOut(resultSceneName);
    }

    /// <summary>
    /// ゲームオーバーシーンへ切り替える（プレイヤー死亡時など）。
    /// 死亡アニメーションを見せるため、少し待ってからフェードを始める。
    /// </summary>
    public void RequestGameOver()
    {
        if (hasRequestedTransition)
            return;

        hasRequestedTransition = true;
        StartCoroutine(GameOverRoutine());
    }

    private IEnumerator GameOverRoutine()
    {
        // スキルツリーで一時停止していても進むよう、実時間で待つ
        yield return new WaitForSecondsRealtime(gameOverDelay);

        BeginFadeOut(gameOverSceneName);
    }

    private void BeginFadeOut(string sceneName)
    {
        isFadingOut = true;

        // 次のシーンでボタンを押せるよう、遷移の前にカーソルを表示する
        ApplyCursorState();

        sceneFader.FadeOutAndLoad(sceneName);
    }

    // ========================================
    // カーソル
    // ========================================

    /// <summary>
    /// カーソルの表示を依頼する。依頼が1つでもあれば表示する。
    /// 表示が不要になったら、同じ引数で CancelCursorVisible を呼ぶ。
    /// </summary>
    public void RequestCursorVisible(object requester)
    {
        if (requester == null)
            return;

        cursorRequesters.Add(requester);
        ApplyCursorState();
    }

    /// <summary>
    /// カーソルの表示の依頼を取り消す。依頼がなくなれば、画面中央に固定する。
    /// </summary>
    public void CancelCursorVisible(object requester)
    {
        if (requester == null)
            return;

        cursorRequesters.Remove(requester);
        ApplyCursorState();
    }

    /// <summary>
    /// 今の状態に合わせて、カーソルの表示・固定を切り替える。
    /// </summary>
    private void ApplyCursorState()
    {
        bool showCursor = isFadingOut || cursorRequesters.Count > 0;

        Cursor.lockState = showCursor ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = showCursor;
    }

    /// <summary>
    /// 固定するべきなのに外れている場合（ブラウザでEscキーを押したときなど）、
    /// クリックで再び固定する。ブラウザはクリックなどの操作がないと固定を許可しないため。
    /// </summary>
    private void RelockCursorIfNeeded()
    {
        if (!relockCursorOnClick || isFadingOut || cursorRequesters.Count > 0)
            return;

        if (Cursor.lockState == CursorLockMode.Locked)
            return;

        if (Input.GetMouseButtonDown(0))
            ApplyCursorState();
    }
}
