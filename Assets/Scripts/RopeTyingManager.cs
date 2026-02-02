using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Rope Tying Manager - Manages the rope tying sequence
/// Phase 1: Player ties rope to left tree
/// Phase 2: Player pulls rope across to right tree
/// </summary>
public class RopeTyingManager : MonoBehaviour
{
    [Header("=== TREE REFERENCES ===")]
    [Tooltip("Left tree where rope starts")]
    [SerializeField] private Transform leftTree;
    
    [Tooltip("Right tree where rope ends")]
    [SerializeField] private Transform rightTree;
    
    [Tooltip("Tie point on left tree (optional - uses tree position if not set)")]
    [SerializeField] private Transform leftTiePoint;
    
    [Tooltip("Tie point on right tree (optional - uses tree position if not set)")]
    [SerializeField] private Transform rightTiePoint;
    
    [Header("=== ROPE SETTINGS ===")]
    [Tooltip("Rope material")]
    [SerializeField] private Material ropeMaterial;
    
    [Tooltip("Rope width")]
    [Range(0.01f, 0.5f)]
    [SerializeField] private float ropeWidth = 0.05f;
    
    [Tooltip("Rope color")]
    [SerializeField] private Color ropeColor = new Color(0.6f, 0.4f, 0.2f);
    
    [Tooltip("Number of segments in rope (more = smoother but heavier)")]
    [Range(10, 100)]
    [SerializeField] private int ropeSegments = 30;
    
    [Tooltip("Rope sag amount (how much it droops)")]
    [Range(0f, 5f)]
    [SerializeField] private float ropeSag = 1.5f;
    
    [Header("=== INTERACTION ===")]
    [Tooltip("Distance player must be from tree to tie")]
    [Range(1f, 10f)]
    [SerializeField] private float tieDistance = 3f;
    
    [Tooltip("Key to press to tie rope")]
    [SerializeField] private KeyCode tieKey = KeyCode.E;
    
    [Tooltip("How fast rope extends when pulling")]
    [Range(0.5f, 5f)]
    [SerializeField] private float ropeExtendSpeed = 2f;
    
    [Header("=== UI ===")]
    [Tooltip("UI Text for instructions")]
    [SerializeField] private Text instructionText;
    
    [Tooltip("Show distance to tree in UI")]
    [SerializeField] private bool showDistance = true;
    
    [Header("=== AUDIO ===")]
    [SerializeField] private AudioClip tieSound;
    [SerializeField] private AudioClip pullSound;
    [SerializeField] private AudioClip completeSound;
    
    [Header("=== EVENTS ===")]
    [Tooltip("Called when rope is fully tied")]
    [SerializeField] private UnityEngine.Events.UnityEvent onRopeComplete;
    
    // State tracking
    private enum RopeState
    {
        NotStarted,
        WaitingForLeftTie,
        ExtendingRope,
        WaitingForRightTie,
        Complete
    }
    
    private RopeState currentState = RopeState.NotStarted;
    private GameObject player;
    private LineRenderer ropeLineRenderer;
    private GameObject ropeObject;
    private float currentRopeExtension = 0f;
    private bool hasRope = false;
    
    void Start()
    {
        // Auto-find trees if not assigned
        if (leftTree == null)
        {
            GameObject leftTreeObj = GameObject.Find("LeftTree");
            if (leftTreeObj != null) leftTree = leftTreeObj.transform;
        }
        
        if (rightTree == null)
        {
            GameObject rightTreeObj = GameObject.Find("RightTree");
            if (rightTreeObj != null) rightTree = rightTreeObj.transform;
        }
        
        // Use tree positions if tie points not set
        if (leftTiePoint == null) leftTiePoint = leftTree;
        if (rightTiePoint == null) rightTiePoint = rightTree;
        
        // Validate setup
        if (leftTree == null || rightTree == null)
        {
            Debug.LogError("⚠️ RopeTyingManager: Left or Right tree not assigned!");
        }
        
        UpdateInstructionText("");
    }
    
    void Update()
    {
        if (currentState == RopeState.NotStarted || currentState == RopeState.Complete)
            return;
        
        if (player == null)
            return;
        
        switch (currentState)
        {
            case RopeState.WaitingForLeftTie:
                HandleLeftTiePhase();
                break;
                
            case RopeState.ExtendingRope:
                HandleRopeExtension();
                break;
                
            case RopeState.WaitingForRightTie:
                HandleRightTiePhase();
                break;
        }
    }
    
