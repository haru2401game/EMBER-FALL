
using System;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// ボスの行動を管理する。
/// 状態（State）ごとに処理を分け、HPが一定以下になると第2フェーズへ移行する。
/// 攻撃の種類はInspectorの AttackPattern で定義し、コードを変えずに追加・調整できる。
/// HP・経験値・死亡後の削除は EnemyHealth に任せ、イベントで連携する。
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(EnemyHealth))]
public class BossAI : MonoBehaviour
{
    public enum BossState
    {
        Dormant,          // 戦闘開始前（待機）
        Chase,            // 追跡・攻撃の選択
        Attack,           // 攻撃中
        Recover,          // 攻撃後の隙
        PhaseTransition,  // 第2フェーズへの移行演出
        Dead
    }

    /// <summary>
    /// 攻撃1種類分の設定。
    /// </summary>
    [Serializable]
    public class AttackPattern
    {
        [Tooltip("ログやInspectorで見分けるための名前")]
        public string name = "Attack";

        [Tooltip("再生するAnimatorのState名")]
        public string animationStateName = "Attack";

        [Tooltip("この攻撃を使い始めるフェーズ（1 or 2）")]
        [Min(1)] public int minPhase = 1;

        [Tooltip("この攻撃を選ぶプレイヤーとの距離")]
        [Min(0f)] public float minRange = 0f;
        [Min(0f)] public float maxRange = 3f;

        [Tooltip("同じ攻撃を再び使えるまでの秒数")]
        [Min(0f)] public float cooldown = 3f;

        [Tooltip("選ばれやすさ。大きいほど選ばれやすい")]
        [Min(0.01f)] public float weight = 1f;

        [Header("攻撃判定")]
        public EnemyWeaponHitbox hitbox;
        [Min(0)] public int damage = 20;

        [Tooltip("攻撃判定を有効にする区間（アニメーションの進行度 0〜1）")]
        [Range(0f, 1f)] public float hitStartNormalizedTime = 0.35f;
        [Range(0f, 1f)] public float hitEndNormalizedTime = 0.6f;

        [Tooltip("攻撃判定が出るまでプレイヤーの方を向き続けるか")]
        public bool trackTargetUntilHit = true;

        [NonSerialized] public float lastUsedTime = float.NegativeInfinity;
        [NonSerialized] public int stateHash;
    }

    [Header("参照")]
    [SerializeField] private Animator animator;
    [SerializeField] private Rigidbody rb;

    [Header("移動")]
    [SerializeField, Min(0f)] private float phase1MoveSpeed = 3f;
    [SerializeField, Min(0f)] private float phase2MoveSpeed = 4.5f;
    [SerializeField, Min(0f)] private float turnSpeed = 240f;
    [SerializeField, Min(0.05f)] private float destinationUpdateInterval = 0.2f;

    [Header("攻撃")]
    [SerializeField] private AttackPattern[] attackPatterns =
    {
        new AttackPattern()
    };

    [Tooltip("攻撃後の隙（秒）")]
    [SerializeField, Min(0f)] private float phase1RecoverDuration = 1.2f;
    [SerializeField, Min(0f)] private float phase2RecoverDuration = 0.6f;

    [Tooltip("アニメーション終了を検知できない場合に攻撃を打ち切る秒数")]
    [SerializeField, Min(0.1f)] private float attackFallbackDuration = 5f;

    [Header("第2フェーズ")]
    [Tooltip("HPがこの割合以下になると第2フェーズへ移行する")]
    [SerializeField, Range(0.05f, 0.95f)] private float phase2HealthRatio = 0.5f;

    [Tooltip("第2フェーズでのアニメーション速度（攻撃が速くなる）")]
    [SerializeField, Min(0.1f)] private float phase2AnimationSpeed = 1.2f;

    [Tooltip("第2フェーズでのクールダウン倍率（小さいほど攻撃頻度が上がる）")]
    [SerializeField, Range(0.1f, 1f)] private float phase2CooldownMultiplier = 0.7f;

    [Tooltip("移行演出の最大秒数（アニメーション終了を検知できない場合）")]
    [SerializeField, Min(0.1f)] private float phaseTransitionFallbackDuration = 3f;

