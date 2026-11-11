
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// ボス撃破をクリア条件として、クリア演出を行い、リザルトへの遷移をGamePlaySceneManagerに依頼する。
/// 流れ：ボス撃破 → 「BOSS DEFEATED」を表示 → 少し待つ → リザルトへの遷移を依頼
/// BossHealthの死亡イベントを受けて動き、ボスの処理やシーン遷移の方法には関わらない。
/// </summary>
public class StageClearController : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private GamePlaySceneManager sceneManager;

    [Header("クリア表示")]
    [Tooltip("「BOSS DEFEATED」の文字")]
    [SerializeField] private TMP_Text bossDefeatedText;

    [Tooltip("撃破してから文字を出すまでの秒数")]
    [SerializeField, Min(0f)] private float textAppearDelay = 0.5f;

    [Tooltip("文字が浮かび上がる秒数")]
    [SerializeField, Min(0f)] private float textFadeInDuration = 0.6f;

    [Tooltip("文字が出始めるときの大きさの倍率（だんだん等倍に縮む）")]
    [SerializeField, Min(1f)] private float textStartScale = 1.4f;

    [Tooltip("文字を出してから、リザルトへの遷移を依頼するまでの秒数")]
    [SerializeField, Min(0f)] private float textHoldDuration = 2.5f;

    private bool isCleared;
    private bool isSubscribed;
    private Vector3 textBaseScale = Vector3.one;

    private void Awake()
    {
        if (bossHealth == null)
            bossHealth = FindFirstObjectByType<BossHealth>();

        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (sceneManager == null)
            sceneManager = FindFirstObjectByType<GamePlaySceneManager>();

        // 撃破するまでは文字を出さない
        if (bossDefeatedText != null)
        {
            textBaseScale = bossDefeatedText.transform.localScale;
            bossDefeatedText.gameObject.SetActive(false);
        }
    }

    private void Start()
    {
        if (bossHealth == null)
        {
            Debug.LogError("StageClearController: BossHealthが見つかりません。", this);
            enabled = false;
            return;
        }

        if (sceneManager == null)
        {
            Debug.LogError("StageClearController: GamePlaySceneManagerが見つかりません。", this);
        }

        bossHealth.OnDied += HandleBossDied;
        isSubscribed = true;
    }

    private void OnDestroy()
    {
        // ボスが先に削除されている場合もあるため、Unityのnull判定で確認する
        if (isSubscribed && bossHealth != null)
            bossHealth.OnDied -= HandleBossDied;

        isSubscribed = false;
    }

    private void HandleBossDied(BossHealth _)
    {
        if (isCleared)
            return;

        // 相打ちの場合はゲームオーバーを優先する
        if (playerHealth != null && playerHealth.IsDead)
            return;

        isCleared = true;
        StartCoroutine(ClearSequence());
    }

    /// <summary>
    /// クリア演出。スキルツリーを開いて一時停止していても進むよう、実時間で待つ。
    /// </summary>
    private IEnumerator ClearSequence()
    {
        // 演出中に残った攻撃や雑魚の攻撃を受けて、ゲームオーバーにならないようにする
        if (playerHealth != null)
            playerHealth.SetInvincible(true);

        // セーブは消さずに残す（リザルトから「CONTINUE」で続けられるようにするため）。
        // レベル・コイン・スキルは、変化したときに各クラスがすでに保存している。

        yield return new WaitForSecondsRealtime(textAppearDelay);

        yield return ShowBossDefeatedText();

        yield return new WaitForSecondsRealtime(textHoldDuration);

        // フェードとシーンの切り替えはマネージャーに任せる
        if (sceneManager != null)
            sceneManager.LoadResultScene();
    }

    /// <summary>
    /// 「BOSS DEFEATED」を、大きめの状態から縮みながら浮かび上がらせる。
    /// </summary>
    private IEnumerator ShowBossDefeatedText()
    {
        if (bossDefeatedText == null)
            yield break;

        bossDefeatedText.gameObject.SetActive(true);
        bossDefeatedText.alpha = 0f;

        float elapsed = 0f;

        while (elapsed < textFadeInDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / textFadeInDuration);
            float eased = 1f - (1f - t) * (1f - t);   // 最初は速く、最後はゆっくり

            bossDefeatedText.alpha = eased;
            bossDefeatedText.transform.localScale =
                textBaseScale * Mathf.Lerp(textStartScale, 1f, eased);

            yield return null;
        }

        bossDefeatedText.alpha = 1f;
        bossDefeatedText.transform.localScale = textBaseScale;
    }
}