    /// <summary>
    /// Called by HangingRope when player grabs it
    /// </summary>
    public void StartRopeTying(GameObject playerObj)
    {
        player = playerObj;
        hasRope = true;
        currentState = RopeState.WaitingForLeftTie;
        
        Debug.Log("🪢 Rope tying sequence started!");
        UpdateInstructionText($"Go to the left tree and press [{tieKey}] to tie the rope");
    }
    
    /// <summary>
    /// Phase 1: Tie rope to left tree
    /// </summary>
    void HandleLeftTiePhase()
    {
        if (leftTree == null) return;
        
        float distance = Vector3.Distance(player.transform.position, leftTree.position);
        
        // Update UI
        if (showDistance)
        {
            UpdateInstructionText($"Distance to left tree: {distance:F1}m - Press [{tieKey}] to tie");
        }
        
        // Check if player is close enough and presses key
        if (distance <= tieDistance && Input.GetKeyDown(tieKey))
        {
            TieToLeftTree();
        }
    }
    
    /// <summary>
    /// Tie rope to left tree
    /// </summary>
    void TieToLeftTree()
    {
        Debug.Log("✅ Rope tied to left tree!");
        
        // Play sound
        // PlaySound(tieSound);
        
        // Create rope visual
        CreateRopeVisual();
        
        // Change state
        currentState = RopeState.ExtendingRope;
        currentRopeExtension = 0f;
        
        UpdateInstructionText("Walk towards the right tree to extend the rope");
    }
    
    /// <summary>
    /// Phase 2: Extend rope as player walks toward right tree
    /// </summary>
    void HandleRopeExtension()
    {
        if (rightTree == null || player == null) return;
        
        // Calculate how much rope should be extended based on player position
        float totalDistance = Vector3.Distance(leftTiePoint.position, rightTiePoint.position);
        float playerDistanceFromLeft = Vector3.Distance(player.transform.position, leftTiePoint.position);
        
        // Target extension is how far player has walked (clamped to total distance)
        float targetExtension = Mathf.Clamp(playerDistanceFromLeft, 0f, totalDistance);
        
        // Smoothly extend rope
        currentRopeExtension = Mathf.Lerp(currentRopeExtension, targetExtension, Time.deltaTime * ropeExtendSpeed);
        
        // Update rope visual
        UpdateRopeVisual(currentRopeExtension);
        
        // Check if player is close to right tree
        float distanceToRightTree = Vector3.Distance(player.transform.position, rightTree.position);
        
        if (distanceToRightTree <= tieDistance)
        {
            // Player can now tie to right tree
            currentState = RopeState.WaitingForRightTie;
            UpdateInstructionText($"Press [{tieKey}] to tie rope to right tree");
        }
        else
        {
            // Show progress
            float progress = (currentRopeExtension / totalDistance) * 100f;
            UpdateInstructionText($"Extending rope... {progress:F0}% - Distance to right tree: {distanceToRightTree:F1}m");
        }
    }
    
    /// <summary>
    /// Phase 3: Tie rope to right tree
    /// </summary>
    void HandleRightTiePhase()
    {
        if (rightTree == null) return;
        
        float distance = Vector3.Distance(player.transform.position, rightTree.position);
        
        // Update UI
        if (showDistance)
        {
            UpdateInstructionText($"Distance to right tree: {distance:F1}m - Press [{tieKey}] to tie");
        }
        
        // Check if player presses key
        if (Input.GetKeyDown(tieKey))
        {
            TieToRightTree();
        }
    }
    
    /// <summary>
    /// Complete rope tying
    /// </summary>
    void TieToRightTree()
    {
        Debug.Log("✅ Rope tied to right tree! Rope tying complete!");
        
        // Play sound
        // PlaySound(completeSound);
        
        // Extend rope fully
        float totalDistance = Vector3.Distance(leftTiePoint.position, rightTiePoint.position);
        UpdateRopeVisual(totalDistance);
        
        // Change state
        currentState = RopeState.Complete;
        
        UpdateInstructionText("✅ Rope successfully tied between trees!");
        
        SceneManager.LoadScene("Catapult");
    }
    
