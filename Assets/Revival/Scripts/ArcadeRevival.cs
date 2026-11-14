using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>
/// POP 90 - the arcade comes back to life, one game at a time.
///
/// Every game you complete (the hero cabinet, PUNCH PALACE, ZOOM DASH, MEGA BLOX,
/// TURBO TOKEN) lights its icon on the wake-up board, puts a spotlight on its cabinet
/// and switches on one more "stage" of neon + lights. The room gets brighter and the
/// fog thins each time. When all 5 are done: every light and screen comes on, the
/// sheets come off, the cobwebs and litter vanish and the CLOSED sign flips to OPEN.
///
/// New script - it only LISTENS to the existing games (MiniGame.Finished,
/// KartWinHandler.CabinetAwake, GameState Win). It never changes how they play.
/// Built by the menu "POP OUT/Revival/Build Arcade Revival".
/// Test in Play mode: right-click this component > "Test: complete next game".
/// </summary>
public class ArcadeRevival : MonoBehaviour
{
    [Serializable] public class Stage
    {
        public Light[] lights;
        public Renderer[] neons;
    }

    [Serializable] public class GameSlot
    {
        public string label;
        [Tooltip("Leave empty for the hero cabinet (counts on GameState Win) or the kart.")]
        public MiniGame mini;
        public KartWinHandler kart;
        public bool isHero;
        public Renderer icon;
        public Light accent;
    }

    [Header("Existing room mood (only read / called)")]
    public ArcadeAmbience ambience;
    [Tooltip("ON: the hero win no longer lights the WHOLE room at once - it counts as 1 of 5 like the others. The full lights-up plays after all 5.")]
    public bool holdFullLightsUntilAllDone = true;

    [Header("Games (one per stage)")]
    public GameSlot[] games;
    [Header("Stage N switches on after the N-th completed game")]
    public Stage[] stages;

    [Header("Finale")]
    public GameObject[] showAtEnd;
    public GameObject[] hideAtEnd;
    public Renderer[] endScreens;
    public Color[] screenColors = { new Color(0.3f, 0.8f, 1f), new Color(1f, 0.4f, 0.8f), new Color(1f, 0.85f, 0.3f), new Color(0.4f, 1f, 0.6f) };

    [Header("Room mood at the very end")]
    public Color endAmbient = new Color(0.95f, 0.82f, 1f);
    public Color endFog = new Color(0.42f, 0.3f, 0.48f);
    public float endFogDensity = 0.005f;
    [Tooltip("Wait this long after Kip is back in the room before the reveal.")]
    public float revealDelay = 0.9f;

    // ------------------------------------------------------------------ state
    bool[] done;
    readonly Queue<int> pending = new Queue<int>();
    int stagesLit;
    bool revealing, finished;
    float level, targetLevel;
    Color startAmbient, startFog;
    float startDensity;
    bool moodCaptured;
    readonly Dictionary<Light, float> lightFull = new Dictionary<Light, float>();
    readonly Dictionary<Renderer, Color> neonFull = new Dictionary<Renderer, Color>();
    readonly List<Renderer> allNeons = new List<Renderer>();
    const float OffGlow = 0.035f;

    public int CompletedCount { get { return stagesLit; } }

    void Awake()
    {
        done = new bool[games.Length];
        foreach (Stage s in stages)
        {
            foreach (Light l in s.lights) if (l) { lightFull[l] = l.intensity; l.intensity = 0f; }
            foreach (Renderer r in s.neons) if (r) { Remember(r); SetNeon(r, OffGlow); allNeons.Add(r); }
        }
        foreach (GameSlot g in games)
        {
            if (g.icon) { Remember(g.icon); g.icon.enabled = false; }
            if (g.accent) { lightFull[g.accent] = g.accent.intensity; g.accent.intensity = 0f; }
        }
        foreach (GameObject go in showAtEnd) if (go) go.SetActive(false);
    }

    IEnumerator Start()
    {
        for (int i = 0; i < games.Length; i++)
        {
            int idx = i;
            if (games[i].mini != null) games[i].mini.Finished += bonus => MarkDone(idx);
        }
        if (GameState.Instance != null) GameState.Instance.OnModeChanged += HandleMode;

        // Let ArcadeAmbience.Start run first (it sets the dark mood and subscribes).
        yield return null;
        startAmbient = RenderSettings.ambientLight;
        startFog = RenderSettings.fogColor;
        startDensity = RenderSettings.fogDensity;
        moodCaptured = true;

        if (holdFullLightsUntilAllDone && ambience != null && GameState.Instance != null)
            DetachAmbienceWinHook();
    }

    void OnDestroy()
    {
        if (GameState.Instance != null) GameState.Instance.OnModeChanged -= HandleMode;
    }

