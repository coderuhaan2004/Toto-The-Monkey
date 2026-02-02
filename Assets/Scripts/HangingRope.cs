using UnityEngine;


public class HangingRope : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioClip grabSound;
    [SerializeField] private AudioSource audioSource;
    
    [Header("Visual Feedback")]
    [SerializeField] private float disappearDuration = 0.3f;
    [SerializeField] private bool fadeOut = true;
    
    [Header("Particle Effect")]
    [SerializeField] private ParticleSystem grabEffect;
    
    private bool isGrabbed = false;
    
    void Start()
    {
        // Get audio source if not assigned
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (isGrabbed) return;
        
        if (other.CompareTag("Player"))
        {
            GrabRope(other.gameObject);
        }
    }
    
    /// <summary>
    /// Player grabs the rope
    /// </summary>
    void GrabRope(GameObject player)
    {
        isGrabbed = true;
        
        Debug.Log("🪢 Player grabbed the hanging rope!");
        
        // Play sound effect
        // PlayGrabSound();
        
        // Play particle effect
        if (grabEffect != null)
        {
            grabEffect.transform.SetParent(null); // Detach so it doesn't get destroyed
            grabEffect.Play();
            Destroy(grabEffect.gameObject, 2f);
        }
        
        // Notify RopeTyingManager
        RopeTyingManager ropeTyingManager = FindFirstObjectByType<RopeTyingManager>();
        if (ropeTyingManager != null)
        {
            ropeTyingManager.StartRopeTying(player);
        }
        else
        {
            Debug.LogError("⚠️ No RopeTyingManager found in scene! Add one to enable rope tying.");
        }
        
        // Hide/destroy the rope
        if (fadeOut && disappearDuration > 0)
        {
            StartCoroutine(FadeOutAndDestroy());
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// Play grab sound
    /// </summary>
    // void PlayGrabSound()
    // {
    //     if (grabSound != null)
    //     {
    //         // Use AudioManager if available, otherwise play locally
    //         AudioManager audioManager = FindFirstObjectByType<AudioManager>();
    //         if (audioManager != null)
    //         {
    //             AudioManager.PlaySound(grabSound);
    //         }
    //         else if (audioSource != null)
    //         {
    //             audioSource.PlayOneShot(grabSound);
    //         }
    //     }
    // }
    
    /// <summary>
    /// Fade out rope before destroying
    /// </summary>
    System.Collections.IEnumerator FadeOutAndDestroy()
    {
        // Disable collider immediately
        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;
        
        // Get renderers
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        LineRenderer lineRenderer = GetComponent<LineRenderer>();
        
        float elapsed = 0f;
        
        while (elapsed < disappearDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / disappearDuration;
            float alpha = 1f - t;
            
            // Fade materials
            foreach (Renderer r in renderers)
            {
                foreach (Material mat in r.materials)
                {
                    if (mat.HasProperty("_Color"))
                    {
                        Color color = mat.color;
                        color.a = alpha;
                        mat.color = color;
                    }
                }
            }
            
            // Fade line renderer if exists
            if (lineRenderer != null)
            {
                Color startColor = lineRenderer.startColor;
                Color endColor = lineRenderer.endColor;
                startColor.a = alpha;
                endColor.a = alpha;
                lineRenderer.startColor = startColor;
                lineRenderer.endColor = endColor;
            }
            
            yield return null;
        }
        
        Destroy(gameObject);
    }
}
