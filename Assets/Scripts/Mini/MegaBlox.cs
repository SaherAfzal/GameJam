using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// MEGA BLOX - a one-button tower stacker.
/// A row of blocks slides left and right; press SPACE to drop it on the tower.
/// Whatever hangs over the edge breaks off - the row gets narrower. Miss completely = GAME OVER.
/// 12 rows in 3 stages of 4 rows - easy to start, hard to master:
///   STAGE 1  normal slide.
///   STAGE 2  WOBBLE! the row speeds up and slows down (timing changes mid-swing).
///   STAGE 3  BLINK!  the row flickers out of sight - watch the crane hook, it never blinks.
/// A PERFECT drop (exactly on the row below) grows the tower back by one block.
/// Bonus tickets: 1 per stage cleared (max 3).
/// </summary>
public class MegaBlox : MiniGame
{
    [Header("Sprites")]
    [SerializeField] private Sprite[] blockSprites;
    [SerializeField] private Sprite hook;
    [SerializeField] private Sprite gameOver, youWin, perfect;
    [SerializeField] private SpriteRenderer background;
    [Header("Stages")]
    [SerializeField] private Sprite stage2Banner;
    [SerializeField] private Sprite stage3Banner;
    [SerializeField] private Sprite perfectGrow;
    [SerializeField] private Sprite megaTower;

    const float FloorY = -4.4f;      // centre of the first row
    const int StartWidth = 5, RowsPerStage = 4, WinRows = 12;

    class Row { public int left, width; public List<SpriteRenderer> cells = new List<SpriteRenderer>(); }

    private readonly List<Row> tower = new List<Row>();
    private readonly List<(SpriteRenderer sr, Vector2 vel)> falling = new List<(SpriteRenderer, Vector2)>();
    private Row moving;
    private SpriteRenderer hookSr;
    private float movePos, prevMovePos, moveDir = 1f, camY, dropAnim;
    private bool over;
    private float overTimer;
    private float pauseTimer;     // short freeze while a STAGE banner is shown
    private float wobbleT, blinkT;
    private InputAction drop;

    protected override void Start()
    {
        drop = new InputAction("MB_Drop", binding: "<Keyboard>/space");
        drop.Enable();
        hookSr = MakeSprite("Hook", hook, Vector2.zero, 15);
        base.Start();
    }

    protected override void OnDestroy() { base.OnDestroy(); drop?.Dispose(); }

    protected override void ResetGame()
    {
        foreach (Row r in tower) foreach (var c in r.cells) Destroy(c.gameObject);
        tower.Clear();
        if (moving != null) foreach (var c in moving.cells) Destroy(c.gameObject);
        foreach (var f in falling) if (f.sr != null) Destroy(f.sr.gameObject);
        falling.Clear();
        over = false; overTimer = 0f; camY = 0f; pauseTimer = 0f; wobbleT = 0f; blinkT = 0f;

        // The base row.
        tower.Add(MakeRow(-StartWidth / 2, StartWidth, 0));
        SpawnMoving();
    }

    Row MakeRow(int left, int width, int level)
    {
        var r = new Row { left = left, width = width };
        Sprite s = blockSprites[level % blockSprites.Length];
        for (int i = 0; i < width; i++)
            r.cells.Add(MakeSprite("Block", s, new Vector2(left + i + 0.5f, RowY(level)), 10));
        return r;
    }

    float RowY(int level) => FloorY + level;

    /// <summary>Stage of the row being placed: rows 1-4 = 1, 5-8 = 2, 9-12 = 3.</summary>
    int StageOf(int level) => Mathf.Clamp((level - 1) / RowsPerStage + 1, 1, 3);

    void SpawnMoving()
    {
        Row top = tower[tower.Count - 1];
        moving = MakeRow(-8, top.width, tower.Count);
        movePos = -8f; moveDir = 1f;
    }