    [Header("Animator State名")]
    [SerializeField] private string idleStateName = "Idle";
    [SerializeField] private string moveStateName = "Move";
    [Tooltip("第2フェーズ移行時の咆哮など。空欄なら演出なしで移行する")]
    [SerializeField] private string phaseTransitionStateName = "Roar";
    [SerializeField] private string deathStateName = "Death";
    [SerializeField, Min(0f)] private float transitionDuration = 0.15f;

    private NavMeshAgent agent;
    private EnemyHealth health;
    private Transform target;

    private BossState state = BossState.Dormant;
    private int phase = 1;
    private float stateStartTime;
    private float nextDestinationUpdateTime;

    private AttackPattern currentAttack;
    private bool isHitboxActive;

    private int phaseTransitionHash;
    private string currentAnimation;

    public BossState State => state;
    public int Phase => phase;
    public EnemyHealth Health => health;

    /// <summary>戦闘開始時に通知する。</summary>
    public event Action OnBattleStarted;

    /// <summary>フェーズが変わったときに通知する。（新しいフェーズ番号）</summary>
    public event Action<int> OnPhaseChanged;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<EnemyHealth>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (rb == null)
            rb = GetComponent<Rigidbody>();

        if (animator == null)
        {
            Debug.LogError("BossAI: Animatorが見つかりません。", this);
            enabled = false;
            return;
        }

        animator.applyRootMotion = false;

        agent.updateRotation = false;
        agent.angularSpeed = turnSpeed;
        agent.speed = phase1MoveSpeed;

        phaseTransitionHash = Animator.StringToHash(phaseTransitionStateName);

