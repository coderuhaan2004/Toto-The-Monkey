using UnityEngine;
using System.Collections;

/// <summary>
/// Chaser AI - Enemies that walk toward slingshot
/// - Walks toward target (slingshot)
/// - Gets hit by projectiles
/// - Plays falling animation when hit
/// - Stays down after falling
/// - Triggers game over if reaches kill zone
/// </summary>
[RequireComponent(typeof(Animator))]
public class ChaserAI : MonoBehaviour
{
    [Header("=== TARGET ===")]
    [Tooltip("What the chaser walks toward (usually the slingshot position)")]
    [SerializeField] private Transform target;
    
    [Header("=== MOVEMENT ===")]
    [Tooltip("How fast the chaser walks")]
    [Range(0.5f, 5f)]
    [SerializeField] private float moveSpeed = 1.5f;
    
    [Tooltip("Distance to stop from target (triggers game over)")]
    [Range(0.1f, 5f)]
    [SerializeField] private float killDistance = 2f;
    
    [Tooltip("How fast chaser rotates to face target")]
    [Range(1f, 10f)]
    [SerializeField] private float rotationSpeed = 5f;
    
    [Tooltip("Use CharacterController for movement (better terrain handling)")]
    [SerializeField] private bool useCharacterController = true;
    
    [Header("=== HEALTH ===")]
    [Tooltip("Health of the chaser - dies when reaches 0")]
    [SerializeField] private float maxHealth = 50f;
    
    [Header("=== PROJECTILE DAMAGE ===")]
    [Tooltip("Tag of projectiles that can damage this chaser")]
    [SerializeField] private string projectileTag = "Projectile";
    
    [Tooltip("Damage taken from each projectile hit")]
    [SerializeField] private float projectileDamage = 50f;
    
    [Tooltip("Force to apply when hit by projectile")]
    [SerializeField] private float hitForce = 5f;
    
    [Header("=== ANIMATIONS ===")]
    [Tooltip("Name of walking animation parameter in Animator")]
    [SerializeField] private string walkAnimationParam = "IsWalking";
    
    [Tooltip("Name of falling animation trigger in Animator")]
    [SerializeField] private string fallingAnimationTrigger = "Fall";
    
    [Tooltip("How long to wait before disabling movement after fall animation")]
    [SerializeField] private float fallAnimationDuration = 2f;
    
    [Tooltip("Despawn dead chaser after this time (0 = never despawn)")]
    [Range(0f, 30f)]
    [SerializeField] private float despawnDelay = 5f;
    
    [Tooltip("Fade out before despawning (looks smoother but uses more resources)")]
    [SerializeField] private bool fadeOutBeforeDespawn = false;
    
    [Header("=== GAME OVER ===")]
    [Tooltip("Distance from target that triggers game over")]
    [Range(0.5f, 10f)]
    [SerializeField] private float gameOverDistance = 2f;
    
    // Private variables
    private Animator animator;
    private float currentHealth;
    private bool isDead = false;
    private bool isWalking = false;
    private Rigidbody rb;
    private CharacterController characterController;
    private bool hasTriggeredGameOver = false;
    
    void Start()
    {
        animator = GetComponent<Animator>();
        currentHealth = maxHealth;
        
        // Setup movement components
        if (useCharacterController)
        {
            characterController = GetComponent<CharacterController>();
            if (characterController == null)
            {
                characterController = gameObject.AddComponent<CharacterController>();
                characterController.radius = 0.5f;
                characterController.height = 2f;
                characterController.center = new Vector3(0, 1f, 0);
                Debug.Log($"✅ {gameObject.name}: Added CharacterController");
            }
        }
        else
        {
            rb = GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = gameObject.AddComponent<Rigidbody>();
                rb.useGravity = true;
                rb.constraints = RigidbodyConstraints.FreezeRotation;
                Debug.Log($"✅ {gameObject.name}: Added Rigidbody");
            }
        }
        
        // Find target if not assigned (look for GameObject with "Slingshot" tag or name)
        if (target == null)
        {
            FindSlingshotTarget();
        }
        
        // Ensure collider exists for projectile detection
        if (GetComponent<Collider>() == null)
        {
            CapsuleCollider capsule = gameObject.AddComponent<CapsuleCollider>();
            capsule.radius = 0.5f;
            capsule.height = 2f;
            capsule.center = new Vector3(0, 1f, 0);
            Debug.Log($"✅ {gameObject.name}: Added CapsuleCollider for projectile detection");
        }
        
