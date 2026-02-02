using UnityEngine;

/// <summary>
/// Dynamic Rope/Elastic Band for Slingshot
/// Creates visual stretching effect when pulling
/// Uses LineRenderer for simple but effective visualization
/// </summary>
public class SlingshotRope : MonoBehaviour
{
    [Header("=== ROPE SETUP ===")]
    [Tooltip("Left anchor point (left arm of slingshot)")]
    [SerializeField] private Transform leftAnchor;
    
    [Tooltip("Right anchor point (right arm of slingshot)")]
    [SerializeField] private Transform rightAnchor;
    
    [Tooltip("Projectile/stone position (center pull point)")]
    [SerializeField] private Transform pullPoint;
    
    [Header("=== ROPE VISUAL ===")]
    [Tooltip("Width of the rope")]
    [Range(0.01f, 0.2f)]
    [SerializeField] private float ropeWidth = 0.05f;
    
    [Tooltip("Color of the rope")]
    [SerializeField] private Color ropeColor = new Color(0.4f, 0.2f, 0.1f); // Brown
    
    [Tooltip("Number of segments for curve smoothness")]
    [Range(5, 50)]
    [SerializeField] private int curveSegments = 15;
    
    [Tooltip("How much the rope sags when not pulled")]
    [Range(0f, 2f)]
    [SerializeField] private float sagAmount = 0.3f;
    
    [Header("=== PHYSICS SIMULATION ===")]
    [Tooltip("Make rope look stretchy/elastic")]
    [SerializeField] private bool simulateElasticity = true;
    
    [Tooltip("How stretchy the rope appears")]
    [Range(0f, 1f)]
    [SerializeField] private float elasticityFactor = 0.5f;
    
    // LineRenderers for the two rope segments
    private LineRenderer leftRope;
    private LineRenderer rightRope;
    
    // For elastic animation
    private Vector3 leftRopeVelocity;
    private Vector3 rightRopeVelocity;
    
    void Start()
    {
        CreateRopes();
    }
    
    void Update()
    {
        UpdateRopes();
    }
    
    /// <summary>
    /// Create two LineRenderers for left and right rope segments
    /// </summary>
    void CreateRopes()
    {
        // Create left rope (left anchor to pull point)
        GameObject leftRopeObj = new GameObject("LeftRope");
        leftRopeObj.transform.SetParent(transform);
        leftRope = leftRopeObj.AddComponent<LineRenderer>();
        SetupLineRenderer(leftRope);
        
        // Create right rope (right anchor to pull point)
        GameObject rightRopeObj = new GameObject("RightRope");
        rightRopeObj.transform.SetParent(transform);
        rightRope = rightRopeObj.AddComponent<LineRenderer>();
        SetupLineRenderer(rightRope);
        
        Debug.Log("✅ Slingshot ropes created!");
    }
    
    /// <summary>
    /// Setup LineRenderer properties
    /// </summary>
    void SetupLineRenderer(LineRenderer lr)
    {
        lr.startWidth = ropeWidth;
        lr.endWidth = ropeWidth;
        lr.positionCount = curveSegments;
        lr.material = CreateRopeMaterial();
        lr.startColor = ropeColor;
        lr.endColor = ropeColor;
        lr.numCapVertices = 5;
        lr.numCornerVertices = 5;
        lr.useWorldSpace = true;
        
        // Make it render nicely
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
    }
    
    /// <summary>
    /// Create a simple material for the rope
    /// </summary>
    Material CreateRopeMaterial()
    {
        // Use Unity's default Sprites/Default shader (works well for lines)
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Unlit/Color");
        
        Material mat = new Material(shader);
        mat.color = ropeColor;
        return mat;
    }
    
    /// <summary>
    /// Update rope positions every frame
    /// </summary>
    void UpdateRopes()
    {
        if (leftAnchor == null || rightAnchor == null || pullPoint == null)
        {
            Debug.LogWarning("⚠️ Rope anchors not set!");
            return;
        }
        
        // Update left rope
        DrawCurvedRope(leftRope, leftAnchor.position, pullPoint.position, ref leftRopeVelocity);
        
        // Update right rope
        DrawCurvedRope(rightRope, rightAnchor.position, pullPoint.position, ref rightRopeVelocity);
    }
    
    /// <summary>
    /// Draw a curved rope between two points
    /// </summary>
    void DrawCurvedRope(LineRenderer lr, Vector3 start, Vector3 end, ref Vector3 velocity)
    {
        // Calculate midpoint
        Vector3 midpoint = (start + end) / 2f;
        
        // Calculate distance for sag amount
        float distance = Vector3.Distance(start, end);
        
        // Add downward sag based on distance
        float currentSag = sagAmount * (distance / 2f);
        midpoint += Vector3.down * currentSag;
        
        // Add elastic wobble if enabled
        if (simulateElasticity)
        {
            Vector3 targetOffset = Vector3.zero;
            Vector3 currentOffset = midpoint - ((start + end) / 2f + Vector3.down * currentSag);
            
            // Simple spring physics
            Vector3 force = (targetOffset - currentOffset) * 10f - velocity * 5f;
            velocity += force * Time.deltaTime;
            midpoint += velocity * Time.deltaTime * elasticityFactor;
        }
        
        // Draw bezier curve
        for (int i = 0; i < curveSegments; i++)
        {
            float t = i / (float)(curveSegments - 1);
            Vector3 point = CalculateBezierPoint(t, start, midpoint, end);
            lr.SetPosition(i, point);
        }
    }
    
    /// <summary>
    /// Calculate point on quadratic bezier curve
    /// </summary>
    Vector3 CalculateBezierPoint(float t, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        float u = 1 - t;
        float tt = t * t;
        float uu = u * u;
        
        Vector3 point = uu * p0; // (1-t)^2 * P0
        point += 2 * u * t * p1; // 2(1-t)t * P1
        point += tt * p2; // t^2 * P2
        
        return point;
    }
    
    /// <summary>
    /// Show/hide ropes
    /// </summary>
    public void SetRopeVisible(bool visible)
    {
        if (leftRope != null)
            leftRope.enabled = visible;
        if (rightRope != null)
            rightRope.enabled = visible;
    }
    
    /// <summary>
    /// Update rope color (useful for feedback)
    /// </summary>
    public void SetRopeColor(Color color)
    {
        ropeColor = color;
        if (leftRope != null)
        {
            leftRope.startColor = color;
            leftRope.endColor = color;
        }
        if (rightRope != null)
        {
            rightRope.startColor = color;
            rightRope.endColor = color;
        }
    }
    
    // Debug visualization
    void OnDrawGizmos()
    {
        if (leftAnchor == null || rightAnchor == null || pullPoint == null)
            return;
        
        // Draw anchor points
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(leftAnchor.position, 0.1f);
        Gizmos.DrawSphere(rightAnchor.position, 0.1f);
        
        // Draw pull point
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(pullPoint.position, 0.15f);
        
        // Draw straight lines (preview)
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(leftAnchor.position, pullPoint.position);
        Gizmos.DrawLine(rightAnchor.position, pullPoint.position);
    }
}
