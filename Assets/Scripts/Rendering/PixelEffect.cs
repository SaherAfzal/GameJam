using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Attach to Main Camera.
// Assign a RawImage (full-screen Canvas) for the pixel render output.
// In pixel world: renders scene to a low-res RT, displays it via RawImage (Unity scales it up = pixelated).
// In real world: RawImage hidden, camera renders normally.
[RequireComponent(typeof(Camera))]
public class PixelEffect : MonoBehaviour
{
    [Header("Pixel Render")]
    public int pixelWidth = 320;
    public int pixelHeight = 180;
    public RawImage displayImage;      // Fullscreen RawImage on a Screen Space - Overlay canvas

    [Header("Glitch")]
    public Image glitchOverlay;        // A black Image used for the scanline flash
    public AnimationCurve glitchCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);

    private Camera _cam;
    private RenderTexture _pixelRT;

    void Awake()
    {
        _cam = GetComponent<Camera>();
        _pixelRT = new RenderTexture(pixelWidth, pixelHeight, 24);
        _pixelRT.filterMode = FilterMode.Point; // key: no smoothing = pixel-perfect

        if (displayImage)
        {
            displayImage.texture = _pixelRT;
            displayImage.gameObject.SetActive(false);
        }
    }

    void OnEnable()
    {
        WorldSwitchManager.Instance.OnWorldChanged += HandleWorldChanged;
        WorldSwitchManager.Instance.OnGlitchStart += StartGlitch;
        WorldSwitchManager.Instance.OnGlitchEnd += EndGlitch;
    }

    void OnDisable()
    {
        if (WorldSwitchManager.Instance)
        {
            WorldSwitchManager.Instance.OnWorldChanged -= HandleWorldChanged;
            WorldSwitchManager.Instance.OnGlitchStart -= StartGlitch;
            WorldSwitchManager.Instance.OnGlitchEnd -= EndGlitch;
        }
    }

    void HandleWorldChanged(World world)
    {
        bool isPixel = world == World.Pixel;
        _cam.targetTexture = isPixel ? _pixelRT : null;

        if (displayImage)
            displayImage.gameObject.SetActive(isPixel);
    }

    void StartGlitch()
    {
        StopAllCoroutines();
        StartCoroutine(GlitchCoroutine());
    }

    void EndGlitch() { /* coroutine handles full duration */ }

    IEnumerator GlitchCoroutine()
    {
        if (!glitchOverlay) yield break;

        float duration = WorldSwitchManager.Instance != null
            ? WorldSwitchManager.Instance.glitchDuration
            : 0.5f;

        float t = 0;
        Color c = glitchOverlay.color;
        glitchOverlay.gameObject.SetActive(true);

        while (t < duration)
        {
            t += Time.deltaTime;
            float alpha = glitchCurve.Evaluate(t / duration);
            glitchOverlay.color = new Color(c.r, c.g, c.b, alpha);
            yield return null;
        }

        glitchOverlay.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (_pixelRT) _pixelRT.Release();
    }
}
