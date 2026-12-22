using UnityEngine;

public class Spawner : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Optional: drag your RushHourManager here (auto-finds if left empty)")]
    public RushHourManager rushHourManager;

    [Header("Spawning Rules")]
    public GameObject customerPrefab;
    public float timeBetweenCustomers = 5f;
    public float rushHourSpawnSpeed = 1f;

    private float spawnTimer;
    private bool wasRushHourActive = false;

    [Header("Positioning")]
    [Tooltip("Drag all your spawn points (e.g., Register 1, Register 2) here")]
    public Transform[] spawnPoints;

    private GameObject[] currentCustomers;

    private void Start()
    {
        if (rushHourManager == null)
        {
            rushHourManager = FindFirstObjectByType<RushHourManager>();
        }

        if (rushHourManager == null)
        {
            Debug.LogWarning("Spawner could not find RushHourManager in the scene!");
        }

        spawnTimer = timeBetweenCustomers;
        currentCustomers = new GameObject[spawnPoints.Length];
    }

    private void Update()
    {
        if (Time.timeScale == 0f || currentCustomers == null || currentCustomers.Length == 0) return;

        bool isRushHour = rushHourManager != null && rushHourManager.isRushHourActive;
        float currentSpawnDelay = isRushHour ? rushHourSpawnSpeed : timeBetweenCustomers;

        // Cut the waiting timer immediately when Rush Hour starts (even if counters are full)
        if (isRushHour && !wasRushHourActive)
        {
            wasRushHourActive = true;
            spawnTimer = Mathf.Min(spawnTimer, rushHourSpawnSpeed);
            Debug.Log("Spawner switched to Rush Hour speed (" + rushHourSpawnSpeed + "s)!");
        }
        else if (!isRushHour && wasRushHourActive)
        {
            wasRushHourActive = false;
        }

        // Never let spawnTimer sit higher than the active delay
        if (spawnTimer > currentSpawnDelay)
        {
            spawnTimer = currentSpawnDelay;
        }

        bool hasEmptySpot = false;
        for (int i = 0; i < currentCustomers.Length; i++)
        {
            if (currentCustomers[i] == null)
            {
                hasEmptySpot = true;
                break;
            }
        }

        if (!hasEmptySpot) return;

        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f)
        {
            SpawnCustomer();
            spawnTimer = currentSpawnDelay;
        }
    }

    private void SpawnCustomer()
    {
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (currentCustomers[i] == null)
            {
                currentCustomers[i] = Instantiate(customerPrefab, spawnPoints[i]);
                currentCustomers[i].transform.localPosition = Vector3.zero;
                currentCustomers[i].transform.localScale = Vector3.one;

                // Keep newly spawned customers behind any uncollected coins on the counter
                currentCustomers[i].transform.SetAsFirstSibling();

                Debug.Log("A new customer arrived at Spawn Point " + i);
                return;
            }
        }
    }
}