using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// PUNCH PALACE - a tiny 90s-style 1-on-1 fighting game.
///
///   A / D  walk        Space  punch (fast)        E  kick (slow, strong)        S  block (hold)
///
/// BEST OF 3 ROUNDS (ROUND 1, ROUND 2, FINAL ROUND). Each round: empty the other bar, or most health after 30 s.
///
/// Easy to start, hard to master:
///  - SUPER KICK: every hit you land fills the gold meter under your health bar. Full meter = your next kick
///    is a SUPER KICK (big damage, knocks the CPU across the screen, even through a block).
///  - The CPU fights back when you're doing well: win a round, or get far ahead on health, and
///    "CPU IS ANGRY!" - it turns red, attacks faster, blocks more and hits harder.
///    Lose a round and it calms down again, so beginners are never stuck.
///
/// Demo mode: two CPUs fight each other forever.
/// Bonus tickets: win the match = 3, win one round = 2, otherwise 1.
/// </summary>
public class PunchPalace : MiniGame
{
    // Sprite order for both fighters: idle0, idle1, walk, punch, kick, block, hit, ko
    [Header("Fighters")]
    [SerializeField] private Sprite[] p1Sprites;
    [SerializeField] private Sprite[] p2Sprites;
    [SerializeField] private Sprite spark;
    [SerializeField] private Sprite pixel;

    [Header("Banners")]
    [SerializeField] private Sprite round1, fight, ko, youWin, youLose;
    [SerializeField] private Sprite round2, finalRound, superKick, cpuAngry;

    const float FloorY = -1.45f, MinX = -8f, MaxX = 8f, RoundTime = 30f;
    const float SuperPerHit = 20f, SuperPerBlockedHit = 8f;
    const float AngryLead = 40f;          // health lead that makes the CPU angry mid-round

    enum State { Idle, Walk, Punch, Kick, Block, Hit, KO }

    class Fighter
    {
        public SpriteRenderer sr;
        public Sprite[] sprites;
        public float x, hp = 100f, stateTime, cooldown, freeze;
        public State state;
        public bool hitDone;
        public int facing = 1;
        public SpriteRenderer barFill;
        public SpriteRenderer[] pips;
        public int wins;
        public float meter;          // super meter 0..100 (only P1 uses it)
        public bool superKick;       // the current kick is a SUPER KICK
    }

    private Fighter p1, p2;
    private SpriteRenderer sparkSr, superFill;
    private float roundTimer, introTimer, endTimer;
    private bool roundOver, matchOver, angry;
    private int round = 1;
    private InputAction move, punch, kick, block;

    protected override void Start()
    {
        move = new InputAction("PP_Move");
        move.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
        punch = new InputAction("PP_Punch", binding: "<Keyboard>/space");
        kick = new InputAction("PP_Kick", binding: "<Keyboard>/e");
        block = new InputAction("PP_Block", binding: "<Keyboard>/s");
        move.Enable(); punch.Enable(); kick.Enable(); block.Enable();

        p1 = MakeFighter("P1", p1Sprites, -3f, new Color(0.25f, 0.84f, 0.76f), -4.6f, new[] { -2.1f, -1.5f });
        p2 = MakeFighter("CPU", p2Sprites, 3f, new Color(1f, 0.43f, 0.78f), 4.6f, new[] { 1.5f, 2.1f });

        // Super meter under the P1 health bar (gold).
        var back = MakeSprite("P1_SuperBack", pixel, new Vector2(-5.4f, 3.95f), 20);
        back.transform.localScale = new Vector3(5.6f * 4f, 0.25f * 4f, 1f);
        back.color = new Color(0.1f, 0.05f, 0.15f);
        superFill = MakeSprite("P1_Super", pixel, new Vector2(-5.4f, 3.95f), 21);

        sparkSr = MakeSprite("Spark", spark, Vector2.zero, 30);
        sparkSr.enabled = false;
        base.Start();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        move?.Dispose(); punch?.Dispose(); kick?.Dispose(); block?.Dispose();
    }

