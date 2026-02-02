using UnityEngine;

/// <summary>
/// 3D Slingshot/Catapult System - Angry Birds Style
/// - Mouse drag to pull back
/// - Release to launch
/// - Trajectory prediction
/// - Works in 3D space
/// </summary>
public class Slingshot3D : MonoBehaviour
{
    [Header("=== PROJECTILE ===")]
    [Tooltip("The stone/projectile prefab to launch")]
    [SerializeField] private GameObject projectilePrefab;
    
    [Tooltip("Where projectile spawns (attach point on slingshot)")]
    [SerializeField] private Transform launchPoint;
    
    [Header("=== PULL MECHANICS ===")]
    [Tooltip("Maximum distance you can pull back")]
    [Range(1f, 10f)]
    [SerializeField] private float maxPullDistance = 3f;
    
    [Tooltip("Launch force multiplier")]
    [Range(1f, 50f)]
    [SerializeField] private float launchPower = 20f;
    
    [Tooltip("Camera to use for mouse input")]
    [SerializeField] private Camera mainCamera;
    
    [Header("=== TRAJECTORY ===")]
    [Tooltip("Show predicted trajectory line")]
    [SerializeField] private bool showTrajectory = true;
    
    [Tooltip("Number of points in trajectory line")]
    [Range(10, 100)]
    [SerializeField] private int trajectoryPoints = 30;
    
    [Tooltip("Time step for trajectory prediction")]
    [Range(0.01f, 0.1f)]
    [SerializeField] private float trajectoryTimeStep = 0.05f;
    
    [Header("=== VISUALS ===")]
    [Tooltip("Line renderer for trajectory")]
    [SerializeField] private LineRenderer trajectoryLine;
    
    [Tooltip("Visual object that moves when pulling (optional)")]
    [SerializeField] private Transform pullVisual;
    
    [Tooltip("Rope system for elastic bands (optional)")]
    [SerializeField] private SlingshotRope ropeSystem;
    
    [Header("=== LIMITS ===")]
    [Tooltip("Cooldown between shots (seconds)")]
    [SerializeField] private float shotCooldown = 0.5f;
    
    [Tooltip("Max number of active projectiles")]
    [SerializeField] private int maxActiveProjectiles = 5;
    
    // Private variables
    private Vector3 pullStartPosition;
    private Vector3 currentPullPosition;
    private bool isPulling = false;
    private bool canShoot = true;
    private float lastShotTime;
    private int activeProjectileCount = 0;
    
    // For mouse input in 3D
    private Plane pullPlane;
    private Vector3 originalLaunchPointPosition;
    
    void Start()
    {
        // Get camera if not assigned
        if (mainCamera == null)
            mainCamera = Camera.main;
        
        // Setup trajectory line
        if (trajectoryLine != null)
        {
            trajectoryLine.positionCount = trajectoryPoints;
            trajectoryLine.enabled = false;
        }
        
        // Store original position
        if (launchPoint != null)
            originalLaunchPointPosition = launchPoint.localPosition;
        
        Debug.Log("🎯 Slingshot Ready! Click and drag to pull back, release to launch!");
    }
    
    void Update()
    {
        HandleInput();
        
        if (isPulling)
        {
            UpdatePull();
            if (showTrajectory && trajectoryLine != null)
            {
                DrawTrajectory();
            }
        }
    }
    
    /// <summary>
    /// Handle mouse input for pulling and releasing
    /// </summary>
    void HandleInput()
    {
        // Start pulling
        if (Input.GetMouseButtonDown(0) && canShoot)
        {
            StartPull();
        }
        
        // Release and launch
        if (Input.GetMouseButtonUp(0) && isPulling)
        {
            Launch();
        }
    }
    
    /// <summary>
    /// Initialize pull mechanics
    /// </summary>
    void StartPull()
    {
        // Check cooldown
        if (Time.time - lastShotTime < shotCooldown)
            return;
        
        // Check max projectiles
        if (activeProjectileCount >= maxActiveProjectiles)
        {
            Debug.Log("⚠️ Too many projectiles! Wait for some to be destroyed.");
            return;
        }
        
        isPulling = true;
        
        // Create a plane perpendicular to camera at launch point
        pullPlane = new Plane(mainCamera.transform.forward, launchPoint.position);
        pullStartPosition = launchPoint.position;
        
        // Enable trajectory
        if (trajectoryLine != null)
            trajectoryLine.enabled = true;
        
        // Show rope if available
        if (ropeSystem != null)
            ropeSystem.SetRopeVisible(true);
        
        Debug.Log("🎯 Pulling slingshot...");
    }
    
