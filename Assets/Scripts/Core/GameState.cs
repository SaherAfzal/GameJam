using System;
using UnityEngine;

/// <summary>
/// The single "brain" that knows which world the player is in.
///
///   Hub (3D)  ->  Inside (2D)  ->  PoppedOut (3D, 2D frozen)  ->  Inside  ->  ...  ->  Win
///
/// It also owns the 2D physics clock. Unity normally steps 2D physics by itself;
/// we switch that off and step it manually, so the 2D world can be FROZEN while
/// the player is popped out (except in the final Castle zone).
///
/// Other scripts can:
///   - read  GameState.Instance.Current
///   - ask   GameState.Instance.Is2DRunning   (2D scripts check this before moving)
///   - listen to GameState.Instance.OnModeChanged
/// </summary>
public class GameState : MonoBehaviour
{
    public enum Mode { Hub, Inside, PoppedOut, Win, Mini }   // Mini = playing a side-cabinet game (main game paused)

    // Easy global access: GameState.Instance
    public static GameState Instance { get; private set; }

    [Tooltip("Which state the game starts in. Normally Hub.")]
    [SerializeField] private Mode startMode = Mode.Hub;

    [Tooltip("Turned on by the Castle zone. When true, the 2D game keeps running even while popped out.")]
    [SerializeField] private bool finalZoneActive = false;

    /// <summary>The current state.</summary>
    public Mode Current { get; private set; }

    /// <summary>True once the player reaches the Castle (final zone).</summary>
    public bool FinalZoneActive => finalZoneActive;

    /// <summary>
    /// Should the 2D game be moving right now?
    /// Inside = yes. Popped out = only in the final zone. Hub / Win = no.
    /// </summary>
    public bool Is2DRunning =>
        Current == Mode.Inside || (Current == Mode.PoppedOut && (finalZoneActive || nudgeTimer > 0f));

    // Seconds the 2D world is allowed to "wake up" while popped out (see Nudge).
    private float nudgeTimer;

    /// <summary>Fired whenever the state changes: (oldMode, newMode).</summary>
    public event Action<Mode, Mode> OnModeChanged;

    /// <summary>Fired when the final zone turns on or off.</summary>
    public event Action<bool> OnFinalZoneChanged;

    void Awake()
    {
        // Only one GameState may exist.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Take manual control of 2D physics (see FixedUpdate).
        Physics2D.simulationMode = SimulationMode2D.Script;

        Current = startMode;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            // Give 2D physics back to Unity so other scenes behave normally.
            Physics2D.simulationMode = SimulationMode2D.FixedUpdate;
        }
    }

    void Update()
    {
        if (nudgeTimer > 0f) nudgeTimer -= Time.deltaTime;
    }

    /// <summary>
    /// Let the frozen 2D world run for a few seconds while popped out, so the player
    /// can WATCH the result of using the crank / lever on the cabinet screen.
    /// </summary>
    public void Nudge(float seconds) => nudgeTimer = Mathf.Max(nudgeTimer, seconds);

    void FixedUpdate()
    {
        // Step the 2D world only when it is allowed to run.
        // (Inside FixedUpdate, Time.deltaTime equals the fixed timestep.)
        if (Is2DRunning)
        {
            Physics2D.Simulate(Time.deltaTime);
        }
    }

    /// <summary>Change state. Does nothing if we are already in that state.</summary>
    public void SetMode(Mode newMode)
    {
        if (newMode == Current) return;

        Mode oldMode = Current;
        Current = newMode;
        Debug.Log($"[GameState] {oldMode} -> {newMode}");
        OnModeChanged?.Invoke(oldMode, newMode);
    }

    /// <summary>Called by the Castle zone trigger (true) or on reset (false).</summary>
    public void SetFinalZone(bool active)
    {
        if (finalZoneActive == active) return;
        finalZoneActive = active;
        OnFinalZoneChanged?.Invoke(active);
    }
}
