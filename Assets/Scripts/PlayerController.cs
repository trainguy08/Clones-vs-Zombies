using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] internal float speed = 8f;

    [Header("Jump Settings")]
    [SerializeField] internal float jumpPower = 7f;
    [SerializeField] internal int numberOfJumps = 2;

    [Header("Lunge Settings")]
    [SerializeField] internal float lungeSpeed = 18f;
    [SerializeField] internal float lungeUpwardPower = 4f;
    [SerializeField] internal float lungeDuration = 0.18f;
    [SerializeField] internal float lungeCooldown = 0.5f;

    [Header("Lunge Replica Settings")]
    [SerializeField] internal GameObject itemPrefab;
    [SerializeField] internal int maxClones = 3;

    [Header("Optional Ground Layer")]
    [SerializeField] private LayerMask groundLayer;

    [SerializeField] private Animator animator;

    private Rigidbody rb;
    private float moveForwardBackward;
    private float moveStrafeLeftRight;
    private int jumpsRemaining;
    private bool isGrounded;
    private bool isLunging;
    private float lastLungeTime = -Mathf.Infinity;

    private List<GameObject> activeClones = new List<GameObject>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        jumpsRemaining = numberOfJumps;

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
    }

    private void Update()
    {
        HandleLungeInput();

        if (isLunging) return;

        moveForwardBackward = 0f;
        if (Input.GetKey(KeyCode.W)) moveForwardBackward += 0.5f;
        if (Input.GetKey(KeyCode.W) && Input.GetKey(KeyCode.LeftShift)) moveForwardBackward += 1.0f;
        if (Input.GetKey(KeyCode.S)) moveForwardBackward -= 0.5f;

        moveStrafeLeftRight = 0f;
        if (Input.GetKey(KeyCode.D)) moveStrafeLeftRight += 1f;
        if (Input.GetKey(KeyCode.A)) moveStrafeLeftRight -= 1f;

        HandleJumpInput();

        if (animator != null)
        {
            animator.SetFloat("leftAndRight", moveStrafeLeftRight);
            animator.SetFloat("forwardAndBackward", moveForwardBackward);
        }
    }

    private void FixedUpdate()
    {
        if (isLunging) return;

        Vector3 currentVelocity = rb.velocity;
        currentVelocity.x = moveStrafeLeftRight * speed;
        currentVelocity.z = moveForwardBackward * speed;
        rb.velocity = currentVelocity;
    }

    private void HandleJumpInput()
    {
        if (Input.GetButtonDown("Jump") && jumpsRemaining > 0)
        {
            Vector3 currentVelocity = rb.velocity;
            currentVelocity.y = 0f;
            rb.velocity = currentVelocity;

            rb.AddForce(Vector3.up * jumpPower, ForceMode.Impulse);
            jumpsRemaining--;
            isGrounded = false;
        }
    }

    private void HandleLungeInput()
    {
        if (Time.time < lastLungeTime + lungeCooldown) return;

        bool enterPressed = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
        bool enterHeld = Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter);

        bool aPressed = Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
        bool aHeld = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);

        bool dPressed = Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
        bool dHeld = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);

        if ((enterPressed && aHeld) || (aPressed && enterHeld))
        {
            StartCoroutine(PerformLunge(-1f));
        }
        else if ((enterPressed && dHeld) || (dPressed && enterHeld))
        {
            StartCoroutine(PerformLunge(1f));
        }
    }

    private IEnumerator PerformLunge(float direction)
    {
        isLunging = true;
        lastLungeTime = Time.time;

        if (itemPrefab != null)
        {
            activeClones.RemoveAll(clone => clone == null);

            while (activeClones.Count >= maxClones)
            {
                GameObject oldestClone = activeClones[0];
                activeClones.RemoveAt(0);
                if (oldestClone != null)
                {
                    Destroy(oldestClone);
                }
            }

            GameObject newClone = Instantiate(itemPrefab, transform.position, transform.rotation);
            activeClones.Add(newClone);
        }

        bool useGravityOriginal = rb.useGravity;
        rb.useGravity = false;

        Vector3 lungeVel = new Vector3(direction * lungeSpeed, lungeUpwardPower, 0f);
        rb.velocity = lungeVel;

        yield return new WaitForSeconds(lungeDuration);

        rb.useGravity = useGravityOriginal;
        isLunging = false;
    }

    public void CopyStatsFrom(PlayerController other)
    {
        this.speed = other.speed;
        this.jumpPower = other.jumpPower;
        this.numberOfJumps = other.numberOfJumps;
        this.jumpsRemaining = other.numberOfJumps;
        this.lungeSpeed = other.lungeSpeed;
        this.lungeUpwardPower = other.lungeUpwardPower;
        this.lungeDuration = other.lungeDuration;
        this.lungeCooldown = other.lungeCooldown;
        this.itemPrefab = other.itemPrefab;
        this.maxClones = other.maxClones;
    }

    public void DieAndSwitchToNearestClone()
    {
        FullMovementCamera cam = Camera.main.GetComponent<FullMovementCamera>();
        CloneBehavior[] allClones = FindObjectsOfType<CloneBehavior>();

        if (allClones.Length > 0)
        {
            CloneBehavior nearestClone = null;
            float shortestDistance = Mathf.Infinity;

            foreach (CloneBehavior clone in allClones)
            {
                float distanceToClone = Vector3.Distance(transform.position, clone.transform.position);
                if (distanceToClone < shortestDistance)
                {
                    shortestDistance = distanceToClone;
                    nearestClone = clone;
                }
            }

            if (nearestClone != null)
            {
                nearestClone.PromoteToMainPlayer(cam, this);
            }
        }
        else
        {
            Debug.Log("No clones available! Game Over.");
        }

        Destroy(gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        foreach (ContactPoint contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                isGrounded = true;
                jumpsRemaining = numberOfJumps;
                break;
            }
        }
    }
}