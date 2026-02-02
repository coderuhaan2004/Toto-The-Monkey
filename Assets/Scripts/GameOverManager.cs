using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Game Over Manager
/// Handles game over state when chaser reaches kill zone
/// </summary>
public class GameOverManager : MonoBehaviour
{
    [Header("=== GAME OVER SETTINGS ===")]
    [Tooltip("Show game over message in console")]
    [SerializeField] private bool showConsoleMessage = true;
    
    [Tooltip("Pause game on game over")]
    [SerializeField] private bool pauseOnGameOver = true;
    
    [Tooltip("Restart key")]
    [SerializeField] private KeyCode restartKey = KeyCode.R;
    
    [Header("=== KILL ZONE ===")]
    [Tooltip("Kill zone collider (place near slingshot)")]
    [SerializeField] private Collider killZone;
    
    [Tooltip("Auto-create kill zone if none exists")]
    [SerializeField] private bool autoCreateKillZone = true;
    
    [Tooltip("Kill zone radius (if auto-created)")]
    [Range(1f, 10f)]
    [SerializeField] private float killZoneRadius = 3f;
    
    // Private variables
    private bool isGameOver = false;
    
    void Start()
    {
        // Auto-create kill zone if needed
        if (killZone == null && autoCreateKillZone)
        {
            CreateKillZone();
        }
        
        // Validate kill zone has correct tag
        if (killZone != null && !killZone.CompareTag("KillZone"))
        {
            Debug.LogWarning("⚠️ Kill zone doesn't have 'KillZone' tag! Adding it...");
            killZone.gameObject.tag = "KillZone";
        }
        
        Debug.Log("✅ GameOverManager ready!");
    }
    
    void Update()
    {
        // Restart game if game over and R is pressed
        if (isGameOver && Input.GetKeyDown(restartKey))
        {
            RestartGame();
        }
    }
    
    /// <summary>
    /// Create a kill zone around the slingshot
    /// </summary>
    void CreateKillZone()
    {
        // Find slingshot
        GameObject slingshot = GameObject.Find("Slingshot");
        if (slingshot == null)
        {
            Debug.LogError("⚠️ Cannot create kill zone: No 'Slingshot' GameObject found!");
            return;
        }
        
        // Create kill zone GameObject
        GameObject killZoneObj = new GameObject("KillZone");
        killZoneObj.transform.position = slingshot.transform.position;
        killZoneObj.transform.SetParent(transform);
        killZoneObj.tag = "KillZone";
        
        // Add sphere collider as trigger
        SphereCollider sphereCollider = killZoneObj.AddComponent<SphereCollider>();
        sphereCollider.isTrigger = true;
        sphereCollider.radius = killZoneRadius;
        
        killZone = sphereCollider;
        
        Debug.Log($"✅ Kill zone created around slingshot! Radius: {killZoneRadius}m");
    }
    
    /// <summary>
    /// Trigger game over
    /// </summary>
    public void TriggerGameOver()
    {
        if (isGameOver) return;
        
        isGameOver = true;
        
        if (showConsoleMessage)
        {
            Debug.Log("═══════════════════════════════");
            Debug.Log("🚨 GAME OVER! 🚨");
            Debug.Log("A chaser reached the slingshot!");
            Debug.Log($"Press {restartKey} to restart");
            Debug.Log("═══════════════════════════════");
        }
        
        // Pause game if enabled
        if (pauseOnGameOver)
        {
            Time.timeScale = 0f;
            Debug.Log("⏸️ Game paused");
        }
        
        // Stop chaser spawning
        ChaserSpawner spawner = FindFirstObjectByType<ChaserSpawner>();
        if (spawner != null)
        {
            spawner.StopSpawning();
        }
        
        // TODO: Show game over UI here if you have one
        // GameOverUI.SetActive(true);
    }
    
    /// <summary>
    /// Restart the game
    /// </summary>
    void RestartGame()
    {
        Debug.Log("🔄 Restarting game...");
        
        // Resume time
        Time.timeScale = 1f;
        
        // Reload scene
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    
    /// <summary>
    /// Check if game is over (for other scripts)
    /// </summary>
    public bool IsGameOver()
    {
        return isGameOver;
    }
    
    // Debug visualization
    void OnDrawGizmos()
    {
        if (killZone == null) return;
        
        // Draw kill zone
        Gizmos.color = new Color(1, 0, 0, 0.3f); // Red transparent
        
        if (killZone is SphereCollider sphere)
        {
            Gizmos.DrawSphere(killZone.transform.position, sphere.radius);
        }
        else if (killZone is BoxCollider box)
        {
            Gizmos.matrix = killZone.transform.localToWorldMatrix;
            Gizmos.DrawCube(box.center, box.size);
        }
    }
}
