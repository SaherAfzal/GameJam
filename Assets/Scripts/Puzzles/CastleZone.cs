using UnityEngine;

/// <summary>
/// Invisible trigger at the castle gate. When 2D Kip walks through it:
/// the final zone starts (the 2D game no longer freezes when you pop out)
/// and the glitch wave begins to rise.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class CastleZone : MonoBehaviour
{
    [SerializeField] private GlitchWave glitchWave;

    private bool triggered;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered || other.GetComponent<PixelKipController>() == null) return;
        triggered = true;

        if (GameState.Instance != null) GameState.Instance.SetFinalZone(true);
        if (glitchWave != null) glitchWave.Begin();
        if (Juice.Instance != null)
            Juice.Instance.Feedback2D(Juice.Tier.Medium, other.transform.position, new Color(1f, 0.31f, 0.85f));
    }
}
