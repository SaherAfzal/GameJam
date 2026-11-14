using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Arcade sphere kart: an invisible Rigidbody ball rolls on the track, the kart model follows it.
/// Inputs (Throttle, Steer, DriftHeld) come from the keyboard (player) or from KartAI.
/// W/S throttle-brake, A/D steer, Space drift (KartDrift), E use the item.
/// </summary>
public class KartController : MonoBehaviour
{
    [Header("Parts")]
    public Rigidbody sphere;
    public Transform model;
    public KartDrift drift;
    public AudioSource engine;

    [Header("Driving")]
    public float acceleration = 30f;
    public float maxSpeed = 22f;
    public float reverseSpeed = 7f;
    public float steerRate = 115f;            // degrees per second at full lock
    public float grip = 7f;                   // how fast sideways sliding is removed
    public float grassSpeedFactor = 0.5f;     // off-road top speed
    public float boostSpeedFactor = 1.45f;
    public float boostAccel = 45f;

    [Header("State (read only)")]
    public bool isPlayer;
    public bool canDrive;                     // set by LapManager / puzzles
    public float speedMultiplier = 1f;        // AI rubber band
    public float speedCap = 999f;             // e.g. dark tunnel
    public bool hasItem;

    [HideInInspector] public float Throttle, Steer;
    [HideInInspector] public bool DriftHeld;
    public float Speed { get; private set; }          // forward speed, m/s
    public bool Boosting => boostTimer > 0f;
    public bool Grounded { get; private set; }
    public bool OnGrass { get; private set; }
    public event System.Action Bumped;

    private float yaw, boostTimer, lean;
    private Vector3 savedVel;
    private const float Radius = 0.6f;

    void OnEnable() { KartFreeze.Changed += OnFreeze; yaw = model.eulerAngles.y; }
    void OnDisable() => KartFreeze.Changed -= OnFreeze;

    void OnFreeze(bool f)
    {
        if (f) { savedVel = sphere.linearVelocity; sphere.isKinematic = true; }
        else { sphere.isKinematic = false; sphere.linearVelocity = savedVel; }
    }

    void Update()
    {
        if (KartFreeze.Frozen) return;
        if (isPlayer && canDrive && Keyboard.current != null)
        {
            var k = Keyboard.current;
            Throttle = (k.wKey.isPressed ? 1f : 0f) - (k.sKey.isPressed ? 1f : 0f);
            Steer = (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f);
            DriftHeld = k.spaceKey.isPressed;
            if (k.eKey.wasPressedThisFrame) UseItem();
        }
        else if (!canDrive) { Throttle = 0f; DriftHeld = false; }

        boostTimer -= Time.deltaTime;
        if (drift != null) drift.Tick(this, Time.deltaTime);

        // Model follows the ball; leans into turns; hops when a drift starts.
        float hop = drift != null ? drift.HopOffset : 0f;
        lean = Mathf.Lerp(lean, -Steer * Mathf.Clamp01(Speed / maxSpeed) * 8f, Time.deltaTime * 6f);
        model.position = sphere.position + Vector3.down * Radius + Vector3.up * hop;
        model.rotation = Quaternion.Euler(0f, yaw, lean);

        if (engine != null)
        {
            engine.pitch = 0.75f + Mathf.Abs(Speed) / maxSpeed * 1.1f + (Boosting ? 0.25f : 0f);
            engine.volume = KartCabinetLink.EngineVolume() * (0.35f + 0.25f * Mathf.Abs(Throttle));
        }
    }

    void FixedUpdate()
    {
        if (KartFreeze.Frozen || sphere.isKinematic) return;
        float dt = Time.fixedDeltaTime;
        float before = Speed;
        Grounded = Physics.Raycast(sphere.position, Vector3.down, out RaycastHit hit, Radius + 0.35f, 1 << gameObject.layer, QueryTriggerInteraction.Ignore);
        OnGrass = Grounded && hit.collider.name.StartsWith("Ground");

        Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        Vector3 v = sphere.linearVelocity;
        Speed = Vector3.Dot(v, fwd);
        if (before - Speed > 5f) Bumped?.Invoke();      // sudden stop = hit a wall

        float steer = drift != null && drift.Drifting ? drift.DriftSteer(Steer) : Steer;
        float turn = Mathf.Clamp01(Mathf.Abs(Speed) / 6f) * Mathf.Sign(Speed);
        yaw += steer * steerRate * turn * dt;

        if (!Grounded) return;
        float top = Mathf.Min(maxSpeed * speedMultiplier * (OnGrass ? grassSpeedFactor : 1f) * (Boosting ? boostSpeedFactor : 1f), speedCap);
        Vector3 force = Vector3.zero;
        if (Throttle > 0f && Speed < top) force += fwd * acceleration * Throttle;
        else if (Throttle < 0f) force += fwd * (Speed > 0.5f ? acceleration * 1.6f * Throttle : (Speed > -reverseSpeed ? acceleration * 0.6f * Throttle : 0f));
        if (Boosting && Speed < top) force += fwd * boostAccel;
        sphere.AddForce(force, ForceMode.Acceleration);

        // Remove sideways slide (less while drifting), cap speed, roll to a stop without throttle.
        Vector3 side = v - fwd * Speed; side.y = 0f;
        float g = grip * (drift != null && drift.Drifting ? 0.35f : 1f);
        Vector3 nv = v - side * Mathf.Clamp01(g * dt);
        if (Speed > top) nv -= fwd * (Speed - top) * Mathf.Clamp01(3f * dt);
        if (Mathf.Abs(Throttle) < 0.1f) nv -= fwd * Speed * Mathf.Clamp01(0.9f * dt);
        sphere.linearVelocity = nv;
    }

    public void Boost(float seconds) => boostTimer = Mathf.Max(boostTimer, seconds);

    public void UseItem()
    {
        if (!hasItem) return;
        hasItem = false;
        Boost(1.4f);
        if (isPlayer) AudioManager.Play("whoosh");
    }

    /// <summary>Put the kart back on the track at a point, facing forward, stopped.</summary>
    public void Place(Vector3 pos, Vector3 forward)
    {
        sphere.position = pos + Vector3.up * (Radius + 0.1f);
        sphere.transform.position = sphere.position;
        if (!sphere.isKinematic) { sphere.linearVelocity = Vector3.zero; sphere.angularVelocity = Vector3.zero; }
        savedVel = Vector3.zero;
        yaw = Quaternion.LookRotation(forward).eulerAngles.y;
        boostTimer = 0f; Speed = 0f;
        model.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
    }
}
