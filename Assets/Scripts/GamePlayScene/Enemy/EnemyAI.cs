
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Transform target;
    [SerializeField] private EnemyAnimationController animationController;
    [SerializeField] private EnemyWeaponHitbox weaponHitbox;
    [SerializeField] private Rigidbody rb;

    [Header("索敵設定")]
    [SerializeField, Min(0.1f)] private float detectionRange = 8f;

    [Header("移動設定")]
    [SerializeField] private float moveSpeed = 3.5f;
    [SerializeField] private float turnSpeed = 360f;
    [SerializeField] private float destinationUpdateInterval = 0.2f;

    [Header("ランダム巡回設定")]
    [SerializeField, Min(0.1f)] private float patrolRadius = 5f;
    [SerializeField, Min(0.1f)] private float patrolPointReachDistance = 0.5f;
    [SerializeField, Min(0f)] private float patrolMinWaitTime = 1f;
    [SerializeField, Min(0f)] private float patrolMaxWaitTime = 3f;
    [SerializeField, Min(0.1f)] private float patrolSampleRadius = 2f;

    [Header("攻撃設定")]
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float attackCooldown = 1.5f;

    [Tooltip("攻撃の長さと、攻撃判定を出す区間。武器を振り下ろしている間だけ判定を出す")]
    [SerializeField] private AttackHitWindow attackWindow = new AttackHitWindow(1.13f, 0.35f, 0.6f);

    [Tooltip("攻撃の終わりを判定できなかったときに、攻撃を打ち切る秒数（攻撃の長さより長くする）")]
    [SerializeField] private float attackFallbackDuration = 2f;

    [Header("被ダメージ設定")]
    [SerializeField] private float hurtFallbackDuration = 0.8f;

    [Tooltip("一度怯んでから、次に怯むようになるまでの秒数。" +
             "この間は攻撃を受けても怯まないので、連続で殴るだけで一方的に倒せないようにする")]
    [SerializeField, Min(0f)] private float flinchCooldown = 2.5f;

    private NavMeshAgent agent;

    private Vector3 patrolCenter;
    private bool hasPatrolDestination;
    private bool isWaitingAtPatrolPoint;
    private float patrolWaitEndTime;

    private float nextDestinationUpdateTime;
    private float lastAttackTime;
    private float attackStartTime;
    private float hurtStartTime;

    // 今回の攻撃で、攻撃判定を出したか・消したか
    private bool hasStartedHit;
    private bool hasEndedHit;

    // 次に怯むことができる時刻
    private float nextFlinchTime;

    private bool isPlayerDetected;
    private bool isAttacking;
    private bool isHitReacting;
    private bool isDead;

    public bool IsDead => isDead;
    public bool IsPlayerDetected => isPlayerDetected;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();

        if (animationController == null)
        {
            animationController =
                GetComponentInChildren<EnemyAnimationController>(true);
        }

        if (weaponHitbox == null)
        {
            weaponHitbox =
                GetComponentInChildren<EnemyWeaponHitbox>(true);
        }

        if (rb == null)
        {
            rb = GetComponent<Rigidbody>();
        }

        agent.speed = moveSpeed;
        agent.angularSpeed = turnSpeed;
        agent.updateRotation = false;
        agent.stoppingDistance = attackRange * 0.8f;

        patrolCenter = transform.position;

        weaponHitbox?.EndAttack();
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    private void Update()
    {
        if (isDead || !agent.isOnNavMesh)
        {
            return;
        }

        // 被ダメージアニメーションの終了を待つ
        if (isHitReacting)
        {
            if (animationController != null &&
                animationController.IsHurtAnimationFinished())
            {
                EndHitReaction();
            }
            else if (Time.time - hurtStartTime >= hurtFallbackDuration)
            {
                EndHitReaction();
            }
            else
            {
                return;
            }
        }

        // 攻撃中は、攻撃判定の区間を管理し、攻撃の終わりを待つ
        if (isAttacking)
        {
            float elapsed = Time.time - attackStartTime;

            UpdateAttackHitbox(elapsed);

            if (attackWindow.IsFinished(elapsed) ||
                elapsed >= Mathf.Max(attackFallbackDuration, attackWindow.Duration))
            {
                EndAttack();
            }
            else
            {
                return;
            }
        }

        // プレイヤーの感知判定
        isPlayerDetected = false;

        if (target != null)
        {
            float distance = Vector3.Distance(
                transform.position,
                target.position
            );

            isPlayerDetected = distance <= detectionRange;
        }

        if (isPlayerDetected)
        {
            HandleDetectedPlayer();
        }
        else
        {
            HandlePatrol();
        }
    }

    // ========================================
    // 索敵・追跡・攻撃
    // ========================================

    private void HandleDetectedPlayer()
    {
        if (target == null)
        {
            return;
        }

        RotateTowardsDirection(target.position - transform.position);

        float distance = Vector3.Distance(
            transform.position,
            target.position
        );

        if (distance <= attackRange)
        {
            agent.isStopped = true;

            if (Time.time - lastAttackTime >= attackCooldown)
            {
                StartAttack();
            }
            else
            {
                animationController?.PlayIdle();
            }
        }
        else
        {
            ChaseTarget();
        }
    }

    private void ChaseTarget()
    {
        agent.isStopped = false;

        if (Time.time >= nextDestinationUpdateTime)
        {
            agent.SetDestination(target.position);

            nextDestinationUpdateTime =
                Time.time + destinationUpdateInterval;
        }

        animationController?.PlayMove();
    }

    // ========================================
    // ランダム巡回
    // ========================================

    private void HandlePatrol()
    {
        // 攻撃範囲内で停止していた場合などに備える
        agent.isStopped = false;

        // 巡回地点で待機中
        if (isWaitingAtPatrolPoint)
        {
            if (Time.time < patrolWaitEndTime)
            {
                animationController?.PlayIdle();
                return;
            }

            isWaitingAtPatrolPoint = false;
            hasPatrolDestination = false;
        }

        // 現在の巡回地点に到着したか確認
        if (hasPatrolDestination &&
            !agent.pathPending)
        {
            if (agent.pathStatus == NavMeshPathStatus.PathInvalid)
            {
                hasPatrolDestination = false;
            }
            else if (agent.hasPath &&
                     agent.remainingDistance <=
                     Mathf.Max(
                         patrolPointReachDistance,
                         agent.stoppingDistance
                     ))
            {
                StartPatrolWait();
                return;
            }
        }

        // 次の巡回地点を選ぶ
        if (!hasPatrolDestination)
        {
            if (!TrySetRandomPatrolDestination())
            {
                animationController?.PlayIdle();
                return;
            }
        }

        RotateTowardsDirection(agent.desiredVelocity);
        animationController?.PlayMove();
    }

    private bool TrySetRandomPatrolDestination()
    {
        // ランダムな地点を何度か探す
        for (int i = 0; i < 10; i++)
        {
            Vector2 randomCircle = Random.insideUnitCircle * patrolRadius;

            Vector3 randomPosition = patrolCenter + new Vector3(
                randomCircle.x,
                0f,
                randomCircle.y
            );

            if (!NavMesh.SamplePosition(
                    randomPosition,
                    out NavMeshHit hit,
                    patrolSampleRadius,
                    NavMesh.AllAreas))
            {
                continue;
            }

            // スポーン地点から遠く離れすぎないようにする
            Vector3 offset = hit.position - patrolCenter;
            offset.y = 0f;

            if (offset.magnitude > patrolRadius + patrolSampleRadius)
            {
                continue;
            }

            if (!agent.SetDestination(hit.position))
            {
                continue;
            }

            hasPatrolDestination = true;

            return true;
        }

        return false;
    }

    private void StartPatrolWait()
    {
        hasPatrolDestination = false;
        isWaitingAtPatrolPoint = true;

        float minWait = Mathf.Min(
            patrolMinWaitTime,
            patrolMaxWaitTime
        );

        float maxWait = Mathf.Max(
            patrolMinWaitTime,
            patrolMaxWaitTime
        );

        patrolWaitEndTime =
            Time.time + Random.Range(minWait, maxWait);

        agent.isStopped = true;
        animationController?.PlayIdle();
    }

    // ========================================
    // 回転
    // ========================================

    private void RotateTowardsDirection(Vector3 direction)
    {
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            turnSpeed * Time.deltaTime
        );
    }

    // ========================================
    // 攻撃
    // ========================================

    private void StartAttack()
    {
        if (isDead || isHitReacting || isAttacking)
        {
            return;
        }

        isAttacking = true;
        attackStartTime = Time.time;
        lastAttackTime = Time.time;

        // 攻撃判定は振りかぶりの間は出さず、攻撃判定の区間に入ってから出す
        hasStartedHit = false;
        hasEndedHit = false;

        agent.isStopped = true;

        animationController?.PlayAttack();
    }

    /// <summary>
    /// 攻撃の進み具合に合わせて、攻撃判定を出す・消す。
    /// </summary>
    private void UpdateAttackHitbox(float elapsed)
    {
        float progress = attackWindow.GetProgress(elapsed);

        if (!hasStartedHit && attackWindow.IsInHitWindow(progress))
        {
            weaponHitbox?.BeginAttack();
            hasStartedHit = true;
        }

        if (hasStartedHit && !hasEndedHit && attackWindow.IsPastHitWindow(progress))
        {
            weaponHitbox?.EndAttack();
            hasEndedHit = true;
        }
    }

    private void EndAttack()
    {
        isAttacking = false;

        weaponHitbox?.EndAttack();

        if (!isDead && !isHitReacting && agent.isOnNavMesh)
        {
            agent.isStopped = false;
        }
    }

    // ========================================
    // 被ダメージ
    // ========================================

    public void OnDamaged()
    {
        if (isDead)
        {
            return;
        }

        // 一度怯んだら、しばらくは怯まない（ダメージは受ける）。
        // 攻撃も中断されないので、殴り続けていると反撃を受ける。
        if (Time.time < nextFlinchTime)
        {
            return;
        }

        nextFlinchTime = Time.time + flinchCooldown;

        EndAttack();

        isHitReacting = true;
        hurtStartTime = Time.time;

        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
        }

        animationController?.PlayHurt();
    }

    private void EndHitReaction()
    {
        isHitReacting = false;

        animationController?.EndHurt();

        if (!isDead && agent.isOnNavMesh)
        {
            agent.isStopped = false;
        }
    }

    // ========================================
    // 死亡
    // ========================================

    public void OnDeath()
    {
        if (isDead)
        {
            return;
        }

        isDead = true;
        isPlayerDetected = false;
        isAttacking = false;
        isHitReacting = false;

        weaponHitbox?.EndAttack();

        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        agent.enabled = false;

        if (rb != null)
        {
            // 物理演算が有効な場合のみ速度をリセットする
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            // 敵の位置を固定する
            rb.constraints |= RigidbodyConstraints.FreezePosition;
        }

        animationController?.PlayDeath();

        GameLog.Log(
            $"{gameObject.name}: 死亡処理を開始しました。",
            this
        );
    }

    // ========================================
    // デバッグ表示
    // ========================================

    private void OnDrawGizmosSelected()
    {
        // 索敵範囲
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        // 巡回範囲
        Gizmos.color = Color.cyan;

        Vector3 center = Application.isPlaying
            ? patrolCenter
            : transform.position;

        Gizmos.DrawWireSphere(center, patrolRadius);
    }

    private void OnDisable()
    {
        weaponHitbox?.EndAttack();
    }
}
