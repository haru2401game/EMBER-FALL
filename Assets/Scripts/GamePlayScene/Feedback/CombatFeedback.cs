
using UnityEngine;

/// <summary>
/// 戦闘の手応えを出す演出（ヒットストップ・カメラの揺れ）を、場面ごとに依頼する。
/// プレイヤー・ボスのイベントを受け取り、GamePlaySceneManager（ヒットストップ）と
/// CameraShaker（カメラの揺れ）に依頼する。
/// 各クラスは「当たった」「ダメージを受けた」と知らせるだけで、演出のことは知らない。
/// どの場面でどれくらい止める・揺らすかは、このクラスのInspectorでまとめて調整する。
/// </summary>
public class CombatFeedback : MonoBehaviour
{
    [System.Serializable]
    public class Feedback
    {
        [Tooltip("ヒットストップの秒数（0なら止めない）")]
        [Min(0f)] public float hitStopDuration;

        [Tooltip("ヒットストップのあと、通常の速さに戻るまでの秒数")]
        [Min(0f)] public float hitStopRecover;

        [Tooltip("カメラの揺れの強さ（0〜1。0なら揺らさない）")]
        [Range(0f, 1f)] public float shakeStrength;

        [Tooltip("揺れの強さを保つ秒数")]
        [Min(0f)] public float shakeSustain;

        // Unityのシリアライズ用
        public Feedback() { }

        public Feedback(float hitStop, float recover, float shake, float sustain = 0f)
        {
            hitStopDuration = hitStop;
            hitStopRecover = recover;
            shakeStrength = shake;
            shakeSustain = sustain;
        }
    }

    [Header("参照（未設定ならシーンから探す）")]
    [SerializeField] private GamePlaySceneManager sceneManager;
    [SerializeField] private CameraShaker cameraShaker;
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private BossAI bossAI;
    [SerializeField] private BossHealth bossHealth;

    [Header("プレイヤーの攻撃")]
    [SerializeField] private Feedback playerHit = new Feedback(0.05f, 0f, 0.35f);
    [SerializeField] private Feedback playerKill = new Feedback(0.08f, 0f, 0.5f);

    [Header("プレイヤーが受けたダメージ")]
    [Tooltip("ダメージを受けた瞬間に操作が止まると「入力が効かない」と感じるため、ヒットストップは入れない")]
    [SerializeField] private Feedback playerDamaged = new Feedback(0f, 0f, 0.55f);

    [Header("ボスの攻撃（揺れは着弾点からの距離で弱める）")]
    [SerializeField] private Feedback bossMeleeImpact = new Feedback(0f, 0f, 0.6f);
    [SerializeField, Min(0.1f)] private float bossMeleeShakeRadius = 15f;
    [SerializeField] private Feedback bossAreaImpact = new Feedback(0f, 0f, 1f);
    [SerializeField, Min(0.1f)] private float bossAreaShakeRadius = 20f;

    [Header("ボスの状態")]
    [SerializeField] private Feedback bossPhase2 = new Feedback(0f, 0f, 0.5f, 1f);

    [Tooltip("止める時間は短くし、スローからゆっくり戻すことで、意図した演出だと伝わるようにする")]
    [SerializeField] private Feedback bossDefeated = new Feedback(0.12f, 0.8f, 1f);

    private bool isSubscribed;

    private void Start()
    {
        // 参照先のAwakeが済んでから探して購読する
        if (sceneManager == null)
            sceneManager = FindFirstObjectByType<GamePlaySceneManager>();

        if (cameraShaker == null)
            cameraShaker = FindFirstObjectByType<CameraShaker>();

        if (playerCombat == null)
            playerCombat = FindFirstObjectByType<PlayerCombat>();

        if (playerHealth == null)
            playerHealth = FindFirstObjectByType<PlayerHealth>();

        if (bossAI == null)
            bossAI = FindFirstObjectByType<BossAI>();

        if (bossHealth == null)
            bossHealth = FindFirstObjectByType<BossHealth>();

        Subscribe();
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Subscribe()
    {
        if (isSubscribed)
            return;

        if (playerCombat != null)
            playerCombat.OnHitTarget += HandlePlayerHit;

        if (playerHealth != null)
            playerHealth.OnDamaged += HandlePlayerDamaged;

        if (bossAI != null)
        {
            bossAI.OnAttackImpact += HandleBossAttackImpact;
            bossAI.OnPhaseChanged += HandleBossPhaseChanged;
        }

        if (bossHealth != null)
            bossHealth.OnDied += HandleBossDefeated;

        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!isSubscribed)
            return;

        // 相手が先に削除されている場合もあるため、Unityのnull判定で確認する
        if (playerCombat != null)
            playerCombat.OnHitTarget -= HandlePlayerHit;

        if (playerHealth != null)
            playerHealth.OnDamaged -= HandlePlayerDamaged;

        if (bossAI != null)
        {
            bossAI.OnAttackImpact -= HandleBossAttackImpact;
            bossAI.OnPhaseChanged -= HandleBossPhaseChanged;
        }

        if (bossHealth != null)
            bossHealth.OnDied -= HandleBossDefeated;

        isSubscribed = false;
    }

    // ========================================
    // イベントの処理
    // ========================================

    private void HandlePlayerHit(IDamageable target, bool killed)
    {
        // 帰還中で無敵のボス（EVADE）に当たったときは、手応えを出さない
        if (target is BossHealth boss && boss.IsInvincible)
            return;

        // ボスを倒したときの演出は、ボスの撃破イベントでまとめて行う
        if (killed && target is BossHealth)
            return;

        Play(killed ? playerKill : playerHit);
    }

    private void HandlePlayerDamaged(int damage)
    {
        Play(playerDamaged);
    }

    private void HandleBossAttackImpact(BossAI.AttackType type, Vector3 position)
    {
        if (type == BossAI.AttackType.Area)
            PlayAt(bossAreaImpact, position, bossAreaShakeRadius);
        else
            PlayAt(bossMeleeImpact, position, bossMeleeShakeRadius);
    }

    private void HandleBossPhaseChanged(BossAI.BossPhase phase)
    {
        if (phase == BossAI.BossPhase.Phase2)
            Play(bossPhase2);
    }

    private void HandleBossDefeated(BossHealth _)
    {
        // 直前に攻撃のヒットストップが入っていても、ボス撃破の演出は必ず出す
        Play(bossDefeated, ignoreHitStopInterval: true);
    }

    // ========================================
    // 演出の依頼
    // ========================================

    private void Play(Feedback feedback, bool ignoreHitStopInterval = false)
    {
        RequestHitStop(feedback, ignoreHitStopInterval);

        if (cameraShaker != null && feedback.shakeStrength > 0f)
            cameraShaker.Shake(feedback.shakeStrength, feedback.shakeSustain);
    }

    private void PlayAt(Feedback feedback, Vector3 position, float radius)
    {
        RequestHitStop(feedback);

        if (cameraShaker != null && feedback.shakeStrength > 0f)
            cameraShaker.ShakeAt(feedback.shakeStrength, position, radius, feedback.shakeSustain);
    }

    private void RequestHitStop(Feedback feedback, bool ignoreInterval = false)
    {
        if (sceneManager != null && feedback.hitStopDuration > 0f)
        {
            sceneManager.RequestHitStop(
                feedback.hitStopDuration,
                feedback.hitStopRecover,
                ignoreInterval
            );
        }
    }
}
