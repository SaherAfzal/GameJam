using System.Collections;
using UnityEngine;

/// <summary>
/// Rival driver: steers toward a point a few metres ahead on the WaypointPath.
/// Rubber band: a bit faster when behind the player, a bit slower when far ahead, so races stay close.
/// AI karts don't need the ramp: at the pit they do a scripted hop across.
/// </summary>
public class KartAI : MonoBehaviour
{
    public KartController kart;
    public LapManager lap;
    public int myIndex;
    public int lookAhead = 7;
    [Range(0.8f, 1.1f)] public float skill = 0.95f;   // personal top-speed factor
    public float laneOffset;                           // metres right of the centre line

    private bool hopping;
    private float itemTimer;

    void Update()
    {
        if (lap == null || hopping || KartFreeze.Frozen) return;
        WaypointPath path = lap.path;
        int i = path.Closest(kart.sphere.position);
        Vector3 target = path.Point(i + lookAhead) + Vector3.Cross(Vector3.up, path.Forward(i + lookAhead)) * laneOffset;
        Vector3 local = kart.model.InverseTransformPoint(target);
        float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;

        kart.Steer = Mathf.Clamp(angle / 25f, -1f, 1f);
        kart.Throttle = kart.canDrive && lap.RaceRunning ? (Mathf.Abs(angle) > 50f ? 0.5f : 1f) : 0f;
        kart.DriftHeld = false;

        // Rubber band against the player (not in demo).
        float band = 0f;
        if (!lap.Demo) band = Mathf.Clamp((lap.Progress(0) - lap.Progress(myIndex)) / 40f, -0.12f, 0.15f);
        kart.speedMultiplier = skill + band;

        // Use an item a moment after picking it up.
        if (kart.hasItem) { itemTimer += Time.deltaTime; if (itemTimer > 1.5f) { kart.UseItem(); itemTimer = 0f; } }

        if (i >= lap.gapStart - 3 && i < lap.gapStart && kart.Speed > 3f) StartCoroutine(Hop(i));
    }

    /// <summary>Arc over the pit to the far side, then carry on.</summary>
    IEnumerator Hop(int from)
    {
        hopping = true;
        WaypointPath path = lap.path;
        int to = lap.gapEnd + 3;
        Vector3 a = kart.sphere.position, b = path.Point(to) + Vector3.up * 0.7f;
        float speed = Mathf.Max(kart.Speed, 12f), t = 0f, dur = Vector3.Distance(a, b) / speed;
        bool wasKinematic = kart.sphere.isKinematic;
        kart.sphere.isKinematic = true;
        while (t < 1f)
        {
            if (!KartFreeze.Frozen) t += Time.deltaTime / dur;
            Vector3 p = Vector3.Lerp(a, b, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 2.2f;
            kart.sphere.position = p; kart.sphere.transform.position = p;
            yield return null;
        }
        if (!KartFreeze.Frozen) { kart.sphere.isKinematic = false; kart.sphere.linearVelocity = path.Forward(to) * speed; }
        else kart.sphere.isKinematic = wasKinematic;
        hopping = false;
    }

    void OnDisable() { hopping = false; StopAllCoroutines(); if (kart != null && !KartFreeze.Frozen) kart.sphere.isKinematic = false; }
}
