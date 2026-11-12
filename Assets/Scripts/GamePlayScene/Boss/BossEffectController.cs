
using UnityEngine;

/// <summary>
/// ボスの見た目の演出を担当する。アニメーションが足りない部分を、発光と動きで補う。
/// ・第2フェーズ：移行中は赤く脈打ち、その後も赤くうっすら光り続ける
/// ・被弾：一瞬白く光る（ボスは怯まないため、当たった手応えを出す）
/// ・強化攻撃：振りかぶり中だけオレンジに点滅し、通常攻撃と見分けられるようにする
/// ・死亡：光が消えながら地面に沈む
///
/// BossAI・BossHealthのイベントを受けて動き、ボスの行動の判断には関わらない。
/// マテリアルは複製せず、MaterialPropertyBlockでこのボスの見た目だけを変える。
/// </summary>
public class BossEffectController : MonoBehaviour
{
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
    private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");

    [Header("参照")]
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private BossAI bossAI;

    [Tooltip("発光させるRenderer。未設定なら子のRendererをすべて使う（攻撃範囲の表示は除く）")]
    [SerializeField] private Renderer[] targetRenderers;

    [Header("第2フェーズ")]
    [ColorUsage(false, true)]
    [SerializeField] private Color phase2GlowColor = new Color(0.6f, 0.04f, 0.02f);

    [Tooltip("移行演出中の脈打つ速さ（1秒あたりの回数）")]
    [SerializeField, Min(0.1f)] private float phase2PulseFrequency = 4f;

    [Tooltip("移行演出中、最も明るいときの倍率")]
    [SerializeField, Min(1f)] private float phase2PulseMaxMultiplier = 4f;

    [Header("被弾フラッシュ")]
    [ColorUsage(false, true)]
    [SerializeField] private Color hitFlashColor = new Color(1.2f, 1.2f, 1.2f);

    [SerializeField, Min(0.01f)] private float hitFlashDuration = 0.12f;

    [Header("強化攻撃の予兆")]
    [ColorUsage(false, true)]
    [SerializeField] private Color enhancedGlowColor = new Color(1.5f, 0.45f, 0f);

    [Tooltip("点滅の速さ（1秒あたりの回数）")]
    [SerializeField, Min(0.1f)] private float enhancedPulseFrequency = 6f;

    [Header("死亡演出")]
    [Tooltip("撃破から沈み始めるまでの秒数")]
    [SerializeField, Min(0f)] private float sinkStartDelay = 0.5f;

    [Tooltip("沈む深さ（m）。ボスの高さより少し小さくする")]
    [SerializeField, Min(0f)] private float sinkDepth = 4f;

    private MaterialPropertyBlock propertyBlock;

    private bool isPhase2;
    private float phaseTransitionEndTime = -1f;
    private float hitFlashEndTime = -1f;
    private bool isEnhancedWindup;

    private bool isDying;
    private float deathTime;
    private float sinkDuration;
    private Vector3 deathPosition;

    private bool isSubscribed;
    private bool hasOverride;

    // 前回のHP（HPが減ったときだけフラッシュさせるため）
    private int lastHP = int.MaxValue;

    private void Awake()
    {
        propertyBlock = new MaterialPropertyBlock();

        if (bossHealth == null)
            bossHealth = GetComponentInParent<BossHealth>();

        if (bossAI == null)
            bossAI = GetComponentInParent<BossAI>();

        if (targetRenderers == null || targetRenderers.Length == 0)
            targetRenderers = FindBodyRenderers();
    }

    private void Start()
    {
        // BossHealth・BossAIのAwakeが済んでから購読する
        Subscribe();

        if (bossHealth != null)
            lastHP = bossHealth.CurrentHP;
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Update()
    {
        if (isDying)
            UpdateSink();

        ApplyEmission();
    }

    // ========================================
    // イベント
    // ========================================

    private void Subscribe()
    {
        if (isSubscribed)
            return;

        if (bossHealth != null)
        {
            bossHealth.OnHealthChanged += HandleHealthChanged;
            bossHealth.OnDied += HandleDied;
        }

        if (bossAI != null)
        {
            bossAI.OnPhaseChanged += HandlePhaseChanged;
            bossAI.OnAttackStarted += HandleAttackStarted;
            bossAI.OnAttackHitStarted += HandleAttackFinishedWindup;
            bossAI.OnAttackEnded += HandleAttackFinishedWindup;
        }

        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!isSubscribed)
            return;

        if (bossHealth != null)
        {
            bossHealth.OnHealthChanged -= HandleHealthChanged;
            bossHealth.OnDied -= HandleDied;
        }

        if (bossAI != null)
        {
            bossAI.OnPhaseChanged -= HandlePhaseChanged;
            bossAI.OnAttackStarted -= HandleAttackStarted;
            bossAI.OnAttackHitStarted -= HandleAttackFinishedWindup;
            bossAI.OnAttackEnded -= HandleAttackFinishedWindup;
        }

        isSubscribed = false;
    }

    private void HandleHealthChanged(int currentHP, int maxHP)
    {
        // HPが減ったときだけ光らせる（全回復のときには光らせない）
        if (!isDying && currentHP < lastHP)
            hitFlashEndTime = Time.time + hitFlashDuration;

        lastHP = currentHP;
    }

