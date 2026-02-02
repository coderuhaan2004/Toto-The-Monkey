using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Enhanced Chaser Spawner - Terrain-Aware Spawning
/// - Spawns chasers at terrain height (no floating/underground)
/// - Validates spawn positions for walkable ground
/// - Configurable spawn rate and count
/// - Wave-based spawning with level completion
/// - Properly assigns slingshot target to chasers
/// </summary>
public class ChaserSpawner : MonoBehaviour
{
    public enum SpawnMode
    {
        FixedWave,  // Spawn a fixed number, then stop
        Endless     // Spawn continuously
    }
    [Header("=== CHASER SETUP ===")]
    [Tooltip("Chaser prefab to spawn")]
    [SerializeField] private GameObject chaserPrefab;
    
    [Tooltip("Target for chasers (slingshot position)")]
    [SerializeField] private Transform target;
    
    [Header("=== SPAWN POINTS ===")]
    [Tooltip("List of spawn point positions")]
    [SerializeField] private List<Transform> spawnPoints = new List<Transform>();
    
    [Tooltip("Create spawn points automatically in a circle")]
    [SerializeField] private bool autoCreateSpawnPoints = true;
    
    [Tooltip("Number of spawn points to auto-create")]
    [Range(3, 20)]
    [SerializeField] private int numberOfSpawnPoints = 8;
    
    [Tooltip("Distance from center for spawn points")]
    [Range(1f, 100f)]
    [SerializeField] private float spawnRadius = 20f;
    
    [Header("=== TERRAIN DETECTION ===")]
    [Tooltip("Enable terrain height detection")]
    [SerializeField] private bool useTerrainDetection = true;
    
    [Tooltip("Height above ground to spawn chasers")]
    [Range(0f, 5f)]
    [SerializeField] private float spawnHeightOffset = 0.5f;
    
    [Tooltip("Max raycast distance for ground detection")]
    [Range(10f, 200f)]
    [SerializeField] private float maxGroundCheckDistance = 100f;
    
    [Tooltip("Layers considered as ground")]
    [SerializeField] private LayerMask groundLayers = -1;
    
    [Header("=== SPAWN VALIDATION ===")]
    [Tooltip("Use simple spawn mode (ignores slope/obstacles - easier setup)")]
    [SerializeField] private bool simpleMode = false;
    
    [Tooltip("Check if spawn position is on steep slope")]
    [SerializeField] private bool validateSlope = true;
    
    [Tooltip("Maximum slope angle for valid spawn (degrees)")]
    [Range(0f, 60f)]
    [SerializeField] private float maxSlopeAngle = 35f;
    
    [Tooltip("Minimum distance from obstacles")]
    [Range(0f, 5f)]
    [SerializeField] private float minObstacleDistance = 1f;
    
    [Header("=== SPAWN SETTINGS ===")]
    [Tooltip("Spawn mode: Endless or Fixed Wave")]
    [SerializeField] private SpawnMode spawnMode = SpawnMode.FixedWave;
    
    [Tooltip("Total number of chasers to spawn (Fixed Wave mode only)")]
    [Range(5, 100)]
    [SerializeField] private int totalChasersToSpawn = 20;
    
    [Tooltip("Time between spawns (seconds)")]
    [Range(1f, 10f)]
    [SerializeField] private float spawnInterval = 3f;
    
    [Tooltip("Maximum number of active chasers at once")]
    [Range(1, 50)]
    [SerializeField] private int maxActiveChasers = 15;
    
    [Tooltip("Start spawning automatically")]
    [SerializeField] private bool autoSpawn = true;
    
    [Tooltip("Delay before first spawn")]
    [SerializeField] private float initialDelay = 2f;
    
    [Header("=== LEVEL COMPLETION ===")]
    [Tooltip("Scene name to load when all chasers are defeated")]
    [SerializeField] private string nextSceneName = "NextLevel";
    
    [Tooltip("Delay before loading next scene after all chasers defeated")]
    [Range(0f, 10f)]
    [SerializeField] private float levelCompleteDelay = 3f;
    
    [Tooltip("Show level complete message in console")]
    [SerializeField] private bool showLevelCompleteMessage = true;
    
    [Header("=== VISUALIZATION ===")]
    [Tooltip("Show spawn points in Scene view")]
    [SerializeField] private bool showSpawnPoints = true;
    
    [Tooltip("Show ground detection rays")]
    [SerializeField] private bool showGroundRays = true;
    
    // Private variables
    private List<GameObject> activeChasers = new List<GameObject>();
    private float nextSpawnTime;
    private bool isSpawning = false;
    private int totalSpawned = 0;
    private bool levelCompleted = false;
    
