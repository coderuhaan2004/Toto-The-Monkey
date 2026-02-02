using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Advanced Rope Tying Manager with Physics Simulation
/// Uses Spring Joints for realistic rope physics (swaying, tension, etc.)
/// More realistic but slightly more performance intensive
/// </summary>
public class RopeTyingManager_Physics : MonoBehaviour
{
    [Header("=== TREE REFERENCES ===")]
    [SerializeField] private Transform leftTree;
    [SerializeField] private Transform rightTree;
    [SerializeField] private Transform leftTiePoint;
    [SerializeField] private Transform rightTiePoint;
    
    [Header("=== ROPE PHYSICS ===")]
    [SerializeField] private Material ropeMaterial;
    
    [Range(0.01f, 0.2f)]
    [SerializeField] private float segmentWidth = 0.05f;
    
    [Range(10, 100)]
    [SerializeField] private int ropeSegments = 40;
    
    [Range(0.1f, 2f)]
    [SerializeField] private float segmentMass = 0.2f;
    
    [Range(0f, 100f)]
    [SerializeField] private float springForce = 50f;
    
    [Range(0f, 10f)]
    [SerializeField] private float springDamping = 2f;
    
    [Tooltip("Use physics simulation (realistic swaying) or static rope")]
    [SerializeField] private bool usePhysics = true;
    
    [Header("=== INTERACTION ===")]
    [Range(1f, 10f)]
    [SerializeField] private float tieDistance = 3f;
    
    [SerializeField] private KeyCode tieKey = KeyCode.E;
    
    [Range(0.5f, 5f)]
    [SerializeField] private float ropeGrowthSpeed = 2f;
    
    [Header("=== VISUAL ===")]
    [SerializeField] private Color ropeColor = new Color(0.6f, 0.4f, 0.2f);
    [SerializeField] private UnityEngine.UI.Text instructionText;
    
    // Internal state
    private enum RopeState { NotStarted, WaitingForLeftTie, Growing, WaitingForRightTie, Complete }
    private RopeState currentState = RopeState.NotStarted;
    private GameObject player;
    private List<GameObject> ropeSegmentObjects = new List<GameObject>();
    private LineRenderer ropeLineRenderer;
    private GameObject ropeContainer;
    private int currentSegmentCount = 0;
    private float segmentCreationTimer = 0f;
    
    void Start()
    {
        if (leftTiePoint == null) leftTiePoint = leftTree;
        if (rightTiePoint == null) rightTiePoint = rightTree;
    }
    
    void Update()
    {
        if (currentState == RopeState.NotStarted || currentState == RopeState.Complete)
            return;
        
        if (player == null) return;
        
        switch (currentState)
        {
            case RopeState.WaitingForLeftTie:
                HandleLeftTie();
                break;
            case RopeState.Growing:
                HandleRopeGrowth();
                break;
            case RopeState.WaitingForRightTie:
                HandleRightTie();
                break;
        }
        
        UpdateRopeVisual();
    }
    
    public void StartRopeTying(GameObject playerObj)
    {
        player = playerObj;
        currentState = RopeState.WaitingForLeftTie;
        UpdateUI($"Approach left tree and press [{tieKey}] to tie rope");
    }
    
    void HandleLeftTie()
    {
        float dist = Vector3.Distance(player.transform.position, leftTree.position);
        
        if (dist <= tieDistance && Input.GetKeyDown(tieKey))
        {
            CreateRopePhysics();
            currentState = RopeState.Growing;
            UpdateUI("Walk toward right tree - rope will extend");
        }
    }
    
    void HandleRopeGrowth()
    {
        float totalDist = Vector3.Distance(leftTiePoint.position, rightTiePoint.position);
        float playerDist = Vector3.Distance(player.transform.position, leftTiePoint.position);
        int targetSegments = Mathf.FloorToInt((playerDist / totalDist) * ropeSegments);
        targetSegments = Mathf.Clamp(targetSegments, currentSegmentCount, ropeSegments);
        
        // Create segments gradually
        if (currentSegmentCount < targetSegments)
        {
            segmentCreationTimer += Time.deltaTime;
            if (segmentCreationTimer >= 1f / ropeGrowthSpeed)
            {
                AddRopeSegment();
                segmentCreationTimer = 0f;
            }
        }
        
        // Check if near right tree
        float distToRight = Vector3.Distance(player.transform.position, rightTree.position);
        if (distToRight <= tieDistance && currentSegmentCount >= ropeSegments - 2)
        {
            currentState = RopeState.WaitingForRightTie;
            UpdateUI($"Press [{tieKey}] to tie rope to right tree");
        }
    }
    
    void HandleRightTie()
    {
        if (Input.GetKeyDown(tieKey))
        {
            CompleteRope();
        }
    }
    
