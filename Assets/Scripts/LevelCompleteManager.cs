using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Level Complete Manager - Handles UI and effects when level is completed
/// Optional component that works with ChaserSpawner
/// </summary>
public class LevelCompleteManager : MonoBehaviour
{
    [Header("=== UI ELEMENTS ===")]
    [Tooltip("Panel to show when level is complete")]
    [SerializeField] private GameObject levelCompletePanel;
    
    [Tooltip("Text to display level complete message")]
    [SerializeField] private Text levelCompleteText;
    
    [Header("=== AUDIO ===")]
    [Tooltip("Sound to play when level completes")]
    [SerializeField] private AudioClip levelCompleteSound;
    
    [Tooltip("Audio source for playing sounds")]
    [SerializeField] private AudioSource audioSource;
    
    [Header("=== EFFECTS ===")]
    [Tooltip("Particle effect to play on level complete")]
    [SerializeField] private ParticleSystem celebrationEffect;
    
    [Tooltip("Slow down time on completion")]
    [SerializeField] private bool slowMotionEffect = false;
    
    [Range(0.1f, 1f)]
    [SerializeField] private float slowMotionScale = 0.3f;
    
    [SerializeField] private float slowMotionDuration = 2f;
    
    void Start()
    {
        // Hide level complete panel at start
        if (levelCompletePanel != null)
        {
            levelCompletePanel.SetActive(false);
        }
        
        // Get audio source if not assigned
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }
    }
    
    /// <summary>
    /// Called by ChaserSpawner when level is complete
    /// </summary>
    public void OnLevelComplete()
    {
        Debug.Log("🎊 LevelCompleteManager: Level Complete!");
        
        // Show UI panel
        if (levelCompletePanel != null)
        {
            levelCompletePanel.SetActive(true);
        }
        
        // Update text
        if (levelCompleteText != null)
        {
            levelCompleteText.text = "LEVEL COMPLETE!";
        }
        
        // Play sound
        if (levelCompleteSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(levelCompleteSound);
        }
        
        // Play particle effect
        if (celebrationEffect != null)
        {
            celebrationEffect.Play();
        }
        
        // Slow motion effect
        if (slowMotionEffect)
        {
            StartCoroutine(SlowMotionEffect());
        }
    }
    
    /// <summary>
    /// Slow motion effect
    /// </summary>
    System.Collections.IEnumerator SlowMotionEffect()
    {
        Time.timeScale = slowMotionScale;
        
        yield return new WaitForSecondsRealtime(slowMotionDuration);
        
        Time.timeScale = 1f;
    }
}
