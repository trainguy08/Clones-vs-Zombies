using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class ZombieSpawner : MonoBehaviour
{
    public static ZombieSpawner Instance { get; private set; }

    [System.Serializable]
    public class ZombieType
    {
        public string typeName = "Zombie";
        public GameObject zombiePrefab;
        [Tooltip("Minimum player level required before this specific zombie type can spawn")]
        public int minPlayerLevel = 1;
        [Tooltip("Higher weight = more common when eligible")]
        public float spawnWeight = 10f;
    }

    [Header("Zombie Types (Slot 1 = Easiest, Slot 5 = Hardest)")]
    public ZombieType zombieTier1 = new ZombieType { typeName = "Tier 1: Walker", minPlayerLevel = 1, spawnWeight = 10f };
    public ZombieType zombieTier2 = new ZombieType { typeName = "Tier 2: Runner", minPlayerLevel = 2, spawnWeight = 8f };
    public ZombieType zombieTier3 = new ZombieType { typeName = "Tier 3: Brute", minPlayerLevel = 4, spawnWeight = 6f };
    public ZombieType zombieTier4 = new ZombieType { typeName = "Tier 4: Spitter", minPlayerLevel = 6, spawnWeight = 4f };
    public ZombieType zombieTier5 = new ZombieType { typeName = "Tier 5: Boss", minPlayerLevel = 8, spawnWeight = 2f };

    [Header("Floor Spawn Area")]
    public Transform floorCenter;
    public Vector2 floorSize = new Vector2(80f, 80f);
    public float minDistanceFromPlayer = 12f;
    public int baseZombiesPerWave = 5;
    public int extraZombiesPerLevel = 3;

    [Header("Player & Weapon References")]
    public Transform playerTransform;
    public PlayerController playerController;
    public PlayerHealth playerHealth;
    public Pistol playerPistol;

    [Header("Leveling & Upgrade UI")]
    public int currentLevel = 1;
    public int currentXP = 0;
    public int xpToNextLevel = 50;
    public float xpScalingMultiplier = 1.35f;
    [Tooltip("Assign your Canvas Panel containing Speed, Health, and Weapon buttons")]
    public GameObject levelUpPanel;

    [Header("Upgrade Increments")]
    public float speedUpgradeAmount = 1.0f;
    public int healthUpgradeAmount = 25;
    public float weaponDamageUpgradeAmount = 10f;

    private int activeZombies = 0;
    private List<ZombieType> allTiers = new List<ZombieType>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Cache the 5 inspector slots into a list for easy filtering
        allTiers.Clear();
        allTiers.Add(zombieTier1);
        allTiers.Add(zombieTier2);
        allTiers.Add(zombieTier3);
        allTiers.Add(zombieTier4);
        allTiers.Add(zombieTier5);
    }

    private void Start()
    {
        if (levelUpPanel != null)
            levelUpPanel.SetActive(false);

        SpawnWave();
    }

    public void AddXP(int amount)
    {
        currentXP += amount;
        activeZombies = Mathf.Max(0, activeZombies - 1);

        if (currentXP >= xpToNextLevel)
        {
            LevelUp();
        }
        else if (activeZombies == 0)
        {
            SpawnWave();
        }
    }

    private void LevelUp()
    {
        currentXP -= xpToNextLevel;
        currentLevel++;
        xpToNextLevel = Mathf.RoundToInt(xpToNextLevel * xpScalingMultiplier);

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (levelUpPanel != null)
            levelUpPanel.SetActive(true);
    }

    // --- Hook these 3 methods to your UI Buttons' OnClick() events ---

    public void UpgradeSpeed()
    {
        if (playerController != null)
        {
            playerController.speed += speedUpgradeAmount;
        }
        ResumeAndSpawnNextWave();
    }

    public void UpgradeHealth()
    {
        if (playerHealth != null)
        {
            playerHealth.UpgradeMaxHealth(healthUpgradeAmount);
        }
        ResumeAndSpawnNextWave();
    }

    public void UpgradeWeapon()
    {
        if (playerPistol != null)
        {
            playerPistol.damage += (int)weaponDamageUpgradeAmount;
        }
        ResumeAndSpawnNextWave();
    }

    private void ResumeAndSpawnNextWave()
    {
        if (levelUpPanel != null)
            levelUpPanel.SetActive(false);

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        SpawnWave();
    }

    public void SetActivePlayer(GameObject newPlayer)
    {
        if (newPlayer == null) return;

        playerTransform = newPlayer.transform;
        playerController = newPlayer.GetComponent<PlayerController>();
        playerHealth = newPlayer.GetComponent<PlayerHealth>();
        playerPistol = newPlayer.GetComponentInChildren<Pistol>();
    }

    public void SpawnWave()
    {
        int countToSpawn = baseZombiesPerWave + (currentLevel - 1) * extraZombiesPerLevel;

        for (int i = 0; i < countToSpawn; i++)
        {
            GameObject prefab = ChooseZombiePrefabForLevel();
            if (prefab == null) continue;

            if (TryGetValidFloorPoint(out Vector3 spawnPos))
            {
                Instantiate(prefab, spawnPos, Quaternion.identity);
                activeZombies++;
            }
        }
    }

    private GameObject ChooseZombiePrefabForLevel()
    {
        List<ZombieType> eligible = new List<ZombieType>();
        float totalWeight = 0f;

        for (int i = 0; i < allTiers.Count; i++)
        {
            if (allTiers[i].zombiePrefab != null && currentLevel >= allTiers[i].minPlayerLevel)
            {
                eligible.Add(allTiers[i]);
                float scaledWeight = allTiers[i].spawnWeight * (1f + (i * 0.15f * (currentLevel - 1)));
                totalWeight += scaledWeight;
            }
        }

        if (eligible.Count == 0) return null;

        float roll = Random.Range(0f, totalWeight);
        float cumulative = 0f;

        for (int i = 0; i < eligible.Count; i++)
        {
            float scaledWeight = eligible[i].spawnWeight * (1f + (i * 0.15f * (currentLevel - 1)));
            cumulative += scaledWeight;
            if (roll <= cumulative)
                return eligible[i].zombiePrefab;
        }

        return eligible[eligible.Count - 1].zombiePrefab;
    }

    private bool TryGetValidFloorPoint(out Vector3 result)
    {
        Vector3 center = floorCenter != null ? floorCenter.position : Vector3.zero;

        for (int attempt = 0; attempt < 25; attempt++)
        {
            float randX = Random.Range(-floorSize.x * 0.5f, floorSize.x * 0.5f);
            float randZ = Random.Range(-floorSize.y * 0.5f, floorSize.y * 0.5f);
            Vector3 randomPoint = center + new Vector3(randX, 0f, randZ);

            if (playerTransform != null && Vector3.Distance(randomPoint, playerTransform.position) < minDistanceFromPlayer)
                continue;

            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, 4f, NavMesh.AllAreas))
            {
                result = hit.position;
                return true;
            }
        }

        result = center;
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 1f, 0.4f, 0.35f);
        Vector3 center = floorCenter != null ? floorCenter.position : Vector3.zero;
        Gizmos.DrawWireCube(center, new Vector3(floorSize.x, 1f, floorSize.y));
    }
}