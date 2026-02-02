using UnityEngine;

/// <summary>
/// Simple FPS Slingshot - Keyboard Controlled Power
/// Q = Decrease Power | E = Increase Power | LEFT CLICK = Shoot
/// </summary>
public class SimpleFPSSlingshot : MonoBehaviour
{
    [Header("=== PROJECTILE ===")]
    [Tooltip("What to shoot (sphere, rock, etc.)")]
    [SerializeField] private GameObject projectilePrefab;
    
    [Header("=== POWER SETTINGS ===")]
    [Tooltip("Starting power")]
    [Range(10f, 50f)]
    [SerializeField] private float defaultPower = 30f;
    
    [Tooltip("Minimum power")]
    [Range(5f, 30f)]
    [SerializeField] private float minPower = 10f;
    
    [Tooltip("Maximum power")]
    [Range(30f, 100f)]
    [SerializeField] private float maxPower = 70f;
    
    [Tooltip("Power change per second when holding Q/E")]
    [Range(10f, 100f)]
    [SerializeField] private float powerChangeSpeed = 50f;
    
    [Header("=== MOUSE LOOK ===")]
    [Tooltip("Mouse sensitivity")]
    [Range(1f, 10f)]
    [SerializeField] private float mouseSensitivity = 3f;
    
    [Tooltip("Vertical look limit (degrees)")]
    [Range(60f, 90f)]
    [SerializeField] private float verticalLookLimit = 85f;
    
    [Header("=== SPAWN POINT ===")]
    [Tooltip("Where projectiles spawn (in front of camera)")]
    [Range(0.5f, 2f)]
    [SerializeField] private float spawnDistance = 1f;
    
    [Header("=== UI ===")]
    [Tooltip("Show power meter")]
    [SerializeField] private bool showPowerMeter = true;
    
    [Tooltip("Show crosshair")]
    [SerializeField] private bool showCrosshair = true;
    
    [Tooltip("Show controls help")]
    [SerializeField] private bool showControls = true;
    
    // Private variables
    private float currentPower;
    private float verticalRotation = 0f;
    private Camera playerCamera;
    
    void Start()
    {
        // Get or create camera
        playerCamera = GetComponentInChildren<Camera>();
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }
        
        // Set initial power
        currentPower = defaultPower;
        
