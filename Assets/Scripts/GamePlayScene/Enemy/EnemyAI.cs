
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

    [Header("移動設定")]
    [SerializeField] private float moveSpeed = 3.5f;
    [SerializeField] private float turnSpeed = 360f;
    [SerializeField] private float destinationUpdateInterval = 0.2f;

    [Header("攻撃設定")]
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float attackFallbackDuration = 1.2f;

    [Header("被ダメージ設定")]
    [SerializeField] private float hurtFallbackDuration = 0.8f;

    private NavMeshAgent agent;

    private float nextDestinationUpdateTime;
    private float lastAttackTime;
    private float attackStartTime;
    private float hurtStartTime;

    private bool isAttacking;
    private bool isHitReacting;
    private bool isDead;

    public bool IsDead => isDead;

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
        agent.updateRotation = false;

        weaponHitbox?.EndAttack();
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
    }

    private void Update()
    {
        if (isDead)
        {
            return;
        }

        if (target == null || !agent.isOnNavMesh)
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

        // 攻撃アニメーションの終了を待つ
        if (isAttacking)
        {
            if (animationController != null &&
                animationController.IsAttackAnimationFinished())
            {
                EndAttack();
            }
            else if (Time.time - attackStartTime >= attackFallbackDuration)
            {
                EndAttack();
            }
            else
            {
                return;
            }
        }

        RotateTowardsTarget();

        float distance =
            Vector3.Distance(transform.position, target.position);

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

    private void RotateTowardsTarget()
    {
        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            turnSpeed * Time.deltaTime
        );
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

    private void StartAttack()
    {
        if (isDead || isHitReacting || isAttacking)
        {
            return;
        }

        isAttacking = true;
        attackStartTime = Time.time;
        lastAttackTime = Time.time;

        agent.isStopped = true;

        weaponHitbox?.BeginAttack();
        animationController?.PlayAttack();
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

    public void OnDamaged()
    {
        if (isDead)
        {
            return;
        }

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

    public void OnDeath()
    {
        if (isDead)
        {
            return;
        }

        // 死亡状態にする
        isDead = true;
        isAttacking = false;
        isHitReacting = false;

        // 攻撃判定を無効化
        weaponHitbox?.EndAttack();

        // NavMeshAgentを停止
        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        agent.enabled = false;

        // Rigidbodyの速度をゼロにし、位置を固定する
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            rb.constraints |= RigidbodyConstraints.FreezePosition;
        }

        // 死亡アニメーションを再生
        animationController?.PlayDeath();

        Debug.Log(
            $"{gameObject.name}: 死亡処理を開始しました。",
            this
        );
    }

    private void OnDisable()
    {
        weaponHitbox?.EndAttack();
    }
}