    Fighter MakeFighter(string n, Sprite[] sprites, float x, Color barColor, float barX, float[] pipX)
    {
        var f = new Fighter { sprites = sprites, x = x };
        f.sr = MakeSprite(n, sprites[0], new Vector2(x, FloorY), 10);
        // Health bar: dark back + coloured fill (anchored at the outer edge).
        var back = MakeSprite(n + "_BarBack", pixel, new Vector2(barX, 4.6f), 20);
        back.transform.localScale = new Vector3(7.2f * 4f, 0.5f * 4f, 1f);   // pixel sprite is 4px = 0.25 units
        back.color = new Color(0.1f, 0.05f, 0.15f);
        f.barFill = MakeSprite(n + "_Bar", pixel, new Vector2(barX, 4.6f), 21);
        f.barFill.color = barColor;
        // Round-win pips under the inner end of the bar.
        f.pips = new SpriteRenderer[pipX.Length];
        for (int i = 0; i < pipX.Length; i++)
        {
            f.pips[i] = MakeSprite(n + "_Pip" + i, pixel, new Vector2(pipX[i], 3.95f), 21);
            f.pips[i].transform.localScale = new Vector3(0.4f * 4f, 0.4f * 4f, 1f);
        }
        return f;
    }

    // ------------------------------------------------------------ match / rounds

    protected override void ResetGame()
    {
        round = 1;
        matchOver = false;
        angry = false;
        if (p1 != null) { p1.wins = 0; p1.meter = 0f; p1.superKick = false; }
        if (p2 != null) p2.wins = 0;
        ResetRound();
        introTimer = 0f;
    }

    void ResetRound()
    {
        Reset(p1, -3f); Reset(p2, 3f);
        roundTimer = RoundTime;
        roundOver = false;
        endTimer = 0f;
    }

    void Reset(Fighter f, float x)
    {
        if (f == null) return;
        f.x = x; f.hp = 100f; f.state = State.Idle; f.stateTime = 0f; f.cooldown = 0.5f; f.freeze = 0f; f.superKick = false;
    }

    protected override void OnPlayStart() => StartRoundIntro();

    void StartRoundIntro()
    {
        CancelInvoke();
        if (!Playing) { introTimer = 0.6f; return; }
        float t = 0f;
        if (angry) { ShowBanner(cpuAngry, 0.7f); Sound("bell"); t = 0.9f; }
        introTimer = 1.8f + t;
        Invoke(nameof(ShowRound), t);
        Invoke(nameof(ShowFight), t + 1f);
    }

    void ShowRound()
    {
        if (!Playing) return;
        Sound("bell");
        ShowBanner(round == 1 ? round1 : round == 2 ? round2 : finalRound, 0.8f);
    }

    void ShowFight() { if (Playing) { ShowBanner(fight, 0.6f); Sound("whoosh"); } }

    void Update()
    {
        if (p1 == null) return;
        float dt = Time.deltaTime;
        if (WaitingToStart) { UpdateVisuals(); return; }

        if (introTimer > 0f) { introTimer -= dt; UpdateVisuals(); return; }

        if (!roundOver)
        {
            roundTimer -= dt;
            if (Playing) PlayerControl(p1, p2, dt); else Brain(p1, p2, dt, 1f, false);
            Brain(p2, p1, dt, CpuSkill(), Playing && angry);
            Step(p1, p2, dt);
            Step(p2, p1, dt);

            // Doing really well this round? The CPU gets angry.
            if (Playing && !angry && p1.hp - p2.hp >= AngryLead)
            {
                angry = true;
                ShowBanner(cpuAngry, 0.9f);
                Sound("bell");
                Shake(0.3f);
            }

            if (p1.hp <= 0f || p2.hp <= 0f || roundTimer <= 0f) EndRound();
        }
        else
        {
            endTimer += dt;
            if (endTimer > 1.3f && endTimer - dt <= 1.3f && matchOver && Playing)
            {
                bool won = p1.wins > p2.wins;
                ShowBanner(won ? youWin : youLose, 1.5f);
                Sound(won ? "win" : "respawn");
            }
            if (matchOver)
            {
                if (endTimer > 3f && endTimer - dt <= 3f)
                    Finish(p1.wins >= 2 ? 3 : p1.wins == 1 ? 2 : 1);
            }
            else if (endTimer > 2.2f)
            {
                round++;
                ResetRound();
                StartRoundIntro();
            }
            Step(p1, p2, dt); Step(p2, p1, dt);
        }
        UpdateVisuals();
    }

    float CpuSkill()
    {
        if (!Playing) return 1f;
        return angry ? 0.85f : 0.5f;       // gentle by default, much sharper when angry
    }

    void EndRound()
    {
        roundOver = true;
        bool p1Won = p1.hp > p2.hp;
        Fighter loser = p1Won ? p2 : p1;
        loser.hp = Mathf.Max(0f, loser.hp);
        SetState(loser, State.KO);
        if (p1Won) p1.wins++; else p2.wins++;
        matchOver = p1.wins >= 2 || p2.wins >= 2;

        // Rubber band: beat the CPU and it gets angry; lose and it calms down.
        angry = p1Won;

        if (Playing) { ShowBanner(ko, 1.1f); Sound("ko"); }
        Shake(0.8f);
    }

