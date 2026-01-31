using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
public class ThirdPersonController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float runSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float rotationSpeed = 10f;
    
    [Header("Jump Settings")]
    [SerializeField] private float jumpHeight = 2f;
    [SerializeField] private float gravity = -15f;
    
    [Header("Ground Check")]
    [SerializeField] private float groundCheckDistance = 0.4f;
    [SerializeField] private LayerMask groundLayer = -1;
    
    [Header("Animation Smoothing")]
    [SerializeField] private float animationSmoothTime = 0.1f;
    [SerializeField] private float sprintAnimationMultiplier = 1.3f; // Animation speed boost when sprinting
    
    [Header("Camera")]
    [SerializeField] private Transform cameraTransform;
    
    // Components
    private CharacterController characterController;
    private Animator animator;
    
    // Input
    private Vector2 moveInput;
    private bool jumpPressed;
    private bool isSprintPressed;
    
    // Movement
    private Vector3 velocity;
    private bool isGrounded;
    private float currentMoveSpeed;
    
    // Animation
    private float currentSpeed;
    private float speedVelocity;
    
    // Animator parameter hashes
    private int speedHash;
    private int jumpHash;
    private int groundedHash;
    
    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        
        // Auto-find camera if not assigned
        if (cameraTransform == null)
        {
            cameraTransform = Camera.main?.transform;
        }
        
        // Cache animator parameter hashes
        speedHash = Animator.StringToHash("Speed");
        jumpHash = Animator.StringToHash("Jump");
        groundedHash = Animator.StringToHash("Grounded");
    }
    
    private void Update()
    {
        // Safety check
        if (!characterController.enabled || !this.enabled)
            return;
            
        HandleGroundCheck();
        HandleMovement();
        HandleRotation();
        HandleGravityAndJumping();
        UpdateAnimations();
    }
    
    private void HandleGroundCheck()
    {
        // Use CharacterController's built-in ground check
        isGrounded = characterController.isGrounded;
        
        // Additional raycast check for more reliability
        if (!isGrounded)
        {
            RaycastHit hit;
            Vector3 rayOrigin = transform.position + Vector3.up * 0.1f;
            isGrounded = Physics.Raycast(rayOrigin, Vector3.down, out hit, 0.3f, groundLayer);
        }
        
        // Always update animator
        animator.SetBool(groundedHash, isGrounded);
        
        // Reset vertical velocity when grounded
        if (isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }
    }
    
    private void HandleMovement()
    {
        // Determine current speed based on sprint state
        bool isMoving = moveInput.magnitude >= 0.1f;
        
        if (isMoving)
        {
            if (isSprintPressed)
            {
                currentMoveSpeed = sprintSpeed;
            }
            else
            {
                currentMoveSpeed = runSpeed;
            }
        }
        else
        {
            currentMoveSpeed = 0f;
        }
        
        // Get camera-relative directions
        Vector3 cameraForward = Vector3.forward;
        Vector3 cameraRight = Vector3.right;
        
        if (cameraTransform != null)
        {
            cameraForward = cameraTransform.forward;
            cameraRight = cameraTransform.right;
        }
        
        // Flatten on Y axis
        cameraForward.y = 0f;
        cameraRight.y = 0f;
        cameraForward.Normalize();
        cameraRight.Normalize();
        
        // Calculate movement direction
        Vector3 moveDirection = (cameraForward * moveInput.y + cameraRight * moveInput.x).normalized;
        
        // Apply movement
        if (moveDirection.magnitude >= 0.1f && characterController.enabled)
        {
            Vector3 movement = moveDirection * currentMoveSpeed * Time.deltaTime;
            characterController.Move(movement);
        }
    }
    
    private void HandleRotation()
    {
        Vector3 cameraForward = Vector3.forward;
        Vector3 cameraRight = Vector3.right;
        
        if (cameraTransform != null)
        {
            cameraForward = cameraTransform.forward;
            cameraRight = cameraTransform.right;
        }
        
        cameraForward.y = 0f;
        cameraRight.y = 0f;
        cameraForward.Normalize();
        cameraRight.Normalize();
        
        Vector3 moveDirection = (cameraForward * moveInput.y + cameraRight * moveInput.x).normalized;
        
        // Rotate toward movement direction
        if (moveDirection.magnitude >= 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }
    }
    
    private void HandleGravityAndJumping()
    {
        // Apply gravity
        velocity.y += gravity * Time.deltaTime;
        
        // Handle jump
        if (jumpPressed && isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            animator.SetTrigger(jumpHash);
            jumpPressed = false;
        }
        
        // Apply vertical movement
        if (characterController.enabled)
        {
            characterController.Move(velocity * Time.deltaTime);
        }
    }
    
    private void UpdateAnimations()
    {
        // Calculate target speed for animation based on movement state
        float targetSpeed = 0f;
        
        if (moveInput.magnitude >= 0.1f)
        {
            if (isSprintPressed)
            {
                targetSpeed = 2f; // Sprint animation speed (0 = idle, 1 = run, 2 = sprint)
            }
            else
            {
                targetSpeed = 1f; // Run animation speed
            }
        }
        
        // Smooth speed transition
        currentSpeed = Mathf.SmoothDamp(
            currentSpeed,
            targetSpeed,
            ref speedVelocity,
            animationSmoothTime
        );
        
        // Set animator speed parameter
        animator.SetFloat(speedHash, currentSpeed);
        
        // Boost animator playback speed when sprinting for more realistic look
        if (isSprintPressed && moveInput.magnitude >= 0.1f)
        {
            animator.speed = sprintAnimationMultiplier;
        }
        else
        {
            animator.speed = 1f; // Normal speed
        }
    }
    
    #region Input Callbacks
    
    public void OnMove(InputAction.CallbackContext context)
    {
        moveInput = context.ReadValue<Vector2>();
    }
    
    public void OnJump(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            jumpPressed = true;
        }
    }
    
    public void OnSprint(InputAction.CallbackContext context)
    {
        // Hold to sprint
        isSprintPressed = context.ReadValueAsButton();
    }
    
    #endregion
}