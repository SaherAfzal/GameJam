using UnityEngine;

/// <summary>
/// TOK - the talking arcade token. Floats near the next goal and says one short line
/// (max 6 words) in a pixel speech bubble. Tok lives in BOTH worlds: a 3D Tok in the room
/// and a pixel Tok inside the game; only one is shown at a time.
///
///   Hub, not played yet          -> 3D, at the cabinet   "HOP IN!"
///   Inside, at the river/boulder -> 2D, next to Kip      "STUCK? POP OUT!"
///   Out, bridge still up         -> 3D, at the crank     "TURN THE CRANK!"
///   Out, boulder still there     -> 3D, at the lever     "TILT IT!"
///   Final zone                   -> wherever you are     "HURRY!"
///   Win                          -> 3D, next to Kip      "NEW HERO!"
/// </summary>
public class TokGuide : MonoBehaviour
{
    [Header("3D Tok (room)")]
    [SerializeField] private Transform tok3D;
    [SerializeField] private SpriteRenderer face3D;
    [SerializeField] private SpriteRenderer bubble3D;

    [Header("2D Tok (inside the game)")]
    [SerializeField] private Transform tok2D;
    [SerializeField] private SpriteRenderer face2D;
    [SerializeField] private SpriteRenderer bubble2D;

    [Header("Faces")]
    [SerializeField] private Sprite faceOpen;
    [SerializeField] private Sprite faceBlink;

    [Header("Lines")]
    [SerializeField] private Sprite hopIn;
    [SerializeField] private Sprite stuck;
    [SerializeField] private Sprite crank;
    [SerializeField] private Sprite tilt;
    [SerializeField] private Sprite hurry;
    [SerializeField] private Sprite newHero;

    [Header("Where to float (3D)")]
    [SerializeField] private Transform cabinetSpot;
    [SerializeField] private Transform crankSpot;
    [SerializeField] private Transform leverSpot;
    [SerializeField] private Transform kip3D;

    [Header("Puzzle state")]
    [SerializeField] private Transform kip2D;
    [SerializeField] private Animator drawbridge;
    [SerializeField] private BreakableWall crackedWall;
    [SerializeField] private float riverX = 1021f;
    [SerializeField] private float boulderX = 1037f;
    [SerializeField] private float wallX = 1056f;        // the cracked wall
    [SerializeField] private float bridgeEndX = 1030f;   // right end of the river

    private Sprite currentLine;
    private bool currentIs3D;
    private float shown3D, shown2D, bubblePop;
    private Vector3 vel3D;
    private Vector2 pos2D, vel2D;
    private float blinkTimer = 2f;

    void Start()
    {
        if (tok2D != null) pos2D = tok2D.position;
        Apply(tok3D, 0f); Apply(tok2D, 0f);
    }

    void Update()
    {
        GameState gs = GameState.Instance;
        if (gs == null) return;

        // ---- 1. Decide what Tok should say, and in which world.
        Sprite line = null; bool in3D = true; Vector3 spot = Vector3.zero;
        bool bridgeDown = drawbridge != null && drawbridge.GetBool("Lowered");
        bool wallBroken = crackedWall == null || crackedWall.IsBroken;
        float kx = kip2D != null ? kip2D.position.x : 0f;

        switch (gs.Current)
        {
            case GameState.Mode.Hub:
                line = hopIn; spot = cabinetSpot.position; break;

            case GameState.Mode.Inside:
                in3D = false;
                if (gs.FinalZoneActive) line = hurry;
                else if (!bridgeDown && kx > riverX - 5f && kx < riverX + 2f) line = stuck;
                else if (!wallBroken && kx > boulderX - 2f && kx < wallX) line = stuck;
                break;

            case GameState.Mode.PoppedOut:
                if (gs.FinalZoneActive) { line = hurry; spot = cabinetSpot.position; }
                else if (!bridgeDown) { line = crank; spot = crankSpot.position; }
                else if (!wallBroken && kx > bridgeEndX) { line = tilt; spot = leverSpot.position; }
                else { line = hopIn; spot = cabinetSpot.position; }
                break;

            case GameState.Mode.Win:
                line = newHero; spot = kip3D.position + new Vector3(0.95f, 0.85f, -0.5f); break;   // beside Kip, clear of the Star's glow
        }

        if (line != currentLine || in3D != currentIs3D)
        {
            currentLine = line; currentIs3D = in3D;
            bubblePop = 0f;
            if (line != null) AudioManager.Play("tok", 0.7f);
        }
        bubblePop = Mathf.MoveTowards(bubblePop, 1f, Time.unscaledDeltaTime * 5f);

        // ---- 2. Show the right Tok, hide the other (pop in / out).
        shown3D = Mathf.MoveTowards(shown3D, line != null && in3D ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        shown2D = Mathf.MoveTowards(shown2D, line != null && !in3D ? 1f : 0f, Time.unscaledDeltaTime * 4f);

        if (line != null && in3D) { bubble3D.sprite = line; MoveTok3D(spot); }
        if (line != null && !in3D) { bubble2D.sprite = line; MoveTok2D(); }

        Apply(tok3D, shown3D);
        Apply(tok2D, shown2D);
        float bubbleScale = EaseOutBack(bubblePop);
        bubble3D.transform.localScale = Vector3.one * 0.5f * bubbleScale;
        bubble2D.transform.localScale = Vector3.one * 0.6f * bubbleScale;

        // ---- 3. Blink now and then.
        blinkTimer -= Time.unscaledDeltaTime;
        bool blink = blinkTimer < 0.12f;
        if (blinkTimer <= 0f) blinkTimer = Random.Range(2f, 4f);
        face3D.sprite = face2D.sprite = blink ? faceBlink : faceOpen;
    }

    void MoveTok3D(Vector3 spot)
    {
        Vector3 target = spot + Vector3.up * Mathf.Sin(Time.time * 2.5f) * 0.06f;
        tok3D.position = shown3D < 0.05f ? target : Vector3.SmoothDamp(tok3D.position, target, ref vel3D, 0.35f);
        Camera cam = Camera.main;
        if (cam != null && cam.enabled) tok3D.rotation = cam.transform.rotation;           // always face the player
        face3D.transform.localScale = new Vector3(Mathf.Cos(Time.time * 1.3f) > -0.2f ? 1f : -1f, 1f, 1f);
    }

    void MoveTok2D()
    {
        Vector2 target = (Vector2)kip2D.position + new Vector2(-1.4f, 1.8f + Mathf.Sin(Time.time * 3f) * 0.15f);
        pos2D = shown2D < 0.05f ? target : Vector2.SmoothDamp(pos2D, target, ref vel2D, 0.25f, Mathf.Infinity, Time.unscaledDeltaTime);
        tok2D.position = new Vector3(Mathf.Round(pos2D.x * 16f) / 16f, Mathf.Round(pos2D.y * 16f) / 16f, 0f);
    }

    static void Apply(Transform t, float shown)
    {
        if (t == null) return;
        t.gameObject.SetActive(shown > 0.001f);
        t.localScale = Vector3.one * EaseOutBack(shown) * BaseScale(t);
    }

    static float BaseScale(Transform t) => t.name.Contains("3D") ? 0.65f : 1f;   // 3D Tok is bigger so he reads from the room camera

    static float EaseOutBack(float x)
    {
        if (x <= 0f) return 0f;
        float k = x - 1f;
        return 1f + 2.70158f * k * k * k + 1.70158f * k * k;
    }
}
