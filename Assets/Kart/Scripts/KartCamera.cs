using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// TURBO TOKEN camera. Renders the kart world into the cabinet's 320x180 RenderTexture.
///
/// The room uses dark, heavy fog. This camera swaps in its OWN fog settings just while it
/// renders, then puts the room's settings back - so the arcade room is never changed.
///
/// Follows the kart, widens the view during a boost, and shakes on bumps (Shake).
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class KartCamera : MonoBehaviour
{
    [Header("Kart world fog (only while this camera renders)")]
    public Color fogColor = new Color(1f, 0.85f, 0.7f);
    public float fogStart = 40f;
    public float fogEnd = 160f;

    [Header("Follow")]
    public KartController kart;
    public Transform target;
    public float baseFov = 62f;
    public float boostFov = 74f;
    public float shakeAmount = 0.35f;
    private static float trauma;

    /// <summary>Add screen shake (0..1). Decays by itself.</summary>
    public static void Shake(float amount) => trauma = Mathf.Clamp01(trauma + amount);
    public float distance = 5.5f;
    public float height = 2.4f;
    public float lookAhead = 4f;
    public float followSharpness = 8f;

    private Camera cam;

    // Saved room fog, restored right after this camera finishes.
    private bool savedFog;
    private FogMode savedMode;
    private Color savedColor;
    private float savedStart, savedEnd, savedDensity;

    void OnEnable()
    {
        cam = GetComponent<Camera>();
        RenderPipelineManager.beginCameraRendering += BeginRender;
        RenderPipelineManager.endCameraRendering += EndRender;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeginRender;
        RenderPipelineManager.endCameraRendering -= EndRender;
    }

    void BeginRender(ScriptableRenderContext ctx, Camera c)
    {
        if (c != cam) return;
        savedFog = RenderSettings.fog;
        savedMode = RenderSettings.fogMode;
        savedColor = RenderSettings.fogColor;
        savedStart = RenderSettings.fogStartDistance;
        savedEnd = RenderSettings.fogEndDistance;
        savedDensity = RenderSettings.fogDensity;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = fogEnd;
    }

    void EndRender(ScriptableRenderContext ctx, Camera c)
    {
        if (c != cam) return;
        RenderSettings.fog = savedFog;
        RenderSettings.fogMode = savedMode;
        RenderSettings.fogColor = savedColor;
        RenderSettings.fogStartDistance = savedStart;
        RenderSettings.fogEndDistance = savedEnd;
        RenderSettings.fogDensity = savedDensity;
    }

    void LateUpdate()
    {
        if (!Application.isPlaying) return;
        if (kart != null) target = kart.model;
        if (target == null || KartFreeze.Frozen) return;
        // Sit behind and above the kart, look a little ahead of it.
        Vector3 fwd = Vector3.ProjectOnPlane(target.forward, Vector3.up).normalized;
        Vector3 want = target.position - fwd * distance + Vector3.up * height;
        float k = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, want, k);
        transform.rotation = Quaternion.LookRotation(target.position + fwd * lookAhead - transform.position);

        // FOV kick while boosting, shake (summed sines, decays in real time).
        bool boost = kart != null && kart.Boosting;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, boost ? boostFov : baseFov, Time.deltaTime * 5f);
        trauma = Mathf.Max(0f, trauma - Time.unscaledDeltaTime * 1.6f);
        float s = trauma * trauma * shakeAmount;
        transform.position += transform.right * Mathf.Sin(Time.time * 47f) * s + transform.up * Mathf.Sin(Time.time * 39f) * s;
    }
}
