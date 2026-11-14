using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The mood of the abandoned arcade.
///
/// While playing: the room is dark and foggy, broken lights and neon signs flicker.
/// On WIN (or when you call LightsUp()): lights switch on one by one, the dead
/// cabinet screens wake up, neon glows steady and the fog clears -
/// the arcade comes back to life.
///
/// Tip: right-click this component's header > "Test Lights Up" in Play mode to preview.
/// </summary>
public class ArcadeAmbience : MonoBehaviour
{
    [Header("Broken lights (always flicker until the win)")]
    [SerializeField] private Light[] flickerLights;
    [SerializeField] private Renderer[] flickerNeons;
    [SerializeField] private float flickerSpeed = 7f;

    [Header("OFF now - turned ON at the win")]
    [SerializeField] private Light[] winLights;
    [SerializeField] private Renderer[] winNeons;
    [SerializeField] private Renderer[] winScreens;
    [Tooltip("How much the dead neon still glows before the win (0 = fully off).")]
    [SerializeField] private float deadGlow = 0.02f;

    [SerializeField] private Color[] screenColors = { new Color(0.3f, 0.8f, 1f), new Color(1f, 0.4f, 0.8f), new Color(1f, 0.85f, 0.3f), new Color(0.4f, 1f, 0.6f) };

    [Header("Room mood")]
    [SerializeField] private Color darkAmbient = new Color(0.3f, 0.25f, 0.42f);
    [SerializeField] private Color litAmbient = new Color(0.55f, 0.45f, 0.6f);
    [SerializeField] private Color darkFog = new Color(0.1f, 0.08f, 0.16f);
    [SerializeField] private Color litFog = new Color(0.35f, 0.25f, 0.4f);
    [SerializeField] private float darkFogDensity = 0.03f;
    [SerializeField] private float litFogDensity = 0.012f;
    [SerializeField] private float lightsUpDuration = 3f;

    // Remember each light / neon's full brightness.
    private readonly Dictionary<Light, float> baseIntensity = new Dictionary<Light, float>();
    private readonly Dictionary<Renderer, Color> baseEmission = new Dictionary<Renderer, Color>();
    private bool isLit;

    void Start()
    {
        foreach (Light l in flickerLights) Remember(l);
        foreach (Light l in winLights) { Remember(l); l.intensity = 0f; }
        foreach (Renderer r in flickerNeons) Remember(r);
        foreach (Renderer r in winNeons) { Remember(r); SetGlow(r, deadGlow); }
        foreach (Renderer r in winScreens) SetEmission(r, Color.black);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        ApplyMood(0f);

        if (GameState.Instance != null) GameState.Instance.OnModeChanged += HandleModeChanged;
    }

    void OnDestroy()
    {
        if (GameState.Instance != null) GameState.Instance.OnModeChanged -= HandleModeChanged;
    }

    void HandleModeChanged(GameState.Mode oldMode, GameState.Mode newMode)
    {
        if (newMode == GameState.Mode.Win) LightsUp();
    }

    void Update()
    {
        if (isLit) return;

        // Each broken light gets its own random "buzz" pattern.
        for (int i = 0; i < flickerLights.Length; i++)
            flickerLights[i].intensity = baseIntensity[flickerLights[i]] * FlickerAmount(i);
        for (int i = 0; i < flickerNeons.Length; i++)
            SetGlow(flickerNeons[i], FlickerAmount(i + 50));
    }

    /// <summary>1 = fully on, ~0.1 = almost off. Mostly on, with sudden drop-outs.</summary>
    float FlickerAmount(int seed)
    {
        float n = Mathf.PerlinNoise(Time.time * flickerSpeed, seed * 13.7f);
        return n > 0.35f ? 1f : 0.1f;
    }

    // ------------------------------------------------------------ the win moment

    [ContextMenu("Test Lights Up")]
    public void LightsUp()
    {
        if (isLit) return;
        isLit = true;
        StartCoroutine(LightsUpRoutine());
    }

    IEnumerator LightsUpRoutine()
    {
        // Broken lights stop buzzing.
        foreach (Light l in flickerLights) l.intensity = baseIntensity[l];
        foreach (Renderer r in flickerNeons) SetGlow(r, 1f);

        // Switch things on one by one, each with a quick "ka-chunk" flicker.
        float step = lightsUpDuration / Mathf.Max(1, winLights.Length + winNeons.Length + winScreens.Length);
        StartCoroutine(FadeMood());

        foreach (Light l in winLights)
        {
            AudioManager.Play("crank_tick", 0.8f);   // the "ka-chunk" of a big switch
            yield return Blink(f => l.intensity = baseIntensity[l] * f);
            yield return new WaitForSeconds(step);
        }
        foreach (Renderer r in winNeons)
        {
            yield return Blink(f => SetGlow(r, f));
            yield return new WaitForSeconds(step);
        }
        for (int i = 0; i < winScreens.Length; i++)
        {
            Color c = screenColors[i % screenColors.Length] * 2f;
            Renderer r = winScreens[i];
            yield return Blink(f => SetEmission(r, c * f));
            yield return new WaitForSeconds(step);
        }
    }

    IEnumerator Blink(System.Action<float> set)
    {
        set(1f); yield return new WaitForSeconds(0.06f);
        set(0f); yield return new WaitForSeconds(0.08f);
        set(1f);
    }

    IEnumerator FadeMood()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / lightsUpDuration)
        {
            ApplyMood(t);
            yield return null;
        }
        ApplyMood(1f);
    }

    void ApplyMood(float t) // 0 = abandoned, 1 = alive
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(darkAmbient, litAmbient, t);
        RenderSettings.fogColor = Color.Lerp(darkFog, litFog, t);
        RenderSettings.fogDensity = Mathf.Lerp(darkFogDensity, litFogDensity, t);
    }

    // ------------------------------------------------------------ helpers

    void Remember(Light l) { if (l != null) baseIntensity[l] = l.intensity; }

    void Remember(Renderer r)
    {
        if (r == null) return;
        baseEmission[r] = r.material.GetColor("_EmissionColor");
    }

    void SetGlow(Renderer r, float amount)
    {
        if (r != null && baseEmission.TryGetValue(r, out Color c)) SetEmission(r, c * amount);
    }

    static void SetEmission(Renderer r, Color c)
    {
        if (r == null) return;
        r.material.EnableKeyword("_EMISSION");
        r.material.SetColor("_EmissionColor", c);
    }
}
