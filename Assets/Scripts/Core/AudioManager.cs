using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// All sound in one place.
///
///   AudioManager.Play("jump");          // any script, any time (safe if there is no AudioManager)
///
/// MUSIC - the two worlds sound different:
///   Outside (3D room) : a dusty music-box waltz.
///   Inside the screen : the chiptune, full and crisp.
///   Popped out / Hub  : the chiptune keeps playing FROM THE CABINET - 3D positioned and
///                       muffled (low-pass), like a real arcade machine in an empty room.
///   Final zone        : the chiptune speeds up a little. Win: chiptune fades, waltz warms up.
/// </summary>
public class AudioManager : MonoBehaviour
{
    [System.Serializable]
    public class Sound
    {
        public string name;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.8f;
        [Range(0f, 0.3f)] public float pitchJitter = 0.06f;
    }

    public static AudioManager Instance { get; private set; }

    [Header("Volume (settings menu can change these)")]
    [Range(0f, 1f)] public float musicVolume = 1f;
    [Range(0f, 1f)] public float sfxVolume = 1f;

    [Header("Sound effects")]
    [SerializeField] private Sound[] sounds;

    [Header("Music")]
    [SerializeField] private AudioSource waltz;        // 2D, loops
    [SerializeField] private AudioSource chiptune;     // sits at the cabinet screen, loops
    [SerializeField] private AudioLowPassFilter chipMuffle;
    [SerializeField] private float waltzLevel = 0.45f;
    [SerializeField] private float chipInsideLevel = 0.55f;
    [SerializeField] private float chipOutsideLevel = 0.9f;
    [SerializeField] private float muffledCutoff = 1100f;

    private readonly Dictionary<string, Sound> lookup = new Dictionary<string, Sound>();
    private AudioSource sfx;
    private float inside;   // 0 = outside, 1 = inside (smoothed)

    void Awake()
    {
        Instance = this;
        foreach (Sound s in sounds) if (s.clip != null) lookup[s.name] = s;
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
    }

    /// <summary>Play a sound effect by name, e.g. AudioManager.Play("ticket").</summary>
    public static void Play(string name, float volumeScale = 1f)
    {
        if (Instance == null || !Instance.lookup.TryGetValue(name, out Sound s)) return;
        Instance.sfx.pitch = 1f + Random.Range(-s.pitchJitter, s.pitchJitter);
        Instance.sfx.PlayOneShot(s.clip, s.volume * volumeScale * Instance.sfxVolume);
    }

    void Update()
    {
        GameState gs = GameState.Instance;
        bool isInside = gs != null && (gs.Current == GameState.Mode.Inside || gs.Current == GameState.Mode.Mini);
        bool mini = gs != null && gs.Current == GameState.Mode.Mini;
        bool won = gs != null && gs.Current == GameState.Mode.Win;
        bool hurry = gs != null && gs.FinalZoneActive && !won;

        inside = Mathf.MoveTowards(inside, isInside ? 1f : 0f, Time.unscaledDeltaTime * 3f);

        // Chiptune: flat & clear inside, positioned & muffled outside.
        chiptune.spatialBlend = 1f - inside;
        chipMuffle.cutoffFrequency = Mathf.Lerp(muffledCutoff, 22000f, inside * inside);
        float chipTarget = won ? 0f : Mathf.Lerp(chipOutsideLevel, chipInsideLevel, inside);
        chiptune.volume = Mathf.MoveTowards(chiptune.volume, chipTarget * musicVolume, Time.unscaledDeltaTime);
        float pitch = mini ? 1.18f : (hurry ? 1.12f : 1f);   // mini-games get a peppier version of the tune
        chiptune.pitch = Mathf.MoveTowards(chiptune.pitch, pitch, Time.unscaledDeltaTime * 0.5f);

        // Waltz: the room's music. Silent inside the screen, warmer after the win.
        float waltzTarget = won ? waltzLevel * 1.4f : waltzLevel * (1f - inside);
        waltz.volume = Mathf.MoveTowards(waltz.volume, waltzTarget * musicVolume, Time.unscaledDeltaTime * 0.8f);
    }
}
