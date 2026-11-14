using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// ZOOM DASH - a 90s-style speed runner. ZIP the armadillo runs by himself and keeps
/// getting faster. You only press SPACE to jump (hold for higher). Curl into a ball
/// in the air, bounce off springs, grab gems, dodge spikes, reach the GOAL.
///
/// Forgiving on purpose: spikes only knock gems out of you, pits just put you back.
/// Bonus tickets: 1 + 1 for every 6 gems (max 3).
/// Demo mode: the game plays itself.
/// </summary>
public class ZoomDash : MiniGame
{
    [Header("Sprites")]
    [SerializeField] private Sprite[] runFrames;
    [SerializeField] private Sprite ball, gem, spike, spring, ground, goalPost;
    [SerializeField] private Sprite go, goal, perfect;
    [SerializeField] private SpriteRenderer background;

    // The track (x positions in tiles). Ground runs between the pits.
    static readonly Vector2[] GroundSpans = { new Vector2(-10, 22), new Vector2(24, 48), new Vector2(50, 68), new Vector2(72, 112) };   // small pits; the spring flies you over the big one
    static readonly float[] Spikes = { 12, 33, 41, 58, 84, 92 };
    static readonly float[] Springs = { 64 };
    const float GroundTop = -3.5f, GoalX = 104f;

    private SpriteRenderer zip;
    private readonly List<SpriteRenderer> gems = new List<SpriteRenderer>();
    private readonly List<Vector2> gemSpots = new List<Vector2>();
    private float x, y, vy, speed, coyote, buffer, blink, animTime, finishTimer;
    private bool grounded, finished, jumpHeld;
    private int gemCount;
    private InputAction jump;

    protected override void Start()
    {
        jump = new InputAction("ZD_Jump", binding: "<Keyboard>/space");
        jump.Enable();
        BuildTrack();
        zip = MakeSprite("Zip", runFrames[0], Vector2.zero, 20);
        base.Start();
    }

    protected override void OnDestroy() { base.OnDestroy(); jump?.Dispose(); }

    void BuildTrack()
    {
        Transform track = new GameObject("Track").transform;
        track.SetParent(transform, false);
        foreach (Vector2 span in GroundSpans)
            for (float gx = span.x; gx < span.y; gx++)
            {
                MakeSprite("Ground", ground, new Vector2(gx + 0.5f, GroundTop - 0.5f), 5, track);
                MakeSprite("Ground", ground, new Vector2(gx + 0.5f, GroundTop - 1.5f), 5, track).color = new Color(0.8f, 0.8f, 0.8f);
            }
        foreach (float s in Spikes) MakeSprite("Spike", spike, new Vector2(s, GroundTop + 0.5f), 8, track);
        foreach (float s in Springs) MakeSprite("Spring", spring, new Vector2(s, GroundTop + 0.5f), 8, track);
        MakeSprite("Goal", goalPost, new Vector2(GoalX, GroundTop + 1f), 8, track);

        // Gems: arcs over every spike and pit, plus a trail after the spring.
        foreach (float s in Spikes) for (int i = -1; i <= 1; i++) gemSpots.Add(new Vector2(s + i, GroundTop + 2.4f - Mathf.Abs(i) * 0.6f));
        for (int i = 0; i < 6; i++) gemSpots.Add(new Vector2(66 + i * 1.3f, GroundTop + 5f - Mathf.Abs(i - 2.5f) * 0.6f));
        foreach (Vector2 p in gemSpots) gems.Add(MakeSprite("Gem", gem, p, 9, track));
    }

    protected override void ResetGame()
    {
        x = 0f; y = GroundTop + 0.5f; vy = 0f; speed = 4.5f;
        gemCount = 0; finished = false; finishTimer = 0f; blink = 0f;
        foreach (var g in gems) g.enabled = true;
    }

    protected override void OnPlayStart()
    {
        ShowBanner(go, 0.7f);
        Sound("bell");
    }

