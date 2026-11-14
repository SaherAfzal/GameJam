using System.Collections;
using UnityEngine;

/// <summary>
/// The crank on the side of the cabinet.
///
/// Press E (popped out, standing next to it):
///   1. a little wind-up backwards (anticipation)
///   2. two full turns with a "tick" every quarter turn
///   3. the drawbridge INSIDE the game slams down (Animator bool "Lowered"),
///      the cabinet screen flashes, and the pixel camera looks at the bridge -
///      you watch it happen on the tiny screen from the real room.
/// </summary>
public class CrankPart : CabinetPart
{
    [Header("Crank")]
    [SerializeField] private Transform handlePivot;     // spins around its local X axis
    [SerializeField] private int turns = 2;
    [SerializeField] private float turnTime = 1.1f;

    [Header("What it does inside the game")]
    [SerializeField] private Animator drawbridge;
    [SerializeField] private string loweredBool = "Lowered";
    [SerializeField] private float bridgeSlamDelay = 0.45f;  // matches the "Lower" animation impact
    [SerializeField] private PixelCameraFollow pixelCamera;

    public bool HasCranked { get; private set; }

    private float angle;

    protected override IEnumerator Use()
    {
        // 1. Anticipation: pull back a little (ease in).
        float start = angle;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.12f)
        {
            SetAngle(start - 25f * EaseIn(t));
            yield return null;
        }

        // 2. Turn it! Tick every quarter turn.
        float from = angle;
        float to = start + 360f * turns;
        int lastQuarter = -1;
        for (float t = 0f; t < 1f; t += Time.deltaTime / turnTime)
        {
            SetAngle(Mathf.Lerp(from, to, EaseInOut(t)));
            int quarter = Mathf.FloorToInt((angle - from) / 90f);
            if (quarter != lastQuarter)
            {
                lastQuarter = quarter;
                if (Juice.Instance != null) Juice.Instance.Feedback(Juice.Tier.Small, handlePivot.position);
                AudioManager.Play("crank_tick");
            }
            yield return null;
        }
        SetAngle(to);

        // 3. The game world reacts.
        HasCranked = true;
        RaiseUsed();
        if (Juice.Instance != null)
        {
            Juice.Instance.Feedback(Juice.Tier.Medium, transform.position);
            Juice.Instance.FlashScreen(new Color(1f, 0.85f, 0.4f), 0.25f);
        }

        if (drawbridge != null && !drawbridge.GetBool(loweredBool))
        {
            drawbridge.SetBool(loweredBool, true);
            if (pixelCamera != null) pixelCamera.Focus(drawbridge.transform, 1.8f);
            if (GameState.Instance != null) GameState.Instance.Nudge(1.5f);
            yield return new WaitForSeconds(bridgeSlamDelay);
            AudioManager.Play("bridge");
            if (Juice.Instance != null)
                Juice.Instance.Feedback2D(Juice.Tier.Medium, drawbridge.transform.position + Vector3.left * 3f, new Color(0.79f, 0.54f, 0.29f));
        }
    }

    void SetAngle(float a)
    {
        angle = a;
        handlePivot.localRotation = Quaternion.Euler(a, 0f, 0f);
    }
}
