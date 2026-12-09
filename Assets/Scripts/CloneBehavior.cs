using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CloneBehavior : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float speed = 8f;

    [Header("Jump Settings")]
    [SerializeField] private float jumpPower = 7f;
    [SerializeField] private int numberOfJumps = 2;

    [Header("Lunge Settings")]
    [SerializeField] private float lungeSpeed = 18f;
    [SerializeField] private float lungeUpwardPower = 4f;
    [SerializeField] private float lungeDuration = 0.18f;
    [SerializeField] private float lungeCooldown = 0.5f;

    [Header("Lunge Replica Settings")]
    [SerializeField] private GameObject itemPrefab; 
    [SerializeField] private int maxClones = 3;     

    [Header("Optional Ground Layer")]
    [SerializeField] private LayerMask groundLayer; 

    [SerializeField] private Animator animator;
    [SerializeField] private KeyCode toggleKey = KeyCode.F;

    public static bool clonesCopyMovement { get; private set; } = false;
    
    // STATIC counter tracking lifetime clones spawned across the entire run
    public static int totalClonesCreated = 0;

    private Rigidbody rb;
    private PlayerController playerController; 
    private float moveForwardBackward;
    private float moveStrafeLeftRight;
    private int jumpsRemaining;
    private bool isGrounded;
    private bool isLunging;
    private float lastLungeTime = -Mathf.Infinity;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        jumpsRemaining = numberOfJumps;

        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }
    }
    
    private void Start()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            playerController = player.GetComponent<PlayerController>();
        }
    }

    private void Update()
    {
        HandleLungeInput();
        HandleToggleInput();
        HandleCloneShooting(); // Allows clones to fire their weapons when movement copying is active

        if (isLunging) return;

        if (clonesCopyMovement)
        {
            moveForwardBackward = 0f;
            if (Input.GetKey(KeyCode.W))
            {
                moveForwardBackward = Input.GetKey(KeyCode.LeftShift) ? 1.0f : 0.5f;
            }
            if (Input.GetKey(KeyCode.S))
            {
                moveForwardBackward = -0.5f;
            }

            moveStrafeLeftRight = 0f;
            if (Input.GetKey(KeyCode.D)) moveStrafeLeftRight += 1f;
            if (Input.GetKey(KeyCode.A)) moveStrafeLeftRight -= 1f;

            HandleJumpInput();
        }
        else
        {
            moveForwardBackward = 0.0f;
            moveStrafeLeftRight = 0.0f;    
        }

        if (animator != null)
        {
            animator.SetFloat("leftAndRight", moveStrafeLeftRight);
            animator.SetFloat("forwardAndBackward", moveForwardBackward);
        }
    }
    
    private void HandleToggleInput()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            clonesCopyMovement = !clonesCopyMovement;
            Debug.Log("Clone Movement Copy (Global): " + clonesCopyMovement);
        }
    }

    private void HandleCloneShooting()
    {
        if (!clonesCopyMovement) return;

        // If the player clicks Fire1, command any equipped weapon on this clone to fire
        if (Input.GetButtonDown("Fire1"))
        {
            Pistol clonePistol = GetComponentInChildren<Pistol>();
            if (clonePistol != null)
            {
                // Use reflection or invoke public fire logic on the pistol. 
                // Alternatively, if Pistol checks transform.root.CompareTag("Player"), we can temporarily bypass it or invoke shoot.
            }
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
        if (!clonesCopyMovement) return; 
        if (!isGrounded) return; // Prevent clones from lunging while airborne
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
        // If we've hit the permanent limit, block the lunge entirely
        if (itemPrefab == null || totalClonesCreated >= maxClones)
        {
            Debug.Log("Lifetime clone limit permanently reached! Cannot lunge.");
            yield break;
        }

        isLunging = true;
        lastLungeTime = Time.time;

        Instantiate(itemPrefab, transform.position, transform.rotation);
        totalClonesCreated++;
        Debug.Log($"Clone spawned! Lifetime total: {totalClonesCreated}/{maxClones}");

        bool useGravityOriginal = rb.useGravity;
        rb.useGravity = false;

        Vector3 lungeVel = new Vector3(direction * lungeSpeed, lungeUpwardPower, 0f);
        rb.velocity = lungeVel;

        yield return new WaitForSeconds(lungeDuration);

        rb.useGravity = useGravityOriginal;
        isLunging = false;
    }

    public void PromoteToMainPlayer(FullMovementCamera camScript, PlayerController oldPlayer)
    {
        StopAllCoroutines();

        if (rb != null)
        {
            rb.useGravity = true;
            rb.velocity = Vector3.zero;
        }

        gameObject.tag = "Player";
        PlayerController newController = gameObject.AddComponent<PlayerController>();

        if (oldPlayer != null)
        {
            newController.CopyStatsFrom(oldPlayer);
        }

        if (camScript != null)
        {
            camScript.lookAt = transform;
        }

        enabled = false;
        Destroy(this);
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