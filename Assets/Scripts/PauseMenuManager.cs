using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

/// <summary>
/// Pause Menu Manager - FIXED VERSION
/// Press ESC to open/close pause menu
/// Works across all scenes with proper button clicks
/// </summary>
public class PauseMenuManager : MonoBehaviour
{
    [Header("=== MENU SETTINGS ===")]
    [Tooltip("Key to open/close pause menu")]
    [SerializeField] private KeyCode pauseKey = KeyCode.P;
    
    [Tooltip("Pause the game when menu is open")]
    [SerializeField] private bool pauseTime = true;
    
    [Header("=== VISUALS ===")]
    [Tooltip("Background overlay color (alpha controls transparency)")]
    [SerializeField] private Color backgroundColor = new Color(0, 0, 0, 0.7f);
    
    [Tooltip("Menu title text")]
    [SerializeField] private string menuTitle = "PAUSED";
    
    [Tooltip("Restart button text")]
    [SerializeField] private string restartButtonText = "RESTART";
    
    [Tooltip("Exit button text")]
    [SerializeField] private string exitButtonText = "EXIT";
    
    [Header("=== TEXT STYLING ===")]
    [Tooltip("Font for all text (leave empty for default)")]
    [SerializeField] private Font customFont;
    
    [Tooltip("Title font size")]
    [Range(20, 100)]
    [SerializeField] private int titleFontSize = 60;
    
    [Tooltip("Button font size")]
    [Range(14, 60)]
    [SerializeField] private int buttonFontSize = 30;
    
    [Tooltip("Title text color")]
    [SerializeField] private Color titleColor = Color.white;
    
    [Tooltip("Button text color (normal)")]
    [SerializeField] private Color buttonTextColor = Color.white;
    
    [Tooltip("Button text color (hover)")]
    [SerializeField] private Color buttonHoverColor = new Color(1f, 0.8f, 0f);
    
    [Tooltip("Button background color")]
    [SerializeField] private Color buttonBackgroundColor = new Color(0.2f, 0.2f, 0.2f, 0.8f);
    
    public enum ExitAction
    {
        QuitGame,
        LoadMainMenu,
        LoadSpecificScene
    }
    
    [Tooltip("What exit button does")]
    [SerializeField] private ExitAction exitAction = ExitAction.QuitGame;
    
