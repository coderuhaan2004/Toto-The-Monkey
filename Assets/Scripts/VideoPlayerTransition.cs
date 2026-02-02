using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// Video Player with Scene Transition
/// - Plays a video clip
/// - After video ends, either loads next scene or quits game
/// - Can skip video with key press
/// </summary>
public class VideoPlayerTransition : MonoBehaviour
{
    [Header("=== VIDEO SETTINGS ===")]
    [Tooltip("Video clip to play")]
    [SerializeField] private VideoClip videoClip;
    
    [Tooltip("Play video on start")]
    [SerializeField] private bool playOnStart = true;
    
    [Tooltip("Loop video (won't transition)")]
    [SerializeField] private bool loopVideo = false;
    
    public enum AfterVideoAction
    {
        LoadScene,      // Load next scene
        QuitGame,       // Exit application
        DoNothing       // Just stop (for testing)
    }
    
    [Tooltip("What to do after video ends")]
    [SerializeField] private AfterVideoAction afterVideoAction = AfterVideoAction.LoadScene;
    
    [Header("=== SCENE SETTINGS ===")]
    [Tooltip("Scene to load after video (if LoadScene action)")]
    [SerializeField] private string nextSceneName = "MainMenu";
    
    [Tooltip("Use scene name (true) or index (false)")]
    [SerializeField] private bool useSceneName = true;
    
    [Tooltip("Scene index (if not using name)")]
    [SerializeField] private int sceneIndex = 0;
    
    [Tooltip("Delay after video before action (seconds)")]
    [Range(0f, 5f)]
    [SerializeField] private float delayAfterVideo = 1f;
    
    [Header("=== SKIP OPTIONS ===")]
    [Tooltip("Allow skipping video")]
    [SerializeField] private bool allowSkip = true;
    
    [Tooltip("Key to press to skip video")]
    [SerializeField] private KeyCode skipKey = KeyCode.Space;
    
    [Tooltip("Also allow skip with Escape key")]
    [SerializeField] private bool allowEscapeSkip = true;
    
    [Tooltip("Also allow skip with mouse click")]
    [SerializeField] private bool allowClickSkip = true;
    
    [Header("=== UI ===")]
    [Tooltip("UI Text for skip instruction (optional)")]
    [SerializeField] private UnityEngine.UI.Text skipText;
    
    [Tooltip("Skip message to display")]
    [SerializeField] private string skipMessage = "Press SPACE to skip";
    
    [Tooltip("Show skip message after this many seconds")]
    [Range(0f, 10f)]
    [SerializeField] private float showSkipAfter = 2f;
    
    [Header("=== AUDIO ===")]
    [Tooltip("Audio source for video sound (auto-created if not assigned)")]
    [SerializeField] private AudioSource audioSource;
    
    [Range(0f, 1f)]
    [Tooltip("Video volume")]
    [SerializeField] private float volume = 1f;
    
    // Private variables
    private VideoPlayer videoPlayer;
    private bool hasEnded = false;
    private float playTime = 0f;
    
    void Start()
    {
        SetupVideoPlayer();
        
        if (playOnStart)
        {
            PlayVideo();
        }
        
        // Hide skip text initially
        if (skipText != null)
        {
            skipText.text = "";
        }
    }
    
    void Update()
    {
        if (videoPlayer == null || !videoPlayer.isPlaying) return;
        
        playTime += Time.deltaTime;
        
        // Show skip message after delay
        if (allowSkip && playTime >= showSkipAfter && skipText != null)
        {
            skipText.text = skipMessage;
        }
        
        // Check for skip input
        if (allowSkip)
        {
            bool skipPressed = Input.GetKeyDown(skipKey);
            
            if (allowEscapeSkip)
                skipPressed |= Input.GetKeyDown(KeyCode.Escape);
            
            if (allowClickSkip)
                skipPressed |= Input.GetMouseButtonDown(0);
            
            if (skipPressed)
            {
                SkipVideo();
            }
        }
    }
    
