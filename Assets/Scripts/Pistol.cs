using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Pistol : MonoBehaviour
{
    [Header("Gun Stats")]
    [SerializeField] private int damage = 25;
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

        // If the owner died and a clone was promoted, transfer the gun to the new player
        if (transform.parent == null || !transform.root.CompareTag("Player"))
        {
            GameObject activePlayer = GameObject.FindGameObjectWithTag("Player");
            if (activePlayer != null)
            {
                EquipToPlayer(activePlayer);
            }
            return;
        }

        // Continuously apply live grip offsets so tweaking them in the Inspector updates the hand placement immediately
        transform.localPosition = gripLocalPosition;
        transform.localRotation = Quaternion.Euler(gripLocalEulerAngles);

        if (Input.GetButtonDown("Fire1") && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireRate;
            Shoot();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isEquipped) return;

        if (other.CompareTag("Player"))
        {
            EquipToPlayer(other.gameObject);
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

        // 1. Start at the gun's muzzle position
        Vector3 gunOrigin = muzzlePoint != null ? muzzlePoint.position : transform.position;

        // 2. Fire straight forward along the camera's view direction (bypassing floor hit points)
        Vector3 shootDirection = Camera.main.transform.forward;

        Ray aimRay = new Ray(gunOrigin, shootDirection);
        Debug.DrawRay(aimRay.origin, aimRay.direction * range, Color.green, 2f);

        // 3. Raycast forward into the scene
        RaycastHit[] hits = Physics.RaycastAll(aimRay, range);
        System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));

        foreach (RaycastHit hit in hits)
        {
            // Ignore player, clones, and the gun itself
            if (hit.collider.CompareTag("Player") || hit.collider.GetComponent<Pistol>() != null || hit.collider.transform.root == transform.root)
            {
                continue; 
            }

            Debug.Log($"Raycast hit: '{hit.collider.name}' (Tag: {hit.collider.tag})");

            EnemyHealth enemy = hit.collider.GetComponent<EnemyHealth>();
            if (enemy == null) enemy = hit.collider.GetComponentInParent<EnemyHealth>();
            if (enemy == null) enemy = hit.collider.GetComponentInChildren<EnemyHealth>();

            if (enemy != null)
            {
                Debug.Log("Successfully damaged enemy!");
                enemy.TakeDamage(damage);
            }
            else
            {
                Debug.LogWarning($"Hit non-enemy object: '{hit.collider.name}'");
            }

            break; // Stop at the first valid target hit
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