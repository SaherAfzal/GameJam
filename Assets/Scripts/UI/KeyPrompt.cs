using UnityEngine;

/// <summary>
/// A floating key icon like [E] or [Q] - used instead of text tutorials.
/// Pops in with a little overshoot, bobs gently, and (in 3D) always faces the camera.
///
/// Other scripts call SetVisible(true/false). Tick "Always Visible" for icons
/// that just float in the level (e.g. [SPACE] at the start of the pixel level).
/// </summary>
public class KeyPrompt : MonoBehaviour
{
    [SerializeField] private bool alwaysVisible = false;
    [SerializeField] private bool faceCamera = true;
    [SerializeField] private float bobHeight = 0.06f;
    [SerializeField] private float bobSpeed = 3f;
    [SerializeField] private float popSpeed = 6f;

    private Vector3 startLocalPos;
    private Vector3 fullScale;
    private Renderer rend;
    private bool visible;
    private float shown;    // 0 = hidden, 1 = fully shown

    void Awake()
    {
        startLocalPos = transform.localPosition;
        fullScale = transform.localScale;
        rend = GetComponent<Renderer>();
        visible = alwaysVisible;
        shown = alwaysVisible ? 1f : 0f;
        Apply();
    }

    public void SetVisible(bool v) => visible = v || alwaysVisible;

    void LateUpdate()
    {
        shown = Mathf.MoveTowards(shown, visible ? 1f : 0f, Time.unscaledDeltaTime * popSpeed);
        Apply();
    }

    void Apply()
    {
        if (rend != null) rend.enabled = shown > 0.001f;
        if (shown <= 0.001f) return;

        // Ease-out-back: grows a bit past full size, then settles.
        float k = shown - 1f;
        float ease = 1f + 2.70158f * k * k * k + 1.70158f * k * k;
        transform.localScale = fullScale * ease;

        float bob = Mathf.Sin(Time.unscaledTime * bobSpeed) * bobHeight;
        transform.localPosition = startLocalPos + Vector3.up * bob;

        if (faceCamera && Camera.main != null && Camera.main.enabled)
            transform.rotation = Camera.main.transform.rotation;
    }
}