    /// <summary>
    /// Update pull position based on mouse movement
    /// </summary>
    void UpdatePull()
    {
        // Cast ray from mouse position
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        
        // Find where ray intersects the pull plane
        float enter;
        if (pullPlane.Raycast(ray, out enter))
        {
            // Get world position
            Vector3 mouseWorldPos = ray.GetPoint(enter);
            
            // Calculate pull direction (opposite of aim direction)
            Vector3 pullDirection = pullStartPosition - mouseWorldPos;
            
            // Limit pull distance
            if (pullDirection.magnitude > maxPullDistance)
            {
                pullDirection = pullDirection.normalized * maxPullDistance;
            }
            
            currentPullPosition = pullStartPosition - pullDirection;
            
            // Update visual if assigned
            if (pullVisual != null)
            {
                pullVisual.position = currentPullPosition;
            }
            
            // Update launch point position for visual feedback
            if (launchPoint != null)
            {
                launchPoint.position = currentPullPosition;
            }
        }
    }
    
    /// <summary>
    /// Launch the projectile
    /// </summary>
    void Launch()
    {
        isPulling = false;
        
        // Calculate launch direction and force
        Vector3 launchDirection = (pullStartPosition - currentPullPosition).normalized;
        float pullAmount = Vector3.Distance(pullStartPosition, currentPullPosition);
        float launchForce = pullAmount * launchPower;
        
        // Spawn projectile
        if (projectilePrefab != null)
        {
            GameObject projectile = Instantiate(projectilePrefab, pullStartPosition, Quaternion.identity);
            
            // Apply force
            Rigidbody rb = projectile.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = launchDirection * launchForce;
                
                // Track projectile
                ProjectileTracker tracker = projectile.GetComponent<ProjectileTracker>();
                if (tracker != null)
                {
                    tracker.Initialize(this);
                }
                else
                {
                    // Add tracker if not present
                    tracker = projectile.AddComponent<ProjectileTracker>();
                    tracker.Initialize(this);
                }
                
                activeProjectileCount++;
            }
            
            Debug.Log($"🚀 Launched with force: {launchForce}");
        }
        
        // Reset visuals
        if (trajectoryLine != null)
            trajectoryLine.enabled = false;
        
        if (launchPoint != null)
            launchPoint.localPosition = originalLaunchPointPosition;
        
        if (pullVisual != null)
            pullVisual.position = pullStartPosition;
        
        // Set cooldown
        lastShotTime = Time.time;
    }
    
    /// <summary>
    /// Draw trajectory prediction line
    /// </summary>
    void DrawTrajectory()
    {
        Vector3 launchDirection = (pullStartPosition - currentPullPosition).normalized;
        float pullAmount = Vector3.Distance(pullStartPosition, currentPullPosition);
        float launchForce = pullAmount * launchPower;
        
        Vector3 velocity = launchDirection * launchForce;
        Vector3 position = pullStartPosition;
        
        for (int i = 0; i < trajectoryPoints; i++)
        {
            trajectoryLine.SetPosition(i, position);
            
            // Calculate next position using physics
            velocity += Physics.gravity * trajectoryTimeStep;
            position += velocity * trajectoryTimeStep;
        }
    }
    
    /// <summary>
    /// Called by projectile when destroyed
    /// </summary>
    public void OnProjectileDestroyed()
    {
        activeProjectileCount--;
        if (activeProjectileCount < 0)
            activeProjectileCount = 0;
    }
    
    // Debug visualization
    void OnDrawGizmos()
    {
        if (launchPoint == null)
            return;
        
        // Draw max pull radius
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(launchPoint.position, maxPullDistance);
        
        // Draw launch point
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(launchPoint.position, 0.1f);
    }
}

/// <summary>
/// Helper script to track projectile lifetime
/// </summary>
public class ProjectileTracker : MonoBehaviour
{
    private Slingshot3D slingshot;
    private float lifetime = 10f; // Auto-destroy after 10 seconds
    
    public void Initialize(Slingshot3D owner)
    {
        slingshot = owner;
        Destroy(gameObject, lifetime);
    }
    
    void OnDestroy()
    {
        if (slingshot != null)
        {
            slingshot.OnProjectileDestroyed();
        }
    }
}