    /// <summary>Stops ArcadeAmbience from lighting everything on the hero win (runtime only, no code edited).</summary>
    void DetachAmbienceWinHook()
    {
        MethodInfo mi = typeof(ArcadeAmbience).GetMethod("HandleModeChanged", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        EventInfo ev = typeof(GameState).GetEvent("OnModeChanged");
        if (mi == null || ev == null) return;
        Delegate d = Delegate.CreateDelegate(ev.EventHandlerType, ambience, mi, false);
        if (d != null) ev.RemoveEventHandler(GameState.Instance, d);
    }

    void HandleMode(GameState.Mode oldMode, GameState.Mode newMode)
    {
        if (newMode != GameState.Mode.Win) return;
        for (int i = 0; i < games.Length; i++) if (games[i].isHero) MarkDone(i);
    }

    void MarkDone(int i)
    {
        if (done == null || i < 0 || i >= done.Length || done[i]) return;
        done[i] = true;
        pending.Enqueue(i);
    }

    [ContextMenu("Test: complete next game")]
    public void TestCompleteNext()
    {
        for (int i = 0; i < games.Length; i++) if (!done[i]) { MarkDone(i); return; }
    }

    static bool InRoom()
    {
        if (GameState.Instance == null) return true;
        GameState.Mode m = GameState.Instance.Current;
        return m == GameState.Mode.Hub || m == GameState.Mode.Win;
    }

    void Update()
    {
        for (int i = 0; i < games.Length; i++)
            if (!done[i] && games[i].kart != null && games[i].kart.CabinetAwake) MarkDone(i);

        if (!revealing && pending.Count > 0 && InRoom())
            StartCoroutine(Reveal(pending.Dequeue()));

        level = Mathf.MoveTowards(level, targetLevel, Time.deltaTime * 0.4f);

        if (finished)
        {
            // The revived arcade hums: neon breathes gently.
            for (int i = 0; i < allNeons.Count; i++)
                SetNeon(allNeons[i], 0.85f + 0.15f * Mathf.Sin(Time.time * 2.2f + i * 0.9f));
        }
    }

    void LateUpdate()
    {
        if (!moodCaptured || level <= 0f) return;
        // Runs after ArcadeAmbience, so the room follows the revival level.
        float t = Mathf.SmoothStep(0f, 1f, level);
        RenderSettings.ambientLight = Color.Lerp(startAmbient, endAmbient, t);
        RenderSettings.fogColor = Color.Lerp(startFog, endFog, t);
        RenderSettings.fogDensity = Mathf.Lerp(startDensity, endFogDensity, t);
    }

    // ------------------------------------------------------------------ reveal
    IEnumerator Reveal(int gameIndex)
    {
        revealing = true;
        yield return new WaitForSeconds(revealDelay);
        while (!InRoom()) yield return null;

        GameSlot g = games[gameIndex];
        AudioManager.Play("star", 0.9f);
        if (g.icon) yield return Blink(f => g.icon.enabled = f > 0.5f);
        if (g.accent) { Light a = g.accent; yield return Blink(f => a.intensity = lightFull[a] * f); }

        int s = stagesLit;
        stagesLit++;
        targetLevel = stagesLit / (float)Mathf.Max(1, games.Length);

        if (s < stages.Length)
        {
            AudioManager.Play("lights_on", 0.8f);
            foreach (Light l in stages[s].lights)
            {
                if (!l) continue;
                Light lt = l;
                yield return Blink(f => lt.intensity = lightFull[lt] * f);
            }
            foreach (Renderer r in stages[s].neons)
            {
                if (!r) continue;
                Renderer rr = r;
                yield return Blink(f => SetNeon(rr, Mathf.Max(OffGlow, f)));
            }
        }

        if (stagesLit >= games.Length) yield return Finale();
        revealing = false;
    }

    IEnumerator Finale()
    {
        yield return new WaitForSeconds(0.6f);
        AudioManager.Play("win", 0.9f);
        if (ambience != null) ambience.LightsUp();   // the original "lights up" moment

        foreach (GameObject go in hideAtEnd) if (go) go.SetActive(false);
        foreach (GameObject go in showAtEnd)
        {
            if (!go) continue;
            GameObject o = go;
            yield return Blink(f => o.SetActive(f > 0.5f));
        }
        for (int i = 0; i < endScreens.Length; i++)
        {
            if (!endScreens[i]) continue;
            Renderer r = endScreens[i];
            Color c = screenColors[i % screenColors.Length] * 2f;
            yield return Blink(f => SetScreen(r, c * f));
        }
        finished = true;
    }

    static IEnumerator Blink(Action<float> set)
    {
        set(1f); yield return new WaitForSeconds(0.06f);
        set(0f); yield return new WaitForSeconds(0.09f);
        set(1f); yield return new WaitForSeconds(0.05f);
        set(0.3f); yield return new WaitForSeconds(0.05f);
        set(1f); yield return new WaitForSeconds(0.12f);
    }

    // ------------------------------------------------------------------ helpers
    void Remember(Renderer r)
    {
        if (neonFull.ContainsKey(r)) return;
        Material m = r.material;
        neonFull[r] = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
    }

    void SetNeon(Renderer r, float amount)
    {
        Color full;
        if (!neonFull.TryGetValue(r, out full)) return;
        Color c = full * amount; c.a = full.a;
        r.material.SetColor("_BaseColor", c);
    }

    static void SetScreen(Renderer r, Color c)
    {
        Material m = r.material;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.Lerp(Color.black, c, 0.5f));
        if (m.HasProperty("_EmissionColor")) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c); }
    }
}
