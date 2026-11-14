using System.Collections;
using UnityEngine;

/// <summary>
/// The tilt lever on the side of the cabinet.
///
/// Press E (popped out, next to it): yank the lever and the WHOLE cabinet tips
/// 12 degrees onto its right edge (with a springy overshoot). Inside the game,
/// gravity turns to match - so loose things like the boulder roll downhill.
/// Press E again to set it back down.
///
/// While tilted, the full-screen pixel view is also tilted, so when you hop
/// back in you can FEEL that the machine is leaning.
/// </summary>
public class TiltPart : CabinetPart
{
    [Header("Lever")]
    [SerializeField] private Transform leverPivot;          // rotates around local X
    [SerializeField] private float leverUpAngle = 35f;
    [SerializeField] private float leverDownAngle = -35f;

    [Header("Tilting the cabinet")]
    [SerializeField] private Transform tiltPivot;           // sits at the cabinet's bottom-right edge
    [SerializeField] private float tiltAngle = 12f;
    [SerializeField] private float springStiffness = 140f;
    [SerializeField] private float springDamping = 9f;
    [SerializeField] private RectTransform insideView;      // the full-screen RawImage

    [Header("What it does inside the game")]
    [SerializeField] private PixelCameraFollow pixelCamera;
    [SerializeField] private Transform lookAtWhenTilted;    // e.g. the boulder
    [SerializeField] private float worldWakeSeconds = 4f;   // let the 2D world react while you watch

    public bool IsTilted { get; private set; }

    private Vector2 normalGravity;
    private float current;      // current tilt in degrees
    private float speed;        // spring velocity
    private bool landedThud;

    protected override void Awake()
    {
        base.Awake();
        normalGravity = Physics2D.gravity;
        if (leverPivot != null) leverPivot.localRotation = Quaternion.Euler(leverUpAngle, 0f, 0f);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Physics2D.gravity = normalGravity;   // never leave the project with sideways gravity
    }

    protected override void Update()
    {
        base.Update();

        // Springy tilt: overshoots a little, then settles. Feels heavy and physical.
        float target = IsTilted ? tiltAngle : 0f;
        speed += (target - current) * springStiffness * Time.deltaTime;
        speed *= Mathf.Clamp01(1f - springDamping * Time.deltaTime);
        float before = current;
        current += speed * Time.deltaTime;

        // A "thud" the first time the cabinet hits the floor on its way down.
        if (!landedThud && IsTilted && before < tiltAngle && current >= tiltAngle)
        {
            landedThud = true;
            if (Juice.Instance != null) Juice.Instance.Feedback(Juice.Tier.Medium, tiltPivot.position);
            AudioManager.Play("thud");
        }

        // Right side down = negative Z rotation (seen from the front).
        tiltPivot.localRotation = Quaternion.Euler(0f, 0f, -current);
        if (insideView != null) insideView.localRotation = Quaternion.Euler(0f, 0f, -current);

        // Gravity leans the same way, so things roll to the right.
        float rad = current * Mathf.Deg2Rad;
        Physics2D.gravity = new Vector2(
            normalGravity.x * Mathf.Cos(rad) - normalGravity.y * Mathf.Sin(rad),
            normalGravity.x * Mathf.Sin(rad) + normalGravity.y * Mathf.Cos(rad));
    }

    protected override IEnumerator Use()
    {
        // Yank the lever: small wind-up, then a fast snap.
        float from = IsTilted ? leverDownAngle : leverUpAngle;
        float to = IsTilted ? leverUpAngle : leverDownAngle;
        float windUp = from + Mathf.Sign(from - to) * 10f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.1f)
        {
            leverPivot.localRotation = Quaternion.Euler(Mathf.Lerp(from, windUp, t), 0f, 0f);
            yield return null;
        }
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.18f)
        {
            leverPivot.localRotation = Quaternion.Euler(Mathf.LerpUnclamped(windUp, to, EaseOutBack(t)), 0f, 0f);
            yield return null;
        }
        leverPivot.localRotation = Quaternion.Euler(to, 0f, 0f);

        IsTilted = !IsTilted;
        landedThud = !IsTilted;          // only thud when tipping over
        speed += IsTilted ? 25f : -25f;  // a kick so it starts moving right away
        RaiseUsed();

        if (Juice.Instance != null) Juice.Instance.Feedback(Juice.Tier.Small, leverPivot.position);
        AudioManager.Play("lever");

        // Let the pixel world react while the player watches the screen.
        if (GameState.Instance != null) GameState.Instance.Nudge(worldWakeSeconds);
        if (IsTilted && pixelCamera != null && lookAtWhenTilted != null)
            pixelCamera.Focus(lookAtWhenTilted, worldWakeSeconds);
    }
}
