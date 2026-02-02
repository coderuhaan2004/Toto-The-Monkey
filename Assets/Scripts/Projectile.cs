using UnityEngine;

/// <summary>
/// Projectile (Stone) script
/// Handles physics, collision, and damage
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    [Header("=== DAMAGE ===")]
    [Tooltip("Damage dealt on impact")]
    [SerializeField] private float damage = 50f;
    
    [Tooltip("Tags that this projectile can damage")]
    [SerializeField] private string[] damageableTags = { "Enemy", "Chaser" };
    
    [Header("=== PHYSICS ===")]
    [Tooltip("Mass of the projectile")]
    [SerializeField] private float mass = 1f;
    
    [Tooltip("Drag (air resistance)")]
    [SerializeField] private float drag = 0.1f;
    
    [Header("=== EFFECTS ===")]
    [Tooltip("Particle effect on impact (optional)")]
    [SerializeField] private GameObject impactEffect;
    
    [Tooltip("Destroy on impact?")]
    [SerializeField] private bool destroyOnImpact = true;
    
    [Tooltip("Delay before destroying after impact")]
    [SerializeField] private float destroyDelay = 0.1f;
    
    private Rigidbody rb;
    private bool hasHit = false;
    
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        
        // Setup physics
        rb.mass = mass;
        rb.linearDamping = drag;
        rb.useGravity = true;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
    }
    
    void OnCollisionEnter(Collision collision)
    {
        if (hasHit) return;
        
        hasHit = true;
        
        // Check if we hit a damageable target
        bool hitTarget = false;
        foreach (string tag in damageableTags)
        {
            if (collision.gameObject.CompareTag(tag))
            {
                hitTarget = true;
                DealDamage(collision.gameObject);
                break;
            }
        }
        
        // Impact effect
        if (impactEffect != null)
        {
            Instantiate(impactEffect, collision.contacts[0].point, Quaternion.identity);
        }
        
        // Log impact
        string targetInfo = hitTarget ? $"HIT {collision.gameObject.name}!" : $"hit {collision.gameObject.name}";
        Debug.Log($"💥 Projectile {targetInfo} at velocity: {rb.linearVelocity.magnitude:F1}");
        
        // Destroy or bounce
        if (destroyOnImpact)
        {
            Destroy(gameObject, destroyDelay);
        }
    }
    
    /// <summary>
    /// Deal damage to target
    /// </summary>
    void DealDamage(GameObject target)
    {
        // Try ChaserAI component first
        var chaserAI = target.GetComponent<ChaserAI>();
        if (chaserAI != null)
        {
            chaserAI.TakeDamage(damage);
            Debug.Log($"⚔️ Dealt {damage} damage to {target.name}");
            return;
        }
        
        // Fallback to EnemyHealth component (if you have other enemies)
        var health = target.GetComponent<EnemyHealth>();
        if (health != null)
        {
            health.TakeDamage(damage);
            Debug.Log($"⚔️ Dealt {damage} damage to {target.name}");
        }
        else
        {
            Debug.Log($"⚠️ {target.name} has no damage component!");
        }
    }
    
    /// <summary>
    /// Get current velocity for UI/debugging
    /// </summary>
    public float GetSpeed()
    {
        return rb != null ? rb.linearVelocity.magnitude : 0f;
    }
}

/// <summary>
/// Example Enemy Health Component
/// Add this to your chasers/enemies
/// </summary>
public class EnemyHealth : MonoBehaviour
{
    [Header("=== HEALTH ===")]
    [SerializeField] private float maxHealth = 100f;
    
    private float currentHealth;
    
    void Start()
    {
        currentHealth = maxHealth;
    }
    
    public void TakeDamage(float damage)
    {
        currentHealth -= damage;
        
        Debug.Log($"{gameObject.name} health: {currentHealth}/{maxHealth}");
        
        if (currentHealth <= 0)
        {
            Die();
        }
    }
    
    void Die()
    {
        Debug.Log($"💀 {gameObject.name} destroyed!");
        Destroy(gameObject);
    }
    
    public float GetHealthPercentage()
    {
        return currentHealth / maxHealth;
    }
}