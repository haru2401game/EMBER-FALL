
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// GamePlaySceneの「出入口」・カーソル・時間の速さを管理する。
/// ・シーン遷移：リザルト・ゲームオーバーへの切り替えを、フェードしてから行う
/// ・カーソル：普段は画面中央に固定し、UIなどから依頼があったときだけ表示する
/// ・時間の速さ：一時停止（スキルツリーなど）とヒットストップの依頼をまとめて、Time.timeScaleを決める
/// ほかのクラスはシーン名・カーソル・Time.timeScaleを直接扱わず、このクラスに依頼する。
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

    [Header("ヒットストップ")]
    [Tooltip("ヒットストップ中の時間の速さ（0に近いほど止まって見える）")]
    [SerializeField, Range(0f, 1f)] private float hitStopTimeScale = 0.05f;

    [Tooltip("ヒットストップを入れてから、次のヒットストップを受け付けるまでの秒数。" +
             "連続して止まり、かくついて見えるのを防ぐ")]
    [SerializeField, Min(0f)] private float hitStopMinInterval = 0.2f;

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

    // 一時停止を依頼しているもの（スキルツリーなど）
    private readonly HashSet<object> pauseRequesters = new HashSet<object>();

    // ヒットストップの終了時刻と、通常の速さに戻るまでの秒数（実時間）
    private float hitStopEndTime = -1f;
    private float hitStopRecoverDuration;
    private float lastHitStopStartTime = float.NegativeInfinity;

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
        ApplyTimeScale();
    }

    private void OnDestroy()
    {
        // ヒットストップや一時停止の途中でシーンを移っても、次のシーンに遅い時間を持ち越さない
        Time.timeScale = 1f;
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
    // 時間の速さ（一時停止・ヒットストップ）
    // ========================================

    /// <summary>
    /// ゲームの一時停止を依頼する。依頼が1つでもあれば時間を止める。
    /// 不要になったら、同じ引数で CancelPause を呼ぶ。
    /// </summary>
    public void RequestPause(object requester)
    {
        if (requester == null)
            return;

        pauseRequesters.Add(requester);
        ApplyTimeScale();
    }

    /// <summary>
    /// 一時停止の依頼を取り消す。
    /// </summary>
    public void CancelPause(object requester)
    {
        if (requester == null)
            return;

        pauseRequesters.Remove(requester);
        ApplyTimeScale();
    }

    /// <summary>
    /// ヒットストップを依頼する。攻撃が当たった瞬間に、ゲーム全体の時間を一瞬だけ止める。
    /// 重なった場合は、終わるのが遅い方に合わせる。
    /// </summary>
    /// <param name="duration">止める秒数（実時間）</param>
    /// <param name="recoverDuration">止めたあと、通常の速さに戻るまでの秒数（0ならすぐ戻る）</param>
    /// <param name="ignoreInterval">trueなら、前回からの間隔に関係なく必ず止める（ボス撃破など）</param>
    public void RequestHitStop(float duration, float recoverDuration = 0f, bool ignoreInterval = false)
    {
        if (duration <= 0f || hasRequestedTransition)
            return;

        // 前回のヒットストップから間がないときは入れない（連続して止まるとかくついて見えるため）
        if (!ignoreInterval &&
            Time.unscaledTime - lastHitStopStartTime < hitStopMinInterval)
            return;

        lastHitStopStartTime = Time.unscaledTime;

        float endTime = Time.unscaledTime + duration;

        if (endTime > hitStopEndTime)
        {
            hitStopEndTime = endTime;
            hitStopRecoverDuration = Mathf.Max(0f, recoverDuration);
        }

        ApplyTimeScale();
    }

    /// <summary>
    /// 一時停止とヒットストップの状態から、時間の速さを決める。
    /// 一時停止が最優先で、次にヒットストップ、どちらでもなければ通常の速さ。
    /// </summary>
    private void ApplyTimeScale()
    {
        Time.timeScale = CalculateTimeScale();
    }

    private float CalculateTimeScale()
    {
        if (pauseRequesters.Count > 0)
            return 0f;

        if (hitStopEndTime < 0f)
            return 1f;

        float now = Time.unscaledTime;

        if (now < hitStopEndTime)
            return hitStopTimeScale;

        // ヒットストップのあと、だんだん通常の速さに戻す
        if (hitStopRecoverDuration > 0f && now < hitStopEndTime + hitStopRecoverDuration)
        {
            float t = (now - hitStopEndTime) / hitStopRecoverDuration;
            return Mathf.Lerp(hitStopTimeScale, 1f, t * t);
        }

        hitStopEndTime = -1f;
        return 1f;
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
