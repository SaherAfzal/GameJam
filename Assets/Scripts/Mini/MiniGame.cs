using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Base class for the small arcade games in the other cabinets (PUNCH PALACE, ZOOM DASH, MEGA BLOX).
///
/// Every mini-game:
///  - draws into its OWN 320x180 pixel screen (RenderTexture) shown on its cabinet,
///  - plays itself in DEMO mode when nobody is playing (so the arcade feels alive),
///  - is controlled by the player only after MiniCabinet calls Play(),
///  - calls Finish(bonusTickets) when the round is over.
///
/// The mini-games use simple hand-written movement (no Rigidbody2D), so they never
/// interfere with the main game's frozen/unfrozen 2D physics.
/// </summary>
public abstract class MiniGame : MonoBehaviour
{
    [Header("Screen")]
    [SerializeField] protected Camera cam;
    [SerializeField] private Renderer cabinetScreen;
    [SerializeField] private float screenBrightness = 1.4f;

    [Header("Text overlays")]
    [SerializeField] protected SpriteRenderer banner;   // big centre text (ROUND 1, GOAL!...)
    [SerializeField] protected SpriteRenderer hint;     // bottom line (PRESS Q TO PLAY / [Q] EXIT)
    [SerializeField] private Sprite pressQ;
    [SerializeField] private Sprite qExit;
    [Tooltip("Controls card shown before the round. The round starts when the player presses SPACE.")]
    [SerializeField] private SpriteRenderer howToCard;

    /// <summary>Fired when a played round ends. The int is bonus tickets earned.</summary>
    public event Action<int> Finished;

    public Texture ScreenTexture => rt;
    public bool Playing { get; private set; }

    /// <summary>True while the how-to-play card is up. Games should not run gameplay then.</summary>
    protected bool WaitingToStart { get; private set; }

    private InputAction startKey;

    private RenderTexture rt;
    private Vector3 camHome;
    private float trauma;
    private Coroutine bannerRoutine;

    protected virtual void Start()
    {
        startKey = new InputAction("MiniStart", binding: "<Keyboard>/space");
        startKey.AddBinding("<Gamepad>/buttonSouth");
        startKey.Enable();
        if (howToCard != null) howToCard.enabled = false;
        rt = new RenderTexture(320, 180, 16) { filterMode = FilterMode.Point, name = name + "_Screen" };
        rt.Create();
        cam.targetTexture = rt;
        if (cabinetScreen != null)
        {
            Material m = cabinetScreen.material;
            m.SetTexture("_BaseMap", rt);
            m.SetColor("_BaseColor", Color.white * screenBrightness);
        }
        camHome = cam.transform.localPosition;
        if (banner != null) banner.enabled = false;
        SetHint(pressQ);
        ResetGame();
    }

    protected virtual void OnDestroy()
    {
        if (rt != null) rt.Release();
        startKey?.Dispose();
    }

    // ------------------------------------------------------------ called by MiniCabinet

    public void Play()
    {
        Playing = true;
        SetHint(qExit);
        ResetGame();
        // Show the controls first; the round starts on SPACE (see LateUpdate).
        WaitingToStart = howToCard != null;
        if (howToCard != null) howToCard.enabled = true;
        else OnPlayStart();
    }

    public void StopToDemo()
    {
        Playing = false;
        WaitingToStart = false;
        if (howToCard != null) howToCard.enabled = false;
        SetHint(pressQ);
        StopAllCoroutines();
        if (banner != null) banner.enabled = false;
        ResetGame();
    }

    // ------------------------------------------------------------ for the games

    /// <summary>Set everything back to the start (used for both demo and real play).</summary>
    protected abstract void ResetGame();

    /// <summary>Optional: intro banners etc. when a player starts.</summary>
    protected virtual void OnPlayStart() { }

    /// <summary>End of a round. In demo mode the game just starts over.</summary>
    protected void Finish(int bonusTickets)
    {
        if (!Playing) { StartCoroutine(RestartDemoSoon()); return; }
        Finished?.Invoke(bonusTickets);
    }

    IEnumerator RestartDemoSoon()
    {
        yield return new WaitForSeconds(1.5f);
        if (!Playing) ResetGame();
    }

    /// <summary>Only play sounds when the player is actually in this game.</summary>
    protected void Sound(string name, float volume = 1f)
    {
        if (Playing) AudioManager.Play(name, volume);
    }

    protected void Shake(float amount) => trauma = Mathf.Clamp01(trauma + amount);

    /// <summary>Pop a big text sprite in the middle of the screen for a while.</summary>
    protected void ShowBanner(Sprite s, float seconds)
    {
        if (banner == null) return;
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(BannerRoutine(s, seconds));
    }

    IEnumerator BannerRoutine(Sprite s, float seconds)
    {
        banner.sprite = s;
        banner.enabled = true;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.18f)
        {
            float k = t - 1f;
            banner.transform.localScale = Vector3.one * (1f + 2.70158f * k * k * k + 1.70158f * k * k);
            yield return null;
        }
        banner.transform.localScale = Vector3.one;
        yield return new WaitForSeconds(seconds);
        banner.enabled = false;
    }

    protected virtual void LateUpdate()
    {
        if (WaitingToStart && startKey.WasPressedThisFrame())
        {
            WaitingToStart = false;
            howToCard.enabled = false;
            AudioManager.Play("ticket");
            OnPlayStart();
        }

        // Pixel camera shake (summed sines, decays by itself).
        trauma = Mathf.Max(0f, trauma - Time.unscaledDeltaTime * 1.5f);
        float s = trauma * trauma * 0.35f;
        Vector3 offset = new Vector3(Mathf.Sin(Time.unscaledTime * 51f), Mathf.Sin(Time.unscaledTime * 43f), 0f) * s;
        Vector3 p = CameraTarget() + offset;
        cam.transform.localPosition = new Vector3(Mathf.Round(p.x * 16f) / 16f, Mathf.Round(p.y * 16f) / 16f, camHome.z);
    }

    /// <summary>Where the camera should look (local position). Override to follow something.</summary>
    protected virtual Vector3 CameraTarget() => camHome;

    void SetHint(Sprite s)
    {
        if (hint != null) { hint.sprite = s; hint.enabled = s != null; }
    }

    // ------------------------------------------------------------ helpers for building sprites at runtime

    protected SpriteRenderer MakeSprite(string n, Sprite s, Vector2 localPos, int order, Transform parent = null)
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent != null ? parent : transform, false);
        go.transform.localPosition = localPos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        sr.sortingOrder = order;
        if (banner != null) sr.sharedMaterial = banner.sharedMaterial;   // same unlit sprite material
        return sr;
    }

    protected static float Snap(float v) => Mathf.Round(v * 16f) / 16f;
}
