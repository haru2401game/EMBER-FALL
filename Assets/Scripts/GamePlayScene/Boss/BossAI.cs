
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

    private enum AttackType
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
    [SerializeField, Min(0.1f)]
    private float areaAttackRange = 4f;

    [SerializeField, Min(0)]
    private int areaAttackDamage = 25;

    [SerializeField]
    private LayerMask areaAttackLayers = ~0;

    [SerializeField]
    private Transform areaAttackOrigin;

    [SerializeField]
    private GameObject areaAttackEffectPrefab;

    [Header("攻撃演出")]
    [SerializeField]
    private GameObject enhancedAttackEffectPrefab;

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

    private readonly HashSet<PlayerHealth> areaHitPlayers =
        new HashSet<PlayerHealth>();

    public BossPhase CurrentPhase => currentPhase;
    public bool IsDead => currentState == BossState.Dead;
    public bool IsPlayerDetected => isPlayerDetected;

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

        int random = Random.Range(0, 3);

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
    }

    private void UpdateAttack()
    {
        float elapsed = Time.time - attackStartTime;

        float progress = Mathf.Clamp01(
            elapsed / Mathf.Max(0.1f, attackDuration)
        );

        if (!hasTriggeredAttack && target != null)
        {
            RotateTowardsDirection(
                target.position - transform.position
            );
        }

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

        switch (currentAttack)
        {
            case AttackType.Normal:
                if (weaponHitbox != null)
                    weaponHitbox.BeginAttack(normalDamage);
                break;

            case AttackType.Enhanced:
                if (weaponHitbox != null)
                    weaponHitbox.BeginAttack(enhancedDamage);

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

        hasEndedHitbox = true;
        hasTriggeredAttack = false;

        animationController?.EndAttack();

        if (currentState == BossState.Dead)
            return;

        ChangeState(BossState.Chase);
    }

    // ========================================
    // 円形範囲攻撃
    // ========================================

    private void ExecuteAreaAttack()
    {
        Vector3 center = areaAttackOrigin.position;

        SpawnEffect(areaAttackEffectPrefab, center);

        areaHitPlayers.Clear();

        Collider[] hits = Physics.OverlapSphere(
            center,
            areaAttackRange,
            areaAttackLayers,
            QueryTriggerInteraction.Collide
        );

        foreach (Collider hit in hits)
        {
            PlayerHealth player =
                hit.GetComponentInParent<PlayerHealth>();

            if (player == null || player.IsDead)
                continue;

            if (!areaHitPlayers.Add(player))
                continue;

            player.TakeDamage(areaAttackDamage);
        }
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

    private void EnterPhase2()
    {
        currentPhase = BossPhase.Phase2;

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

        Debug.Log("Bossがフェーズ2に移行しました。", this);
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

        currentState = newState;

        if (newState == BossState.Return)
            isReturning = false;

        if (newState == BossState.Chase ||
            newState == BossState.Return)
        {
            if (agent.enabled && agent.isOnNavMesh)
                agent.isStopped = false;
        }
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

    private void SpawnEffect(GameObject prefab, Vector3 position)
    {
        if (prefab == null)
            return;

        Instantiate(prefab, position, Quaternion.identity);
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
