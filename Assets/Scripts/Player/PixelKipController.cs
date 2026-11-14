using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 2D Kip inside the arcade cabinet.
///
/// - A / D (or arrows) to run, Space to jump.
/// - Coyote time: you can still jump for 0.1 s after running off a ledge.
/// - Jump buffer: pressing jump up to 0.1 s BEFORE landing still counts.
/// - Only listens to the keyboard while GameState is "Inside".
/// - Only moves while GameState.Is2DRunning (frozen while popped out,
///   except in the final zone).
/// - Touching a "Checkpoint" saves your respawn spot. Touching a "KillZone" respawns you.
/// - Juice: stretches on jump, squashes + dust puff on landing.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PixelKipController : MonoBehaviour
{
    [Header("Running")]
    [SerializeField] private float moveSpeed = 6f;

    [Header("Jumping")]
    [Tooltip("Upward speed when the jump starts (units per second).")]
    [SerializeField] private float jumpSpeed = 12.5f;
    [SerializeField] private float coyoteTime = 0.1f;
    [SerializeField] private float jumpBufferTime = 0.1f;
    [Tooltip("Falls faster than it rises - feels snappier.")]
    [SerializeField] private float fallGravityScale = 3.2f;
    [SerializeField] private float riseGravityScale = 2f;
    [Tooltip("Gravity while rising with Space released - short taps make small hops.")]
    [SerializeField] private float jumpCutGravityScale = 5f;

    [Header("Ground check")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Vector2 groundCheckOffset = new Vector2(0f, -0.5f);
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.45f, 0.1f);

    [Header("Look")]
    [SerializeField] private SpriteRenderer spriteRenderer;   // on a child object, so squash doesn't touch the collider
    [SerializeField] private Sprite[] idleFrames;
    [SerializeField] private Sprite[] runFrames;
    [SerializeField] private Sprite jumpFrame;
    [SerializeField] private float idleFps = 6f;
    [SerializeField] private float runFps = 12f;

    // --- state ---
    private Rigidbody2D rb;
    private InputAction moveAction;
    private InputAction jumpAction;

    private float moveInput;      // -1 .. 1
    private bool jumpHeld;
    private float coyoteTimer;    // > 0 means "we were grounded very recently"
    private float jumpBufferTimer;// > 0 means "jump was pressed very recently"
    private bool isGrounded;
    private bool wasGrounded;
    private float lastFallSpeed;
    private bool justJumped, justLanded;
    private Vector2 respawnPoint;
    private float animTime;
    private Coroutine squashRoutine;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        respawnPoint = rb.position;

        moveAction = new InputAction("Move2D");
        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
        moveAction.AddBinding("<Gamepad>/leftStick/x");

        jumpAction = new InputAction("Jump2D", InputActionType.Button);
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");
    }

    void OnEnable()  { moveAction.Enable();  jumpAction.Enable(); }
    void OnDisable() { moveAction.Disable(); jumpAction.Disable(); }
    void OnDestroy() { moveAction.Dispose(); jumpAction.Dispose(); }

    void Update()
    {
        GameState gs = GameState.Instance;
        bool playerControlsMe = gs != null && gs.Current == GameState.Mode.Inside;

        // 1. Read input (only while the player is inside the screen).
        if (playerControlsMe)
        {
            moveInput = moveAction.ReadValue<float>();
            jumpHeld = jumpAction.IsPressed();
            if (jumpAction.WasPressedThisFrame()) jumpBufferTimer = jumpBufferTime;
        }
        else
        {
            moveInput = 0f;
            jumpHeld = false;
        }

        // 2. Count timers down only while the 2D world is running (so a freeze pauses them).
        if (gs != null && gs.Is2DRunning)
        {
            jumpBufferTimer -= Time.deltaTime;
            Animate();
        }

        // 3. Juice (events are flagged in FixedUpdate, played here).
        if (justJumped) { justJumped = false; Squash(new Vector2(0.75f, 1.3f)); AudioManager.Play("jump"); }
        if (justLanded)
        {
            justLanded = false;
            Squash(new Vector2(1.3f, 0.72f));
            AudioManager.Play("land");
            if (Juice.Instance != null)
                Juice.Instance.Puff2D(rb.position + groundCheckOffset, new Color(0.9f, 0.85f, 0.75f), 5);
        }
    }

    void FixedUpdate()
    {
        if (GameState.Instance == null || !GameState.Instance.Is2DRunning) return;

        // Ground check: a thin box under Kip's feet.
        wasGrounded = isGrounded;
        isGrounded = Physics2D.OverlapBox(rb.position + groundCheckOffset, groundCheckSize, 0f, groundLayer);
        if (isGrounded) coyoteTimer = coyoteTime;
        else            coyoteTimer -= Time.fixedDeltaTime;

        if (isGrounded && !wasGrounded && lastFallSpeed < -5f) justLanded = true;

        Vector2 v = rb.linearVelocity;
        lastFallSpeed = v.y;
        v.x = moveInput * moveSpeed;

        // Jump if: pressed recently (buffer) AND grounded recently (coyote).
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            v.y = jumpSpeed;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            justJumped = true;
        }
        rb.linearVelocity = v;

        // Snappy gravity: heavier when falling, and when Space is let go early.
        if (v.y < -0.01f)        rb.gravityScale = fallGravityScale;
        else if (!jumpHeld)      rb.gravityScale = jumpCutGravityScale;
        else                     rb.gravityScale = riseGravityScale;
    }

    // ------------------------------------------------------------ checkpoints & death

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Checkpoint"))
            respawnPoint = (Vector2)other.transform.position + Vector2.up * 0.5f;
        else if (other.CompareTag("KillZone"))
            Respawn();
    }

    /// <summary>Send Kip back to the last flag. Also used by the glitch wave.</summary>
    public void Respawn()
    {
        rb.linearVelocity = Vector2.zero;
        rb.position = respawnPoint;
        transform.position = respawnPoint;
        jumpBufferTimer = 0f;
        Squash(new Vector2(0.4f, 1.6f));
        AudioManager.Play("respawn");
        if (Juice.Instance != null) Juice.Instance.Puff2D(respawnPoint, Color.white, 10);
    }

    public void SetCheckpoint(Vector2 point) => respawnPoint = point;

    // ------------------------------------------------------------ animation & squash

    void Animate()
    {
        if (spriteRenderer == null) return;

        if (moveInput > 0.01f)       spriteRenderer.flipX = false;
        else if (moveInput < -0.01f) spriteRenderer.flipX = true;

        animTime += Time.deltaTime;
        if (!isGrounded && jumpFrame != null)
            spriteRenderer.sprite = jumpFrame;
        else if (Mathf.Abs(moveInput) > 0.01f && runFrames.Length > 0)
            spriteRenderer.sprite = runFrames[(int)(animTime * runFps) % runFrames.Length];
        else if (idleFrames.Length > 0)
            spriteRenderer.sprite = idleFrames[(int)(animTime * idleFps) % idleFrames.Length];
    }

    void Squash(Vector2 squash)
    {
        if (spriteRenderer == null || spriteRenderer.transform == transform) return; // needs a child visual
        if (squashRoutine != null) StopCoroutine(squashRoutine);                     // never let two fight
        squashRoutine = StartCoroutine(SquashRoutine(squash));
    }

    IEnumerator SquashRoutine(Vector2 squash)
    {
        Transform v = spriteRenderer.transform;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.18f)
        {
            float k = t - 1f;
            float ease = 1f + 2.70158f * k * k * k + 1.70158f * k * k;    // ease-out-back
            Vector2 s = Vector2.LerpUnclamped(squash, Vector2.one, ease);
            v.localScale = new Vector3(s.x, s.y, 1f);
            v.localPosition = new Vector3(0f, (s.y - 1f) * 0.5f, 0f);        // keep feet on the ground
            yield return null;
        }
        v.localScale = Vector3.one;              // always end exactly at rest
        v.localPosition = Vector3.zero;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube((Vector2)transform.position + groundCheckOffset, groundCheckSize);
    }
#endif
}
