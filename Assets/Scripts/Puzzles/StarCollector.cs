using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// The Star at the end of the pixel level - and the big finale.
///
///  1. Kip touches it: freeze frame, the pixel Star spins and grows, the screen flashes.
///  2. Kip pops out of the cabinet automatically.
///  3. A REAL 3D Star bursts out of the cabinet screen and flies into the room,
///     trailing sparkles, then hovers.
///  4. GameState -> Win: the arcade's lights come back on (ArcadeAmbience), confetti,
///     fanfare, Tok says "New hero!".
///  5. The win screen slides in with time, tickets and rank.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class StarCollector : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private CabinetPortal portal;
    [SerializeField] private Transform cabinetScreen;
    [SerializeField] private Transform star3D;            // inactive at start
    [SerializeField] private Transform hoverPoint;
    [SerializeField] private CinemachineCamera winCamera;
    [SerializeField] private ParticleSystem[] confetti;
    [SerializeField] private WinScreen winScreen;
    [SerializeField] private Transform kip3D;

    [Header("Timing")]
    [SerializeField] private float flightTime = 1.6f;
    [SerializeField] private float winScreenDelay = 2.8f;

    private bool collected;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || other.GetComponent<PixelKipController>() == null) return;
        collected = true;
        GetComponent<Collider2D>().enabled = false;
        StartCoroutine(Finale());
    }

    IEnumerator Finale()
    {
        // 1. Inside the game: the Star reacts.
        AudioManager.Play("star");
        if (Juice.Instance != null) Juice.Instance.Feedback2D(Juice.Tier.Large, transform.position, new Color(1f, 0.83f, 0.31f));
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.7f)
        {
            transform.localScale = Vector3.one * (1f + 1.5f * t);
            transform.Rotate(0f, 0f, 720f * Time.unscaledDeltaTime);
            yield return null;
        }
        GetComponent<SpriteRenderer>().enabled = false;

        // 2. Pop out to the room.
        portal.ForcePopOut();
        yield return new WaitForSeconds(0.5f);
        if (winCamera != null) winCamera.Priority = 100;

        // 3. The real Star bursts out of the screen and flies into the room.
        star3D.gameObject.SetActive(true);
        Vector3 a = cabinetScreen.position + cabinetScreen.forward * -0.05f;
        Vector3 c = hoverPoint.position;
        Vector3 b = (a + c) / 2f + Vector3.up * 1.5f + Vector3.left * 1.2f;   // curve control point
        if (Juice.Instance != null) Juice.Instance.Feedback(Juice.Tier.Medium, a);
        AudioManager.Play("pop_out");

        for (float t = 0f; t < 1f; t += Time.deltaTime / flightTime)
        {
            float k = 1f - (1f - t) * (1f - t);                      // ease-out
            Vector3 p = (1 - k) * (1 - k) * a + 2 * (1 - k) * k * b + k * k * c; // smooth curve
            star3D.position = p;
            star3D.localScale = Vector3.one * Mathf.Min(1f, t * 3f) * 0.6f;
            star3D.Rotate(0f, 540f * Time.deltaTime, 0f, Space.World);
            yield return null;
        }

        // Hover for a moment.
        for (float t = 0f; t < 0.7f; t += Time.deltaTime)
        {
            star3D.position = c + Vector3.up * Mathf.Sin(t * 6f) * 0.06f;
            star3D.Rotate(0f, 360f * Time.deltaTime, 0f, Space.World);
            yield return null;
        }

        // 4. WIN! Lights, confetti, fanfare.
        if (kip3D != null) kip3D.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(c - kip3D.position, Vector3.up));
        GameState.Instance.SetMode(GameState.Mode.Win);
        AudioManager.Play("win");
        AudioManager.Play("lights_on", 0.7f);
        if (Juice.Instance != null) Juice.Instance.Feedback(Juice.Tier.Large, c);
        foreach (ParticleSystem p in confetti) if (p != null) p.Play();

        // Star pulses and keeps spinning above Kip.
        StartCoroutine(StarIdle(c));

        // 5. Results.
        yield return new WaitForSeconds(winScreenDelay);
        if (winScreen != null && TicketCounter.Instance != null)
            winScreen.Show(TicketCounter.Instance.RunTime, TicketCounter.Instance.Collected, TicketCounter.Instance.Total);
    }

    IEnumerator StarIdle(Vector3 center)
    {
        float t = 0f;
        while (true)
        {
            t += Time.deltaTime;
            star3D.position = center + Vector3.up * Mathf.Sin(t * 2f) * 0.08f;
            star3D.localScale = Vector3.one * 0.6f * (1f + 0.06f * Mathf.Sin(t * 5f));
            star3D.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            yield return null;
        }
    }
}
