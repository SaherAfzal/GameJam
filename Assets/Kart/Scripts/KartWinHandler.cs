using System.Collections;
using UnityEngine;

/// <summary>
/// End of the race. Top 3 = WIN: "YOU WIN!", back to the room, and the dark cabinet powers up
/// (marquee glows, warm light, confetti, coin ting) - Tok: "Cabinet two awake!". +3 bonus tickets.
/// 4th = "TRY AGAIN" and a quick rematch.
/// </summary>
public class KartWinHandler : MonoBehaviour
{
    public LapManager lap;
    public KartHUD hud;
    public KartCabinetLink link;
    public Sprite youWin, tryAgain;
    [Header("Cabinet wake-up")]
    public Renderer marquee;
    public Light winLight, screenGlow;
    public ParticleSystem confetti;
    public int bonusTickets = 3;

    public bool CabinetAwake { get; private set; }

    public void OnPlayerFinished(int place)
    {
        StartCoroutine(place <= 3 ? Win() : Lose());
    }

    IEnumerator Win()
    {
        hud.Banner(youWin, 2.4f);
        AudioManager.Play("win");
        KartCamera.Shake(0.4f);
        yield return new WaitForSeconds(2.6f);
        link.EndSession();                       // back to the room, kart screen returns to demo
        yield return new WaitForSeconds(0.5f);

        // Wake up the cabinet.
        if (TicketCounter.Instance != null && !CabinetAwake) TicketCounter.Instance.AddBonus(bonusTickets);
        CabinetAwake = true;
        AudioManager.Play("lights_on"); AudioManager.Play("ticket");
        if (confetti != null) confetti.Play();
        if (Juice.Instance != null) Juice.Instance.Feedback(Juice.Tier.Large, marquee.transform.position);
        KartPuzzleManager.Instance.ShowAwake(4f);
        winLight.enabled = true;
        Material m = marquee.material;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
        {
            float k = t < 0.5f ? (Mathf.Sin(t * 60f) > 0f ? 1f : 0.2f) : 1f;   // flicker on
            m.SetColor("_BaseColor", Color.Lerp(new Color(0.35f, 0.35f, 0.35f), Color.white, t * k));
            m.SetColor("_EmissionColor", Color.white * 1.4f * t * k);
            winLight.intensity = 3f * t * k;
            yield return null;
        }
        m.SetColor("_BaseColor", Color.white); m.SetColor("_EmissionColor", Color.white * 1.4f);
        winLight.intensity = 3f; screenGlow.intensity = 1.6f;
    }

    IEnumerator Lose()
    {
        hud.Banner(tryAgain, 2f);
        AudioManager.Play("respawn");
        yield return new WaitForSeconds(2.4f);
        if (link.Active) lap.BeginPlayerRace();  // quick rematch (puzzles stay solved) - only if still playing
    }
}
