using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Rigidbody))]
public class EnemyFollow : MonoBehaviour
{
    [Header("Chase Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float detectionRange = 12f;
    [SerializeField] private float stoppingDistance = 1.5f;
    [SerializeField] private float turnSpeed = 8f;

    [Header("Attack & Knockback Settings")]
    [SerializeField] private int attackDamage = 15;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float attackRange = 2.0f;
    [SerializeField] private float knockbackForce = 12f;
    [SerializeField] private float knockbackUpwardForce = 4f;

    [Header("Targeting Tags")]
    [SerializeField] private string playerTag = "Player";

    private NavMeshAgent agent;
    private Rigidbody rb;
    private Animator animator;
    private Transform currentNearestTarget;
    private float lastAttackTime = -Mathf.Infinity;

    private static readonly int IsWalkingHash = Animator.StringToHash("isWalking");
    private static readonly int AttackHash = Animator.StringToHash("Attack");

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>();

        agent.speed = moveSpeed;
        agent.stoppingDistance = stoppingDistance;

        if (rb != null)
        {
            rb.isKinematic = true;
        }
    }

    private void Update()
    {
        FindNearestTarget();
        HandleMovement();
        HandleAttack();
        UpdateAnimations();
    }

    private void HandleMovement()
    {
        if (currentNearestTarget == null)
        {
            agent.isStopped = true;
            return;
        }

        float distance = Vector3.Distance(transform.position, currentNearestTarget.position);

        // If outside stopping distance, chase the target. If inside, stop agent and face target manually.
        if (distance > stoppingDistance)
        {
            agent.isStopped = false;
            agent.SetDestination(currentNearestTarget.position);
        }
        else
        {
            agent.isStopped = true;
            FaceTarget(currentNearestTarget.position);
        }
    }

    private void FaceTarget(Vector3 targetPosition)
    {
        Vector3 direction = (targetPosition - transform.position);
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * turnSpeed);
        }
    }

    private void HandleAttack()
    {
        if (currentNearestTarget == null) return;
        if (Time.time < lastAttackTime + attackCooldown) return;

        float sqrDistance = (currentNearestTarget.position - transform.position).sqrMagnitude;
        if (sqrDistance <= attackRange * attackRange)
        {
            AttackTarget(currentNearestTarget.gameObject);
        }
    }

    private void AttackTarget(GameObject target)
    {
        lastAttackTime = Time.time;

        if (animator != null)
        {
            animator.SetTrigger(AttackHash);
        }

        if (target.TryGetComponent(out PlayerHealth targetHealth))
        {
            targetHealth.TakeDamage(attackDamage);
        }

        if (target.TryGetComponent(out Rigidbody targetRb))
        {
            Vector3 pushDirection = (target.transform.position - transform.position);
            pushDirection.y = 0f;
            pushDirection.Normalize();

            Vector3 knockbackVector = (pushDirection * knockbackForce) + (Vector3.up * knockbackUpwardForce);
            targetRb.AddForce(knockbackVector, ForceMode.Impulse);
        }
    }

    private void UpdateAnimations()
    {
        if (animator == null) return;

        // Drive walk animation based on whether the agent is actively moving
        bool isMoving = !agent.isStopped && agent.velocity.sqrMagnitude > 0.1f;
        animator.SetBool(IsWalkingHash, isMoving);
    }

    private void FindNearestTarget()
    {
        Transform closest = null;
        float shortestSqrDistance = detectionRange * detectionRange;

        GameObject[] players = GameObject.FindGameObjectsWithTag(playerTag);
        foreach (GameObject player in players)
        {
            EvaluateCandidate(player.transform, ref closest, ref shortestSqrDistance);
        }

        CloneBehavior[] clones = FindObjectsByType<CloneBehavior>(FindObjectsSortMode.None);
        foreach (CloneBehavior clone in clones)
        {
            EvaluateCandidate(clone.transform, ref closest, ref shortestSqrDistance);
        }

        currentNearestTarget = (shortestSqrDistance <= detectionRange * detectionRange) ? closest : null;
    }

    private void EvaluateCandidate(Transform candidate, ref Transform closest, ref float shortestSqrDistance)
    {
        if (candidate == null) return;

        float sqrDist = (candidate.position - transform.position).sqrMagnitude;
        if (sqrDist < shortestSqrDistance)
        {
            shortestSqrDistance = sqrDist;
            closest = candidate;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}