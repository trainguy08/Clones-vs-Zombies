using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Pistol : MonoBehaviour
{
    [Header("Gun Stats")]
    [SerializeField] public int damage = 25;
    [SerializeField] private float range = 50f;
    [SerializeField] private float fireRate = 0.35f;

    [Header("References")]
    [SerializeField] private Transform muzzlePoint;
    [SerializeField] private ParticleSystem muzzleFlash;

    [Header("Hand Grip Offset (Editable in Real-Time)")]
    [SerializeField] private Vector3 gripLocalPosition = Vector3.zero;
    [SerializeField] private Vector3 gripLocalEulerAngles = Vector3.zero;

    private bool isEquipped = false;
    private float nextFireTime = 0f;
    private float nextPickupTime = 0f; // Prevents instantly re-picking up a gun you just dropped
    private Animator ownerAnimator;
    private Collider pickupCollider;

    private void Awake()
    {
        pickupCollider = GetComponent<Collider>();
        pickupCollider.isTrigger = true;
    }

    private void Update()
    {
        if (!isEquipped) return;
        if (!gameObject.activeSelf) return;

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

        bool canFire = transform.root.CompareTag("Player") || (CloneBehavior.clonesCopyMovement && transform.root.CompareTag("Clone"));

        if (canFire && Input.GetButtonDown("Fire1") && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireRate;
            Shoot();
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
            else
            {
                EquipToPlayer(other.gameObject);
            }
        }
    }

    public void EquipToPlayer(GameObject player)
    {
        Transform handSocket = FindChildByName(player.transform, "HandSocket");
        if (handSocket == null)
        {
            Debug.LogWarning("No 'HandSocket' found on " + player.name + "! Attaching to player root.");
            handSocket = player.transform;
        }

        isEquipped = true;
        pickupCollider.enabled = false;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        transform.SetParent(handSocket);
        transform.localPosition = gripLocalPosition;
        transform.localRotation = Quaternion.Euler(gripLocalEulerAngles);

        ownerAnimator = player.GetComponentInChildren<Animator>();
    }

    public void DropToGround(Vector3 tossForce)
    {
        isEquipped = false;
        nextPickupTime = Time.time + 1.0f; // 1-second grace period before it can be picked up again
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

        Vector3 gunOrigin = muzzlePoint != null ? muzzlePoint.position : transform.position;
        bool isClone = transform.root.CompareTag("Clone");
        Vector3 shootDirection = isClone ? transform.root.forward : Camera.main.transform.forward;

        Ray aimRay = new Ray(gunOrigin, shootDirection);
        Debug.DrawRay(aimRay.origin, aimRay.direction * range, Color.green, 2f);

        RaycastHit[] hits = Physics.RaycastAll(aimRay, range);
        System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.CompareTag("Player") || hit.collider.CompareTag("Clone") || hit.collider.GetComponent<Pistol>() != null || hit.collider.transform.root == transform.root)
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