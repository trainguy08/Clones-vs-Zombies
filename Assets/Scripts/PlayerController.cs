using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] internal float speed = 8f;
    [SerializeField] private float rotationSpeed = 15f;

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

    [Header("Weapon Inventory (Max 2)")]
    [SerializeField] private List<GameObject> inventory = new List<GameObject>();
    private int currentWeaponIndex = 0;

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
        // Start completely unarmed
        inventory.Clear();
        currentWeaponIndex = 0;
    }

    private void Update()
    {
        HandleWeaponSwitchInput();
        HandleLungeInput();

        if (isLunging) return;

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
        HandleMouseLook();

        if (animator != null)
        {
            animator.SetFloat("leftAndRight", moveStrafeLeftRight);
            animator.SetFloat("forwardAndBackward", moveForwardBackward);
        }
    }

    private void HandleWeaponSwitchInput()
    {
        if (inventory.Count <= 1) return;

        if (Input.GetKeyDown(KeyCode.Alpha1) && currentWeaponIndex != 0)
        {
            currentWeaponIndex = 0;
            UpdateActiveWeaponDisplay();
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2) && inventory.Count > 1 && currentWeaponIndex != 1)
        {
            currentWeaponIndex = 1;
            UpdateActiveWeaponDisplay();
        }
    }

    private void UpdateActiveWeaponDisplay()
    {
        for (int i = 0; i < inventory.Count; i++)
        {
            if (inventory[i] != null)
            {
                inventory[i].SetActive(i == currentWeaponIndex);
            }
        }
    }

    public void PickUpExistingWeapon(MonoBehaviour weaponComponent)
    {
        if (weaponComponent == null || inventory.Contains(weaponComponent.gameObject)) return;

        GameObject newWeaponObj = weaponComponent.gameObject;

        if (inventory.Count >= 2)
        {
            GameObject oldWeaponObj = inventory[currentWeaponIndex];
            if (oldWeaponObj != null)
            {
                Pistol oldPistol = oldWeaponObj.GetComponent<Pistol>();
                if (oldPistol != null) oldPistol.DropToGround(transform.forward * 3f + Vector3.up * 2f);

                Sniper oldSniper = oldWeaponObj.GetComponent<Sniper>();
                if (oldSniper != null) oldSniper.DropToGround(transform.forward * 3f + Vector3.up * 2f);
            }

            // Equip the new weapon
            Pistol newPistol = newWeaponObj.GetComponent<Pistol>();
            if (newPistol != null) newPistol.EquipToPlayer(gameObject);

            Sniper newSniper = newWeaponObj.GetComponent<Sniper>();
            if (newSniper != null) newSniper.EquipToPlayer(gameObject);

            inventory[currentWeaponIndex] = newWeaponObj;
        }
        else
        {
            Pistol newPistol = newWeaponObj.GetComponent<Pistol>();
            if (newPistol != null) newPistol.EquipToPlayer(gameObject);

            Sniper newSniper = newWeaponObj.GetComponent<Sniper>();
            if (newSniper != null) newSniper.EquipToPlayer(gameObject);

            inventory.Add(newWeaponObj);
            currentWeaponIndex = inventory.Count - 1;
        }

        UpdateActiveWeaponDisplay();
    }
    private void FixedUpdate()
    {
        if (isLunging) return;

        Transform camTransform = Camera.main.transform;
        Vector3 camForward = camTransform.forward;
        Vector3 camRight = camTransform.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 moveDirection = (camForward * moveForwardBackward) + (camRight * moveStrafeLeftRight);

        Vector3 currentVelocity = rb.velocity;
        currentVelocity.x = moveDirection.x * speed;
        currentVelocity.z = moveDirection.z * speed;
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

    private void HandleMouseLook()
    {
        Transform camTransform = Camera.main.transform;

        Vector3 camForward = camTransform.forward;
        camForward.y = 0f;
        camForward.Normalize();

        if (camForward.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(camForward);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * 100f * Time.deltaTime);
        }
    }

    private void HandleLungeInput()
    {
        if (!isGrounded) return;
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
        if (itemPrefab == null || CloneBehavior.totalClonesCreated >= maxClones)
        {
            Debug.Log("Lifetime clone limit permanently reached! Cannot lunge.");
            yield break;
        }

        isLunging = true;
        lastLungeTime = Time.time;

        GameObject newClone = Instantiate(itemPrefab, transform.position, transform.rotation);
        CloneBehavior.totalClonesCreated++;
        Debug.Log($"Clone spawned from player! Lifetime total: {CloneBehavior.totalClonesCreated}/{maxClones}");

        // Pass the currently active weapon to the clone if the player is holding one
        if (inventory.Count > 0 && inventory[currentWeaponIndex] != null)
        {
            GameObject activeWeapon = inventory[currentWeaponIndex];
            Transform cloneHandSocket = FindChildByName(newClone.transform, "HandSocket");
            if (cloneHandSocket != null)
            {
                GameObject clonedWeapon = Instantiate(activeWeapon, cloneHandSocket.position, cloneHandSocket.rotation, cloneHandSocket);
                clonedWeapon.SetActive(true);

                Pistol clonePistol = clonedWeapon.GetComponent<Pistol>();
                if (clonePistol != null)
                {
                    clonePistol.EquipToPlayer(newClone);
                }
            }
        }

        bool useGravityOriginal = rb.useGravity;
        rb.useGravity = false;

        Vector3 lungeVel = new Vector3(direction * lungeSpeed, lungeUpwardPower, 0f);
        rb.velocity = lungeVel;

        yield return new WaitForSeconds(lungeDuration);

        rb.useGravity = useGravityOriginal;
        isLunging = false;
    }

    private Transform FindChildByName(Transform parent, string targetName)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == targetName) return child;
        }
        return null;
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
        gameObject.tag = "Untagged";

        FullMovementCamera cam = null;
        if (Camera.main != null)
        {
            cam = Camera.main.GetComponent<FullMovementCamera>();
        }

        CloneBehavior[] allClones = FindObjectsOfType<CloneBehavior>();

        if (allClones.Length > 0)
        {
            CloneBehavior nearestClone = null;
            float shortestDistance = Mathf.Infinity;

            foreach (CloneBehavior clone in allClones)
            {
                if (clone == null) continue;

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

                if (ZombieSpawner.Instance != null)
                {
                    ZombieSpawner.Instance.SetActivePlayer(nearestClone.gameObject);
                }
            }
        }
        else
        {
            Debug.Log("No clones available in the scene! Game Over.");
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