    private void HandlePhaseChanged(BossAI.BossPhase phase)
    {
        // 第1フェーズに戻ったら（戦闘の仕切り直し）、赤い発光を消す
        if (phase == BossAI.BossPhase.Phase1)
        {
            isPhase2 = false;
            phaseTransitionEndTime = -1f;
            return;
        }

        if (phase != BossAI.BossPhase.Phase2)
            return;

        isPhase2 = true;
        isEnhancedWindup = false;

        float duration = bossAI != null ? bossAI.PhaseTransitionDuration : 1.5f;
        phaseTransitionEndTime = Time.time + duration;
    }

    private void HandleAttackStarted(BossAI.AttackType type)
    {
        isEnhancedWindup = type == BossAI.AttackType.Enhanced;
    }

    private void HandleAttackFinishedWindup()
    {
        isEnhancedWindup = false;
    }

    private void HandleDied(BossHealth health)
    {
        isDying = true;
        isEnhancedWindup = false;
        deathTime = Time.time;
        deathPosition = transform.position;

        // 削除されるまでに沈みきるよう、BossHealthの削除までの秒数に合わせる
        float destroyDelay = health != null ? health.DestroyDelay : 3f;
        sinkDuration = Mathf.Max(0.1f, destroyDelay - sinkStartDelay - 0.1f);

        Unsubscribe();
    }

    // ========================================
    // 死亡時に沈む
    // ========================================

    private void UpdateSink()
    {
        float t = GetSinkProgress();

        // 最初はゆっくり、だんだん速く沈む
        float eased = t * t;

        transform.position = deathPosition + Vector3.down * (sinkDepth * eased);
    }

    private float GetSinkProgress()
    {
        float elapsed = Time.time - deathTime - sinkStartDelay;
        return Mathf.Clamp01(elapsed / sinkDuration);
    }

    // ========================================
    // 発光
    // ========================================

    /// <summary>
    /// 今の状態から発光の色を決めて反映する。
    /// 演出がないときは、元のマテリアルの見た目に戻す。
    /// </summary>
    private void ApplyEmission()
    {
        Color emission = Color.black;

        // 第2フェーズの赤い発光（移行演出中は脈打つ）
        if (isPhase2)
        {
            float multiplier = 1f;

            if (Time.time < phaseTransitionEndTime)
            {
                float wave = (Mathf.Sin(Time.time * phase2PulseFrequency * Mathf.PI * 2f) + 1f) * 0.5f;
                multiplier = Mathf.Lerp(1f, phase2PulseMaxMultiplier, wave);
            }

            emission += phase2GlowColor * multiplier;
        }

        // 強化攻撃の振りかぶり中はオレンジに点滅する
        if (isEnhancedWindup)
        {
            float wave = (Mathf.Sin(Time.time * enhancedPulseFrequency * Mathf.PI * 2f) + 1f) * 0.5f;
            emission += enhancedGlowColor * wave;
        }

        // 被弾の瞬間は白く光り、すぐに消える
        if (Time.time < hitFlashEndTime)
        {
            float remaining = (hitFlashEndTime - Time.time) / hitFlashDuration;
            emission += hitFlashColor * remaining;
        }

        // 死亡後は光を消していく
        if (isDying)
            emission *= 1f - GetSinkProgress();

        bool needsOverride = emission.maxColorComponent > 0.001f;

        if (needsOverride)
        {
            SetOverride(emission);
        }
        else if (hasOverride)
        {
            ClearOverride();
        }
    }

    /// <summary>
    /// 発光テクスチャを白に差し替え、体全体を指定の色で光らせる。
    /// （元の発光テクスチャはほぼ黒で、目などのごく一部しか光らないため）
    /// </summary>
    private void SetOverride(Color emission)
    {
        foreach (Renderer target in targetRenderers)
        {
            if (target == null)
                continue;

            target.GetPropertyBlock(propertyBlock);
            propertyBlock.SetTexture(EmissionMapId, Texture2D.whiteTexture);
            propertyBlock.SetColor(EmissionColorId, emission);
            target.SetPropertyBlock(propertyBlock);
        }

        hasOverride = true;
    }

    /// <summary>
    /// 元のマテリアルの見た目に戻す。
    /// </summary>
    private void ClearOverride()
    {
        foreach (Renderer target in targetRenderers)
        {
            if (target != null)
                target.SetPropertyBlock(null);
        }

        hasOverride = false;
    }

    /// <summary>
    /// ボスの体のRendererを探す。攻撃範囲の表示（攻撃判定に付いているもの）は除く。
    /// </summary>
    private Renderer[] FindBodyRenderers()
    {
        Renderer[] all = GetComponentsInChildren<Renderer>(true);
        var bodies = new System.Collections.Generic.List<Renderer>();

        foreach (Renderer candidate in all)
        {
            if (candidate.GetComponent<EnemyWeaponHitbox>() != null)
                continue;

            if (candidate is ParticleSystemRenderer)
                continue;

            bodies.Add(candidate);
        }

        return bodies.ToArray();
    }
}
