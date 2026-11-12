
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Bossの待機、索敵、追跡、帰還、攻撃、フェーズ管理。
/// Animation Eventは使用しない。
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(BossHealth))]
public class BossAI : MonoBehaviour
{
    public enum BossPhase
    {
        Phase1,
        Phase2
    }

    private enum BossState
    {
        Idle,
        Chase,
        Attack,
        Return,
        PhaseTransition,
        Dead
    }

    public enum AttackType
    {
        Normal,
        Enhanced,
        Area
    }

    [Header("参照")]
    [SerializeField] private Transform target;
    [SerializeField] private BossHealth bossHealth;
    [SerializeField] private BossAnimationController animationController;
    [SerializeField] private EnemyWeaponHitbox weaponHitbox;
    [SerializeField] private Rigidbody rb;

    [Header("索敵・帰還")]
    [SerializeField, Min(0.1f)]
    private float detectionRange = 8f;

    [SerializeField, Min(0.1f)]
    private float leashRange = 15f;

    [SerializeField, Min(0.1f)]
    private float returnReachDistance = 0.5f;

    [Header("移動")]
    [SerializeField, Min(0.1f)]
    private float moveSpeed = 3.5f;

    [SerializeField, Min(0.1f)]
    private float phase2MoveSpeed = 4.5f;

    [SerializeField, Min(0f)]
    private float turnSpeed = 360f;

    [SerializeField, Min(0.01f)]
    private float destinationUpdateInterval = 0.2f;

    [Header("攻撃")]
    [SerializeField, Min(0.1f)]
    private float attackRange = 1.8f;

    [SerializeField, Min(0f)]
    private float attackCooldown = 1.5f;

    [SerializeField, Min(0f)]
    private float phase2AttackCooldown = 1.2f;

    [Header("近接攻撃")]
    [SerializeField, Min(0)]
    private int normalDamage = 10;

    [SerializeField, Min(0)]
    private int enhancedDamage = 20;

    [Header("攻撃アニメーション")]
    [SerializeField, Min(0.1f)]
    private float attackDuration = 2.07f;

    [SerializeField, Range(0f, 1f)]
    private float hitStartTime = 0.25f;

    [SerializeField, Range(0f, 1f)]
    private float hitEndTime = 0.85f;

    [SerializeField, Min(0.1f)]
    private float attackFallbackDuration = 2.5f;

    [Header("範囲攻撃")]
    [Tooltip("プレイヤーがこの距離以内なら範囲攻撃を選べる。" +
             "範囲攻撃の判定の半径と同じ値にする。")]
    [SerializeField, Min(0.1f)]
    private float areaAttackRange = 4f;

    [SerializeField, Min(0)]
    private int areaAttackDamage = 25;

    [Tooltip("範囲攻撃の判定。地面付近だけの平たい範囲にすると、ジャンプで避けられる。")]
    [SerializeField]
    private EnemyWeaponHitbox areaAttackHitbox;

    [Tooltip("範囲攻撃の判定を有効にしておく秒数（衝撃波が地面を走る一瞬）")]
    [SerializeField, Min(0.02f)]
    private float areaHitDuration = 0.15f;

    [Tooltip("範囲攻撃の予兆表示。攻撃開始から攻撃判定が出るまで表示する。" +
             "未設定の場合は、範囲攻撃の判定と同じオブジェクトのRendererを使う。")]
    [SerializeField]
    private Renderer areaAttackIndicator;

    [Tooltip("範囲攻撃のエフェクトを出す位置。未設定ならボスの足元")]
    [SerializeField]
    private Transform areaAttackOrigin;

    [SerializeField]
    private GameObject areaAttackEffectPrefab;

    [Header("攻撃演出")]
    [SerializeField]
    private GameObject enhancedAttackEffectPrefab;

    [Tooltip("近接攻撃の振りかぶり中に出すパーティクル（ループするもの）。攻撃判定が出ると止める。")]
    [SerializeField]
    private GameObject meleeWindupEffectPrefab;

