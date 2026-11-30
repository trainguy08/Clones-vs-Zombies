using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class EnemyFollow : MonoBehaviour
{
    [Header("Chase Settings")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private float detectionRange = 12f;
    [SerializeField] private float stoppingDistance = 1.2f;
    [SerializeField] private float rotationSpeed = 10f;

    [Header("Attack & Knockback Settings")]
    [SerializeField] private int attackDamage = 15;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float attackRange = 1.8f;
    [SerializeField] private float knockbackForce = 12f;
    [SerializeField] private float knockbackUpwardForce = 4f;

    [Header("Targeting Tags")]
    [SerializeField] private string playerTag = "Player";

    private Rigidbody rb;
    private Transform currentNearestTarget;
    private GameObject touchedTarget;
    private float lastAttackTime = -Mathf.Infinity;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        FindNearestTarget();

        // Clear stale contact reference if the touched object was destroyed or is no longer the active target
        if (touchedTarget == null || currentNearestTarget == null || touchedTarget.transform != currentNearestTarget)
        {
            touchedTarget = null;
        }

        HandleAttack();
    }

    private void FixedUpdate()
    {
        if (currentNearestTarget == null || touchedTarget != null)
        {
            StopMovement();
            return;
        }

        Vector3 directionToTarget = currentNearestTarget.position - transform.position;
        directionToTarget.y = 0f;
        float distance = directionToTarget.magnitude;

        if (distance <= detectionRange && distance > stoppingDistance)
        {
            Vector3 moveDir = directionToTarget.normalized;

            Quaternion targetRotation = Quaternion.LookRotation(moveDir);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRotation, rotationSpeed * Time.fixedDeltaTime));

            Vector3 currentVelocity = rb.velocity;
            currentVelocity.x = moveDir.x * moveSpeed;
            currentVelocity.z = moveDir.z * moveSpeed;
            rb.velocity = currentVelocity;
        }
        else
        {
            StopMovement();
        }
    }

    private void HandleAttack()
    {
        if (currentNearestTarget == null) return;
        if (Time.time < lastAttackTime + attackCooldown) return;

        float distance = Vector3.Distance(transform.position, currentNearestTarget.position);
        if (distance <= attackRange)
        {
            AttackTarget(currentNearestTarget.gameObject);
        }
    }

    private void AttackTarget(GameObject target)
    {
        lastAttackTime = Time.time;

        PlayerHealth targetHealth = target.GetComponent<PlayerHealth>();
        if (targetHealth != null)
        {
            targetHealth.TakeDamage(attackDamage);
        }

        Rigidbody targetRb = target.GetComponent<Rigidbody>();
        if (targetRb != null)
        {
            Vector3 pushDirection = (target.transform.position - transform.position);
            pushDirection.y = 0f;
            pushDirection = pushDirection.normalized;

            Vector3 knockbackVector = (pushDirection * knockbackForce) + (Vector3.up * knockbackUpwardForce);
            targetRb.AddForce(knockbackVector, ForceMode.Impulse);
        }
    }

    private void FindNearestTarget()
    {
        Transform closest = null;
        float shortestDistance = Mathf.Infinity;

        GameObject[] players = GameObject.FindGameObjectsWithTag(playerTag);
        foreach (GameObject player in players)
        {
            float dist = Vector3.Distance(transform.position, player.transform.position);
            if (dist < shortestDistance)
            {
                shortestDistance = dist;
                closest = player.transform;
            }
        }

        CloneBehavior[] clones = FindObjectsOfType<CloneBehavior>();
        foreach (CloneBehavior clone in clones)
        {
            float dist = Vector3.Distance(transform.position, clone.transform.position);
            if (dist < shortestDistance)
            {
                shortestDistance = dist;
                closest = clone.transform;
            }
        }

        currentNearestTarget = (shortestDistance <= detectionRange) ? closest : null;
    }

    private void StopMovement()
    {
        Vector3 currentVelocity = rb.velocity;
        currentVelocity.x = 0f;
        currentVelocity.z = 0f;
        rb.velocity = currentVelocity;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.transform == currentNearestTarget || collision.gameObject.CompareTag(playerTag) || collision.gameObject.GetComponent<CloneBehavior>() != null)
        {
            touchedTarget = collision.gameObject;
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject == touchedTarget)
        {
            touchedTarget = null;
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