    void Update()
    {
        if (hookSr == null || moving == null) return;
        float dt = Time.deltaTime;
        if (WaitingToStart) return;
        int level = tower.Count;

        // Pieces that broke off tumble away.
        for (int i = falling.Count - 1; i >= 0; i--)
        {
            var f = falling[i];
            if (f.sr == null) { falling.RemoveAt(i); continue; }
            f.vel += Vector2.down * 25f * dt;
            f.sr.transform.localPosition += (Vector3)(f.vel * dt);
            f.sr.transform.Rotate(0f, 0f, 400f * dt);
            falling[i] = f;
            if (f.sr.transform.localPosition.y < camY - 8f) { Destroy(f.sr.gameObject); falling.RemoveAt(i); }
        }

        camY = Mathf.Lerp(camY, Mathf.Max(0f, (level - 4) * 1f), dt * 4f);
        if (background != null) background.transform.localPosition = new Vector3(0f, camY, 0f);   // starry sky stays behind the tower

        if (over)
        {
            overTimer += dt;
            if (overTimer > 2f && overTimer - dt <= 2f)
                Finish(Mathf.Min(3, (tower.Count - 1) / RowsPerStage));
            return;
        }

        // Stage banner pause: the row waits above the tower so the player can read it.
        if (pauseTimer > 0f)
        {
            pauseTimer -= dt;
            DrawMoving(level, true);
            return;
        }

        int stage = StageOf(level);

        // Slide back and forth, a little faster every row.
        prevMovePos = movePos;
        float speed = 3.5f + level * 0.3f;
        if (stage >= 2)
        {
            // WOBBLE: speed swings between ~45% and ~155%, so the rhythm keeps changing.
            wobbleT += dt;
            speed *= 1f + 0.55f * Mathf.Sin(wobbleT * 4.2f);
        }
        movePos += moveDir * speed * dt;
        float maxLeft = 8f - moving.width;
        if (movePos > maxLeft) { movePos = maxLeft; moveDir = -1f; }
        if (movePos < -8f) { movePos = -8f; moveDir = 1f; }

        bool press = Playing ? drop.WasPressedThisFrame() : DemoWantsDrop();
        if (press) Drop();

        // BLINK: the row is hidden for part of every beat. The crane hook stays visible as the clue.
        bool visible = true;
        if (stage >= 3)
        {
            blinkT += dt;
            visible = (blinkT % 0.75f) < 0.42f;
        }
        if (moving != null && !over) DrawMoving(tower.Count, visible);
    }

    void DrawMoving(int level, bool visible)
    {
        dropAnim = Mathf.MoveTowards(dropAnim, 0f, Time.deltaTime * 6f);
        for (int i = 0; i < moving.cells.Count; i++)
        {
            moving.cells[i].transform.localPosition = new Vector3(Snap(movePos + i + 0.5f), RowY(level) + 1.2f, 0f);
            moving.cells[i].enabled = visible;
        }
        hookSr.transform.localPosition = new Vector3(Snap(movePos + moving.width / 2f), RowY(level) + 2.2f, 0f);
    }

    bool DemoWantsDrop()
    {
        // Drop the moment the row passes over the tower (works at any frame rate).
        Row top = tower[tower.Count - 1];
        float a = prevMovePos - top.left, b = movePos - top.left;
        bool crossed = Mathf.Abs(b) < 0.12f || (a < 0f) != (b < 0f);
        if (crossed && Random.value < 0.9f) { movePos = top.left; return true; }
        return false;
    }

    void Drop()
    {
        Row top = tower[tower.Count - 1];
        int left = Mathf.RoundToInt(movePos);
        int overlapLeft = Mathf.Max(left, top.left);
        int overlapRight = Mathf.Min(left + moving.width, top.left + top.width);
        int width = overlapRight - overlapLeft;
        int level = tower.Count;

        // Every cell outside the overlap breaks off and falls.
        foreach (var c in moving.cells) Destroy(c.gameObject);
        for (int i = 0; i < moving.width; i++)
        {
            int cx = left + i;
            if (cx < overlapLeft || cx >= overlapRight)
            {
                var piece = MakeSprite("Piece", blockSprites[level % blockSprites.Length], new Vector2(cx + 0.5f, RowY(level)), 9);
                falling.Add((piece, new Vector2(cx < overlapLeft ? -2f : 2f, 3f)));
            }
        }

        if (width <= 0)
        {
            over = true; moving = MakeRow(0, 0, level);
            if (Playing) { ShowBanner(gameOver, 1.6f); Sound("smash"); }
            Shake(0.6f);
            return;
        }

        bool perfectDrop = left == top.left && moving.width == top.width;
        // Reward: a perfect drop on a shrunken tower grows it back by one block.
        bool grow = perfectDrop && width < StartWidth;
        tower.Add(MakeRow(overlapLeft, grow ? width + 1 : width, level));
        Shake(perfectDrop ? 0.15f : 0.3f);
        Sound("drop");
        if (perfectDrop && Playing)
        {
            ShowBanner(grow && perfectGrow != null ? perfectGrow : perfect, 0.5f);
            Sound("gem");
        }

        int rowsDone = tower.Count - 1;
        if (rowsDone >= WinRows)
        {
            over = true; moving = MakeRow(0, 0, level + 1);
            if (Playing) { ShowBanner(megaTower != null ? megaTower : youWin, 1.8f); Sound("win"); }
            Shake(0.5f);
            return;
        }
        SpawnMoving();
        dropAnim = 1f;

        // Entering a new stage: banner + short pause so nobody gets surprised.
        if (rowsDone % RowsPerStage == 0)
        {
            Sprite b = rowsDone == RowsPerStage ? stage2Banner : stage3Banner;
            if (Playing && b != null) { ShowBanner(b, 1.1f); Sound("bell"); }
            Shake(0.35f);
            pauseTimer = Playing ? 1.3f : 0.4f;
            wobbleT = 0f; blinkT = 0f;
        }
    }

    protected override Vector3 CameraTarget() => new Vector3(0f, camY, -10f);
}
