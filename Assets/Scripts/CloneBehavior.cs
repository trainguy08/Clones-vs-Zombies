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
    public bool clonesCopyMovement { get; private set; } = false;

    private Rigidbody rb;
    private PlayerController playerController; 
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
            Debug.Log("Clone Movement Copy: " + clonesCopyMovement);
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
        if ((Time.time < lastLungeTime + lungeCooldown) && !isGrounded) return;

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

    // Promotes this clone into the main player upon soul transfer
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