        // Lock cursor
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        
        Debug.Log("═══════════════════════════════════");
        Debug.Log("🎯 Simple FPS Slingshot Ready!");
        Debug.Log("═══════════════════════════════════");
        Debug.Log("CONTROLS:");
        Debug.Log("• MOUSE: Look around");
        Debug.Log("• Q: Decrease power");
        Debug.Log("• E: Increase power");
        Debug.Log("• LEFT CLICK: Shoot");
        Debug.Log("• ESC: Unlock cursor");
        Debug.Log("═══════════════════════════════════");
    }
    
    void Update()
    {
        HandleCursor();
        HandleMouseLook();
        HandlePowerControl();
        HandleShooting();
    }
    
    void HandleCursor()
    {
        // Unlock cursor
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        
        // Re-lock cursor
        if (Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
    
    void HandleMouseLook()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
            return;
        
        // Get mouse input
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;
        
        // Rotate player horizontally (Y-axis)
        transform.Rotate(Vector3.up * mouseX);
        
        // Rotate camera vertically (X-axis)
        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, -verticalLookLimit, verticalLookLimit);
        playerCamera.transform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
    }
    
    void HandlePowerControl()
    {
        // Q = Decrease power
        if (Input.GetKey(KeyCode.Q))
        {
            currentPower -= powerChangeSpeed * Time.deltaTime;
            currentPower = Mathf.Clamp(currentPower, minPower, maxPower);
        }
        
        // E = Increase power
        if (Input.GetKey(KeyCode.E))
        {
            currentPower += powerChangeSpeed * Time.deltaTime;
            currentPower = Mathf.Clamp(currentPower, minPower, maxPower);
        }
    }
    
    void HandleShooting()
    {
        // Left click to shoot
        if (Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.Locked)
        {
            Shoot();
        }
    }
    
    void Shoot()
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning("⚠️ No projectile prefab assigned! Add one in the Inspector.");
            return;
        }
        
        // Spawn position (in front of camera)
        Vector3 spawnPos = playerCamera.transform.position + playerCamera.transform.forward * spawnDistance;
        
        // Create projectile
        GameObject projectile = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
        
        // Add rigidbody if it doesn't have one
        Rigidbody rb = projectile.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = projectile.AddComponent<Rigidbody>();
            rb.mass = 0.1f;
        }
        
        // Launch projectile
        Vector3 shootDirection = playerCamera.transform.forward;
        rb.linearVelocity = shootDirection * currentPower;
        
        // Auto-destroy after 10 seconds
        Destroy(projectile, 10f);
        
        Debug.Log($"🚀 Shot! Power: {currentPower:F1}");
    }
    
    void OnGUI()
    {
        if (showPowerMeter)
        {
            DrawPowerMeter();
        }
        
        if (showCrosshair && Cursor.lockState == CursorLockMode.Locked)
        {
            DrawCrosshair();
        }
        
        if (showControls)
        {
            DrawControls();
        }
    }
    
    void DrawPowerMeter()
    {
        float meterWidth = 250f;
        float meterHeight = 35f;
        float x = Screen.width - meterWidth - 20f;
        float y = 20f;
        
        // Calculate fill percentage
        float fillPercent = (currentPower - minPower) / (maxPower - minPower);
        
        // Background
        GUI.color = new Color(0, 0, 0, 0.7f);
        GUI.Box(new Rect(x - 2, y - 2, meterWidth + 4, meterHeight + 4), "");
        
        // Fill bar
        Color fillColor = Color.Lerp(Color.red, Color.green, fillPercent);
        GUI.color = fillColor;
        GUI.Box(new Rect(x, y, meterWidth * fillPercent, meterHeight), "");
        
        // Border
        GUI.color = Color.white;
        GUI.Box(new Rect(x - 1, y - 1, meterWidth + 2, meterHeight + 2), "");
        
        // Text
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.alignment = TextAnchor.MiddleCenter;
        style.fontSize = 16;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;
        
        string powerText = $"POWER: {currentPower:F0}";
        
        // Shadow
        GUI.color = new Color(0, 0, 0, 0.8f);
        GUI.Label(new Rect(x + 1, y + 1, meterWidth, meterHeight), powerText, style);
        
        // Main text
        GUI.color = Color.white;
        GUI.Label(new Rect(x, y, meterWidth, meterHeight), powerText, style);
    }
    
    void DrawCrosshair()
    {
        float size = 10f;
        float thickness = 2f;
        float gap = 8f;
        float centerX = Screen.width / 2;
        float centerY = Screen.height / 2;
        
        GUI.color = new Color(1f, 1f, 1f, 0.9f);
        
        // Horizontal lines
        GUI.Box(new Rect(centerX - size - gap, centerY - thickness/2, size, thickness), "");
        GUI.Box(new Rect(centerX + gap, centerY - thickness/2, size, thickness), "");
        
        // Vertical lines
        GUI.Box(new Rect(centerX - thickness/2, centerY - size - gap, thickness, size), "");
        GUI.Box(new Rect(centerX - thickness/2, centerY + gap, thickness, size), "");
        
        // Center dot
        GUI.color = new Color(1f, 0f, 0f, 0.7f);
        GUI.Box(new Rect(centerX - 1.5f, centerY - 1.5f, 3, 3), "");
    }
    
    void DrawControls()
    {
        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 13;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;
        style.alignment = TextAnchor.MiddleLeft;
        
        float x = 10f;
        float y = 10f;
        float lineHeight = 20f;
        
        string[] controls = new string[]
        {
            "Q / E: Adjust Power",
            "LEFT CLICK: Shoot",
            "MOUSE: Look Around",
            "ESC: Unlock Cursor"
        };
        
        for (int i = 0; i < controls.Length; i++)
        {
            // Shadow
            GUI.color = new Color(0, 0, 0, 0.8f);
            GUI.Label(new Rect(x + 1, y + 1 + i * lineHeight, 300, lineHeight), controls[i], style);
            
            // Main text
            GUI.color = Color.white;
            GUI.Label(new Rect(x, y + i * lineHeight, 300, lineHeight), controls[i], style);
        }
    }
}