    [Tooltip("振りかぶりのパーティクルを付ける位置（腕や手の骨など）。" +
             "未設定ならボスの体の中心あたりに出す。")]
    [SerializeField]
    private Transform meleeWindupEffectPoint;

    [Tooltip("振りかぶりのパーティクルの位置を指定しない場合の、ボスの足元からの高さ")]
    [SerializeField, Min(0f)]
    private float meleeWindupEffectHeight = 3f;

    [Tooltip("近接攻撃の攻撃判定が出た瞬間に、着弾点（攻撃判定の足元）に出すパーティクル")]
    [SerializeField]
    private GameObject meleeImpactEffectPrefab;

    [Header("攻撃範囲の予兆表示")]
    [Tooltip("近接攻撃の範囲を示す表示（半透明の箱など）。" +
             "攻撃開始から攻撃判定が出るまで表示する。" +
             "未設定の場合は、攻撃判定と同じオブジェクトのRendererを使う。")]
    [SerializeField]
    private Renderer meleeAttackIndicator;

    [Header("フェーズ移行")]
    [SerializeField, Range(0.01f, 1f)]
    private float phase2Threshold = 0.5f;

    [SerializeField, Min(0f)]
    private float phaseTransitionDuration = 1.5f;

    [SerializeField]
    private GameObject phaseTransitionEffectPrefab;

    private NavMeshAgent agent;
    private PlayerHealth targetHealth;

    private BossPhase currentPhase = BossPhase.Phase1;
    private BossState currentState = BossState.Idle;
    private AttackType currentAttack;

    private Vector3 spawnPosition;

    private float nextDestinationUpdateTime;
    private float nextAttackTime;
    private float attackStartTime;
    private float transitionEndTime;

    private bool isPlayerDetected;
    private bool hasTriggeredAttack;
    private bool hasEndedHitbox;
    private bool isReturning;

    // 範囲攻撃の判定を終える時刻
    private float areaHitEndTime;

    // 再生中の振りかぶりのパーティクル
    private GameObject activeWindupEffect;

    public BossPhase CurrentPhase => currentPhase;
    public bool IsDead => currentState == BossState.Dead;
    public bool IsPlayerDetected => isPlayerDetected;

    /// <summary>
    /// プレイヤーと戦闘中か（追跡・攻撃・フェーズ移行中）。
    /// </summary>
    public bool IsEngaged => IsEngagedState(currentState);

    /// <summary>
    /// 戦闘を開始・終了したときに通知する。（true = 戦闘開始）
    /// ボスのHPバーの表示切り替えなどに使う。
    /// </summary>
    public event Action<bool> OnEngagedChanged;

    /// <summary>
    /// フェーズが変わったときに通知する。
    /// </summary>
    public event Action<BossPhase> OnPhaseChanged;

    /// <summary>攻撃（振りかぶり）を始めたときに通知する。</summary>
    public event Action<AttackType> OnAttackStarted;

    /// <summary>攻撃判定が出たときに通知する。</summary>
    public event Action OnAttackHitStarted;

    /// <summary>攻撃が終了・中断したときに通知する。</summary>
    public event Action OnAttackEnded;

    /// <summary>
    /// 攻撃判定が出た瞬間に、攻撃の種類と着弾した位置を通知する。
    /// カメラの揺れなど、場所によって強さを変える演出に使う。
    /// </summary>
    public event Action<AttackType, Vector3> OnAttackImpact;

    /// <summary>第2フェーズへの移行演出の秒数。</summary>
    public float PhaseTransitionDuration => phaseTransitionDuration;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (bossHealth == null)
            bossHealth = GetComponent<BossHealth>();

        if (animationController == null)
            animationController =
                GetComponentInChildren<BossAnimationController>(true);

        if (weaponHitbox == null)
            weaponHitbox =
                GetComponentInChildren<EnemyWeaponHitbox>(true);

        if (rb == null)
            rb = GetComponent<Rigidbody>();

