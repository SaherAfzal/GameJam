using UnityEngine;

/// <summary>
/// The 3 "stuck" moments of TURBO TOKEN and what Tok says about them.
///  1. START  - engine blocked until the real GEAR LEVER goes P -> D.
///  2. TUNNEL - pitch black (kart crawls) until the HEADLIGHT SWITCH is flipped.
///  3. GAP    - the ramp lies flat until the real STEERING WHEEL is turned.
/// Solved puzzles stay solved (a rematch is just a race).
/// </summary>
public class KartPuzzleManager : MonoBehaviour
{
    public static KartPuzzleManager Instance { get; private set; }

    public LapManager lap;
    public KartHUD hud;
    public GearLever gear;
    public SteeringWheelPart wheel;
    public HeadlightSwitch lightSwitch;

    [Header("Kart world")]
    public Transform rampPivot;
    public float rampUpAngle = -17f;
    public Light[] tunnelLights;
    public Renderer[] tunnelBulbs;
    public Material bulbOn;
    public Light[] headlights;
    public int tunnelStart, tunnelEnd;
    public float darkSpeedCap = 6f;

    [Header("Tok")]
    public SpriteRenderer roomBubble;     // above the kart cabinet (seen when popped out)
    public Sprite stuck, hopIn, needWheel, needLight, awake;

    [Header("State")]
    public bool GearInDrive;
    public bool LightsOn;
    [Range(0f, 1f)] public float RampProgress;

    private Quaternion rampBase;
    private float awakeTimer;

    void Awake() { Instance = this; rampBase = rampPivot.localRotation; }

    public void GearDone() { GearInDrive = true; lap.GearReady(); }

    public void SetRamp(float p)
    {
        RampProgress = Mathf.Max(RampProgress, p);
        rampPivot.localRotation = rampBase * Quaternion.Euler(rampUpAngle * RampProgress, 0f, 0f);
    }

    public void TurnLightsOn()
    {
        LightsOn = true;
        foreach (var l in tunnelLights) l.enabled = true;
        foreach (var l in headlights) l.enabled = true;
        foreach (var b in tunnelBulbs) b.sharedMaterial = bulbOn;
    }

    public void ShowAwake(float seconds) => awakeTimer = seconds;

    void Update()
    {
        var link = KartCabinetLink.Instance;
        bool racing = link != null && link.Active && !lap.Demo;
        int i = lap.PlayerIndex;

        bool needGear = racing && !GearInDrive;
        bool nearTunnel = i >= tunnelStart - 30 && i <= tunnelEnd;
        bool nearGap = i >= lap.gapStart - 35 && i <= lap.gapStart + 2;
        bool needL = racing && GearInDrive && !LightsOn && nearTunnel;
        bool needW = racing && GearInDrive && RampProgress < 1f && nearGap;

        gear.isObjective = needGear;
        lightSwitch.isObjective = needL;
        wheel.isObjective = needW;

        // Dark tunnel: the player can only crawl without headlights.
        lap.karts[0].speedCap = racing && !LightsOn && i >= tunnelStart - 2 && i <= tunnelEnd ? darkSpeedCap : 999f;

        // What Tok says - on the kart screen while inside, above the cabinet while popped out.
        Sprite line = needGear ? stuck : needL ? needLight : needW ? needWheel : null;
        hud.SetTok(racing && link.Inside ? line : null);

        Sprite room = null;
        if (awakeTimer > 0f) { awakeTimer -= Time.deltaTime; room = awake; }
        else if (racing && link.PoppedOut) room = needGear ? null : needL ? needLight : needW ? needWheel : hopIn;
        if (needGear && link != null && link.PoppedOut && gear.done) room = hopIn;
        if (roomBubble.sprite != room) { roomBubble.sprite = room; if (room != null) AudioManager.Play("tok", 0.6f); }
        roomBubble.enabled = room != null;
        if (room != null) roomBubble.transform.rotation = Camera.main != null ? Camera.main.transform.rotation : roomBubble.transform.rotation;
    }
}
