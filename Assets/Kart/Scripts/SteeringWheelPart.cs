using UnityEngine;

/// <summary>
/// Puzzle 2: hold E to turn the real steering wheel. The ramp before the gap tilts up as you turn
/// (proportional to how far the wheel has turned). Fully turned = the ramp locks in place.
/// </summary>
public class SteeringWheelPart : KartPart
{
    public Transform wheel;
    public float turnsNeeded = 1.5f;      // full turns of the wheel
    public float turnSpeed = 360f;        // degrees per second while holding E

    private float angle, tickTimer;
    private Quaternion baseRot;

    protected override void Start() { base.Start(); baseRot = wheel.localRotation; }

    protected override void Tick()
    {
        if (done || !Usable || !EHeld) return;
        angle += turnSpeed * Time.deltaTime;
        wheel.localRotation = baseRot * Quaternion.Euler(0f, 0f, -angle);
        float p = Mathf.Clamp01(angle / (turnsNeeded * 360f));
        KartPuzzleManager.Instance.SetRamp(p);

        tickTimer -= Time.deltaTime;
        if (tickTimer <= 0f) { tickTimer = 0.12f; AudioManager.Play("crank_tick", 0.6f); }

        if (p >= 1f)
        {
            done = true;
            AudioManager.Play("bridge");
            if (Juice.Instance != null) Juice.Instance.Feedback(Juice.Tier.Medium, wheel.position);
        }
    }
}