    void CreateRopePhysics()
    {
        ropeContainer = new GameObject("PhysicsRope");
        ropeContainer.transform.position = leftTiePoint.position;
        
        // Create LineRenderer for visuals
        ropeLineRenderer = ropeContainer.AddComponent<LineRenderer>();
        ropeLineRenderer.material = ropeMaterial;
        ropeLineRenderer.startColor = ropeColor;
        ropeLineRenderer.endColor = ropeColor;
        ropeLineRenderer.startWidth = segmentWidth;
        ropeLineRenderer.endWidth = segmentWidth;
        ropeLineRenderer.useWorldSpace = true;
        
        // Create first anchor segment (attached to left tree)
        GameObject anchorSegment = CreateRopeSegment(leftTiePoint.position, true);
        ropeSegmentObjects.Add(anchorSegment);
        currentSegmentCount = 1;
    }
    
    void AddRopeSegment()
    {
        if (currentSegmentCount >= ropeSegments) return;
        
        Vector3 start = leftTiePoint.position;
        Vector3 end = rightTiePoint.position;
        float t = currentSegmentCount / (float)ropeSegments;
        Vector3 position = Vector3.Lerp(start, end, t);
        
        GameObject newSegment = CreateRopeSegment(position, false);
        
        // Connect to previous segment with spring joint
        if (ropeSegmentObjects.Count > 0)
        {
            GameObject prevSegment = ropeSegmentObjects[ropeSegmentObjects.Count - 1];
            ConnectSegments(prevSegment, newSegment);
        }
        
        ropeSegmentObjects.Add(newSegment);
        currentSegmentCount++;
    }
    
    GameObject CreateRopeSegment(Vector3 position, bool isAnchor)
    {
        GameObject segment = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        segment.name = $"RopeSegment_{ropeSegmentObjects.Count}";
        segment.transform.position = position;
        segment.transform.localScale = Vector3.one * segmentWidth;
        segment.transform.SetParent(ropeContainer.transform);
        
        // Make invisible (LineRenderer will show the rope)
        Renderer renderer = segment.GetComponent<Renderer>();
        renderer.enabled = false;
        
        if (usePhysics)
        {
            Rigidbody rb = segment.AddComponent<Rigidbody>();
            rb.mass = segmentMass;
            rb.linearDamping = 0.5f;
            rb.angularDamping = 0.5f;
            
            if (isAnchor)
            {
                rb.isKinematic = true; // First segment fixed to tree
            }
        }
        else
        {
            Destroy(segment.GetComponent<Collider>());
        }
        
        return segment;
    }
    
    void ConnectSegments(GameObject segmentA, GameObject segmentB)
    {
        if (!usePhysics) return;
        
        SpringJoint spring = segmentA.AddComponent<SpringJoint>();
        spring.connectedBody = segmentB.GetComponent<Rigidbody>();
        spring.autoConfigureConnectedAnchor = false;
        spring.connectedAnchor = Vector3.zero;
        spring.spring = springForce;
        spring.damper = springDamping;
        spring.minDistance = 0;
        spring.maxDistance = Vector3.Distance(segmentA.transform.position, segmentB.transform.position);
    }
    
    void CompleteRope()
    {
        // Create final segments to reach right tree
        while (currentSegmentCount < ropeSegments)
        {
            AddRopeSegment();
        }
        
        // Anchor last segment to right tree
        if (ropeSegmentObjects.Count > 0)
        {
            GameObject lastSegment = ropeSegmentObjects[ropeSegmentObjects.Count - 1];
            lastSegment.transform.position = rightTiePoint.position;
            
            if (usePhysics)
            {
                Rigidbody rb = lastSegment.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;
            }
        }
        
        currentState = RopeState.Complete;
        UpdateUI("✅ Rope completed!");
        Invoke(nameof(HideUI), 3f);
    }
    
    void UpdateRopeVisual()
    {
        if (ropeLineRenderer == null || ropeSegmentObjects.Count == 0) return;
        
        ropeLineRenderer.positionCount = ropeSegmentObjects.Count;
        
        for (int i = 0; i < ropeSegmentObjects.Count; i++)
        {
            if (ropeSegmentObjects[i] != null)
            {
                ropeLineRenderer.SetPosition(i, ropeSegmentObjects[i].transform.position);
            }
        }
    }
    
    void UpdateUI(string message)
    {
        if (instructionText != null)
            instructionText.text = message;
    }
    
    void HideUI()
    {
        UpdateUI("");
    }
    
    void OnDrawGizmos()
    {
        if (leftTree == null || rightTree == null) return;
        
        Vector3 leftPos = leftTiePoint != null ? leftTiePoint.position : leftTree.position;
        Vector3 rightPos = rightTiePoint != null ? rightTiePoint.position : rightTree.position;
        
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(leftPos, rightPos);
        
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(leftPos, tieDistance);
        Gizmos.DrawWireSphere(rightPos, tieDistance);
    }
}
