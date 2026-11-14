using UnityEngine;

/// <summary>Puzzle 3: press E to flip the headlight switch. The kart gets headlights, the tunnel lights come on.</summary>
public class HeadlightSwitch : KartPart
{
    public Transform toggle;
    public Renderer lamp;
    public Material lampOn;

    protected override void Tick()
    {
        if (done || !Usable || !EPressed) return;
        done = true;
        toggle.localRotation = Quaternion.Euler(30f, 0f, 0f);
        if (lamp != null && lampOn != null) lamp.sharedMaterial = lampOn;
        AudioManager.Play("crank_tick"); AudioManager.Play("lights_on", 0.7f);
        if (Juice.Instance != null) Juice.Instance.Feedback(Juice.Tier.Small, toggle.position);
        KartPuzzleManager.Instance.TurnLightsOn();
    }
}
