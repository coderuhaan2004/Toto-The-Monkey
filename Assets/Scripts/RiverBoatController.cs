using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// River Boat Controller with ENHANCED Rapids System
/// Now with stronger, more visible sideways movement
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class RiverBoatController : MonoBehaviour
{
    [Header("=== MOVEMENT ===")]
    [Tooltip("Forward speed")]
    [SerializeField] private float forwardSpeed = 5f;
    
    [Header("=== STEERING ===")]
    [Tooltip("How fast the boat turns (degrees per second)")]
    [Range(10f, 180f)]
    [SerializeField] private float turnSpeed = 80f;
    
    [Header("=== REALISTIC BOAT MOTION ===")]
    [Tooltip("How high/low the boat bobs")]
    [Range(0f, 1f)]
    [SerializeField] private float bobHeight = 0.2f;
    
    [Tooltip("How fast the boat bobs up and down")]
    [Range(0f, 5f)]
    [SerializeField] private float bobSpeed = 1.5f;
    
    [Tooltip("How much the boat rocks side to side")]
    [Range(0f, 10f)]
    [SerializeField] private float rollAmount = 3f;
    
    [Tooltip("How much the boat pitches forward/backward")]
    [Range(0f, 10f)]
    [SerializeField] private float pitchAmount = 2f;
    
    [Header("=== RAPIDS RESISTANCE (ENHANCED) ===")]
    [Tooltip("Speed multiplier when in rapids (>1 = faster)")]
    [Range(1f, 30f)]
    [SerializeField] private float rapidsSpeedMultiplier = 1.6f;
    
    [Tooltip("Main sideways wave strength (BIG WAVES)")]
    [Range(0f, 20f)]
    [SerializeField] private float rapidsWaveAmplitude = 8f;
    
    [Tooltip("How fast the big waves move (lower = slower, bigger waves)")]
    [Range(0.5f, 5f)]
    [SerializeField] private float rapidsWaveFrequency = 1.2f;
    
    [Tooltip("Secondary wave strength (adds complexity)")]
    [Range(0f, 15f)]
    [SerializeField] private float rapidsSecondaryWaveAmplitude = 5f;
    
    [Tooltip("Secondary wave speed")]
    [Range(0.5f, 8f)]
    [SerializeField] private float rapidsSecondaryWaveFrequency = 2.5f;
    
    [Tooltip("Random turbulence strength")]
    [Range(0f, 10f)]
    [SerializeField] private float rapidsTurbulenceStrength = 4f;
    
    [Tooltip("Extra bobbing in rapids")]
    [Range(0f, 1f)]
    [SerializeField] private float rapidsExtraBob = 0.3f;
    
    [Tooltip("How much rapids affect roll (visual tilt)")]
    [Range(0f, 20f)]
    [SerializeField] private float rapidsRollAmount = 10f;
    
    [Header("=== PLAYER ===")]
    [Tooltip("Player object to attach to the boat (drag your player here)")]
    [SerializeField] private Transform player;
    
    [Header("=== GAME SETTINGS ===")]
    [Tooltip("Invulnerability time at start")]
    [SerializeField] private float invulnerabilityTime = 1f;
    
    [Tooltip("Delay before loading next scene (seconds)")]
    [SerializeField] private float sceneTransitionDelay = 1.5f;
    
    [Header("=== SCENE MANAGEMENT ===")]
    [Tooltip("Name of the next scene to load when reaching finish (leave empty to load next in build order)")]
    [SerializeField] private string nextSceneName = "";
    
    [Tooltip("If true, uses scene build index. If false, uses nextSceneName")]
    [SerializeField] private bool useSceneIndex = true;
    
    [Header("=== VISUAL FEEDBACK ===")]
    [Tooltip("Show debug messages for rapids")]
    [SerializeField] private bool showRapidsDebug = true;
    
    // Private variables
    private Rigidbody rb;
    private bool isGameOver = false;
    private bool levelComplete = false;
    private float gameStartTime;
    private float timeOffset;
    private float startYPosition;
    private Vector3 playerLocalPosition;
    
    // Rapids state
    private bool inRapids = false;
    private float originalSpeed;
    private float originalTurnSpeed;
    private float currentBobHeight;
    private float rapidsTimeOffset; // Separate time offset for rapids
    private float currentSidewaysDisplacement = 0f; // Track current sideways position
    
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        
        // Physics setup
        rb.useGravity = false;
        rb.linearDamping = 0.5f;
        rb.angularDamping = 1f;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        
        gameStartTime = Time.time;
        timeOffset = Random.Range(0f, 100f);
        rapidsTimeOffset = Random.Range(0f, 100f);
        startYPosition = transform.position.y;
        
        // Store original values
        originalSpeed = forwardSpeed;
        originalTurnSpeed = turnSpeed;
        currentBobHeight = bobHeight;
        
        // Store player's offset from boat (if assigned)
        if (player != null)
        {
            playerLocalPosition = player.position - transform.position;
            Debug.Log("✅ Player will follow boat's X and Z position!");
        }
        
        Debug.Log("🚤 Boat Ready! A = Turn Left, D = Turn Right");
        Debug.Log("💡 TIP: Rapids zones will make the boat swing wildly side-to-side!");
    }
    
    void FixedUpdate()
    {
        if (isGameOver || levelComplete) return;
        
        // Get steering input
        float steerInput = 0f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
            steerInput = -1f;
        else if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
            steerInput = 1f;
        
        // Rotate the boat
        if (Mathf.Abs(steerInput) > 0.01f)
        {
            float rotation = steerInput * turnSpeed * Time.fixedDeltaTime;
            transform.Rotate(0, rotation, 0);
        }
        
        // Move forward in the direction the boat is facing
        Vector3 forward = transform.right * -1;
        
        // Apply rapids sideways movement if in rapids
        if (inRapids)
        {
            ApplyRapidsSidewaysMovement();
        }
        
        // Set forward velocity
        rb.linearVelocity = forward * forwardSpeed;
        
        // Apply realistic sinusoidal bobbing motion
        ApplyBobbingMotion();
    }
    
    /// <summary>
    /// Creates realistic water bobbing motion using sine waves
    /// </summary>
    void ApplyBobbingMotion()
    {
        float time = Time.time + timeOffset;
        
        // VERTICAL BOBBING (up and down) - increased in rapids
        float verticalBob = Mathf.Sin(time * bobSpeed) * currentBobHeight;
        Vector3 pos = rb.position;
        pos.y = startYPosition + verticalBob;
        rb.MovePosition(new Vector3(pos.x, pos.y, pos.z));
        
        // PITCH (forward/backward tilt) - more aggressive in rapids
        float pitchMultiplier = inRapids ? 1.8f : 1f;
        float pitch = Mathf.Sin(time * bobSpeed * 0.8f) * pitchAmount * pitchMultiplier;
        
        // ROLL (side to side tilt) - GREATLY increased in rapids
        float baseRoll = Mathf.Sin(time * bobSpeed * 1.3f) * rollAmount;
        
        // Add rapids roll based on sideways displacement
        float rapidsRoll = 0f;
        if (inRapids)
        {
            rapidsRoll = currentSidewaysDisplacement * rapidsRollAmount;
        }
        
        float totalRoll = baseRoll + rapidsRoll;
        
        // Apply bobbing rotation
        Quaternion bobbingRotation = Quaternion.Euler(pitch, transform.eulerAngles.y, totalRoll);
        transform.rotation = Quaternion.Slerp(transform.rotation, bobbingRotation, 3f * Time.fixedDeltaTime);
    }
    
    /// <summary>
    /// Applies STRONG sideways movement in rapids using wave patterns
    /// </summary>
    void ApplyRapidsSidewaysMovement()
    {
        float time = Time.time + rapidsTimeOffset;
        
        // === PRIMARY WAVE (Big slow wave) ===
        float primaryWave = Mathf.Sin(time * rapidsWaveFrequency) * rapidsWaveAmplitude;
        
        // === SECONDARY WAVE (Faster medium wave) ===
        float secondaryWave = Mathf.Sin(time * rapidsSecondaryWaveFrequency) * rapidsSecondaryWaveAmplitude;
        
        // === TERTIARY WAVE (Very fast small wave for detail) ===
        float tertiaryWave = Mathf.Sin(time * rapidsSecondaryWaveFrequency * 2.5f) * rapidsSecondaryWaveAmplitude * 0.4f;
        
        // === RANDOM TURBULENCE (Unpredictable jolts) ===
        float turbulence = Mathf.PerlinNoise(time * 2f, rapidsTimeOffset) * rapidsTurbulenceStrength * 2f - rapidsTurbulenceStrength;
        
        // === COMBINE ALL FORCES ===
        float totalSidewaysForce = primaryWave + secondaryWave + tertiaryWave + turbulence;
        
        // Store for roll calculation
        currentSidewaysDisplacement = Mathf.Clamp(totalSidewaysForce / (rapidsWaveAmplitude + rapidsSecondaryWaveAmplitude), -1f, 1f);
        
        // Apply the sideways force
        rb.AddForce(Vector3.right * totalSidewaysForce, ForceMode.Acceleration);
        
        // === RANDOM STRONG JOLTS (Occasional big hits) ===
        if (Random.value < 0.03f) // 3% chance per fixed frame
        {
            float joltDirection = Random.Range(-1f, 1f);
            float joltStrength = Random.Range(5f, 10f);
            rb.AddForce(Vector3.right * joltDirection * joltStrength, ForceMode.Impulse);
            
            if (showRapidsDebug)
            {
                Debug.Log($"💥 Rapids JOLT! Direction: {joltDirection:F2}");
            }
        }
    }
    
    /// <summary>
    /// Update player position to match boat's X and Z, and face movement direction
    /// </summary>
    void LateUpdate()
    {
        if (player != null)
        {
            // Keep player's X and Z same as boat
            Vector3 newPos = player.position;
            newPos.x = transform.position.x + playerLocalPosition.x;
            newPos.z = transform.position.z + playerLocalPosition.z;
            player.position = newPos;
            
            // Make player face the direction of boat movement
            if (rb.linearVelocity.magnitude > 0.1f)
            {
                Vector3 moveDirection = rb.linearVelocity.normalized;
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
                player.rotation = Quaternion.Slerp(player.rotation, targetRotation, 8f * Time.deltaTime);
            }
        }
        
        // Restart game (only if game over, not if level complete)
        if (isGameOver && !levelComplete && Input.GetKeyDown(KeyCode.R))
        {
            RestartCurrentScene();
        }
    }
    
    // ==========================================
    // COLLISION DETECTION
    // ==========================================
    
    void OnCollisionEnter(Collision collision)
    {
        if (Time.time - gameStartTime < invulnerabilityTime) return;
        
        if (collision.gameObject.CompareTag("Rock"))
        {
            GameOver(collision.gameObject.name);
        }
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (Time.time - gameStartTime < invulnerabilityTime) return;
        
        if (other.CompareTag("Finish"))
        {
            LevelComplete();
        }
        
        if (other.CompareTag("Rapids"))
        {
            EnterRapids();
        }
        
        if (other.CompareTag("Checkpoint"))
        {
            Debug.Log("✓ Checkpoint reached!");
        }
    }
    
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Rapids"))
        {
            ExitRapids();
        }
    }
    
    // ==========================================
    // RAPIDS SYSTEM
    // ==========================================
    
    void EnterRapids()
    {
        if (inRapids) return;
        
        inRapids = true;
        
        // Increase speed
        forwardSpeed = originalSpeed * rapidsSpeedMultiplier;
        
        // Slightly reduce turn speed (harder to steer in rapids)
        turnSpeed = originalTurnSpeed * 0.85f;
        
        // Increase bobbing for rough water feel
        currentBobHeight = bobHeight + rapidsExtraBob;
        
        // Reduce damping so sideways forces work better
        rb.linearDamping = 0.2f;
        
        if (showRapidsDebug)
        {
            Debug.Log("⚡⚡⚡ ENTERED RAPIDS! HOLD ON TIGHT! ⚡⚡⚡");
            Debug.Log($"Speed: {forwardSpeed:F1} | Wave Amplitude: {rapidsWaveAmplitude:F1}");
        }
    }
    
    void ExitRapids()
    {
        if (!inRapids) return;
        
        inRapids = false;
        
        // Restore normal speed
        forwardSpeed = originalSpeed;
        turnSpeed = originalTurnSpeed;
        currentBobHeight = bobHeight;
        currentSidewaysDisplacement = 0f;
        
        // Restore damping
        rb.linearDamping = 0.5f;
        
        if (showRapidsDebug)
        {
            Debug.Log("✅ Exited rapids. Back to calm water.");
        }
    }
    
    // ==========================================
    // GAME STATE HANDLING
    // ==========================================
    
    void GameOver(string rockName)
    {
        if (isGameOver) return;
        
        isGameOver = true;
        
        Debug.Log($"💥 GAME OVER! Hit rock: {rockName}");
        Debug.Log("🔄 Press R to restart");
        
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }
    
    void LevelComplete()
    {
        if (levelComplete || isGameOver) return;
        
        levelComplete = true;
        
        Debug.Log("🎉 LEVEL COMPLETE!");
        Debug.Log($"Loading next scene in {sceneTransitionDelay} seconds...");
        
        rb.linearDamping = 5f;
        
        StartCoroutine(LoadNextSceneAfterDelay());
    }
    
    IEnumerator LoadNextSceneAfterDelay()
    {
        yield return new WaitForSeconds(sceneTransitionDelay);
        LoadNextScene();
    }
    
    void LoadNextScene()
    {
        if (useSceneIndex)
        {
            int currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
            int nextSceneIndex = currentSceneIndex + 1;
            
            if (nextSceneIndex < SceneManager.sceneCountInBuildSettings)
            {
                Debug.Log($"Loading scene {nextSceneIndex}...");
                SceneManager.LoadScene(nextSceneIndex);
            }
            else
            {
                Debug.Log("🏆 All levels complete! Restarting from first level...");
                SceneManager.LoadScene(0);
            }
        }
        else
        {
            if (!string.IsNullOrEmpty(nextSceneName))
            {
                Debug.Log($"Loading scene: {nextSceneName}...");
                SceneManager.LoadScene(nextSceneName);
            }
            else
            {
                Debug.LogError("❌ Next scene name is empty!");
            }
        }
    }
    
    void RestartCurrentScene()
    {
        Debug.Log("🔄 Restarting current scene...");
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    
    // ==========================================
    // PUBLIC METHODS
    // ==========================================
    
    public bool IsGameOver() => isGameOver;
    public bool IsLevelComplete() => levelComplete;
    public bool IsInRapids() => inRapids;
    public float GetCurrentSpeed() => forwardSpeed;
    public float GetSidewaysDisplacement() => currentSidewaysDisplacement;
    
    public void ForceComplete()
    {
        LevelComplete();
    }
    
    public void ForceGameOver()
    {
        GameOver("External Trigger");
    }
}