using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class Player_Mov : MonoBehaviour
{
    [Header("Movement")]
    public float playerSpeed = 8.5f;
    public float acceleration = 70f;
    public float airAcceleration = 48f;

    [Header("Jumping (Mario Feel)")]
    public float jumpVelocity = 16f;
    public float airJumpVelocity = 14.5f;
    [Tooltip("Extra jumps allowed in mid-air (0 = single jump, 1 = double jump).")]
    public int maxAirJumps = 0;
    public float normalGravityScale = 4f;
    public float fallGravityScale = 6.2f;
    public float maxFallSpeed = 22f;
    [Range(0.2f, 1f)]
    public float jumpCutMultiplier = 0.5f;
    public float coyoteTime = 0.12f;
    public float jumpBufferTime = 0.12f;

    [Header("Ground Check")]
    public string groundTag = "Ground";
    public Vector2 groundCheckSizeOffset = new Vector2(-0.12f, 0.14f);
    public float groundCheckDepth = 0.08f;

    private Rigidbody2D rb;
    private BoxCollider2D boxCollider;
    private Animator anim;

    private float moveX;
    private bool facingRight = true;
    private bool isGrounded = false;
    private bool controlsEnabled = true;

    private float coyoteTimer = 0f;
    private float jumpBufferTimer = 0f;
    private int airJumpsRemaining = 0;
    private bool jumpHeld = false;
    private bool jumpCutPending = false;
    private float hurtTimer = 0f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int IsHurtHash = Animator.StringToHash("IsHurt");
    private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");

    public bool IsGrounded => isGrounded;
    public bool IsHurt => hurtTimer > 0f;
    public int AirJumpsRemaining => airJumpsRemaining;
    public Rigidbody2D Body => rb;
    public BoxCollider2D Collider => boxCollider;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        boxCollider = GetComponent<BoxCollider2D>();
        anim = GetComponent<Animator>();

        if (rb != null)
        {
            rb.gravityScale = normalGravityScale;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
        airJumpsRemaining = maxAirJumps;
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            return;
        }

        if (hurtTimer > 0f)
        {
            hurtTimer = Mathf.Max(0f, hurtTimer - Time.deltaTime);
        }

        if (!controlsEnabled)
        {
            moveX = 0f;
            jumpHeld = false;
            UpdateAnimator();
            return;
        }

        moveX = Input.GetAxisRaw("Horizontal");

        bool jumpPressed = Input.GetButtonDown("Jump")
            || Input.GetKeyDown(KeyCode.W)
            || Input.GetKeyDown(KeyCode.UpArrow);

        jumpHeld = Input.GetButton("Jump")
            || Input.GetKey(KeyCode.W)
            || Input.GetKey(KeyCode.UpArrow);

        bool jumpReleased = Input.GetButtonUp("Jump")
            || Input.GetKeyUp(KeyCode.W)
            || Input.GetKeyUp(KeyCode.UpArrow);

        if (jumpPressed)
        {
            jumpBufferTimer = jumpBufferTime;
        }
        else if (jumpBufferTimer > 0f)
        {
            jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);
        }

        if (jumpReleased && rb.linearVelocity.y > 0f)
        {
            jumpCutPending = true;
        }

        if (hurtTimer <= 0f)
        {
            if (moveX < -0.01f && facingRight)
            {
                FlipPlayer();
            }
            else if (moveX > 0.01f && !facingRight)
            {
                FlipPlayer();
            }
        }

        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        CheckGrounded();

        if (isGrounded)
        {
            coyoteTimer = coyoteTime;
            airJumpsRemaining = maxAirJumps;
        }
        else if (coyoteTimer > 0f)
        {
            coyoteTimer = Mathf.Max(0f, coyoteTimer - Time.fixedDeltaTime);
        }

        Vector2 vel = rb.linearVelocity;

        if (!controlsEnabled)
        {
            vel.x = Mathf.MoveTowards(vel.x, 0f, acceleration * Time.fixedDeltaTime);
            rb.linearVelocity = vel;
            rb.gravityScale = normalGravityScale;
            return;
        }

        if (hurtTimer <= 0f)
        {
            float targetVx = moveX * playerSpeed;
            float accel = isGrounded ? acceleration : airAcceleration;
            vel.x = Mathf.MoveTowards(vel.x, targetVx, accel * Time.fixedDeltaTime);
        }

        if (jumpBufferTimer > 0f && hurtTimer <= 0f)
        {
            if (coyoteTimer > 0f)
            {
                vel.y = jumpVelocity;
                isGrounded = false;
                coyoteTimer = 0f;
                jumpBufferTimer = 0f;
                jumpCutPending = false;

                MiniGameManager manager = MiniGameManager.Instance;
                if (manager != null)
                {
                    manager.PlayJumpSFX();
                }
            }
            else if (airJumpsRemaining > 0)
            {
                vel.y = airJumpVelocity;
                airJumpsRemaining--;
                jumpBufferTimer = 0f;
                jumpCutPending = false;

                MiniGameManager manager = MiniGameManager.Instance;
                if (manager != null)
                {
                    manager.PlayJumpSFX();
                }
            }
        }

        if (jumpCutPending && vel.y > 0f)
        {
            vel.y *= jumpCutMultiplier;
            jumpCutPending = false;
        }
        else if (!jumpHeld && vel.y > 0f)
        {
            jumpCutPending = false;
        }

        rb.gravityScale = vel.y < -0.1f ? fallGravityScale : normalGravityScale;

        if (vel.y < -maxFallSpeed)
        {
            vel.y = -maxFallSpeed;
        }

        rb.linearVelocity = vel;
    }

    private void CheckGrounded()
    {
        if (boxCollider == null)
        {
            isGrounded = false;
            return;
        }

        Bounds bounds = boxCollider.bounds;
        Vector2 checkCenter = new Vector2(bounds.center.x, bounds.min.y - groundCheckDepth * 0.5f);
        Vector2 checkSize = new Vector2(
            Mathf.Max(0.1f, bounds.size.x + groundCheckSizeOffset.x),
            Mathf.Max(0.05f, groundCheckSizeOffset.y)
        );

        Collider2D[] hits = Physics2D.OverlapBoxAll(checkCenter, checkSize, 0f);
        bool groundedNow = false;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null || hit == boxCollider || hit.isTrigger)
            {
                continue;
            }

            if (hit.CompareTag(groundTag))
            {
                groundedNow = true;
                break;
            }
        }

        isGrounded = groundedNow;
    }

    public void Bounce(float bounceVelocity)
    {
        if (rb == null) return;

        rb.linearVelocity = new Vector2(rb.linearVelocity.x, bounceVelocity);
        isGrounded = false;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
        jumpCutPending = false;
        // Restore air jump after stomping an enemy or hitting a spring pad
        airJumpsRemaining = maxAirJumps;
    }

    public void ApplyKnockback(Vector2 velocity, float lockDuration)
    {
        if (rb == null) return;

        rb.linearVelocity = velocity;
        hurtTimer = lockDuration;
        isGrounded = false;
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
        jumpCutPending = false;
    }

    public void ResetMotion()
    {
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
        hurtTimer = 0f;
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        jumpCutPending = false;
        airJumpsRemaining = maxAirJumps;
    }

    public void SetControlsEnabled(bool enabledState)
    {
        controlsEnabled = enabledState;
        if (!enabledState)
        {
            moveX = 0f;
            jumpBufferTimer = 0f;
            jumpCutPending = false;
        }
    }

    private void FlipPlayer()
    {
        facingRight = !facingRight;
        Vector3 localScale = transform.localScale;
        localScale.x *= -1f;
        transform.localScale = localScale;
    }

    private void UpdateAnimator()
    {
        if (anim == null) return;

        anim.SetFloat(SpeedHash, controlsEnabled ? Mathf.Abs(moveX) : 0f);
        anim.SetBool(IsGroundedHash, isGrounded);
        anim.SetBool(IsHurtHash, hurtTimer > 0f);
        if (rb != null)
        {
            anim.SetFloat(VerticalSpeedHash, rb.linearVelocity.y);
        }
    }

    private void OnDrawGizmosSelected()
    {
        BoxCollider2D col = boxCollider != null ? boxCollider : GetComponent<BoxCollider2D>();
        if (col == null) return;

        Bounds bounds = col.bounds;
        Vector2 checkCenter = new Vector2(bounds.center.x, bounds.min.y - groundCheckDepth * 0.5f);
        Vector2 checkSize = new Vector2(
            Mathf.Max(0.1f, bounds.size.x + groundCheckSizeOffset.x),
            Mathf.Max(0.05f, groundCheckSizeOffset.y)
        );

        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireCube(checkCenter, checkSize);
    }
}
