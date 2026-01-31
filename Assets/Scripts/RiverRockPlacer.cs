using UnityEngine;

public class RiverRockPlacer : MonoBehaviour
{
    [Header("Rock Prefabs")]
    [SerializeField] private GameObject[] rockPrefabs;
    
    [Header("River Boundaries")]
    [SerializeField] private float riverStartZ = 0f;
    [SerializeField] private float riverEndZ = 100f;
    [SerializeField] private float riverWidth = 8f; // Total width
    [SerializeField] private float rockHeight = 0.5f; // Y position
    
    [Header("Placement Settings")]
    [SerializeField] private int numberOfRocks = 30;
    [SerializeField] private float minSpacing = 5f; // Minimum distance between rocks
    [SerializeField] private float minDistanceFromEdge = 1f;
    
    [Header("Rock Variation")]
    [SerializeField] private Vector2 scaleRange = new Vector2(0.7f, 1.3f);
    [SerializeField] private bool randomRotation = true;
    
    [Header("Difficulty Zones (Optional)")]
    [SerializeField] private bool useProgressiveDifficulty = true;
    [SerializeField] private AnimationCurve difficultyCurve = AnimationCurve.Linear(0, 0.3f, 1, 1f);
    
    [Header("Debug")]
    [SerializeField] private bool showGizmos = true;
    [SerializeField] private bool clearOnStart = true;
    
    private Transform rocksParent;
    
    private void Start()
    {
        // Create parent object for organization
        rocksParent = new GameObject("River Rocks").transform;
        
        if (clearOnStart)
        {
            ClearExistingRocks();
        }
        
        PlaceRocks();
    }
    
    [ContextMenu("Place Rocks")]
    public void PlaceRocks()
    {
        if (rockPrefabs == null || rockPrefabs.Length == 0)
        {
            Debug.LogError("No rock prefabs assigned!");
            return;
        }
        
        ClearExistingRocks();
        
        if (rocksParent == null)
        {
            rocksParent = new GameObject("River Rocks").transform;
        }
        
        int rocksPlaced = 0;
        int attempts = 0;
        int maxAttempts = numberOfRocks * 10; // Prevent infinite loop
        
        System.Collections.Generic.List<Vector3> placedPositions = new System.Collections.Generic.List<Vector3>();
        
        while (rocksPlaced < numberOfRocks && attempts < maxAttempts)
        {
            attempts++;
            
            // Calculate position progress (0 to 1)
            float progress = (float)rocksPlaced / numberOfRocks;
            
            // Random Z position along river
            float randomZ = Mathf.Lerp(riverStartZ + 10f, riverEndZ - 5f, progress);
            
            // Calculate max X offset based on difficulty
            float maxXOffset = riverWidth * 0.5f - minDistanceFromEdge;
            
            if (useProgressiveDifficulty)
            {
                // Difficulty increases as you go down the river
                float difficultyFactor = difficultyCurve.Evaluate(progress);
                
                // More rocks toward center = harder
                maxXOffset *= (1f - difficultyFactor * 0.5f);
            }
            
            // Random X position within bounds
            float randomX = Random.Range(-maxXOffset, maxXOffset);
            
            Vector3 newPosition = new Vector3(randomX, rockHeight, randomZ);
            
            // Check if position is valid (not too close to other rocks)
            if (IsValidPosition(newPosition, placedPositions))
            {
                SpawnRock(newPosition);
                placedPositions.Add(newPosition);
                rocksPlaced++;
            }
        }
        
        Debug.Log($"Placed {rocksPlaced} rocks in {attempts} attempts");
    }
    
    private bool IsValidPosition(Vector3 newPos, System.Collections.Generic.List<Vector3> existingPositions)
    {
        foreach (Vector3 existingPos in existingPositions)
        {
            float distance = Vector3.Distance(newPos, existingPos);
            if (distance < minSpacing)
            {
                return false;
            }
        }
        return true;
    }
    
    private void SpawnRock(Vector3 position)
    {
        // Select random rock prefab
        GameObject rockPrefab = rockPrefabs[Random.Range(0, rockPrefabs.Length)];
        
        // Instantiate rock
        GameObject rock = Instantiate(rockPrefab, position, Quaternion.identity, rocksParent);
        
        // Random rotation
        if (randomRotation)
        {
            rock.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        }
        
        // Random scale variation
        float randomScale = Random.Range(scaleRange.x, scaleRange.y);
        rock.transform.localScale *= randomScale;
        
        // Ensure proper tag
        rock.tag = "Rock";
        
        // Ensure it has a collider
        if (rock.GetComponent<Collider>() == null)
        {
            rock.AddComponent<BoxCollider>();
        }
        
        // Make it static (doesn't move)
        Rigidbody rb = rock.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
        }
    }
    
    [ContextMenu("Clear All Rocks")]
    public void ClearExistingRocks()
    {
        // Clear rocks created at runtime
        if (rocksParent != null)
        {
            foreach (Transform child in rocksParent)
            {
                if (Application.isPlaying)
                    Destroy(child.gameObject);
                else
                    DestroyImmediate(child.gameObject);
            }
        }
        
        // Also clear any rocks tagged "Rock" in scene
        GameObject[] existingRocks = GameObject.FindGameObjectsWithTag("Rock");
        foreach (GameObject rock in existingRocks)
        {
            if (Application.isPlaying)
                Destroy(rock);
            else
                DestroyImmediate(rock);
        }
    }
    
    // Place rocks in a specific pattern (for level design)
    public void PlaceRockPattern(Vector3 startPosition, int count, float spacing, bool zigzag = false)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 position = startPosition + Vector3.forward * (i * spacing);
            
            if (zigzag)
            {
                // Alternate left and right
                position.x += (i % 2 == 0) ? -1.5f : 1.5f;
            }
            
            SpawnRock(position);
        }
    }
    
    private void OnDrawGizmos()
    {
        if (!showGizmos) return;
        
        // Draw river boundaries
        Gizmos.color = Color.cyan;
        
        Vector3 startLeft = new Vector3(-riverWidth * 0.5f, 0, riverStartZ);
        Vector3 startRight = new Vector3(riverWidth * 0.5f, 0, riverStartZ);
        Vector3 endLeft = new Vector3(-riverWidth * 0.5f, 0, riverEndZ);
        Vector3 endRight = new Vector3(riverWidth * 0.5f, 0, riverEndZ);
        
        // Draw river outline
        Gizmos.DrawLine(startLeft, endLeft);
        Gizmos.DrawLine(startRight, endRight);
        Gizmos.DrawLine(startLeft, startRight);
        Gizmos.DrawLine(endLeft, endRight);
        
        // Draw safe zones
        Gizmos.color = Color.green;
        float safeZoneWidth = riverWidth - (minDistanceFromEdge * 2);
        Vector3 safeLeft = new Vector3(-safeZoneWidth * 0.5f, 0, riverStartZ);
        Vector3 safeRight = new Vector3(safeZoneWidth * 0.5f, 0, riverStartZ);
        Vector3 safeEndLeft = new Vector3(-safeZoneWidth * 0.5f, 0, riverEndZ);
        Vector3 safeEndRight = new Vector3(safeZoneWidth * 0.5f, 0, riverEndZ);
        
        Gizmos.DrawLine(safeLeft, safeEndLeft);
        Gizmos.DrawLine(safeRight, safeEndRight);
    }
}
