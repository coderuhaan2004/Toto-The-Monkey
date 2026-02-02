using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Scene Transition with Fade Effect
/// Smoothly fades to black before loading new scene
/// </summary>
public class SceneTransitionFade : MonoBehaviour
{
    [Header("=== SCENE SETTINGS ===")]
    [SerializeField] private string sceneName = "NextScene";
    [SerializeField] private int sceneIndex = -1;
    [SerializeField] private bool useSceneName = true;
    
    [Header("=== TRIGGER SETTINGS ===")]
    [SerializeField] private string triggerTag = "Player";
    [SerializeField] private bool oneTimeUse = true;
    
    [Header("=== FADE SETTINGS ===")]
    [Tooltip("Duration of fade to black (seconds)")]
    [Range(0.1f, 5f)]
    [SerializeField] private float fadeDuration = 1f;
    
    [Tooltip("Color to fade to")]
    [SerializeField] private Color fadeColor = Color.black;
    
    [Tooltip("Pause before loading scene (at black screen)")]
    [Range(0f, 3f)]
    [SerializeField] private float pauseAtBlack = 0.5f;
    
    [Header("=== UI ===")]
    [Tooltip("UI Image for fade overlay (automatically created if not assigned)")]
    [SerializeField] private UnityEngine.UI.Image fadeImage;
    
    [Tooltip("Loading text to show during transition")]
    [SerializeField] private UnityEngine.UI.Text loadingText;
    
    [Tooltip("Loading message")]
    [SerializeField] private string loadingMessage = "Loading...";
    
    [Header("=== AUDIO ===")]
    [SerializeField] private AudioClip transitionSound;
    
    private bool hasTriggered = false;
    private Canvas fadeCanvas;
    
    void Start()
    {
        // Ensure trigger collider exists
        Collider col = GetComponent<Collider>();
        if (col == null)
        {
            BoxCollider box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
        }
        else if (!col.isTrigger)
        {
            col.isTrigger = true;
        }
        
        // Create fade overlay if not assigned
        if (fadeImage == null)
        {
            CreateFadeOverlay();
        }
        else
        {
            // Make sure it starts transparent
            Color c = fadeImage.color;
            c.a = 0;
            fadeImage.color = c;
        }
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (hasTriggered && oneTimeUse) return;
        
        if (other.CompareTag(triggerTag))
        {
            TriggerTransition();
        }
    }
    
    /// <summary>
    /// Create fade overlay UI
    /// </summary>
    void CreateFadeOverlay()
    {
        // Create canvas
        GameObject canvasObj = new GameObject("FadeCanvas");
        fadeCanvas = canvasObj.AddComponent<Canvas>();
        fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        fadeCanvas.sortingOrder = 9999; // Render on top of everything
        
        canvasObj.AddComponent<GraphicRaycaster>();
        
        // Create fade image
        GameObject imageObj = new GameObject("FadeImage");
        imageObj.transform.SetParent(canvasObj.transform, false);
        
        fadeImage = imageObj.AddComponent<Image>();
        fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0); // Start transparent
        
        RectTransform rect = imageObj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero; // Bottom-left
        rect.offsetMax = Vector2.zero; // Top-right
        
        DontDestroyOnLoad(canvasObj);
        
        Debug.Log("✅ Fade overlay created");
    }
    
    /// <summary>
    /// Start transition
    /// </summary>
    void TriggerTransition()
    {
        hasTriggered = true;
        
        Debug.Log($"🌅 Starting fade transition to scene: {(useSceneName ? sceneName : sceneIndex.ToString())}");
        
        // Play sound
        if (transitionSound != null)
        {
            AudioSource.PlayClipAtPoint(transitionSound, transform.position);
        }
        
        // Start fade
        StartCoroutine(FadeAndLoadScene());
    }
    
    /// <summary>
    /// Fade to black and load scene
    /// </summary>
    IEnumerator FadeAndLoadScene()
    {
        // Show loading text
        if (loadingText != null)
        {
            loadingText.text = loadingMessage;
        }
        
        // Fade to black
        float elapsed = 0f;
        Color startColor = fadeImage.color;
        Color targetColor = fadeColor;
        targetColor.a = 1f;
        
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fadeDuration;
            fadeImage.color = Color.Lerp(startColor, targetColor, t);
            yield return null;
        }
        
        fadeImage.color = targetColor;
        
        // Pause at black
        yield return new WaitForSeconds(pauseAtBlack);
        
        // Load scene
        if (useSceneName)
        {
            SceneManager.LoadScene(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneIndex);
        }
    }
    
    /// <summary>
    /// Manually trigger transition
    /// </summary>
    public void ManualTrigger()
    {
        TriggerTransition();
    }
    
    void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            Gizmos.color = new Color(1, 0.5f, 0, 0.3f);
            
            if (col is BoxCollider)
            {
                BoxCollider box = col as BoxCollider;
                Gizmos.matrix = transform.localToWorldMatrix;
                Gizmos.DrawCube(box.center, box.size);
            }
        }
        
        #if UNITY_EDITOR
        string label = useSceneName ? $"🌅 → {sceneName}" : $"🌅 → Scene {sceneIndex}";
        UnityEditor.Handles.Label(transform.position + Vector3.up, label);
        #endif
    }
}