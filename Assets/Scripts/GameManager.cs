using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    
    [Header("Game State")]
    [SerializeField] private bool isGameActive = false;
    [SerializeField] private float gameTime = 0f;
    
    [Header("References")]
    [SerializeField] private RiverBoatController boat;
    [SerializeField] private Vector3 boatStartPosition = new Vector3(0, 1, 0);
    
    [Header("UI References (Optional)")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject hudPanel;
    
    private void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        
        // Find boat if not assigned
        if (boat == null)
        {
            boat = FindObjectOfType<RiverBoatController>();
        }
    }
    
    private void Start()
    {
        StartGame();
    }
    
    private void Update()
    {
        if (isGameActive)
        {
            gameTime += Time.deltaTime;
        }
        
        // Restart with R key
        if (Input.GetKeyDown(KeyCode.R))
        {
            RestartGame();
        }
    }
    
    public void StartGame()
    {
        isGameActive = true;
        gameTime = 0f;
        
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (winPanel != null) winPanel.SetActive(false);
        if (hudPanel != null) hudPanel.SetActive(true);
        
        Debug.Log("🎮 Game Started! Use A/D or Arrow Keys to steer");
    }
    
    public void OnGameOver()
    {
        isGameActive = false;
        
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }
        
        Debug.Log($"💥 GAME OVER! Time survived: {gameTime:F2}s - Press R to restart");
    }
    
    public void OnLevelComplete()
    {
        isGameActive = false;
        
        if (winPanel != null)
        {
            winPanel.SetActive(true);
        }
        
        Debug.Log($"🎉 LEVEL COMPLETE! Time: {gameTime:F2}s - Press R to restart");
    }
    
    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    
    public void QuitGame()
    {
        Debug.Log("Quitting game...");
        Application.Quit();
        
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
        #endif
    }
    
    // Get current game time
    public float GetGameTime()
    {
        return gameTime;
    }
    
    // Check if game is active
    public bool IsGameActive()
    {
        return isGameActive;
    }
}