    /// <summary>
    /// Create the rope visual (LineRenderer)
    /// </summary>
    void CreateRopeVisual()
    {
        // Create rope GameObject
        ropeObject = new GameObject("TiedRope");
        ropeObject.transform.position = leftTiePoint.position;
        
        // Add LineRenderer
        ropeLineRenderer = ropeObject.AddComponent<LineRenderer>();
        
        // Configure LineRenderer
        ropeLineRenderer.material = ropeMaterial;
        ropeLineRenderer.startColor = ropeColor;
        ropeLineRenderer.endColor = ropeColor;
        ropeLineRenderer.startWidth = ropeWidth;
        ropeLineRenderer.endWidth = ropeWidth;
        ropeLineRenderer.positionCount = ropeSegments;
        ropeLineRenderer.useWorldSpace = true;
        
        // Use curve for better visuals
        ropeLineRenderer.textureMode = LineTextureMode.Tile;
        
        Debug.Log("🪢 Rope visual created");
    }
    
    /// <summary>
    /// Update rope visual to show extension and sag
    /// </summary>
    void UpdateRopeVisual(float extension)
    {
        if (ropeLineRenderer == null) return;
        
        Vector3 start = leftTiePoint.position;
        Vector3 end = rightTiePoint.position;
        
        // Calculate current end point based on extension
        float totalDistance = Vector3.Distance(start, end);
        float extensionRatio = Mathf.Clamp01(extension / totalDistance);
        Vector3 currentEnd = Vector3.Lerp(start, end, extensionRatio);
        
        // Generate rope curve with sag
        for (int i = 0; i < ropeSegments; i++)
        {
            float t = i / (float)(ropeSegments - 1);
            
            // Linear interpolation between start and current end
            Vector3 point = Vector3.Lerp(start, currentEnd, t);
            
            // Add sag (parabolic curve)
            float sagAmount = ropeSag * (1f - Mathf.Pow(2f * t - 1f, 2f)); // Parabola
            point.y -= sagAmount * extensionRatio; // Scale sag by extension
            
            ropeLineRenderer.SetPosition(i, point);
        }
    }
    
    /// <summary>
    /// Update instruction text
    /// </summary>
    void UpdateInstructionText(string message)
    {
        if (instructionText != null)
        {
            instructionText.text = message;
        }
    }
    
    /// <summary>
    /// Hide instruction text
    /// </summary>
    void HideInstructions()
    {
        UpdateInstructionText("");
    }
    
    /// <summary>
    /// Play sound effect
    /// </summary>
    // void PlaySound(AudioClip clip)
    // {
    //     if (clip == null) return;
        
    //     AudioManager audioManager = FindFirstObjectByType<AudioManager>();
    //     if (audioManager != null)
    //     {
    //         AudioManager.PlaySound(clip);
    //     }
    //     else
    //     {
    //         AudioSource.PlayClipAtPoint(clip, player.transform.position);
    //     }
    // }
    
    /// <summary>
    /// Get current rope state
    /// </summary>
    public bool IsRopeComplete()
    {
        return currentState == RopeState.Complete;
    }
    
    /// <summary>
    /// Get current state
    /// </summary>
    public string GetCurrentState()
    {
        return currentState.ToString();
    }
    
    // Debug visualization
    void OnDrawGizmos()
    {
        if (leftTree == null || rightTree == null) return;
        
        Vector3 leftPos = leftTiePoint != null ? leftTiePoint.position : leftTree.position;
        Vector3 rightPos = rightTiePoint != null ? rightTiePoint.position : rightTree.position;
        
        // Draw line between trees
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(leftPos, rightPos);
        
        // Draw tie distance spheres
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(leftPos, tieDistance);
        Gizmos.DrawWireSphere(rightPos, tieDistance);
        
        // Draw labels
        #if UNITY_EDITOR
        UnityEditor.Handles.Label(leftPos + Vector3.up * 2, "Left Tree\nTie Point");
        UnityEditor.Handles.Label(rightPos + Vector3.up * 2, "Right Tree\nTie Point");
        
        float distance = Vector3.Distance(leftPos, rightPos);
        Vector3 midPoint = (leftPos + rightPos) / 2f;
        UnityEditor.Handles.Label(midPoint, $"Distance: {distance:F1}m");
        #endif
    }
}
