using UnityEngine;

/// <summary>Puzzle 1: hold E to pull the real gear lever from P to D. Then the kart can drive.</summary>
public class GearLever : KartPart
{
    public Transform pivot;
    public float parkAngle = -25f, driveAngle = 25f;
    public float holdSeconds = 0.6f;

    private float t;

    protected override void Tick()
    {
        if (done) { t = 1f; }
        else if (Usable && EHeld) t += Time.deltaTime / holdSeconds;
        else t = Mathf.MoveTowards(t, 0f, Time.deltaTime * 3f);      // let go early: springs back to P

        t = Mathf.Clamp01(t);
        pivot.localRotation = Quaternion.Euler(Mathf.Lerp(parkAngle, driveAngle, t * t), 0f, 0f);

        if (!done && t >= 1f)
        {
            done = true;
            AudioManager.Play("thud"); AudioManager.Play("lever", 0.8f);
            if (Juice.Instance != null) Juice.Instance.Feedback(Juice.Tier.Small, pivot.position);
            KartPuzzleManager.Instance.GearDone();
        }
    }
}