        Debug.Log($"👹 {gameObject.name} spawned! Target: {(target != null ? target.name : "NONE")}");
    }
    
    void Update()
    {
        if (isDead || target == null) return;
        
        MoveTowardTarget();
        CheckGameOverDistance();
    }
    
    /// <summary>
    /// Find the slingshot target in the scene
    /// </summary>
    void FindSlingshotTarget()
    {
        // Try finding by tag first
        GameObject slingshotObj = GameObject.FindGameObjectWithTag("Slingshot");
        
        // If not found by tag, try finding by name
        if (slingshotObj == null)
        {
            slingshotObj = GameObject.Find("Slingshot");
        }
        
        if (slingshotObj != null)
        {
            target = slingshotObj.transform;
            Debug.Log($"✅ {gameObject.name}: Found target '{target.name}'");
        }
        else
        {
            Debug.LogWarning($"⚠️ {gameObject.name}: No target found! Tag your slingshot with 'Slingshot' or name it 'Slingshot'");
        }
    }
    
    /// <summary>
    /// Set target externally (called by spawner)
    /// </summary>
    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        Debug.Log($"✅ {gameObject.name}: Target set to '{target.name}'");
    }
    
    /// <summary>
    /// Move chaser toward the target (slingshot)
    /// </summary>
    void MoveTowardTarget()
    {
        // Calculate distance to target
        float distance = Vector3.Distance(transform.position, target.position);
        
        // Calculate direction to target (ignore Y difference for horizontal movement)
        Vector3 direction = target.position - transform.position;
        direction.y = 0; // Keep movement horizontal
        direction.Normalize();
        
        // Move toward target using appropriate method
        if (useCharacterController && characterController != null)
        {
            // Apply gravity
            Vector3 moveVector = direction * moveSpeed;
            moveVector.y = -9.81f; // Apply gravity
            characterController.Move(moveVector * Time.deltaTime);
        }
        else if (rb != null)
        {
            // Move using transform (simple method)
            transform.position += direction * moveSpeed * Time.deltaTime;
        }
        
        // Rotate to face target
        if (direction != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, rotationSpeed * Time.deltaTime);
        }
        
        // Set walking animation
        if (!isWalking)
        {
            StartWalking();
        }
    }
    
    /// <summary>
    /// Check if chaser is close enough to trigger game over
    /// </summary>
    void CheckGameOverDistance()
    {
        if (hasTriggeredGameOver || target == null) return;
        
        float distance = Vector3.Distance(transform.position, target.position);
        
        if (distance <= gameOverDistance)
        {
            TriggerGameOver();
        }
    }
    
    /// <summary>
    /// Trigger game over when chaser reaches slingshot
    /// </summary>
    void TriggerGameOver()
    {
        if (hasTriggeredGameOver) return;
        
        hasTriggeredGameOver = true;
        
        Debug.Log($"🚨 GAME OVER! {gameObject.name} reached the slingshot!");
        
        // Find and notify game manager
        GameOverManager gameManager = FindFirstObjectByType<GameOverManager>();
        if (gameManager != null)
        {
            gameManager.TriggerGameOver();
        }
        else
        {
            Debug.LogError("⚠️ No GameOverManager found in scene! Add a GameOverManager component.");
        }
    }
    
    /// <summary>
    /// Start walking animation
    /// </summary>
    void StartWalking()
    {
        isWalking = true;
        if (animator != null)
        {
            animator.SetBool(walkAnimationParam, true);
        }
    }
    
    /// <summary>
    /// Stop walking animation
    /// </summary>
    void StopWalking()
    {
        isWalking = false;
        if (animator != null)
        {
            animator.SetBool(walkAnimationParam, false);
        }
    }
    
    /// <summary>
    /// Detect collision with projectiles
    /// </summary>
    void OnCollisionEnter(Collision collision)
    {
        if (isDead) return;
        
        // Check if hit by projectile
        if (collision.gameObject.CompareTag(projectileTag))
        {
            Debug.Log($"💥 {gameObject.name} hit by {collision.gameObject.name}!");
            
            // Apply hit force
            if (characterController == null && rb != null)
            {
                Vector3 hitDirection = collision.contacts[0].normal * -1;
                rb.AddForce(hitDirection * hitForce, ForceMode.Impulse);
            }
            
            // Take damage
            TakeDamage(projectileDamage);
            
            // Destroy projectile
            Destroy(collision.gameObject);
        }
    }
    
    /// <summary>
    /// Alternative trigger detection for projectiles
    /// </summary>
    void OnTriggerEnter(Collider other)
    {
        if (isDead) return;
        
        // Check if hit by projectile
        if (other.CompareTag(projectileTag))
        {
            Debug.Log($"💥 {gameObject.name} hit by {other.name}!");
            
            // Take damage
            TakeDamage(projectileDamage);
            
            // Destroy projectile
            Destroy(other.gameObject);
        }
    }
    
    /// <summary>
    /// Take damage from projectile
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (isDead) return;
        
        currentHealth -= damage;
        
        Debug.Log($"💔 {gameObject.name} took {damage} damage! Health: {currentHealth}/{maxHealth}");
        
        if (currentHealth <= 0)
        {
            Die();
        }
    }
    
    /// <summary>
    /// Chaser dies and plays falling animation
    /// </summary>
    void Die()
    {
        if (isDead) return;
        
        isDead = true;
        
        Debug.Log($"💀 {gameObject.name} defeated!");
        
        // Stop walking
        StopWalking();
        
        // Play falling animation
        if (animator != null)
        {
            animator.SetTrigger(fallingAnimationTrigger);
        }
        
        // Disable movement
        moveSpeed = 0;
        
        // Disable character controller if using it
        if (characterController != null)
        {
            characterController.enabled = false;
        }
        
        // Enable ragdoll physics if using rigidbody
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }
        
        // Disable collider so other chasers can walk through the corpse
        Collider[] colliders = GetComponents<Collider>();
        foreach (Collider col in colliders)
        {
            col.enabled = false;
        }
        
        Debug.Log($"👻 {gameObject.name} collider disabled - other chasers can pass through");
        
        // Keep chaser in place after fall animation completes
        StartCoroutine(StayDownAfterFall());
    }
    
    /// <summary>
    /// After fall animation, freeze chaser in lying down position
    /// </summary>
    IEnumerator StayDownAfterFall()
    {
        // Wait for fall animation to complete
        yield return new WaitForSeconds(fallAnimationDuration);
        
        // Freeze animator to keep last frame
        if (animator != null)
        {
            animator.enabled = false;
        }
        
        // Freeze rigidbody
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        
        Debug.Log($"💤 {gameObject.name} is now lying down permanently.");
        
        // Despawn after delay (if enabled)
        if (despawnDelay > 0)
        {
            yield return new WaitForSeconds(despawnDelay);
            
            Debug.Log($"🗑️ Despawning {gameObject.name}");
            
            // Fade out or destroy instantly based on setting
            if (fadeOutBeforeDespawn)
            {
                StartCoroutine(FadeOutAndDestroy());
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
    
    /// <summary>
    /// Fade out the chaser before destroying it
    /// </summary>
    IEnumerator FadeOutAndDestroy()
    {
        // Get all renderers on this object and children
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        
        if (renderers.Length > 0)
        {
            // Fade out over 1 second
            float fadeDuration = 1f;
            float elapsed = 0f;
            
            // Store original materials
            Material[][] originalMaterials = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                originalMaterials[i] = renderers[i].materials;
            }
            
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                float alpha = 1f - (elapsed / fadeDuration);
                
                // Fade all materials
                for (int i = 0; i < renderers.Length; i++)
                {
                    foreach (Material mat in renderers[i].materials)
                    {
                        // Try to set alpha if material supports it
                        if (mat.HasProperty("_Color"))
                        {
                            Color color = mat.color;
                            color.a = alpha;
                            mat.color = color;
                        }
                        
                        // Enable transparency
                        if (mat.HasProperty("_Mode"))
                        {
                            mat.SetFloat("_Mode", 3); // Transparent mode
                            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                            mat.SetInt("_ZWrite", 0);
                            mat.DisableKeyword("_ALPHATEST_ON");
                            mat.EnableKeyword("_ALPHABLEND_ON");
                            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                            mat.renderQueue = 3000;
                        }
                    }
                }
                
                yield return null;
            }
        }
        
        // Destroy the game object
        Destroy(gameObject);
    }
    
    /// <summary>
    /// Get current health for UI
    /// </summary>
    public float GetHealthPercentage()
    {
        return currentHealth / maxHealth;
    }
    
    public bool IsDead()
    {
        return isDead;
    }
    
    // Debug visualization
    void OnDrawGizmos()
    {
        if (target == null) return;
        
        // Draw line to target
        Gizmos.color = isDead ? Color.gray : Color.red;
        Gizmos.DrawLine(transform.position, target.position);
        
        // Draw game over distance sphere around target
        Gizmos.color = new Color(1, 0, 0, 0.3f);
        Gizmos.DrawWireSphere(target.position, gameOverDistance);
        
        // Draw distance text
        #if UNITY_EDITOR
        if (Application.isPlaying)
        {
            float distance = Vector3.Distance(transform.position, target.position);
            UnityEditor.Handles.Label(transform.position + Vector3.up * 2.5f, 
                $"{gameObject.name}\nDist: {distance:F1}m\nHP: {currentHealth}/{maxHealth}");
        }
        #endif
    }
}