    void Start()
    {
        // Auto-find target if not assigned
        if (target == null)
        {
            FindSlingshotTarget();
        }
        
        // Auto-create spawn points if enabled
        if (autoCreateSpawnPoints || spawnPoints.Count == 0)
        {
            CreateTerrainAwareSpawnPoints();
        }
        
        // Validate setup
        if (chaserPrefab == null)
        {
            Debug.LogError("⚠️ ChaserSpawner: No chaser prefab assigned!");
            return;
        }
        
        if (target == null)
        {
            Debug.LogError("⚠️ ChaserSpawner: No target found! Tag or name your slingshot 'Slingshot'");
            // Don't return - we can still create spawn points and maybe target will be set later
        }
        
        if (spawnPoints.Count == 0)
        {
            Debug.LogError("⚠️ ChaserSpawner: No spawn points created!");
            Debug.LogError("💡 SOLUTIONS:");
            Debug.LogError("   1. Check that ChaserSpawner is positioned above your terrain");
            Debug.LogError("   2. Increase 'Max Ground Check Distance' to 200+");
            Debug.LogError("   3. Disable 'Validate Slope' temporarily");
            Debug.LogError("   4. Set 'Ground Layers' to 'Everything' or include your terrain layer");
            Debug.LogError("   5. Manually create spawn points and add them to the list");
            return;
        }
        
        // Warn if we have fewer spawn points than requested but still have some
        if (spawnPoints.Count < numberOfSpawnPoints)
        {
            Debug.LogWarning($"⚠️ Only {spawnPoints.Count}/{numberOfSpawnPoints} spawn points created, but continuing...");
        }
        
        // Start spawning if auto-spawn is enabled
        if (autoSpawn)
        {
            Invoke(nameof(StartSpawning), initialDelay);
        }
        
        Debug.Log($"✅ ChaserSpawner ready! {spawnPoints.Count} spawn points configured. Target: {target.name}");
    }
    
    void Update()
    {
        if (!isSpawning) return;
        
        // Clean up destroyed chasers
        activeChasers.RemoveAll(chaser => chaser == null);
        
        // Check for level completion (Fixed Wave mode only)
        if (spawnMode == SpawnMode.FixedWave && !levelCompleted)
        {
            // All chasers spawned and all defeated
            if (totalSpawned >= totalChasersToSpawn && activeChasers.Count == 0)
            {
                OnLevelComplete();
            }
        }
        
        // Spawn new chaser if it's time and within limits
        bool canSpawn = false;
        
        if (spawnMode == SpawnMode.FixedWave)
        {
            // Fixed wave: Check if we haven't reached total spawn limit
            canSpawn = totalSpawned < totalChasersToSpawn && activeChasers.Count < maxActiveChasers;
        }
        else
        {
            // Endless: Just check active limit
            canSpawn = activeChasers.Count < maxActiveChasers;
        }
        
        if (Time.time >= nextSpawnTime && canSpawn)
        {
            SpawnChaser();
            nextSpawnTime = Time.time + spawnInterval;
        }
    }
    
    /// <summary>
    /// Find the slingshot target in the scene
    /// </summary>
    void FindSlingshotTarget()
    {
        // Try finding by tag first
        GameObject slingshotObj = GameObject.FindGameObjectWithTag("Slingshot");
        
        // If not found by tag, try finding by name
        if (slingshotObj == null)
        {
            slingshotObj = GameObject.Find("Slingshot");
        }
        
        if (slingshotObj != null)
        {
            target = slingshotObj.transform;
            Debug.Log($"✅ ChaserSpawner: Auto-found target '{target.name}'");
        }
        else
        {
            Debug.LogWarning($"⚠️ ChaserSpawner: No target found! Please tag or name your slingshot 'Slingshot'");
        }
    }
    
