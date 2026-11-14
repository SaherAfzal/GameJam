using System.Collections;
using UnityEngine;

/// <summary>
/// Runs the TURBO TOKEN race: grid, 3-2-1-GO, laps, positions, checkpoints and respawn.
/// Progress = how far each kart has driven along the WaypointPath (0 at the start line).
/// Demo mode (nobody playing): all four karts are AI and race forever.
/// </summary>
public class LapManager : MonoBehaviour
{
    public WaypointPath path;
    public KartController[] karts;      // [0] = player
    public KartAI[] ai;                 // same order; ai[0] drives the player kart in demo mode
    public Transform[] gridSlots;
    public KartHUD hud;
    public KartWinHandler win;
    public int laps = 2;
    public int startIndex = 30;
    public int gapStart, gapEnd;        // path indices of the pit (no checkpoints there)
    public float fallY = -4f;

    public bool RaceRunning { get; private set; }
    public bool Demo { get; private set; } = true;
    public bool WaitingForGear { get; private set; }
    public int PlayerIndex => idx[0];
    public float Progress(int k) => progress[k];

    private int[] idx, safe;
    private bool[] done;
    private float[] progress;
    private bool playerFinished;
    private int finishedCount;

    void Start() { StartDemo(); }

    void Init()
    {
        int n = karts.Length;
        idx = new int[n]; safe = new int[n]; progress = new float[n]; done = new bool[n];
        for (int k = 0; k < n; k++)
        {
            karts[k].Place(gridSlots[k].position, gridSlots[k].forward);
            idx[k] = safe[k] = path.Closest(gridSlots[k].position);
            progress[k] = -Wrap(startIndex - idx[k]);
        }
        playerFinished = false; finishedCount = 0;
    }

    public void StartDemo()
    {
        StopAllCoroutines();
        Demo = true; WaitingForGear = false; Init();
        for (int k = 0; k < karts.Length; k++) { karts[k].isPlayer = false; ai[k].enabled = true; }
        SetDrive(true); RaceRunning = true;
        if (hud) hud.ShowRace(false);
    }

    /// <summary>Called when the player hops in for a fresh race.</summary>
    public void BeginPlayerRace()
    {
        StopAllCoroutines();
        Demo = false; RaceRunning = false; Init();
        karts[0].isPlayer = true; ai[0].enabled = false;
        SetDrive(false);
        if (hud) { hud.ShowRace(true); hud.SetLap(1, laps); }
        WaitingForGear = !KartPuzzleManager.Instance.GearInDrive;
        if (!WaitingForGear) StartCoroutine(Countdown());
    }

    /// <summary>Gear lever moved to D: start the countdown (once the player is back inside).</summary>
    public void GearReady()
    {
        if (!WaitingForGear) return;
        WaitingForGear = false;
        StartCoroutine(Countdown());
    }

    IEnumerator Countdown()
    {
        while (!KartCabinetLink.Instance.Inside) yield return null;
        yield return new WaitForSeconds(0.6f);
        for (int c = 3; c >= 0; c--)
        {
            hud.Countdown(c);
            AudioManager.Play(c == 0 ? "bell" : "tok", c == 0 ? 1f : 0.7f);
            if (c > 0) yield return new WaitForSeconds(0.8f);
        }
        RaceRunning = true; SetDrive(true);
    }

    void SetDrive(bool on) { foreach (var k in karts) k.canDrive = on; }

    int Wrap(int d) { int n = path.Count; d %= n; if (d < -n / 2) d += n; if (d > n / 2) d -= n; return d; }

    void Update()
    {
        if (KartFreeze.Frozen || idx == null) return;
        int n = path.Count;
        for (int k = 0; k < karts.Length; k++)
        {
            Vector3 p = karts[k].sphere.position;
            // Fell in the pit / off the world: back to the last safe checkpoint.
            if (p.y < path.transform.position.y + fallY) { Respawn(k); continue; }

            int best = idx[k]; float bestD = float.MaxValue;
            for (int o = -12; o <= 12; o++)
            {
                int i = ((idx[k] + o) % n + n) % n;
                float d = (path.Point(i) - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            progress[k] += Wrap(best - idx[k]);
            idx[k] = best;
            bool inGap = best >= gapStart - 8 && best <= gapEnd + 2;
            if (karts[k].Grounded && !karts[k].OnGrass && !inGap && bestD < 30f) safe[k] = best;

            if (!Demo && !playerFinished && k == 0 && progress[0] >= laps * n) PlayerFinish();
            else if (!Demo && k > 0 && !done[k] && progress[k] >= laps * n) { done[k] = true; finishedCount++; }   // AI keeps cruising
        }
        if (!Demo && hud && RaceRunning && !playerFinished)
        {
            int lap = Mathf.Clamp(Mathf.FloorToInt(progress[0] / n) + 1, 1, laps);
            hud.SetLap(lap, laps);
            hud.SetPosition(Place(0));
            hud.SetSpeed(Mathf.Abs(karts[0].Speed) * 3.6f);
            hud.SetItem(karts[0].hasItem);
        }
    }

    /// <summary>1 = first. Karts that already finished stay ahead.</summary>
    public int Place(int k)
    {
        int place = 1;
        for (int o = 0; o < karts.Length; o++)
            if (o != k && progress[o] > progress[k]) place++;
        return place;
    }

    void PlayerFinish()
    {
        playerFinished = true;
        karts[0].canDrive = false;
        int place = Mathf.Min(Place(0), finishedCount + 1);
        win.OnPlayerFinished(place);
    }

    public void Respawn(int k)
    {
        int i = safe[k];
        if (k == 0 && i > gapStart - 30 && i < gapStart) i = gapStart - 30;   // room to run up to the ramp
        karts[k].Place(path.Point(i), path.Forward(i));
        progress[k] += Wrap(i - idx[k]); idx[k] = i;
        if (k == 0 && !Demo) AudioManager.Play("respawn", 0.7f);
    }
}
