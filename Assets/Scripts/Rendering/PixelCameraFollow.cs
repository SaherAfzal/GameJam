using UnityEngine;

/// <summary>
/// Put on the PixelCamera. Smoothly follows 2D Kip, stays inside the level,
/// and snaps to whole pixels so the pixel art never shimmers.
///
/// Extras for game feel:
///   AddTrauma(0..1)        - screen shake (decays by itself, uses real time)
///   Focus(target, seconds) - briefly look at something else (e.g. the drawbridge
///                            when you turn the crank from outside), then come back.
/// </summary>
[RequireComponent(typeof(Camera))]
public class PixelCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector2 offset = new Vector2(2f, 1.5f);
    [SerializeField] private float smoothTime = 0.12f;
    [SerializeField] private int pixelsPerUnit = 16;

    [Header("Level edges (world units)")]
    [SerializeField] private float minX = 1000f;
    [SerializeField] private float maxX = 1100f;
    [SerializeField] private float minY = -6f;
    [SerializeField] private float maxY = 10f;

    [Header("Shake")]
    [SerializeField] private float maxShake = 0.45f;   // world units at full trauma
    [SerializeField] private float traumaDecay = 1.3f; // per real second

    private Camera cam;
    private Vector2 smoothPos;
    private Vector2 velocity;
    private float trauma;
    private float shakeTime;
    private Transform focusTarget;
    private float focusTimer;

    void Awake()
    {
        cam = GetComponent<Camera>();
        smoothPos = transform.position;
    }

    public void AddTrauma(float amount) => trauma = Mathf.Clamp01(trauma + amount);

    public void Focus(Transform t, float seconds)
    {
        if (t == null) return;
        focusTarget = t;
        focusTimer = seconds;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Who are we looking at right now?
        focusTimer -= Time.unscaledDeltaTime;
        bool focusing = focusTimer > 0f && focusTarget != null;
        Vector2 wanted = focusing ? (Vector2)focusTarget.position + Vector2.up : (Vector2)target.position + offset;

        // Keep the view inside the level.
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        wanted.x = Mathf.Clamp(wanted.x, minX + halfW, maxX - halfW);
        wanted.y = Mathf.Clamp(wanted.y, minY + halfH, maxY - halfH);

        smoothPos = Vector2.SmoothDamp(smoothPos, wanted, ref velocity, focusing ? 0.35f : smoothTime,
                                       Mathf.Infinity, Time.unscaledDeltaTime);

        // Shake: trauma squared, smooth summed sines (never random per-frame buzz).
        Vector2 shake = Vector2.zero;
        if (trauma > 0f)
        {
            trauma = Mathf.Max(0f, trauma - traumaDecay * Time.unscaledDeltaTime);
            shakeTime += Time.unscaledDeltaTime * 30f;
            float s = trauma * trauma * maxShake;
            shake = new Vector2(Mathf.Sin(shakeTime * 1.7f), Mathf.Sin(shakeTime * 2.3f)) * s;
        }

        // Snap to the pixel grid (the shake snaps too - it looks crunchy and retro).
        Vector2 p = smoothPos + shake;
        float x = Mathf.Round(p.x * pixelsPerUnit) / pixelsPerUnit;
        float y = Mathf.Round(p.y * pixelsPerUnit) / pixelsPerUnit;
        transform.position = new Vector3(x, y, transform.position.z);
    }

    /// <summary>Jump straight to the target (used after respawn).</summary>
    public void SnapToTarget()
    {
        if (target == null) return;
        smoothPos = (Vector2)target.position + offset;
        velocity = Vector2.zero;
    }
}