    /// <summary>
    /// Create spawn points that align with terrain height
    /// </summary>
    void CreateTerrainAwareSpawnPoints()
    {
        spawnPoints.Clear();
        int successfulSpawns = 0;
        int attempts = 0;
        int maxAttempts = numberOfSpawnPoints * 10; // Try up to 10x the desired count
        
        while (successfulSpawns < numberOfSpawnPoints && attempts < maxAttempts)
        {
            attempts++;
            
            // Generate completely random position within spawn radius
            float randomAngle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float randomDistance = Random.Range(spawnRadius * 0.5f, spawnRadius * 1.5f); // Vary distance significantly
            
            Vector3 horizontalPosition = new Vector3(
                Mathf.Cos(randomAngle) * randomDistance,
                0,
                Mathf.Sin(randomAngle) * randomDistance
            );
            
            // Start from very high position to ensure we can raycast down
            Vector3 startPosition = transform.position + horizontalPosition + Vector3.up * maxGroundCheckDistance;
            
            // Find ground position
            Vector3 groundPosition;
            if (FindGroundPosition(startPosition, out groundPosition))
            {
                // More lenient validation or skip validation if having issues
                bool isValid = true;
                
                // Skip validation in simple mode
                if (!simpleMode && (validateSlope || minObstacleDistance > 0))
                {
                    isValid = IsValidSpawnPosition(groundPosition);
                }
                
                if (isValid)
                {
                    // Check if too close to existing spawn points
                    bool tooClose = false;
                    float minDistanceBetweenSpawns = 3f; // Minimum 3 meters between spawn points
                    
                    foreach (Transform existingPoint in spawnPoints)
                    {
                        if (Vector3.Distance(groundPosition, existingPoint.position) < minDistanceBetweenSpawns)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    
                    if (!tooClose)
                    {
                        // Create spawn point GameObject
                        GameObject spawnPoint = new GameObject($"SpawnPoint_{successfulSpawns + 1}");
                        spawnPoint.transform.SetParent(transform);
                        spawnPoint.transform.position = groundPosition + Vector3.up * spawnHeightOffset;
                        
                        spawnPoints.Add(spawnPoint.transform);
                        successfulSpawns++;
                        
                        Debug.Log($"✅ Created spawn point {successfulSpawns} at position {groundPosition}");
                    }
                }
            }
            else
            {
                Debug.Log($"❌ Attempt {attempts}: No ground found at position {startPosition}");
            }
        }
        
        if (successfulSpawns < numberOfSpawnPoints)
        {
            Debug.LogWarning($"⚠️ Only created {successfulSpawns}/{numberOfSpawnPoints} valid spawn points after {attempts} attempts.");
            Debug.LogWarning($"💡 Try: Disable 'Validate Slope', increase 'Spawn Radius', or adjust 'Ground Layers'");
            
            // If we got at least half, that's acceptable
            if (successfulSpawns >= numberOfSpawnPoints / 2)
            {
                Debug.Log($"✅ Proceeding with {successfulSpawns} spawn points (minimum reached)");
            }
        }
        else
        {
            Debug.Log($"✅ Created {successfulSpawns} randomly distributed terrain-aware spawn points!");
        }
    }
    
    /// <summary>
    /// Find ground position below a point using raycast
    /// </summary>
    bool FindGroundPosition(Vector3 startPos, out Vector3 groundPos)
    {
        RaycastHit hit;
        
        // Use all layers if groundLayers is set to default (-1/Everything)
        LayerMask layersToCheck = groundLayers.value == -1 ? ~0 : groundLayers;
        
        if (Physics.Raycast(startPos, Vector3.down, out hit, maxGroundCheckDistance, layersToCheck))
        {
            groundPos = hit.point;
            
            if (showGroundRays)
            {
                Debug.DrawLine(startPos, hit.point, Color.green, 5f);
            }
            
            return true;
        }
        
        // Try a sphere cast if raycast failed (better for uneven terrain)
        if (Physics.SphereCast(startPos, 0.5f, Vector3.down, out hit, maxGroundCheckDistance, layersToCheck))
        {
            groundPos = hit.point;
            
            if (showGroundRays)
            {
                Debug.DrawLine(startPos, hit.point, Color.yellow, 5f);
            }
            
            return true;
        }
        
        if (showGroundRays)
        {
            Debug.DrawLine(startPos, startPos + Vector3.down * maxGroundCheckDistance, Color.red, 5f);
        }
        
        groundPos = startPos;
        return false;
    }
    
    /// <summary>
    /// Check if spawn position is valid (not too steep, no obstacles)
    /// </summary>
    bool IsValidSpawnPosition(Vector3 position)
    {
        // Check slope angle
        if (validateSlope)
        {
            RaycastHit hit;
            Vector3 checkPos = position + Vector3.up * 2f;
            
            if (Physics.Raycast(checkPos, Vector3.down, out hit, 5f))
            {
                float slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
                
                if (slopeAngle > maxSlopeAngle)
                {
                    Debug.Log($"❌ Invalid spawn: Too steep ({slopeAngle:F1}° > {maxSlopeAngle}°)");
                    return false;
                }
            }
        }
        
        // Check for nearby obstacles (skip if minObstacleDistance is 0)
        if (minObstacleDistance > 0.1f)
        {
            Collider[] obstacles = Physics.OverlapSphere(position, minObstacleDistance);
            
            int obstacleCount = 0;
            // Filter out ground/terrain
            foreach (Collider col in obstacles)
            {
                // Skip if it's a ground layer
                if (IsGroundLayer(col.gameObject.layer))
                    continue;
                    
                // Skip if it's a trigger (not a physical obstacle)
                if (col.isTrigger)
                    continue;
                
                obstacleCount++;
            }
            
            if (obstacleCount > 0)
            {
                Debug.Log($"❌ Invalid spawn: {obstacleCount} obstacle(s) too close");
                return false;
            }
        }
        
        return true;
    }
    
    /// <summary>
    /// Check if layer is a ground layer
    /// </summary>
    bool IsGroundLayer(int layer)
    {
        return ((1 << layer) & groundLayers) != 0;
    }
    
    /// <summary>
    /// Start spawning chasers
    /// </summary>
    public void StartSpawning()
    {
        isSpawning = true;
        nextSpawnTime = Time.time;
        Debug.Log("🚀 Chaser spawning started!");
    }
    
    /// <summary>
    /// Stop spawning chasers
    /// </summary>
    public void StopSpawning()
    {
        isSpawning = false;
        Debug.Log("⏸️ Chaser spawning stopped!");
    }
    
    /// <summary>
    /// Spawn a single chaser at random spawn point with terrain detection
    /// </summary>
    void SpawnChaser()
    {
        if (spawnPoints.Count == 0)
        {
            Debug.LogWarning("⚠️ No spawn points available!");
            return;
        }
        
        // Check spawn limit for Fixed Wave mode
        if (spawnMode == SpawnMode.FixedWave && totalSpawned >= totalChasersToSpawn)
        {
            Debug.Log($"✅ All {totalChasersToSpawn} chasers have been spawned!");
            return;
        }
        
        // Choose random spawn point
        Transform spawnPoint = spawnPoints[Random.Range(0, spawnPoints.Count)];
        Vector3 spawnPosition = spawnPoint.position;
        
        // Final ground check at spawn time (in case terrain changed)
        if (useTerrainDetection)
        {
            Vector3 groundPos;
            if (FindGroundPosition(spawnPosition + Vector3.up * 10f, out groundPos))
            {
                spawnPosition = groundPos + Vector3.up * spawnHeightOffset;
            }
        }
        
        // Spawn chaser
        GameObject chaser = Instantiate(chaserPrefab, spawnPosition, Quaternion.identity);
        totalSpawned++;
        chaser.name = $"Chaser_{totalSpawned}";
        
        // Set target on chaser - THIS IS THE KEY FIX
        ChaserAI chaserAI = chaser.GetComponent<ChaserAI>();
        if (chaserAI != null && target != null)
        {
            chaserAI.SetTarget(target);
            Debug.Log($"✅ Set target '{target.name}' on {chaser.name}");
        }
        else if (chaserAI == null)
        {
            Debug.LogError($"⚠️ {chaser.name} has no ChaserAI component!");
        }
        
        // Add to active list
        activeChasers.Add(chaser);
        
        if (spawnMode == SpawnMode.FixedWave)
        {
            Debug.Log($"👹 Spawned {chaser.name} at {spawnPoint.name} (Y: {spawnPosition.y:F2}). Progress: {totalSpawned}/{totalChasersToSpawn} | Active: {activeChasers.Count}");
        }
        else
        {
            Debug.Log($"👹 Spawned {chaser.name} at {spawnPoint.name} (Y: {spawnPosition.y:F2}). Active: {activeChasers.Count}/{maxActiveChasers}");
        }
    }
    
    /// <summary>
    /// Spawn multiple chasers at once (for waves)
    /// </summary>
    public void SpawnWave(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (activeChasers.Count >= maxActiveChasers) break;
            SpawnChaser();
        }
    }
    
