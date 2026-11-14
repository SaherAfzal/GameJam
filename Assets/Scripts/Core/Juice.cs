using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// One place for ALL "game feel" feedback, so every event in the game stays proportional.
///
///   Juice.Instance.Feedback(Juice.Tier.Medium, somePosition3D);   // things happening in the room
///   Juice.Instance.Feedback2D(Juice.Tier.Large, somePosition2D);  // things happening in the pixel world
///
/// Tiers (from the game-feel rule of thumb):
///   Small  = tiny nudge, a few dust specks          (clicks, landing)
///   Medium = shake + a 0.05 s freeze frame          (crank done, lever pulled, bridge slam)
///   Large  = big shake + 0.12 s freeze + flash      (wall smashed, door opens, caught by glitch)
///
/// Accessibility: Shake Strength (0..1) and Reduce Flashing are on this component.
/// </summary>
public class Juice : MonoBehaviour
{
    public enum Tier { Small, Medium, Large }

    public static Juice Instance { get; private set; }

    [Header("Accessibility")]
    [Range(0f, 1f)] public float shakeStrength = 0.8f;
    public bool reduceFlashing = false;

    [Header("3D room")]
    [SerializeField] private CinemachineImpulseSource impulse;
    [SerializeField] private ParticleSystem dust3D;
    [SerializeField] private Renderer cabinetScreen;
    [SerializeField] private Light screenGlow;

    [Header("2D pixel world")]
    [SerializeField] private PixelCameraFollow pixelCamera;
    [SerializeField] private Material pixelSpriteMaterial;

    //                                      Small  Medium Large
    private static readonly float[] Trauma  = { 0.15f, 0.4f,  0.85f };
    private static readonly float[] Freeze  = { 0f,    0.05f, 0.12f };
    private static readonly int[]   Specks  = { 4,     12,    32 };

    private int hitStopId;
    private Sprite pixel;           // 1x1 white sprite for 2D puffs
    private Color screenBaseColor;
    private bool screenBaseKnown;
    private Color glowBaseColor;
    private Coroutine flashRoutine;

    void Awake()
    {
        Instance = this;
        var tex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
        tex.SetPixel(0, 0, Color.white); tex.Apply();
        pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 16f);
    }

    // ------------------------------------------------------------ main entry points

    /// <summary>Feedback for something happening in the 3D room.</summary>
    public void Feedback(Tier tier, Vector3 position)
    {
        int t = (int)tier;
        if (impulse != null)
            impulse.GenerateImpulseAtPositionWithVelocity(position, Random.onUnitSphere * Trauma[t] * shakeStrength * 0.6f);
        if (dust3D != null)
        {
            dust3D.transform.position = position;
            dust3D.Emit(Specks[t]);
        }
        if (Freeze[t] > 0f) StartCoroutine(HitStop(Freeze[t]));
    }

    /// <summary>Feedback for something happening inside the pixel game.</summary>
    public void Feedback2D(Tier tier, Vector2 position, Color puffColor)
    {
        int t = (int)tier;
        if (pixelCamera != null) pixelCamera.AddTrauma(Trauma[t] * shakeStrength);
        Puff2D(position, puffColor, Specks[t]);
        if (Freeze[t] > 0f) StartCoroutine(HitStop(Freeze[t]));
        // Big things inside the game also rattle the real cabinet a little.
        if (tier == Tier.Large && cabinetScreen != null)
        {
            if (impulse != null) impulse.GenerateImpulseAtPositionWithVelocity(cabinetScreen.transform.position, Vector3.up * 0.3f * shakeStrength);
            FlashScreen(Color.white, 0.15f);
        }
    }

    // ------------------------------------------------------------ pieces

    /// <summary>Freeze frame. Real-time wait; only the newest call restores time (safe to overlap).</summary>
    IEnumerator HitStop(float duration)
    {
        int myId = ++hitStopId;
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(duration);
        if (myId == hitStopId) Time.timeScale = 1f;
    }

    /// <summary>Flash the cabinet screen (tinted instead of bright white if Reduce Flashing is on).</summary>
    public void FlashScreen(Color color, float duration)
    {
        if (cabinetScreen == null) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine(color, duration));
    }

    IEnumerator FlashRoutine(Color color, float duration)
    {
        Material m = cabinetScreen.material;
        if (!screenBaseKnown)   // remember the resting look once, so overlapping flashes can't drift
        {
            screenBaseColor = m.GetColor("_BaseColor");
            if (screenGlow != null) glowBaseColor = screenGlow.color;
            screenBaseKnown = true;
        }
        float strength = reduceFlashing ? 1.2f : 4f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / duration;                     // fade out
            m.SetColor("_BaseColor", Color.Lerp(screenBaseColor, color * strength, k));
            if (screenGlow != null) screenGlow.color = Color.Lerp(glowBaseColor, color, k);
            yield return null;
        }
        m.SetColor("_BaseColor", screenBaseColor);        // always end exactly at rest
        if (screenGlow != null) screenGlow.color = glowBaseColor;
    }

    /// <summary>Little square pixels that burst out and fade (pixel-world dust / sparks).</summary>
    public void Puff2D(Vector2 position, Color color, int count)
    {
        for (int i = 0; i < count; i++) StartCoroutine(PuffPixel(position, color));
    }

    IEnumerator PuffPixel(Vector2 position, Color color)
    {
        var go = new GameObject("PuffPixel");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = pixel; sr.color = color; sr.sortingOrder = 20;
        if (pixelSpriteMaterial != null) sr.sharedMaterial = pixelSpriteMaterial;
        float size = Random.Range(1, 3);                    // 1 or 2 game pixels
        go.transform.localScale = Vector3.one * size;
        Vector2 vel = Random.insideUnitCircle.normalized * Random.Range(1.5f, 4f) + Vector2.up * 1.5f;
        float life = Random.Range(0.35f, 0.6f);
        for (float t = 0f; t < life; t += Time.deltaTime)
        {
            position += vel * Time.deltaTime;
            vel += Vector2.down * 9f * Time.deltaTime;
            go.transform.position = new Vector3(Mathf.Round(position.x * 16f) / 16f, Mathf.Round(position.y * 16f) / 16f, 0f);
            sr.color = new Color(color.r, color.g, color.b, 1f - t / life);
            yield return null;
        }
        Destroy(go);
    }
}