    // ------------------------------------------------------------ control

    void PlayerControl(Fighter me, Fighter other, float dt)
    {
        if (!CanAct(me)) return;
        if (block.IsPressed()) { if (me.state != State.Block) SetState(me, State.Block); return; }
        if (me.state == State.Block) SetState(me, State.Idle);
        if (punch.WasPressedThisFrame()) { SetState(me, State.Punch); Sound("whoosh", 0.6f); return; }
        if (kick.WasPressedThisFrame()) { StartKick(me); return; }
        float m = move.ReadValue<float>();
        Walk(me, other, m, dt);
    }

    void StartKick(Fighter me)
    {
        SetState(me, State.Kick);
        if (me == p1 && me.meter >= 100f) { me.superKick = true; Sound("whoosh", 1f); }   // meter is spent only if it lands
        else Sound("whoosh", 0.8f);
    }

    /// <summary>Simple CPU: walk in, attack now and then, sometimes block. skill below 1 = slower; angry = blocks more.</summary>
    void Brain(Fighter me, Fighter other, float dt, float skill, bool isAngry)
    {
        if (!CanAct(me)) return;
        me.cooldown -= dt * skill;
        float dist = Mathf.Abs(other.x - me.x);

        if (me.state == State.Block)
        {
            if (me.stateTime > 0.6f) SetState(me, State.Idle);
            return;
        }
        if (dist > 1.5f) { Walk(me, other, Mathf.Sign(other.x - me.x), dt); return; }
        if (me.state == State.Walk) SetState(me, State.Idle);

        // An angry CPU reacts to your attacks even while waiting to strike.
        bool attacked = other.state == State.Punch || other.state == State.Kick;
        if (isAngry && attacked && other.stateTime < 0.1f && Random.value < dt * 3f)
        { SetState(me, State.Block); return; }

        if (me.cooldown > 0f) return;

        float r = Random.value;
        if (attacked) { if (r < (isAngry ? 0.6f : 0.35f)) SetState(me, State.Block); }
        else if (r < 0.55f) { SetState(me, State.Punch); Sound("whoosh", 0.5f); }
        else if (r < 0.85f) { StartKick(me); }
        else SetState(me, State.Block);
        me.cooldown = Random.Range(0.6f, 1.2f) / skill;
    }

    void Walk(Fighter me, Fighter other, float dir, float dt)
    {
        if (Mathf.Abs(dir) < 0.1f) { if (me.state == State.Walk) SetState(me, State.Idle); return; }
        float next = Mathf.Clamp(me.x + dir * 3.5f * dt, MinX, MaxX);
        if (Mathf.Abs(next - other.x) < 1.0f) next = me.x;     // don't walk through each other
        me.x = next;
        if (me.state != State.Walk) SetState(me, State.Walk);
    }

    bool CanAct(Fighter f) => f.freeze <= 0f && (f.state == State.Idle || f.state == State.Walk || f.state == State.Block);

    void SetState(Fighter f, State s)
    {
        if (f.state == State.Kick && s != State.Kick) f.superKick = false;
        f.state = s; f.stateTime = 0f; f.hitDone = false;
    }

    // ------------------------------------------------------------ simulation

    void Step(Fighter me, Fighter other, float dt)
    {
        if (me.freeze > 0f) { me.freeze -= dt; return; }     // hit-stop
        me.stateTime += dt;
        if (me.state != State.KO) me.facing = other.x >= me.x ? 1 : -1;

        switch (me.state)
        {
            case State.Punch: Attack(me, other, 0.08f, 0.3f, 1.5f, 8f); break;
            case State.Kick:  Attack(me, other, 0.16f, 0.48f, me.superKick ? 2.3f : 1.9f, 13f); break;
            case State.Hit:   if (me.stateTime > 0.28f) SetState(me, State.Idle); break;
        }
    }