    /// <summary>
    /// Clear all active chasers
    /// </summary>
    public void ClearAllChasers()
    {
        foreach (GameObject chaser in activeChasers)
        {
            if (chaser != null)
                Destroy(chaser);
        }
        activeChasers.Clear();
        Debug.Log("🧹 All chasers cleared!");
    }
    
    /// <summary>
    /// Get number of active chasers
    /// </summary>
    public int GetActiveChaserCount()
    {
        activeChasers.RemoveAll(chaser => chaser == null);
        return activeChasers.Count;
    }
    
    /// <summary>
    /// Get total number of chasers spawned
    /// </summary>
    public int GetTotalSpawned()
    {
        return totalSpawned;
    }
    
    /// <summary>
    /// Get remaining chasers to spawn (Fixed Wave mode)
    /// </summary>
    public int GetRemainingToSpawn()
    {
        if (spawnMode == SpawnMode.FixedWave)
        {
            return Mathf.Max(0, totalChasersToSpawn - totalSpawned);
        }
        return -1; // Endless mode
    }
    
    /// <summary>
    /// Called when all chasers are defeated in Fixed Wave mode
    /// </summary>
    void OnLevelComplete()
    {
        if (levelCompleted) return;
        
        levelCompleted = true;
        isSpawning = false;
        
        if (showLevelCompleteMessage)
        {
            Debug.Log("🎉🎉🎉 LEVEL COMPLETE! 🎉🎉🎉");
            Debug.Log($"All {totalSpawned} chasers defeated!");
            Debug.Log($"Loading next scene '{nextSceneName}' in {levelCompleteDelay} seconds...");
        }
        
        // Find LevelCompleteManager if it exists
        LevelCompleteManager levelManager = FindFirstObjectByType<LevelCompleteManager>();
        if (levelManager != null)
        {
            levelManager.OnLevelComplete();
        }
        
        // Load next scene after delay
        Invoke(nameof(LoadNextScene), levelCompleteDelay);
    }
    