        foreach (AttackPattern attack in attackPatterns)
        {
            if (attack == null)
                continue;

            attack.stateHash = Animator.StringToHash(attack.animationStateName);

            if (attack.hitbox != null)
                attack.hitbox.EndAttack();
        }
    }

    private void OnEnable()
    {
        if (health == null)
            health = GetComponent<EnemyHealth>();

        health.OnHealthChanged += HandleHealthChanged;
        health.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        if (health != null)
        {
            health.OnHealthChanged -= HandleHealthChanged;
            health.OnDied -= HandleDied;
        }

        DisableHitbox();
    }

    private void Start()
    {
        EnterState(BossState.Dormant);
    }

    /// <summary>
    /// 戦闘を開始する。BossArenaから呼び出す。
    /// </summary>
    public void StartBattle(Transform newTarget)
    {
        if (state != BossState.Dormant || newTarget == null)
            return;

        target = newTarget;
        EnterState(BossState.Chase);

        OnBattleStarted?.Invoke();
    }

    private void Update()
    {
        switch (state)
        {
            case BossState.Chase:
                UpdateChase();
                break;

            case BossState.Attack:
                UpdateAttack();
                break;

            case BossState.Recover:
                UpdateRecover();
                break;

            case BossState.PhaseTransition:
                UpdatePhaseTransition();
                break;

            // Dormant・Deadでは何もしない
        }
    }

    // ========================================
    // 状態の切り替え
    // ========================================

    private void EnterState(BossState newState)
    {
        state = newState;
        stateStartTime = Time.time;

        switch (newState)
        {
            case BossState.Dormant:
                StopMoving();
                PlayAnimation(idleStateName);
                break;

            case BossState.Chase:
                // 移動アニメーションは UpdateChase で動いているかに応じて切り替える
                break;

            case BossState.Attack:
                StopMoving();
                PlayAnimation(currentAttack.animationStateName, force: true);
                break;

            case BossState.Recover:
                StopMoving();
                PlayAnimation(idleStateName);
                break;

            case BossState.PhaseTransition:
                StopMoving();
                PlayAnimation(phaseTransitionStateName, force: true);
                break;

            case BossState.Dead:
                StopMoving();
                PlayAnimation(deathStateName, force: true);
                break;
        }
    }

    // ========================================
    // 追跡・攻撃の選択
    // ========================================

    private void UpdateChase()
    {
        if (target == null)
            return;

        Vector3 toTarget = target.position - transform.position;
        RotateTowards(toTarget);

        float distance = Flat(toTarget).magnitude;

        AttackPattern attack = ChooseAttack(distance);

        if (attack != null)
        {
            StartAttack(attack);
            return;
        }

        // 使える攻撃がない場合、近すぎなければ近づき、近ければその場で様子を見る
        if (distance > GetPreferredDistance())
        {
            agent.isStopped = false;

            if (Time.time >= nextDestinationUpdateTime)
            {
                agent.SetDestination(target.position);
                nextDestinationUpdateTime = Time.time + destinationUpdateInterval;
            }

            PlayAnimation(moveStateName);
        }
        else
        {
            StopMoving();
            PlayAnimation(idleStateName);
        }
    }

    /// <summary>
    /// 距離・フェーズ・クールダウンの条件を満たす攻撃から、重み付きランダムで1つ選ぶ。
    /// </summary>
    private AttackPattern ChooseAttack(float distance)
    {
        float totalWeight = 0f;

        foreach (AttackPattern attack in attackPatterns)
        {
            if (IsAttackAvailable(attack, distance))
                totalWeight += attack.weight;
        }

        if (totalWeight <= 0f)
            return null;

        float roll = UnityEngine.Random.value * totalWeight;

        foreach (AttackPattern attack in attackPatterns)
        {
            if (!IsAttackAvailable(attack, distance))
                continue;

            roll -= attack.weight;

            if (roll <= 0f)
                return attack;
        }

        return null;
    }

    private bool IsAttackAvailable(AttackPattern attack, float distance)
    {
        if (attack == null || phase < attack.minPhase)
            return false;

        if (distance < attack.minRange || distance > attack.maxRange)
            return false;

        float cooldown = attack.cooldown *
                         (phase >= 2 ? phase2CooldownMultiplier : 1f);

        return Time.time - attack.lastUsedTime >= cooldown;
    }

    /// <summary>
    /// 今のフェーズで使える近距離攻撃の射程。これより近ければ移動せず待つ。
    /// </summary>
    private float GetPreferredDistance()
    {
        float preferred = float.MaxValue;

        foreach (AttackPattern attack in attackPatterns)
        {
            if (attack == null || phase < attack.minPhase)
                continue;

            preferred = Mathf.Min(preferred, attack.maxRange);
        }

        return preferred == float.MaxValue ? 2f : preferred * 0.8f;
    }

    // ========================================
    // 攻撃
    // ========================================

    private void StartAttack(AttackPattern attack)
    {
        currentAttack = attack;
        attack.lastUsedTime = Time.time;

        EnterState(BossState.Attack);
    }

    private void UpdateAttack()
    {
        if (currentAttack == null)
        {
            EnterState(BossState.Recover);
            return;
        }

        if (Time.time - stateStartTime >= attackFallbackDuration)
        {
            FinishAttack();
            return;
        }

        // アニメーションの進行度を取得する（遷移中は遷移先を見る）
        if (!TryGetStateProgress(currentAttack.stateHash, out float progress))
        {
            if (currentAttack.trackTargetUntilHit && target != null)
                RotateTowards(target.position - transform.position);

            return;
        }

        // 攻撃判定が出る前は、プレイヤーの方を向き続ける
        if (currentAttack.trackTargetUntilHit &&
            progress < currentAttack.hitStartNormalizedTime &&
            target != null)
        {
            RotateTowards(target.position - transform.position);
        }

        // 指定した区間だけ攻撃判定を有効にする
        bool inHitWindow =
            progress >= currentAttack.hitStartNormalizedTime &&
            progress <= currentAttack.hitEndNormalizedTime;

        if (inHitWindow && !isHitboxActive)
            EnableHitbox();
        else if (!inHitWindow && isHitboxActive)
            DisableHitbox();

        if (progress >= 1f)
            FinishAttack();
    }

    private void FinishAttack()
    {
        DisableHitbox();
        currentAttack = null;
        EnterState(BossState.Recover);
    }

    private void EnableHitbox()
    {
        if (currentAttack?.hitbox == null)
            return;

        currentAttack.hitbox.BeginAttack(currentAttack.damage);
        isHitboxActive = true;
    }

    private void DisableHitbox()
    {
        if (currentAttack?.hitbox != null)
            currentAttack.hitbox.EndAttack();

        isHitboxActive = false;
    }

    // ========================================
    // 攻撃後の隙
    // ========================================

    private void UpdateRecover()
    {
        if (target != null)
            RotateTowards(target.position - transform.position);

        float duration = phase >= 2
            ? phase2RecoverDuration
            : phase1RecoverDuration;

        if (Time.time - stateStartTime >= duration)
            EnterState(BossState.Chase);
    }

    // ========================================
    // フェーズ移行
    // ========================================

    private void HandleHealthChanged(int currentHP, int maxHP)
    {
        if (phase >= 2 || state == BossState.Dead || maxHP <= 0)
            return;

        if ((float)currentHP / maxHP > phase2HealthRatio || currentHP <= 0)
            return;

        // 攻撃中でも中断して移行演出に入る
        DisableHitbox();
        currentAttack = null;

        phase = 2;
        agent.speed = phase2MoveSpeed;
        animator.speed = phase2AnimationSpeed;

        OnPhaseChanged?.Invoke(phase);

        Debug.Log($"{name}: 第2フェーズへ移行しました。", this);

        if (string.IsNullOrEmpty(phaseTransitionStateName))
        {
            EnterState(BossState.Chase);
            return;
        }

        EnterState(BossState.PhaseTransition);
    }

    private void UpdatePhaseTransition()
    {
        bool finished =
            TryGetStateProgress(phaseTransitionHash, out float progress) &&
            progress >= 1f;

        if (finished ||
            Time.time - stateStartTime >= phaseTransitionFallbackDuration)
        {
            EnterState(BossState.Chase);
        }
    }

    // ========================================
    // 死亡
    // ========================================

    private void HandleDied(EnemyHealth _)
    {
        if (state == BossState.Dead)
            return;

        DisableHitbox();
        currentAttack = null;

        // 死亡アニメーションは通常速度で再生する
        animator.speed = 1f;

        EnterState(BossState.Dead);

        if (agent.isOnNavMesh)
            agent.ResetPath();

        agent.enabled = false;

        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            rb.constraints |= RigidbodyConstraints.FreezePosition;
        }
    }

    // ========================================
    // 共通処理
    // ========================================

    private void StopMoving()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
            agent.isStopped = true;
    }

    private void RotateTowards(Vector3 direction)
    {
        direction = Flat(direction);

        if (direction.sqrMagnitude < 0.001f)
            return;

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            Quaternion.LookRotation(direction),
            turnSpeed * Time.deltaTime
        );
    }

    private static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    /// <summary>
    /// 指定したStateの進行度（0〜1）を取得する。
    /// 遷移中は遷移先のStateを見る。まだそのStateに入っていなければfalse。
    /// </summary>
    private bool TryGetStateProgress(int stateHash, out float progress)
    {
        AnimatorStateInfo info = animator.IsInTransition(0)
            ? animator.GetNextAnimatorStateInfo(0)
            : animator.GetCurrentAnimatorStateInfo(0);

        progress = info.normalizedTime;
        return info.shortNameHash == stateHash;
    }

    /// <summary>
    /// アニメーションを切り替える。
    /// 同じアニメーションの再指定は無視する（force=trueなら最初から再生し直す）。
    /// </summary>
    private void PlayAnimation(string stateName, bool force = false)
    {
        if (string.IsNullOrEmpty(stateName))
            return;

        if (!force && currentAnimation == stateName)
            return;

        currentAnimation = stateName;
        animator.CrossFadeInFixedTime(stateName, transitionDuration, 0, 0f);
    }

    private void OnDrawGizmosSelected()
    {
        if (attackPatterns == null)
            return;

        foreach (AttackPattern attack in attackPatterns)
        {
            if (attack == null)
                continue;

            Gizmos.color = attack.minPhase >= 2
                ? new Color(1f, 0.3f, 0.3f)
                : new Color(1f, 0.8f, 0.2f);

            Gizmos.DrawWireSphere(transform.position, attack.maxRange);
        }
    }
}