    void Attack(Fighter me, Fighter other, float activeAt, float endAt, float range, float damage)
    {
        if (!me.hitDone && me.stateTime >= activeAt)
        {
            me.hitDone = true;
            float dist = (other.x - me.x) * me.facing;
            if (dist > 0f && dist < range && other.state != State.KO)
            {
                bool blocked = other.state == State.Block;
                bool super = me.superKick;

                if (super)
                {
                    // SUPER KICK: smashes through a block and launches the CPU.
                    other.hp -= blocked ? 12f : 25f;
                    other.x = Mathf.Clamp(other.x + me.facing * 3f, MinX, MaxX);
                    SetState(other, State.Hit);
                    me.freeze = other.freeze = 0.15f;
                    Shake(0.9f);
                    if (Playing) { ShowBanner(superKick, 0.7f); Sound("smash"); }
                    Spark(me, range, 1.8f);
                    me.superKick = false;
                    me.meter = 0f;
                }
                else
                {
                    if (Playing && me == p2) damage *= angry ? 0.85f : 0.65f;   // CPU hits softer unless it's angry
                    other.hp -= blocked ? damage * 0.2f : damage;
                    other.x = Mathf.Clamp(other.x + me.facing * (blocked ? 0.15f : 0.5f), MinX, MaxX);
                    if (!blocked) SetState(other, State.Hit);
                    me.freeze = other.freeze = blocked ? 0.03f : 0.07f;     // hit-stop on both
                    Spark(me, range, blocked ? 0.6f : 1.2f);
                    Shake(blocked ? 0.15f : 0.35f);
                    Sound(blocked ? "drop" : "hit");

                    if (me == p1)
                    {
                        bool wasFull = p1.meter >= 100f;
                        p1.meter = Mathf.Min(100f, p1.meter + (blocked ? SuperPerBlockedHit : SuperPerHit));
                        if (!wasFull && p1.meter >= 100f) Sound("gem");     // ding: super ready
                    }
                }
            }
        }
        if (me.stateTime >= endAt) SetState(me, State.Idle);
    }

    void Spark(Fighter me, float range, float scale)
    {
        sparkSr.transform.localPosition = new Vector3(me.x + me.facing * (range - 0.3f), FloorY + 0.4f, 0f);
        sparkSr.enabled = true;
        sparkSr.transform.localScale = Vector3.one * scale;
        CancelInvoke(nameof(HideSpark));
        Invoke(nameof(HideSpark), scale > 1.5f ? 0.15f : 0.08f);
    }

    void HideSpark() => sparkSr.enabled = false;

    // ------------------------------------------------------------ visuals

    void UpdateVisuals()
    {
        Draw(p1, -4.6f, true);
        Draw(p2, 4.6f, false);

        // Super meter: fills gold, flashes when ready.
        float w = 5.6f * Mathf.Clamp01(p1.meter / 100f);
        superFill.transform.localScale = new Vector3(w * 4f, 0.25f * 4f, 1f);
        superFill.transform.localPosition = new Vector3(-8.2f + w / 2f, 3.95f, 0f);
        bool ready = p1.meter >= 100f;
        superFill.color = ready && (int)(Time.time * 8f) % 2 == 0 ? Color.white : new Color(1f, 0.83f, 0.31f);
    }

    void Draw(Fighter f, float barX, bool leftSide)
    {
        int frame;
        switch (f.state)
        {
            case State.Walk:  frame = (int)(Time.time * 8f) % 2 == 0 ? 2 : 0; break;
            case State.Punch: frame = 3; break;
            case State.Kick:  frame = f.stateTime > 0.08f ? 4 : 0; break;
            case State.Block: frame = 5; break;
            case State.Hit:   frame = 6; break;
            case State.KO:    frame = 7; break;
            default:          frame = (int)(Time.time * 3f) % 2; break;
        }
        f.sr.sprite = f.sprites[frame];
        f.sr.flipX = f.facing < 0;

        Color c = Color.white;
        if (f.state == State.Hit && f.stateTime < 0.06f) c = new Color(1f, 0.6f, 0.6f);
        else if (f == p2 && angry && Playing) c = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.3f), 0.5f + 0.3f * Mathf.Sin(Time.time * 10f));
        else if (f == p1 && (f.meter >= 100f || f.superKick)) c = Color.Lerp(Color.white, new Color(1f, 0.85f, 0.3f), 0.5f + 0.5f * Mathf.Sin(Time.time * 14f));
        f.sr.color = c;
        f.sr.transform.localPosition = new Vector3(Snap(f.x), FloorY, 0f);

        // Health bar shrinks toward the middle of the screen.
        float w = 7.2f * Mathf.Clamp01(f.hp / 100f);
        f.barFill.transform.localScale = new Vector3(w * 4f, 0.5f * 4f, 1f);
        float outer = barX + (leftSide ? -3.6f : 3.6f);
        f.barFill.transform.localPosition = new Vector3(outer + (leftSide ? w / 2f : -w / 2f), 4.6f, 0f);

        // Round pips: gold for each round won.
        for (int i = 0; i < f.pips.Length; i++)
            f.pips[i].color = f.wins > i ? new Color(1f, 0.83f, 0.31f) : new Color(0.25f, 0.2f, 0.35f);
    }
}