    void Update()
    {
        if (zip == null) return;
        float dt = Time.deltaTime;
        if (WaitingToStart) { grounded = true; Draw(0f); return; }

        if (finished)
        {
            finishTimer += dt;
            x += speed * dt * Mathf.Max(0f, 1f - finishTimer);   // coast to a stop
            if (finishTimer > 2.2f && finishTimer - dt <= 2.2f) Finish(Mathf.Min(3, 1 + gemCount / 6));
            Draw(dt);
            return;
        }

        // ---- input (player) or autopilot (demo)
        bool pressed, held;
        if (Playing) { pressed = jump.WasPressedThisFrame(); held = jump.IsPressed(); }
        else { pressed = DemoWantsJump(); held = pressed || vy > 0f; }
        jumpHeld = held;
        if (pressed) buffer = 0.12f;
        buffer -= dt; coyote -= dt;

        // ---- run & jump
        speed = Mathf.Min(9f, speed + dt * 0.4f);
        x += speed * dt;
        if (grounded) coyote = 0.1f;
        if (buffer > 0f && coyote > 0f) { vy = 11.5f; buffer = 0f; coyote = 0f; grounded = false; Sound("jump", 0.7f); }

        float gravity = vy > 0f && !jumpHeld ? 60f : 32f;   // short tap = small hop
        float prevY = y;
        vy -= gravity * dt;
        y += vy * dt;

        // ---- ground: land only if we were above the surface last frame (so pits still swallow you)
        grounded = false;
        float surface = GroundTop + 0.5f;
        if (OverGround(x) && vy <= 0f && prevY >= surface - 0.05f && y <= surface)
        {
            y = surface; vy = 0f; grounded = true;
        }
        if (y < -9f) { Respawn(); return; }

        // ---- springs, spikes, gems, goal
        foreach (float s in Springs)
            if (grounded && Mathf.Abs(x - s) < 0.5f) { vy = 18f; grounded = false; Sound("spring"); Shake(0.2f); }

        blink -= dt;
        if (blink <= 0f)
            foreach (float s in Spikes)
                if (Mathf.Abs(x - s) < 0.6f && y < GroundTop + 1.1f)
                {
                    gemCount = Mathf.Max(0, gemCount - 3);
                    vy = 9f; grounded = false; speed *= 0.6f; blink = 1f;
                    Shake(0.45f); Sound("hit");
                }

        for (int i = 0; i < gems.Count; i++)
            if (gems[i].enabled && Vector2.Distance(gemSpots[i], new Vector2(x, y)) < 0.8f)
            {
                gems[i].enabled = false; gemCount++; Sound("gem", 0.6f);
            }

        if (x >= GoalX)
        {
            finished = true;
            bool all = gemCount >= gems.Count;
            if (Playing) { ShowBanner(all ? perfect : goal, 1.8f); Sound("win"); }
        }

        Draw(dt);
    }

    bool OverGround(float px)
    {
        foreach (Vector2 span in GroundSpans) if (px >= span.x && px <= span.y) return true;
        return false;
    }

    void Respawn()
    {
        // Back to the start of the pit you fell in.
        float back = 0f;
        foreach (Vector2 span in GroundSpans) if (span.y < x) back = span.y - 3f;
        x = back; y = GroundTop + 0.5f; vy = 0f; speed = 5f; blink = 1f;
        Sound("respawn");
    }

    /// <summary>Demo autopilot: jump just before spikes and pit edges.</summary>
    bool DemoWantsJump()
    {
        if (!grounded) return false;
        float look = x + speed * 0.3f;
        foreach (float s in Spikes) if (s > x && s < look + 0.6f) return true;
        if (!OverGround(look + 0.6f)) return true;
        return false;
    }

    void Draw(float dt)
    {
        animTime += dt * speed;
        if (grounded) zip.sprite = runFrames[(int)(animTime * 0.9f) % runFrames.Length];
        else { zip.sprite = ball; zip.transform.Rotate(0f, 0f, -900f * dt); }
        if (grounded) zip.transform.localRotation = Quaternion.identity;
        zip.enabled = blink <= 0f || (int)(Time.time * 20f) % 2 == 0;
        zip.transform.localPosition = new Vector3(Snap(x), Snap(y), 0f);
        foreach (var g in gems) if (g.enabled) g.transform.localScale = new Vector3(Mathf.Cos(Time.time * 4f + g.transform.localPosition.x), 1f, 1f);
        if (background != null) background.transform.localPosition = new Vector3(cam.transform.localPosition.x, 0f, 0f);
    }

    protected override Vector3 CameraTarget()
    {
        float cx = Mathf.Max(0f, (zip != null ? x : 0f) + 4f);
        return new Vector3(cx, 0f, -10f);
    }
}
