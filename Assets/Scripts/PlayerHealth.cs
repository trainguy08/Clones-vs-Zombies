using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private int maxHealth = 100;
    private int currentHealth;

    [Header("UI Reference")]
    [SerializeField] private Slider healthBarSlider;

    [Header("Collision Settings")]
    [SerializeField] private string enemyTag = "Enemy";
    [SerializeField] private int defaultContactDamage = 10;

    private void Start()
    {
        currentHealth = maxHealth;

        if (healthBarSlider != null)
        {
            healthBarSlider.maxValue = maxHealth;
            healthBarSlider.value = currentHealth;
        }
    }

    public void TakeDamage(int damageAmount)
    {
        currentHealth -= damageAmount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        UpdateHealthUI();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void UpdateHealthUI()
    {
        if (healthBarSlider != null)
        {
            healthBarSlider.value = currentHealth;
        }
    }

    private void Die()
    {
        Debug.Log("Player health reached 0. Transferring soul to nearest clone!");

        // Trigger soul transfer to the nearest clone
        PlayerController controller = GetComponent<PlayerController>();
        if (controller != null)
        {
            controller.DieAndSwitchToNearestClone();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag(enemyTag))
        {
            TakeDamage(defaultContactDamage);
            Debug.Log($"Collided with enemy! Current Health: {currentHealth}");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(enemyTag))
        {
            TakeDamage(defaultContactDamage);
            Debug.Log($"Triggered by enemy! Current Health: {currentHealth}");
        }
    }
}