    /// <summary>
    /// Load the next scene
    /// </summary>
    void LoadNextScene()
    {
        if (string.IsNullOrEmpty(nextSceneName))
        {
            Debug.LogWarning("⚠️ Next scene name is empty! Cannot load next level.");
            Debug.LogWarning("💡 Set 'Next Scene Name' in ChaserSpawner to proceed to next level.");
            return;
        }
        
        // Check if scene exists in build settings
        int sceneIndex = UnityEngine.SceneManagement.SceneUtility.GetBuildIndexByScenePath(nextSceneName);
        
        if (sceneIndex == -1)
        {
            // Try finding by name
            Debug.Log($"🔄 Loading scene: {nextSceneName}");
            UnityEngine.SceneManagement.SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneIndex);
        }
    }
    
    /// <summary>
    /// Manually trigger level completion (for testing)
    /// </summary>
    [ContextMenu("Complete Level Now")]
    public void CompleteLevelNow()
    {
        OnLevelComplete();
    }
    
    /// <summary>
    /// Manually recreate spawn points (useful for runtime changes)
    /// </summary>
    [ContextMenu("Recreate Spawn Points")]
    public void RecreateSpawnPoints()
    {
        CreateTerrainAwareSpawnPoints();
    }
    
    // Debug visualization
    void OnDrawGizmos()
    {
        if (!showSpawnPoints) return;
        
        // Draw spawn radius
        Gizmos.color = new Color(0, 1, 1, 0.3f);
        DrawCircle(transform.position, spawnRadius, 32);
        
        // Draw spawn points
        foreach (Transform spawnPoint in spawnPoints)
        {
            if (spawnPoint == null) continue;
            
            // Draw sphere at spawn point
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(spawnPoint.position, 0.5f);
            
            // Draw vertical line
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(spawnPoint.position, spawnPoint.position + Vector3.up * 3f);
            
            // Draw ground check ray
            if (showGroundRays)
            {
                Gizmos.color = Color.cyan;
                RaycastHit hit;
                Vector3 startPos = spawnPoint.position + Vector3.up * 10f;
                if (Physics.Raycast(startPos, Vector3.down, out hit, maxGroundCheckDistance, groundLayers))
                {
                    Gizmos.DrawLine(startPos, hit.point);
                    Gizmos.DrawWireCube(hit.point, Vector3.one * 0.3f);
                }
            }
            
            // Draw obstacle check radius
            Gizmos.color = new Color(1, 0, 0, 0.2f);
            Gizmos.DrawWireSphere(spawnPoint.position, minObstacleDistance);
        }
        
        // Draw connection to target
        if (target != null)
        {
            Gizmos.color = new Color(1, 0.5f, 0, 0.5f);
            Gizmos.DrawLine(transform.position, target.position);
            
            // Draw line from each spawn point to target
            foreach (Transform spawnPoint in spawnPoints)
            {
                if (spawnPoint != null)
                {
                    Gizmos.color = new Color(1, 0, 0, 0.2f);
                    Gizmos.DrawLine(spawnPoint.position, target.position);
                }
            }
        }
    }
    
    void DrawCircle(Vector3 center, float radius, int segments)
    {
        float angleStep = 360f / segments;
        Vector3 prevPoint = center + new Vector3(radius, 0, 0);
        
        for (int i = 1; i <= segments; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;
            Vector3 newPoint = center + new Vector3(
                Mathf.Cos(angle) * radius,
                0,
                Mathf.Sin(angle) * radius
            );
            Gizmos.DrawLine(prevPoint, newPoint);
            prevPoint = newPoint;
        }
    }
}