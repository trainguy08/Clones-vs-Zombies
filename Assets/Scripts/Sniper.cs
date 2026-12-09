using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Sniper : MonoBehaviour
{
    [Header("Gun Stats")]
    [SerializeField] public int damage = 100;
    [SerializeField] private float range = 150f;
    [SerializeField] private float fireRate = 1.2f;

    [Header("Sniper Scope Settings")]
    [SerializeField] private float zoomedFOV = 20f;
    [SerializeField] private float normalFOV = 60f;
    [SerializeField] private float zoomSpeed = 10f;

    [Header("References")]
    [SerializeField] private Transform muzzlePoint;
    [SerializeField] private ParticleSystem muzzleFlash;

    [Header("Hand Grip Offset (Editable in Real-Time)")]
    [SerializeField] private Vector3 gripLocalPosition = Vector3.zero;
    [SerializeField] private Vector3 gripLocalEulerAngles = Vector3.zero;

    private bool isEquipped = false;
    private bool isZoomed = false;
    private float nextFireTime = 0f;
    private float nextPickupTime = 0f;
    private Animator ownerAnimator;
    private Collider pickupCollider;
    private Camera mainCam;

    private void Awake()
    {
        pickupCollider = GetComponent<Collider>();
        pickupCollider.isTrigger = true;
        mainCam = Camera.main;
    }

    private void Update()
    {
        if (!isEquipped) return;

        if (!gameObject.activeSelf)
        {
            if (isZoomed) ToggleZoom(false);
            return;
        }

        bool isOwnerValid = transform.root.CompareTag("Player") || (CloneBehavior.clonesCopyMovement && transform.root.CompareTag("Clone"));

        if (transform.parent == null || !isOwnerValid)
        {
            GameObject activePlayer = GameObject.FindGameObjectWithTag("Player");
            if (activePlayer != null && transform.root.CompareTag("Player"))
            {
                EquipToPlayer(activePlayer);
            }
            return;
        }

        transform.localPosition = gripLocalPosition;
        transform.localRotation = Quaternion.Euler(gripLocalEulerAngles);

        bool isOwnerPlayer = transform.root.CompareTag("Player");

        // Toggle scope zoom on Right Click (Fire2)
        if (isOwnerPlayer && Input.GetButtonDown("Fire2"))
        {
            ToggleZoom(!isZoomed);
        }

        if (mainCam != null && isOwnerPlayer)
        {
            float targetFOV = isZoomed ? zoomedFOV : normalFOV;
            mainCam.fieldOfView = Mathf.Lerp(mainCam.fieldOfView, targetFOV, Time.deltaTime * zoomSpeed);
        }

        bool canFire = isOwnerPlayer || (CloneBehavior.clonesCopyMovement && transform.root.CompareTag("Clone"));

        if (canFire && Input.GetButtonDown("Fire1") && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireRate;
            Shoot();
        }
    }

    private void ToggleZoom(bool zoomState)
    {
        isZoomed = zoomState;
        SetPlayerModelVisible(!zoomState);
    }

    private void SetPlayerModelVisible(bool visible)
    {
        if (transform.root == null) return;

        foreach (Renderer r in transform.root.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer) continue;
            r.enabled = visible;
        }
    }

    private void OnDisable()
    {
        if (isZoomed)
        {
            isZoomed = false;
            SetPlayerModelVisible(true);
            if (mainCam != null) mainCam.fieldOfView = normalFOV;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isEquipped || Time.time < nextPickupTime) return;

        if (other.CompareTag("Player"))
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                player.PickUpExistingWeapon(this);
            }
        }
    }

    public void EquipToPlayer(GameObject player)
    {
        Transform handSocket = FindChildByName(player.transform, "HandSocket");
        if (handSocket == null)
        {
            handSocket = player.transform;
        }

        isEquipped = true;
        if (pickupCollider != null) pickupCollider.enabled = false;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        transform.SetParent(handSocket);
        transform.localPosition = gripLocalPosition;
        transform.localRotation = Quaternion.Euler(gripLocalEulerAngles);

        ownerAnimator = player.GetComponentInChildren<Animator>();
        mainCam = Camera.main;
    }

    public void DropToGround(Vector3 tossForce)
    {
        isEquipped = false;
        if (isZoomed)
        {
            isZoomed = false;
            SetPlayerModelVisible(true);
            if (mainCam != null) mainCam.fieldOfView = normalFOV;
        }

        nextPickupTime = Time.time + 1.0f;
        ownerAnimator = null;

        transform.SetParent(null);
        gameObject.SetActive(true);

        if (pickupCollider != null)
        {
            pickupCollider.enabled = true;
            pickupCollider.isTrigger = true;
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.AddForce(tossForce, ForceMode.Impulse);
        }
    }

    private void Shoot()
    {
        if (ownerAnimator != null)
        {
            ownerAnimator.SetTrigger("Shoot");
        }

        if (muzzleFlash != null)
        {
            muzzleFlash.Play();
        }

        // Fire from camera center when zoomed in (since model/muzzle is hidden), otherwise from muzzlePoint
        bool isClone = transform.root.CompareTag("Clone");
        Vector3 gunOrigin = (isZoomed && !isClone && mainCam != null)
            ? mainCam.transform.position
            : (muzzlePoint != null ? muzzlePoint.position : transform.position);

        Vector3 shootDirection = isClone ? transform.root.forward : mainCam.transform.forward;

        Ray aimRay = new Ray(gunOrigin, shootDirection);
        Debug.DrawRay(aimRay.origin, aimRay.direction * range, Color.red, 2f);

        RaycastHit[] hits = Physics.RaycastAll(aimRay, range);
        System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.CompareTag("Player") || hit.collider.CompareTag("Clone") || hit.collider.transform.root == transform.root)
            {
                continue;
            }

            EnemyHealth enemy = hit.collider.GetComponent<EnemyHealth>();
            if (enemy == null) enemy = hit.collider.GetComponentInParent<EnemyHealth>();
            if (enemy == null) enemy = hit.collider.GetComponentInChildren<EnemyHealth>();

            if (enemy != null)
            {
                enemy.TakeDamage(damage);
            }

            break;
        }
    }

    private Transform FindChildByName(Transform parent, string targetName)
    {
        foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == targetName) return child;
        }
        return null;
    }
}