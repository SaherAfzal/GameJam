using System.Collections;
using UnityEngine;

/// <summary>
/// The castle door in front of the Star. It has two lamps above it:
/// one lights up when you turn the CRANK, one when you pull the TILT lever
/// (only counts in the final zone). Light both within the time window and
/// the door rumbles open. Wait too long and the first lamp blinks... and goes out.
/// </summary>
public class FinalDoor : MonoBehaviour
{
    [Header("Parts on the real cabinet")]
    [SerializeField] private CrankPart crank;
    [SerializeField] private TiltPart tilt;

    [Header("Lamps above the door")]
    [SerializeField] private SpriteRenderer crankLamp;
    [SerializeField] private SpriteRenderer tiltLamp;
    [SerializeField] private Sprite crankOff, crankOn, tiltOff, tiltOn;

    [Header("Rules")]
    [Tooltip("Seconds you have to do the second part after the first.")]
    [SerializeField] private float window = 12f;

    [Header("Opening")]
    [SerializeField] private float openHeight = 3.2f;
    [SerializeField] private float openTime = 1.1f;
    [SerializeField] private PixelCameraFollow pixelCamera;
    [Tooltip("A child object at the middle of the door (the tilemap's own position is at 0,0).")]
    [SerializeField] private Transform doorCenter;

    private bool crankDone, tiltDone, isOpen;
    private float timer;

    void OnEnable()
    {
        if (crank != null) crank.OnUsed += HandleCrank;
        if (tilt != null) tilt.OnUsed += HandleTilt;
    }

    void OnDisable()
    {
        if (crank != null) crank.OnUsed -= HandleCrank;
        if (tilt != null) tilt.OnUsed -= HandleTilt;
    }

    bool FinalZone => GameState.Instance != null && GameState.Instance.FinalZoneActive;

    void HandleCrank()
    {
        if (!FinalZone || isOpen) return;
        crankDone = true;
        LampOn(crankLamp, crankOn);
        Check();
    }

    void HandleTilt()
    {
        if (!FinalZone || isOpen) return;
        tiltDone = true;
        LampOn(tiltLamp, tiltOn);
        Check();
    }

    public bool IsOpen => isOpen;

    /// <summary>Open the door right now (used by the presenter shortcut F1).</summary>
    public void ForceOpen()
    {
        if (!isOpen) StartCoroutine(Open());
    }

    void Check()
    {
        if (crankDone && tiltDone) { StartCoroutine(Open()); return; }
        timer = window;   // first lamp lit: the clock starts
    }

    void Update()
    {
        if (isOpen || (!crankDone && !tiltDone)) return;

        timer -= Time.deltaTime;
        // Last 3 seconds: the lit lamp blinks faster and faster.
        if (timer < 3f)
        {
            bool blinkOn = Mathf.Sin(Time.time * Mathf.Lerp(30f, 8f, timer / 3f)) > 0f;
            if (crankDone) crankLamp.sprite = blinkOn ? crankOn : crankOff;
            if (tiltDone) tiltLamp.sprite = blinkOn ? tiltOn : tiltOff;
        }
        if (timer <= 0f)
        {
            crankDone = tiltDone = false;
            crankLamp.sprite = crankOff;
            tiltLamp.sprite = tiltOff;
        }
    }

    void LampOn(SpriteRenderer lamp, Sprite on)
    {
        lamp.sprite = on;
        StartCoroutine(Pop(lamp.transform));
        AudioManager.Play("ticket");
        if (Juice.Instance != null) Juice.Instance.Puff2D(lamp.transform.position, new Color(1f, 0.83f, 0.31f), 8);
    }

    IEnumerator Pop(Transform t)
    {
        for (float e = 0f; e < 1f; e += Time.deltaTime / 0.2f)
        {
            float k = e - 1f;
            float ease = 1f + 2.70158f * k * k * k + 1.70158f * k * k;
            t.localScale = Vector3.LerpUnclamped(Vector3.one * 1.6f, Vector3.one, ease);
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    IEnumerator Open()
    {
        isOpen = true;
        crankLamp.sprite = crankOn; tiltLamp.sprite = tiltOn;
        if (pixelCamera != null) pixelCamera.Focus(doorCenter, openTime + 1.5f);
        if (GameState.Instance != null) GameState.Instance.Nudge(openTime + 1f);

        yield return new WaitForSeconds(0.25f);
        AudioManager.Play("door");
        Vector3 start = transform.position;
        Vector3 end = start + Vector3.up * openHeight;
        for (float t = 0f; t < 1f; t += Time.deltaTime / openTime)
        {
            // Ease-in-out with a rumble while it grinds upward.
            float k = t * t * (3f - 2f * t);
            transform.position = Vector3.Lerp(start, end, k) + (Vector3)(Random.insideUnitCircle * 0.04f);
            if (pixelCamera != null) pixelCamera.AddTrauma(0.05f);
            yield return null;
        }
        transform.position = end;
        if (Juice.Instance != null)
            Juice.Instance.Feedback2D(Juice.Tier.Large, doorCenter.position + Vector3.down * 1.5f, new Color(0.63f, 0.39f, 0.18f));
    }
}
