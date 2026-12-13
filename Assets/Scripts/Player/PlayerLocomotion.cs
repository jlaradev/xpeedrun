using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
[RequireComponent(typeof(PlayerInputHandler))]
public class PlayerLocomotion : MonoBehaviour
{
    private const float MinGroundNormalY = 0.8f;

    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float jumpSpeed = 12f;
    [SerializeField] private LayerMask groundLayers = ~0;
    [SerializeField] private float groundCheckDistance = 0.08f;
    [SerializeField] private float wallCheckDistance = 0.08f;
    [SerializeField, Min(0f)] private float wallSlideSpeed = 2.5f;
    [SerializeField] private float wallJumpHorizontalSpeed = 12f;
    [SerializeField] private float wallJumpTowardWallHorizontalSpeed = 16f;
    [SerializeField] private float wallJumpVerticalSpeed = 12.5f;
    [SerializeField] private float wallJumpMomentumDuration = 0.18f;
    [SerializeField] private float dashSpeed = 18f;
    [SerializeField] private float dashDuration = 0.15f;
    [SerializeField] private float dashCooldown = 0.35f;
    [SerializeField] private float dashJumpMomentumDuration = 0.25f;
    [SerializeField] private Transform visualRoot;

    private readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];
    private readonly RaycastHit2D[] wallHits = new RaycastHit2D[4];

    private Rigidbody2D body;
    private BoxCollider2D playerCollider;
    private SpriteRenderer fallbackSpriteRenderer;
    private PlayerInputHandler inputHandler;
    private ContactFilter2D groundContactFilter;
    private Vector2 moveInput;
    private float originalGravityScale;
    private float dashTimeRemaining;
    private float dashCooldownRemaining;
    private float dashJumpMomentumRemaining;
    private float wallJumpMomentumRemaining;
    private float wallJumpMomentumSpeed;
    private float hitStunRemaining;
    private int facingDirection = 1;
    private int dashDirection;
    private int dashJumpMomentumDirection;
    private int wallJumpMomentumDirection;
    private bool jumpRequested;
    private bool dashRequested;
    private bool wallJumpFacingLocked;
    private bool airJumpAvailable = true;

    public bool IsGrounded { get; private set; }
    public bool IsGroundedNow
    {
        get
        {
            if (playerCollider == null)
            {
                return false;
            }

            var hitCount = playerCollider.Cast(Vector2.down, groundContactFilter, groundHits, 0.02f);
            for (var i = 0; i < hitCount; i++)
            {
                var hit = groundHits[i];
                if (IsValidGroundHit(hit))
                {
                    return true;
                }
            }

            return false;
        }
    }
    public bool IsDashing { get; private set; }
    public bool IsWallSliding { get; private set; }
    public bool IsHitStunned => hitStunRemaining > 0f;
    public int FacingDirection => facingDirection;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<BoxCollider2D>();
        fallbackSpriteRenderer = GetComponent<SpriteRenderer>();
        if (visualRoot == null)
        {
            visualRoot = transform.Find("Visuals");
        }

        inputHandler = GetComponent<PlayerInputHandler>();
        originalGravityScale = body.gravityScale;

        groundContactFilter = new ContactFilter2D();
        groundContactFilter.SetLayerMask(groundLayers);
        groundContactFilter.useTriggers = false;
        IsGrounded = CheckGrounded();
        UpdateFacingVisual();
    }

    private void OnEnable()
    {
        if (inputHandler == null)
        {
            Debug.LogError("PlayerLocomotion requires a PlayerInputHandler.", this);
            enabled = false;
            return;
        }

        moveInput = inputHandler.MoveInput;
        inputHandler.MoveChanged += OnMoveChanged;
        inputHandler.JumpPressed += OnJumpPressed;
        inputHandler.DashPressed += OnDashPressed;
    }

    private void OnDisable()
    {
        if (inputHandler != null)
        {
            inputHandler.MoveChanged -= OnMoveChanged;
            inputHandler.JumpPressed -= OnJumpPressed;
            inputHandler.DashPressed -= OnDashPressed;
        }

        if (IsDashing && body != null)
        {
            body.gravityScale = originalGravityScale;
        }

        IsDashing = false;
        jumpRequested = false;
        dashRequested = false;
        dashJumpMomentumRemaining = 0f;
        wallJumpMomentumRemaining = 0f;
        IsWallSliding = false;
        wallJumpFacingLocked = false;
    }

    private void FixedUpdate()
    {
        var fixedDeltaTime = Time.fixedDeltaTime;
        dashCooldownRemaining = Mathf.Max(0f, dashCooldownRemaining - fixedDeltaTime);
        dashJumpMomentumRemaining = Mathf.Max(0f, dashJumpMomentumRemaining - fixedDeltaTime);
        wallJumpMomentumRemaining = Mathf.Max(0f, wallJumpMomentumRemaining - fixedDeltaTime);

        if (hitStunRemaining > 0f)
        {
            hitStunRemaining = Mathf.Max(0f, hitStunRemaining - fixedDeltaTime);
            jumpRequested = false;
            dashRequested = false;
            IsGrounded = CheckGrounded();
            if (hitStunRemaining > 0f)
            {
                return;
            }
        }

        IsGrounded = CheckGrounded();
        var hasWallContact = TryGetWallDirection(out var wallDirection);
        var shouldFaceAwayFromWall = hasWallContact && !IsDashing && !IsGrounded;
        var isWallSliding = shouldFaceAwayFromWall && body.linearVelocity.y < -0.01f;
        if (!hasWallContact || IsGrounded)
        {
            wallJumpFacingLocked = false;
        }

        IsWallSliding = isWallSliding;
        if (IsGrounded || IsWallSliding)
        {
            airJumpAvailable = true;
        }

        if (shouldFaceAwayFromWall && !wallJumpFacingLocked && wallJumpMomentumRemaining <= 0f)
        {
            facingDirection = -wallDirection;
            UpdateFacingVisual();
        }
        else if (!IsDashing && !wallJumpFacingLocked && wallJumpMomentumRemaining <= 0f)
        {
            UpdateFacingDirection();
        }

        if (dashRequested)
        {
            dashRequested = false;
            if (!IsDashing && dashCooldownRemaining <= 0f)
            {
                StartDash();
            }
        }

        if (jumpRequested)
        {
            if (IsDashing && IsGrounded)
            {
                dashJumpMomentumDirection = dashDirection;
                dashJumpMomentumRemaining = dashJumpMomentumDuration;
                EndDash(true);

                var velocity = body.linearVelocity;
                velocity.x = dashJumpMomentumDirection * dashSpeed;
                velocity.y = jumpSpeed;
                body.linearVelocity = velocity;
                IsGrounded = false;
            }
            else if (!IsGrounded && hasWallContact)
            {
                StartWallJump(wallDirection);
            }
            else if (!IsDashing && IsGrounded)
            {
                var velocity = body.linearVelocity;
                velocity.y = jumpSpeed;
                body.linearVelocity = velocity;
                IsGrounded = false;
            }
            else if (!IsDashing && !IsGrounded && airJumpAvailable)
            {
                var velocity = body.linearVelocity;
                velocity.y = jumpSpeed;
                body.linearVelocity = velocity;
                airJumpAvailable = false;
            }

            jumpRequested = false;
        }

        if (IsDashing)
        {
            dashTimeRemaining -= fixedDeltaTime;
            jumpRequested = false;

            if (dashTimeRemaining <= 0f)
            {
                EndDash();
            }
            else
            {
                body.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
                return;
            }
        }

        var movement = body.linearVelocity;
        if (dashJumpMomentumRemaining > 0f &&
            moveInput.x * dashJumpMomentumDirection >= -0.01f)
        {
            var momentumRatio = dashJumpMomentumRemaining / dashJumpMomentumDuration;
            var controlledSpeed = Mathf.Abs(moveInput.x) * moveSpeed;
            var momentumSpeed = Mathf.Lerp(controlledSpeed, dashSpeed, momentumRatio);
            movement.x = dashJumpMomentumDirection * momentumSpeed;
        }
        else if (wallJumpMomentumRemaining > 0f && wallJumpMomentumDuration > 0f)
        {
            var momentumRatio = wallJumpMomentumRemaining / wallJumpMomentumDuration;
            var controlledSpeed = Mathf.Clamp(moveInput.x, -1f, 1f) * moveSpeed;
            movement.x = Mathf.Lerp(controlledSpeed,
                wallJumpMomentumDirection * wallJumpMomentumSpeed, momentumRatio);
        }
        else
        {
            movement.x = Mathf.Clamp(moveInput.x, -1f, 1f) * moveSpeed;
        }

        if (hasWallContact && !IsDashing && !IsGrounded && movement.y < -0.01f)
        {
            IsWallSliding = true;
            movement.y = Mathf.Max(movement.y, -Mathf.Max(0f, wallSlideSpeed));
        }

        body.linearVelocity = movement;
    }

    public void ApplyHitStun(Vector2 knockbackVelocity, float duration, bool clearInput = false)
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        if (IsDashing)
        {
            EndDash(true);
        }

        dashTimeRemaining = 0f;
        dashJumpMomentumRemaining = 0f;
        wallJumpMomentumRemaining = 0f;
        IsWallSliding = false;
        jumpRequested = false;
        dashRequested = false;
        if (clearInput)
        {
            moveInput = Vector2.zero;
        }

        hitStunRemaining = Mathf.Max(hitStunRemaining, Mathf.Max(0f, duration));
        body.linearVelocity = knockbackVelocity;
        IsGrounded = false;
    }

    public void PrepareForDeathLanding()
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        if (IsDashing)
        {
            EndDash();
        }

        moveInput = Vector2.zero;
        jumpRequested = false;
        dashRequested = false;
        dashTimeRemaining = 0f;
        dashJumpMomentumRemaining = 0f;
        wallJumpMomentumRemaining = 0f;
        hitStunRemaining = 0f;
        IsWallSliding = false;
        wallJumpFacingLocked = false;
        body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
    }

    private void UpdateFacingDirection()
    {
        if (moveInput.x > 0.01f)
        {
            facingDirection = 1;
            UpdateFacingVisual();
        }
        else if (moveInput.x < -0.01f)
        {
            facingDirection = -1;
            UpdateFacingVisual();
        }
    }

    private void UpdateFacingVisual()
    {
        if (visualRoot != null)
        {
            var scale = visualRoot.localScale;
            scale.x = Mathf.Abs(scale.x) * facingDirection;
            visualRoot.localScale = scale;
        }
        else if (fallbackSpriteRenderer != null)
        {
            fallbackSpriteRenderer.flipX = facingDirection < 0;
        }
    }

    private bool CheckGrounded()
    {
        var hitCount = playerCollider.Cast(Vector2.down, groundContactFilter, groundHits,
            groundCheckDistance);
        for (var i = 0; i < hitCount; i++)
        {
            if (IsValidGroundHit(groundHits[i]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsValidGroundHit(RaycastHit2D hit)
    {
        return hit.collider != null && hit.normal.y > MinGroundNormalY &&
               hit.collider.GetComponentInParent<Health>() == null;
    }

    private bool TryGetWallDirection(out int wallDirection)
    {
        if (HasWallInDirection(facingDirection))
        {
            wallDirection = facingDirection;
            return true;
        }

        if (HasWallInDirection(-facingDirection))
        {
            wallDirection = -facingDirection;
            return true;
        }

        wallDirection = 0;
        return false;
    }

    private bool HasWallInDirection(int direction)
    {
        var hitCount = playerCollider.Cast(Vector2.right * direction, groundContactFilter,
            wallHits, wallCheckDistance);
        for (var i = 0; i < hitCount; i++)
        {
            var hit = wallHits[i];
            if (hit.collider != null && Mathf.Abs(hit.normal.x) > 0.5f &&
                hit.collider.GetComponentInParent<Health>() == null)
            {
                return true;
            }
        }

        return false;
    }

    private void StartWallJump(int wallDirection)
    {
        if (IsDashing)
        {
            EndDash(true);
        }

        wallJumpMomentumDirection = -wallDirection;
        wallJumpMomentumRemaining = Mathf.Max(0f, wallJumpMomentumDuration);
        wallJumpMomentumSpeed = moveInput.x * wallDirection > 0.1f
            ? wallJumpTowardWallHorizontalSpeed
            : wallJumpHorizontalSpeed;
        dashJumpMomentumRemaining = 0f;
        IsWallSliding = false;
        wallJumpFacingLocked = true;
        facingDirection = wallJumpMomentumDirection;
        UpdateFacingVisual();
        body.linearVelocity = new Vector2(
            wallJumpMomentumDirection * wallJumpMomentumSpeed, wallJumpVerticalSpeed);
        IsGrounded = false;
    }

    private void StartDash()
    {
        IsDashing = true;
        dashTimeRemaining = dashDuration;
        dashCooldownRemaining = dashCooldown;
        dashJumpMomentumRemaining = 0f;
        wallJumpMomentumRemaining = 0f;
        dashDirection = facingDirection;
        body.gravityScale = 0f;
        body.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
    }

    private void EndDash(bool preserveHorizontalVelocity = false)
    {
        IsDashing = false;
        body.gravityScale = originalGravityScale;
        if (!preserveHorizontalVelocity)
        {
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        }
    }

    private void OnMoveChanged(Vector2 value)
    {
        moveInput = value;
    }

    private void OnJumpPressed()
    {
        jumpRequested = true;
    }

    private void OnDashPressed()
    {
        dashRequested = true;
    }
}