    /// <summary>
    /// Setup video player component
    /// </summary>
    void SetupVideoPlayer()
    {
        // Get or create VideoPlayer component
        videoPlayer = GetComponent<VideoPlayer>();
        if (videoPlayer == null)
        {
            videoPlayer = gameObject.AddComponent<VideoPlayer>();
        }
        
        // Configure video player
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = loopVideo;
        videoPlayer.renderMode = VideoRenderMode.CameraNearPlane;
        
        // Try to use main camera
        if (Camera.main != null)
        {
            videoPlayer.targetCamera = Camera.main;
        }
        else
        {
            Debug.LogWarning("⚠️ No main camera found! Video may not display correctly.");
        }
        
        // Setup audio
        videoPlayer.audioOutputMode = VideoAudioOutputMode.AudioSource;
        
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }
        
        videoPlayer.SetTargetAudioSource(0, audioSource);
        audioSource.volume = volume;
        
        // Assign video clip
        if (videoClip != null)
        {
            videoPlayer.clip = videoClip;
        }
        else
        {
            Debug.LogError("⚠️ No video clip assigned!");
        }
        
        // Subscribe to video end event
        videoPlayer.loopPointReached += OnVideoEnd;
        
        Debug.Log($"✅ Video player setup complete. Clip: {(videoClip != null ? videoClip.name : "None")}");
    }
    
    /// <summary>
    /// Play the video
    /// </summary>
    public void PlayVideo()
    {
        if (videoPlayer == null || videoClip == null)
        {
            Debug.LogError("⚠️ Cannot play video - VideoPlayer or VideoClip is null!");
            return;
        }
        
        Debug.Log($"▶️ Playing video: {videoClip.name}");
        videoPlayer.Play();
        playTime = 0f;
    }
    
    /// <summary>
    /// Skip the video
    /// </summary>
    void SkipVideo()
    {
        Debug.Log("⏭️ Video skipped!");
        
        if (videoPlayer != null && videoPlayer.isPlaying)
        {
            videoPlayer.Stop();
        }
        
        // Hide skip text
        if (skipText != null)
        {
            skipText.text = "";
        }
        
        PerformAfterVideoAction();
    }
    
    /// <summary>
    /// Called when video ends naturally
    /// </summary>
    void OnVideoEnd(VideoPlayer vp)
    {
        if (hasEnded) return;
        
        hasEnded = true;
        
        Debug.Log("✅ Video finished playing");
        
        // Hide skip text
        if (skipText != null)
        {
            skipText.text = "";
        }
        
        // Perform action after delay
        Invoke(nameof(PerformAfterVideoAction), delayAfterVideo);
    }
    
    /// <summary>
    /// Perform the action after video ends
    /// </summary>
    void PerformAfterVideoAction()
    {
        switch (afterVideoAction)
        {
            case AfterVideoAction.LoadScene:
                LoadNextScene();
                break;
                
            case AfterVideoAction.QuitGame:
                QuitGame();
                break;
                
            case AfterVideoAction.DoNothing:
                Debug.Log("💤 Video ended - doing nothing (as configured)");
                break;
        }
    }
    
    /// <summary>
    /// Load next scene
    /// </summary>
    void LoadNextScene()
    {
        if (useSceneName)
        {
            if (!string.IsNullOrEmpty(nextSceneName))
            {
                Debug.Log($"🚪 Loading scene: {nextSceneName}");
                SceneManager.LoadScene(nextSceneName);
            }
            else
            {
                Debug.LogError("⚠️ Next scene name is empty! Cannot load scene.");
            }
        }
        else
        {
            if (sceneIndex >= 0 && sceneIndex < SceneManager.sceneCountInBuildSettings)
            {
                Debug.Log($"🚪 Loading scene index: {sceneIndex}");
                SceneManager.LoadScene(sceneIndex);
            }
            else
            {
                Debug.LogError($"⚠️ Invalid scene index: {sceneIndex}");
            }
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
    /// Manually trigger video to play (for UI buttons)
    /// </summary>
    public void ManualPlay()
    {
        PlayVideo();
    }
    
    /// <summary>
    /// Manually skip video (for UI buttons)
    /// </summary>
    public void ManualSkip()
    {
        SkipVideo();
    }
    
    /// <summary>
    /// Get current playback time
    /// </summary>
    public float GetPlaybackTime()
    {
        return videoPlayer != null ? (float)videoPlayer.time : 0f;
    }
    
    /// <summary>
    /// Check if video is playing
    /// </summary>
    public bool IsPlaying()
    {
        return videoPlayer != null && videoPlayer.isPlaying;
    }
}