    [Tooltip("Main menu scene name")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    
    [Header("=== AUDIO ===")]
    [Tooltip("Sound when opening menu")]
    [SerializeField] private AudioClip openSound;
    
    [Tooltip("Sound when closing menu")]
    [SerializeField] private AudioClip closeSound;
    
    [Tooltip("Sound when clicking button")]
    [SerializeField] private AudioClip clickSound;
    
    // Private variables
    private GameObject menuCanvas;
    private bool isPaused = false;
    private static GameObject persistentEventSystem;
    
    void Awake()
    {
        // Ensure EventSystem exists FIRST
        EnsureEventSystem();
        
        // Create pause menu UI
        CreatePauseMenu();
        
        Debug.Log("✅ PauseMenuManager initialized");
    }
    
    void Update()
    {
        // Toggle pause menu
        if (Input.GetKeyDown(pauseKey))
        {
            if (isPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }
    
    /// <summary>
    /// Ensure EventSystem exists - CRITICAL for button clicks
    /// </summary>
    void EnsureEventSystem()
    {
        // Check if EventSystem exists in scene
        EventSystem currentES = EventSystem.current;
        
        if (currentES == null)
        {
            Debug.Log("⚠️ No EventSystem found! Creating one...");
            
            // Check if we have a persistent one
            if (persistentEventSystem == null)
            {
                // Create new EventSystem
                persistentEventSystem = new GameObject("EventSystem");
                persistentEventSystem.AddComponent<EventSystem>();
                persistentEventSystem.AddComponent<StandaloneInputModule>();
                DontDestroyOnLoad(persistentEventSystem);
                
                Debug.Log("✅ EventSystem created and set to persist!");
            }
            else
            {
                Debug.Log("✅ Using existing persistent EventSystem");
            }
        }
        else
        {
            Debug.Log("✅ EventSystem already exists in scene");
            
            // If scene has EventSystem, don't create persistent one
            if (persistentEventSystem != null && persistentEventSystem != currentES.gameObject)
            {
                Destroy(persistentEventSystem);
                persistentEventSystem = null;
            }
        }
    }
    
    /// <summary>
    /// Create the pause menu UI
    /// </summary>
    void CreatePauseMenu()
    {
        // Create canvas
        menuCanvas = new GameObject("PauseMenuCanvas");
        Canvas canvas = menuCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999; // Very high to be on top
        
        // Add CanvasScaler
        CanvasScaler scaler = menuCanvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        
        // Add GraphicRaycaster (REQUIRED for clicks!)
        GraphicRaycaster raycaster = menuCanvas.AddComponent<GraphicRaycaster>();
        
        DontDestroyOnLoad(menuCanvas); // Make menu persist
        
        // Create background overlay
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(menuCanvas.transform, false);
        
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.color = backgroundColor;
        bgImage.raycastTarget = true; // Can block clicks behind it
        
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        
        // Create menu panel
        GameObject menuPanel = new GameObject("MenuPanel");
        menuPanel.transform.SetParent(menuCanvas.transform, false);
        
        RectTransform panelRect = menuPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(400, 400);
        panelRect.anchoredPosition = Vector2.zero;
        
        // Create title
        CreateTitle(menuPanel);
        
        // Create buttons
        CreateButton(menuPanel, restartButtonText, new Vector2(0, -20), OnRestartClicked);
        CreateButton(menuPanel, exitButtonText, new Vector2(0, -120), OnExitClicked);
        
        // Hide menu initially
        menuCanvas.SetActive(false);
        
        Debug.Log("✅ Pause menu UI created!");
    }
    
    /// <summary>
    /// Create title text
    /// </summary>
    void CreateTitle(GameObject parent)
    {
        GameObject titleObj = new GameObject("Title");
        titleObj.transform.SetParent(parent.transform, false);
        
        Text titleText = titleObj.AddComponent<Text>();
        titleText.text = menuTitle;
        titleText.font = customFont != null ? customFont : Resources.GetBuiltinResource<Font>("Arial.ttf");
        titleText.fontSize = titleFontSize;
        titleText.color = titleColor;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.fontStyle = FontStyle.Bold;
        titleText.raycastTarget = false; // Don't block clicks
        
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(400, 100);
        titleRect.anchoredPosition = new Vector2(0, -50);
    }
    
    /// <summary>
    /// Create a button with background
    /// </summary>
    void CreateButton(GameObject parent, string text, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        // Create button GameObject
        GameObject buttonObj = new GameObject(text + "Button");
        buttonObj.transform.SetParent(parent.transform, false);
        
        // Setup RectTransform
        RectTransform buttonRect = buttonObj.AddComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(300, 70);
        buttonRect.anchoredPosition = position;
        
        // Add button background image
        Image buttonImage = buttonObj.AddComponent<Image>();
        buttonImage.color = buttonBackgroundColor;
        buttonImage.raycastTarget = true; // MUST be true for clicks!
        
        // Add Button component
        Button button = buttonObj.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.transition = Selectable.Transition.ColorTint;
        
        // Set color transitions
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f);
        button.colors = colors;
        
        // Add click listener
        button.onClick.AddListener(() => {
            Debug.Log($"🖱️ Button clicked: {text}");
            onClick.Invoke();
        });
        
        // Create button text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);
        
        Text buttonText = textObj.AddComponent<Text>();
        buttonText.text = text;
        buttonText.font = customFont != null ? customFont : Resources.GetBuiltinResource<Font>("Arial.ttf");
        buttonText.fontSize = buttonFontSize;
        buttonText.color = buttonTextColor;
        buttonText.alignment = TextAnchor.MiddleCenter;
        buttonText.fontStyle = FontStyle.Bold;
        buttonText.raycastTarget = false; // Don't block clicks on parent button
        
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        
        Debug.Log($"✅ Button created: {text}");
    }
    
    /// <summary>
    /// Pause the game
    /// </summary>
    public void PauseGame()
    {
        // Double-check EventSystem exists
        EnsureEventSystem();
        
        isPaused = true;
        
        if (menuCanvas != null)
        {
            menuCanvas.SetActive(true);
            Debug.Log("✅ Menu canvas activated");
        }
        else
        {
            Debug.LogError("❌ Menu canvas is NULL!");
        }
        
        if (pauseTime)
        {
            Time.timeScale = 0f;
        }
        
        // Check if EventSystem is active
        if (EventSystem.current != null)
        {
            Debug.Log($"✅ EventSystem active: {EventSystem.current.gameObject.name}");
        }
        else
        {
            Debug.LogError("❌ NO EVENTSYSTEM ACTIVE!");
        }
        
        PlaySound(openSound);
        
        Debug.Log("⏸️ Game paused");
    }
    
    /// <summary>
    /// Resume the game
    /// </summary>
    public void ResumeGame()
    {
        isPaused = false;
        
        if (menuCanvas != null)
        {
            menuCanvas.SetActive(false);
        }
        
        if (pauseTime)
        {
            Time.timeScale = 1f;
        }
        
        PlaySound(closeSound);
        
        Debug.Log("▶️ Game resumed");
    }
    
    /// <summary>
    /// Restart button clicked
    /// </summary>
    void OnRestartClicked()
    {
        PlaySound(clickSound);
        
        Debug.Log("🔄 Restarting scene...");
        
        // Reset time scale
        Time.timeScale = 1f;
        isPaused = false;
        
        // Destroy the menu canvas
        if (menuCanvas != null)
        {
            Destroy(menuCanvas);
        }
        
        // Destroy this manager too
        Destroy(gameObject);
        
        // Reload current scene (new manager will be created)
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.name);
    }
    
    /// <summary>
    /// Exit button clicked
    /// </summary>
    void OnExitClicked()
    {
        PlaySound(clickSound);
        
        Debug.Log("🚪 Exit button clicked!");
        
        // Reset time scale
        Time.timeScale = 1f;
        isPaused = false;
        
        // Destroy the menu canvas
        if (menuCanvas != null)
        {
            Destroy(menuCanvas);
        }
        
        // Destroy this manager
        Destroy(gameObject);
        
        switch (exitAction)
        {
            case ExitAction.QuitGame:
                QuitGame();
                break;
                
            case ExitAction.LoadMainMenu:
            case ExitAction.LoadSpecificScene:
                LoadMainMenu();
                break;
        }
    }
    
    /// <summary>
    /// Load main menu scene
    /// </summary>
    void LoadMainMenu()
    {
        Debug.Log($"🏠 Loading main menu: {mainMenuSceneName}");
        
        if (!string.IsNullOrEmpty(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
        else
        {
            Debug.LogError("⚠️ Main menu scene name is empty!");
        }
    }
    
    /// <summary>
    /// Quit the game
    /// </summary>
    void QuitGame()
    {
        Debug.Log("👋 Quitting game...");
        
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #else
        Application.Quit();
        #endif
    }
    
    /// <summary>
    /// Play sound effect
    /// </summary>
    void PlaySound(AudioClip clip)
    {
        if (clip != null && Camera.main != null)
        {
            AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position);
        }
    }
    
    /// <summary>
    /// Check if game is paused
    /// </summary>
    public bool IsPaused()
    {
        return isPaused;
    }
}