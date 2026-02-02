using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Scene Transition Trigger - Simple collider-based scene changer
/// When player enters the trigger, loads a new scene
/// </summary>
public class SceneTransitionTrigger : MonoBehaviour
{
    [Header("=== SCENE SETTINGS ===")]
    [Tooltip("Name of the scene to load (must be in Build Settings)")]
    [SerializeField] private string sceneName = "NextScene";
    
    [Tooltip("OR use scene index (0 = first scene in Build Settings)")]
    [SerializeField] private int sceneIndex = -1;
    
    [Tooltip("Use scene name (true) or scene index (false)")]
    [SerializeField] private bool useSceneName = true;
    
    [Header("=== TRIGGER SETTINGS ===")]
    [Tooltip("Tag that triggers scene change (usually 'Player')")]
    [SerializeField] private string triggerTag = "Player";
    
    [Tooltip("Delay before loading scene (seconds)")]
    [Range(0f, 10f)]
    [SerializeField] private float loadDelay = 0f;
    
    [Header("=== OPTIONS ===")]
    [Tooltip("Only trigger once, then disable")]
    [SerializeField] private bool oneTimeUse = true;
    
    [Tooltip("Show message in console when triggered")]
    [SerializeField] private bool showDebugMessage = true;
    
    [Header("=== VISUAL FEEDBACK ===")]
    [Tooltip("UI Text to show transition message (optional)")]
    [SerializeField] private UnityEngine.UI.Text transitionText;
    
    [Tooltip("Message to display when transitioning")]
    [SerializeField] private string transitionMessage = "Loading...";
    
    [Header("=== AUDIO ===")]
    [Tooltip("Sound to play when trigger is activated")]
    [SerializeField] private AudioClip transitionSound;
    
    private bool hasTriggered = false;
    
    void Start()
    {
        // Make sure this has a trigger collider
        Collider col = GetComponent<Collider>();
        if (col == null)
        {
            Debug.LogWarning($"⚠️ {gameObject.name}: No collider found! Adding BoxCollider as trigger.");
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
        }
        else if (!col.isTrigger)
        {
            Debug.LogWarning($"⚠️ {gameObject.name}: Collider is not set to Trigger! Enabling it now.");
            col.isTrigger = true;
        }
        
        // Hide transition text initially
        if (transitionText != null)
        {
            transitionText.text = "";
        }
    }
    
    void OnTriggerEnter(Collider other)
    {
        // Check if already triggered (if one-time use)
        if (hasTriggered && oneTimeUse)
            return;
        
        // Check if correct tag
        if (other.CompareTag(triggerTag))
        {
            TriggerSceneTransition();
        }
    }
    
    /// <summary>
    /// Trigger the scene transition
    /// </summary>
    void TriggerSceneTransition()
    {
        hasTriggered = true;
        
        if (showDebugMessage)
        {
            if (useSceneName)
                Debug.Log($"🚪 Scene transition triggered! Loading scene: '{sceneName}'");
            else
                Debug.Log($"🚪 Scene transition triggered! Loading scene index: {sceneIndex}");
        }
        
        // Show transition message
        if (transitionText != null)
        {
            transitionText.text = transitionMessage;
        }
        
        // Play sound
        PlayTransitionSound();
        
        // Load scene (with delay if specified)
        if (loadDelay > 0)
        {
            Invoke(nameof(LoadScene), loadDelay);
        }
        else
        {
            LoadScene();
        }
    }
    
    /// <summary>
    /// Load the scene
    /// </summary>
    void LoadScene()
    {
        if (useSceneName)
        {
            // Load by name
            if (!string.IsNullOrEmpty(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
            else
            {
                Debug.LogError("⚠️ Scene name is empty! Cannot load scene.");
            }
        }
        else
        {
            // Load by index
            if (sceneIndex >= 0 && sceneIndex < SceneManager.sceneCountInBuildSettings)
            {
                SceneManager.LoadScene(sceneIndex);
            }
            else
            {
                Debug.LogError($"⚠️ Invalid scene index: {sceneIndex}. Check Build Settings.");
            }
        }
    }
    
    /// <summary>
    /// Play transition sound
    /// </summary>
    void PlayTransitionSound()
    {
        if (transitionSound == null) return;
        
        // Play at this position
        AudioSource.PlayClipAtPoint(transitionSound, transform.position);
    }
    
    /// <summary>
    /// Manually trigger scene change (for other scripts)
    /// </summary>
    public void ManualTrigger()
    {
        TriggerSceneTransition();
    }
    
    // Debug visualization
    void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            // Draw the trigger zone
            Gizmos.color = new Color(0, 1, 0, 0.3f);
            
            if (col is BoxCollider)
            {
                BoxCollider box = col as BoxCollider;
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawCube(box.center, box.size);
                Gizmos.color = Color.green;
                Gizmos.DrawWireCube(box.center, box.size);
            }
            else if (col is SphereCollider)
            {
                SphereCollider sphere = col as SphereCollider;
                Gizmos.DrawSphere(transform.position + sphere.center, sphere.radius);
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(transform.position + sphere.center, sphere.radius);
            }
            else if (col is CapsuleCollider)
            {
                // Just draw approximate sphere for capsule
                CapsuleCollider capsule = col as CapsuleCollider;
                Gizmos.DrawSphere(transform.position + capsule.center, capsule.radius);
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(transform.position + capsule.center, capsule.radius);
            }
        }
        
        // Draw label
        #if UNITY_EDITOR
        string label = useSceneName ? $"→ {sceneName}" : $"→ Scene {sceneIndex}";
        UnityEditor.Handles.Label(transform.position + Vector3.up, label);
        #endif
    }
}