        if (areaAttackOrigin == null)
            areaAttackOrigin = transform;

        spawnPosition = transform.position;

        agent.speed = moveSpeed;
        agent.angularSpeed = turnSpeed;
        agent.updateRotation = false;
        agent.stoppingDistance = attackRange * 0.8f;

        if (weaponHitbox != null)
            weaponHitbox.EndAttack();

        if (meleeAttackIndicator == null && weaponHitbox != null)
            meleeAttackIndicator = weaponHitbox.GetComponent<Renderer>();

        if (areaAttackHitbox != null)
            areaAttackHitbox.EndAttack();

        if (areaAttackIndicator == null && areaAttackHitbox != null)
            areaAttackIndicator = areaAttackHitbox.GetComponent<Renderer>();

        // 攻撃していない間は表示しない
        SetMeleeIndicatorVisible(false);
        SetAreaIndicatorVisible(false);
    }

    private void OnEnable()
    {
        if (bossHealth != null)
        {
            bossHealth.OnHealthChanged += HandleHealthChanged;
            bossHealth.OnDied += HandleDeath;
        }
    }

    private void Start()
    {
        if (target == null)
        {
            PlayerHealth player =
                FindFirstObjectByType<PlayerHealth>();

            if (player != null)
                SetTarget(player.transform);
        }
        else
        {
            CacheTargetHealth();
        }

        if (bossHealth != null)
        {
            HandleHealthChanged(
                bossHealth.CurrentHP,
                bossHealth.MaxHP
            );
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogError(
                "BossAI: BossがNavMesh上に配置されていません。",
                this
            );
        }
    }

    private void OnDisable()
    {
        if (bossHealth != null)
        {
            bossHealth.OnHealthChanged -= HandleHealthChanged;
            bossHealth.OnDied -= HandleDeath;
        }

        if (weaponHitbox != null)
            weaponHitbox.EndAttack();

        if (areaAttackHitbox != null)
            areaAttackHitbox.EndAttack();

        SetMeleeIndicatorVisible(false);
        SetAreaIndicatorVisible(false);
        StopWindupEffect();
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        CacheTargetHealth();
    }

    private void CacheTargetHealth()
    {
        targetHealth = target != null
            ? target.GetComponentInParent<PlayerHealth>()
            : null;
    }

    private void Update()
    {
        if (currentState == BossState.Dead ||
            bossHealth == null ||
            bossHealth.IsDead ||
            !agent.enabled ||
            !agent.isOnNavMesh)
            return;

        switch (currentState)
        {
            case BossState.Idle:
                UpdateIdle();
                break;

            case BossState.Chase:
                UpdateChase();
                break;

            case BossState.Attack:
                UpdateAttack();
                break;

            case BossState.Return:
                UpdateReturn();
                break;

            case BossState.PhaseTransition:
                UpdatePhaseTransition();
                break;
        }
    }

    // ========================================
    // 待機・索敵
    // ========================================

    private void UpdateIdle()
    {
        StopMovement();
        animationController?.PlayIdle();

        isPlayerDetected = false;

        if (CanDetectPlayer())
        {
            isPlayerDetected = true;
            ChangeState(BossState.Chase);
        }
    }

    private bool CanDetectPlayer()
    {
        if (target == null || IsTargetDead())
            return false;

        float distanceToPlayer = HorizontalDistance(
            transform.position,
            target.position
        );

        float distanceFromSpawn = HorizontalDistance(
            spawnPosition,
            transform.position
        );

        return distanceToPlayer <= detectionRange &&
               distanceFromSpawn <= leashRange;
    }

    // ========================================
    // 追跡
    // ========================================

    private void UpdateChase()
    {
        if (target == null || IsTargetDead())
        {
            ChangeState(BossState.Return);
            return;
        }

        float distanceFromSpawn = HorizontalDistance(
            spawnPosition,
            transform.position
        );

        if (distanceFromSpawn >= leashRange)
        {
            ChangeState(BossState.Return);
            return;
        }

        float distance = HorizontalDistance(
            transform.position,
            target.position
        );

        if (distance > detectionRange)
        {
            ChangeState(BossState.Return);
            return;
        }

        isPlayerDetected = true;

        float requiredRange =
            currentPhase == BossPhase.Phase2
                ? Mathf.Max(attackRange, areaAttackRange)
                : attackRange;

        if (distance <= requiredRange &&
            Time.time >= nextAttackTime)
        {
            AttackType selected = SelectAttack(distance);

            if (selected == AttackType.Area ||
                distance <= attackRange)
            {
                StartAttack(selected);
                return;
            }
        }

        if (distance <= attackRange)
        {
            StopMovement();

            RotateTowardsDirection(
                target.position - transform.position
            );

            animationController?.PlayIdle();
            return;
        }

        ChaseTarget();
    }

    private bool IsTargetDead()
    {
        if (target == null)
            return true;

        return targetHealth != null && targetHealth.IsDead;
    }

    private void ChaseTarget()
    {
        if (target == null)
            return;

        agent.stoppingDistance = attackRange * 0.8f;
        agent.isStopped = false;

        if (Time.time >= nextDestinationUpdateTime)
        {
            agent.SetDestination(target.position);

            nextDestinationUpdateTime =
                Time.time + destinationUpdateInterval;
        }

        RotateTowardsDirection(agent.desiredVelocity);
        animationController?.PlayMove();
    }

    // ========================================
    // 帰還
    // ========================================

    private void UpdateReturn()
    {
        isPlayerDetected = false;

        float distance = HorizontalDistance(
            transform.position,
            spawnPosition
        );

        if (distance <= returnReachDistance)
        {
            StopMovement();
            agent.ResetPath();

            agent.stoppingDistance =
                attackRange * 0.8f;

            isReturning = false;

            // 戦闘の範囲から出たので、HPとフェーズを最初の状態に戻して仕切り直す
            ResetBattle();

            ChangeState(BossState.Idle);
            return;
        }

        if (!isReturning)
        {
            isReturning = true;

            agent.stoppingDistance = 0f;
            agent.isStopped = false;

            if (!agent.SetDestination(spawnPosition))
            {
                Debug.LogWarning(
                    "BossAI: 帰還先への経路を設定できません。",
                    this
                );
            }
        }

        RotateTowardsDirection(agent.desiredVelocity);
        animationController?.PlayMove();
    }

    // ========================================
    // 攻撃選択
    // ========================================

    private AttackType SelectAttack(float distance)
    {
        if (currentPhase == BossPhase.Phase1)
            return AttackType.Normal;

        if (distance > attackRange)
            return AttackType.Area;

        int random = UnityEngine.Random.Range(0, 3);

        switch (random)
        {
            case 1:
                return AttackType.Enhanced;

            case 2:
                return AttackType.Area;

            default:
                return AttackType.Normal;
        }
    }

    private void StartAttack(AttackType type)
    {
        currentAttack = type;

        hasTriggeredAttack = false;
        hasEndedHitbox = false;

        attackStartTime = Time.time;

        StopMovement();

        if (weaponHitbox != null)
            weaponHitbox.EndAttack();

        float cooldown =
            currentPhase == BossPhase.Phase2
                ? phase2AttackCooldown
                : attackCooldown;

        nextAttackTime = Time.time + cooldown;

        ChangeState(BossState.Attack);
        animationController?.PlayAttack();

        // 近接攻撃は、攻撃判定が出るまで範囲を表示して予兆にする。
        // 範囲攻撃は範囲が違うため、この表示は使わない。
        SetMeleeIndicatorVisible(type != AttackType.Area);
        SetAreaIndicatorVisible(type == AttackType.Area);

        if (type != AttackType.Area)
            StartWindupEffect();

        OnAttackStarted?.Invoke(type);
    }

    private void UpdateAttack()
    {
        float elapsed = Time.time - attackStartTime;

        float progress = Mathf.Clamp01(
            elapsed / Mathf.Max(0.1f, attackDuration)
        );

        // 攻撃中は回転しない。
        // 攻撃開始時の向きで範囲を固定し、予兆表示を見て横に避けられるようにする。

        // 攻撃判定開始
        if (!hasTriggeredAttack &&
            progress >= hitStartTime &&
            progress < hitEndTime)
        {
            TriggerAttack();
        }

        // 近接攻撃判定終了
        if (hasTriggeredAttack &&
            !hasEndedHitbox &&
            currentAttack != AttackType.Area &&
            progress >= hitEndTime)
        {
            if (weaponHitbox != null)
                weaponHitbox.EndAttack();

            hasEndedHitbox = true;
        }

        // 範囲攻撃の判定終了（判定は衝撃波の一瞬だけ出す）
        if (hasTriggeredAttack &&
            !hasEndedHitbox &&
            currentAttack == AttackType.Area &&
            Time.time >= areaHitEndTime)
        {
            if (areaAttackHitbox != null)
                areaAttackHitbox.EndAttack();

            hasEndedHitbox = true;
        }

        // アニメーション時間で終了判定
        if (elapsed >= attackDuration ||
            elapsed >= attackFallbackDuration)
        {
            EndAttack();
        }
    }

    private void TriggerAttack()
    {
        if (hasTriggeredAttack)
            return;

        hasTriggeredAttack = true;

        // 攻撃判定が出たら予兆表示を消す
        SetMeleeIndicatorVisible(false);
        SetAreaIndicatorVisible(false);
        StopWindupEffect();

        OnAttackHitStarted?.Invoke();

        Vector3 impactPosition = currentAttack == AttackType.Area
            ? areaAttackOrigin.position
            : GetMeleeImpactPosition();

        OnAttackImpact?.Invoke(currentAttack, impactPosition);

        switch (currentAttack)
        {
            case AttackType.Normal:
                if (weaponHitbox != null)
                    weaponHitbox.BeginAttack(normalDamage);

                SpawnMeleeImpactEffect();
                break;

            case AttackType.Enhanced:
                if (weaponHitbox != null)
                    weaponHitbox.BeginAttack(enhancedDamage);

                SpawnMeleeImpactEffect();

                SpawnEffect(
                    enhancedAttackEffectPrefab,
                    transform.position
                );
                break;

            case AttackType.Area:
                ExecuteAreaAttack();
                break;
        }
    }

    private void EndAttack()
    {
        if (weaponHitbox != null)
            weaponHitbox.EndAttack();

        if (areaAttackHitbox != null)
            areaAttackHitbox.EndAttack();

        SetMeleeIndicatorVisible(false);
        SetAreaIndicatorVisible(false);
        StopWindupEffect();

        hasEndedHitbox = true;
        hasTriggeredAttack = false;

        animationController?.EndAttack();

        OnAttackEnded?.Invoke();

        if (currentState == BossState.Dead)
            return;

        ChangeState(BossState.Chase);
    }

    // ========================================
    // 円形範囲攻撃
    // ========================================

    /// <summary>
    /// 範囲攻撃の判定を一瞬だけ出す。
    /// 判定は地面付近の平たい範囲なので、ジャンプして足が地面から離れていれば当たらない。
    /// </summary>
    private void ExecuteAreaAttack()
    {
        SpawnEffect(areaAttackEffectPrefab, areaAttackOrigin.position);

        if (areaAttackHitbox == null)
        {
            Debug.LogWarning(
                "BossAI: 範囲攻撃の判定（Area Attack Hitbox）が設定されていません。",
                this
            );
            return;
        }

        areaAttackHitbox.BeginAttack(areaAttackDamage);
        areaHitEndTime = Time.time + areaHitDuration;
    }

    // ========================================
    // フェーズ管理
    // ========================================

    private void HandleHealthChanged(int currentHP, int maxHP)
    {
        if (currentState == BossState.Dead ||
            currentPhase == BossPhase.Phase2 ||
            currentHP <= 0 ||
            maxHP <= 0)
            return;

        float ratio = (float)currentHP / maxHP;

        if (ratio <= phase2Threshold)
            EnterPhase2();
    }

    /// <summary>
    /// 戦闘を仕切り直す。HPを全回復し、第2フェーズなら第1フェーズに戻す。
    /// </summary>
    private void ResetBattle()
    {
        if (bossHealth != null)
            bossHealth.RestoreFullHealth();

        if (currentPhase == BossPhase.Phase2)
        {
            currentPhase = BossPhase.Phase1;
            agent.speed = moveSpeed;
            OnPhaseChanged?.Invoke(currentPhase);
        }

        GameLog.Log("Bossが初期位置に戻り、HPとフェーズをリセットしました。", this);
    }

    private void EnterPhase2()
    {
        currentPhase = BossPhase.Phase2;
        OnPhaseChanged?.Invoke(currentPhase);

        if (currentState == BossState.Attack)
            EndAttack();

        if (weaponHitbox != null)
            weaponHitbox.EndAttack();

        StopMovement();

        if (agent.enabled && agent.isOnNavMesh)
            agent.ResetPath();

        agent.speed = phase2MoveSpeed;

        animationController?.EndAttack();
        animationController?.PlayIdle();

        SpawnEffect(
            phaseTransitionEffectPrefab,
            transform.position
        );

        transitionEndTime =
            Time.time + phaseTransitionDuration;

        ChangeState(BossState.PhaseTransition);

        GameLog.Log("Bossがフェーズ2に移行しました。", this);
    }

    private void UpdatePhaseTransition()
    {
        if (Time.time >= transitionEndTime)
        {
            nextAttackTime = Time.time;
            ChangeState(BossState.Chase);
        }
    }

    // ========================================
    // 死亡
    // ========================================

    private void HandleDeath(BossHealth health)
    {
        if (currentState == BossState.Dead)
            return;

        currentState = BossState.Dead;
        isPlayerDetected = false;

        if (weaponHitbox != null)
            weaponHitbox.EndAttack();

        if (areaAttackHitbox != null)
            areaAttackHitbox.EndAttack();

        SetMeleeIndicatorVisible(false);
        SetAreaIndicatorVisible(false);
        StopWindupEffect();

        if (agent != null && agent.enabled)
        {
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }

            agent.enabled = false;
        }

        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            rb.constraints |= RigidbodyConstraints.FreezePosition;
        }

        animationController?.StopAnimation();
    }

    // ========================================
    // 共通処理
    // ========================================

    private void ChangeState(BossState newState)
    {
        if (currentState == newState)
            return;

        bool wasEngaged = IsEngagedState(currentState);

        currentState = newState;

        // 戦闘の開始・終了が切り替わったときだけ通知する
        bool isEngaged = IsEngagedState(newState);

        if (wasEngaged != isEngaged)
            OnEngagedChanged?.Invoke(isEngaged);

        if (newState == BossState.Return)
            isReturning = false;

        // 帰還中は無敵にして、帰っていく背中を一方的に攻撃できないようにする
        if (bossHealth != null)
            bossHealth.SetInvincible(newState == BossState.Return);

        if (newState == BossState.Chase ||
            newState == BossState.Return)
        {
            if (agent.enabled && agent.isOnNavMesh)
                agent.isStopped = false;
        }
    }

    /// <summary>
    /// 戦闘中とみなす状態か。待機・帰還・死亡は戦闘中ではない。
    /// </summary>
    private static bool IsEngagedState(BossState state)
    {
        return state == BossState.Chase ||
               state == BossState.Attack ||
               state == BossState.PhaseTransition;
    }

    private void StopMovement()
    {
        if (agent != null &&
            agent.enabled &&
            agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }
    }

    private float HorizontalDistance(
        Vector3 a,
        Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;

        return Vector3.Distance(a, b);
    }

    private void RotateTowardsDirection(Vector3 direction)
    {
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion rotation =
            Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            rotation,
            turnSpeed * Time.deltaTime
        );
    }

    /// <summary>
    /// 近接攻撃の範囲表示を切り替える。
    /// 見た目だけを切り替え、攻撃判定（Collider）には影響しない。
    /// </summary>
    private void SetMeleeIndicatorVisible(bool visible)
    {
        if (meleeAttackIndicator != null)
            meleeAttackIndicator.enabled = visible;
    }

    /// <summary>
    /// 範囲攻撃の範囲表示を切り替える。
    /// 見た目だけを切り替え、攻撃判定（Collider）には影響しない。
    /// </summary>
    private void SetAreaIndicatorVisible(bool visible)
    {
        if (areaAttackIndicator != null)
            areaAttackIndicator.enabled = visible;
    }

    private void SpawnEffect(GameObject prefab, Vector3 position)
    {
        SpawnEffect(prefab, position, Quaternion.identity);
    }

    private void SpawnEffect(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null)
            return;

        // 削除はパーティクル側の Stop Action（Destroy）に任せる
        Instantiate(prefab, position, rotation);
    }

    /// <summary>
    /// 振りかぶりのパーティクルを、腕などの位置に付けて再生する。
    /// 腕の子として生成するので、アニメーションに合わせて一緒に動く。
    /// </summary>
    private void StartWindupEffect()
    {
        StopWindupEffect();

        if (meleeWindupEffectPrefab == null)
            return;

        if (meleeWindupEffectPoint != null)
        {
            activeWindupEffect = Instantiate(
                meleeWindupEffectPrefab,
                meleeWindupEffectPoint.position,
                meleeWindupEffectPoint.rotation,
                meleeWindupEffectPoint
            );
        }
        else
        {
            activeWindupEffect = Instantiate(
                meleeWindupEffectPrefab,
                transform.position + Vector3.up * meleeWindupEffectHeight,
                transform.rotation,
                transform
            );
        }
    }

    /// <summary>
    /// 振りかぶりのパーティクルを止める。
    /// 新しい粒の発生だけを止め、出ている粒は自然に消えるのを待ってから削除する。
    /// </summary>
    private void StopWindupEffect()
    {
        if (activeWindupEffect == null)
        {
            activeWindupEffect = null;
            return;
        }

        // ボスの子のままだと、ボスの削除と一緒に途中で消えるため切り離す
        activeWindupEffect.transform.SetParent(null, true);

        ParticleSystem[] systems =
            activeWindupEffect.GetComponentsInChildren<ParticleSystem>();

        if (systems.Length == 0)
        {
            Destroy(activeWindupEffect);
        }
        else
        {
            foreach (ParticleSystem system in systems)
                system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        activeWindupEffect = null;
    }

    /// <summary>
    /// 近接攻撃の着弾点（攻撃判定の足元）に砂ぼこりを出す。
    /// </summary>
    private void SpawnMeleeImpactEffect()
    {
        if (meleeImpactEffectPrefab == null)
            return;

        SpawnEffect(meleeImpactEffectPrefab, GetMeleeImpactPosition(), transform.rotation);
    }

    /// <summary>
    /// 近接攻撃の着弾点（攻撃判定の足元）。
    /// </summary>
    private Vector3 GetMeleeImpactPosition()
    {
        Vector3 position = weaponHitbox != null
            ? weaponHitbox.transform.position
            : transform.position + transform.forward * attackRange;

        // 高さはボスの足元（地面）にそろえる
        position.y = transform.position.y;
        return position;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = Application.isPlaying
            ? spawnPosition
            : transform.position;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            transform.position,
            detectionRange
        );

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(center, leashRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            transform.position,
            attackRange
        );

        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(
            areaAttackOrigin != null
                ? areaAttackOrigin.position
                : transform.position,
            areaAttackRange
        );
    }
}
