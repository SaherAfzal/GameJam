using UnityEngine;

/// <summary>
/// Drift + spark boost. Hold Space while steering: the kart hops and slides.
/// Keep drifting for chargeTime seconds -> sparks turn BLUE. Let go -> short speed boost.
/// </summary>
public class KartDrift : MonoBehaviour
{
    public float chargeTime = 1.2f;
    public float boostSeconds = 0.9f;
    public float minSpeed = 7f;
    public float hopHeight = 0.35f;

    [Header("Effects")]
    public ParticleSystem sparksL, sparksR, smoke;
    public AudioSource screech;
    public Color chargingColor = new Color(1f, 0.7f, 0.28f);
    public Color readyColor = new Color(0.35f, 0.75f, 1f);

    public bool Drifting { get; private set; }
    public bool Charged => Drifting && charge >= chargeTime;
    public float HopOffset { get; private set; }

    private int dir;
    private float charge, hopT = 1f;
    private bool wasHeld;

    /// <summary>While drifting the kart always turns into the drift; A/D only widen or tighten it.</summary>
    public float DriftSteer(float steer) => dir * Mathf.Lerp(0.45f, 1.15f, (steer * dir + 1f) * 0.5f);

    public void Tick(KartController k, float dt)
    {
        bool held = k.DriftHeld && k.canDrive;
        if (held && !wasHeld && Mathf.Abs(k.Steer) > 0.3f && k.Grounded && k.Speed > minSpeed)
        {
            Drifting = true; dir = k.Steer > 0f ? 1 : -1; charge = 0f; hopT = 0f;
            if (k.isPlayer) AudioManager.Play("jump", 0.5f);
        }
        if (Drifting && (!held || k.Speed < minSpeed * 0.7f))
        {
            if (charge >= chargeTime)
            {
                k.Boost(boostSeconds);
                if (k.isPlayer) AudioManager.Play("whoosh");
            }
            Drifting = false;
        }
        wasHeld = held;
        if (Drifting) charge += dt;

        // Little hop at the start of a drift.
        hopT = Mathf.Min(1f, hopT + dt / 0.25f);
        HopOffset = Mathf.Sin(hopT * Mathf.PI) * hopHeight;

        // Sparks (orange while charging, blue when ready) and tyre smoke.
        Emit(sparksL, Drifting, Charged); Emit(sparksR, Drifting, Charged);
        if (smoke != null) { var e = smoke.emission; e.enabled = Drifting || (k.Boosting && k.Grounded); }
        if (screech != null)
        {
            float target = Drifting ? KartCabinetLink.EngineVolume() * 0.5f : 0f;
            screech.volume = Mathf.MoveTowards(screech.volume, target, dt * 4f);
            if (screech.volume > 0.01f && !screech.isPlaying) screech.Play();
            if (screech.volume <= 0.01f && screech.isPlaying) screech.Stop();
        }
    }

    void Emit(ParticleSystem p, bool on, bool charged)
    {
        if (p == null) return;
        var e = p.emission; e.enabled = on && charge > 0.25f;
        var m = p.main; m.startColor = charged ? readyColor : chargingColor;
        e.rateOverTime = charged ? 60f : 25f;
    }
}
