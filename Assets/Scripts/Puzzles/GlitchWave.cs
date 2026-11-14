using UnityEngine;

/// <summary>
/// The GLITCH WAVE in the Castle (final zone).
///
/// A wall of corrupted pixels slowly rises from below. It keeps rising even while
/// you're popped out (the final zone never freezes) - so you have to hurry.
/// Touching it = respawn at the castle flag, and the wave drops back down.
///
/// It also "leaks" into the real world: the cabinet screen jitters and flashes
/// magenta, more often the closer the wave gets to Kip.
///
/// The visuals are generated in code - just add this component and press Play.
/// </summary>
public class GlitchWave : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float startY = -10f;
    [SerializeField] private float riseSpeed = 0.3f;      // units per second
    [SerializeField] private float maxY = 6f;
    [SerializeField] private float width = 36f;

    [Header("References")]
    [SerializeField] private PixelKipController kip;
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private Renderer cabinetScreen;      // for the "leak" effect

    private static readonly Color[] Palette =
    {
        new Color(1f, 0.31f, 0.85f), new Color(0.25f, 0.84f, 0.76f), new Color(1f, 0.83f, 0.31f),
        Color.white, new Color(0.36f, 0.38f, 0.84f)
    };

    private bool active;
    private float y;
    private SpriteRenderer edge, body;
    private Texture2D edgeTex, bodyTex;
    private float redrawTimer, leakTimer, leakEndTimer;

    void Awake()
    {
        edgeTex = MakeTexture(64, 24);
        bodyTex = MakeTexture(64, 32);
        edge = MakeLayer("Edge", edgeTex, new Vector2(0.5f, 1f), new Vector2(width, 1.5f), 0f);
        body = MakeLayer("Body", bodyTex, new Vector2(0.5f, 1f), new Vector2(width, 16f), -1.5f);

        var rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        var box = gameObject.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(width, 16f);
        box.offset = new Vector2(0f, -8.5f);              // top edge is a little below the visual - fair to the player

        y = startY;
        SetVisible(false);
    }

    /// <summary>Called by CastleZone when Kip enters the castle.</summary>
    public void Begin()
    {
        if (active) return;
        active = true;
        y = startY;
        SetVisible(true);
    }

    public void Stop()
    {
        active = false;
        SetVisible(false);
        ResetScreen();
    }

    void Update()
    {
        if (!active) return;

        GameState gs = GameState.Instance;
        if (gs != null && gs.Current == GameState.Mode.Win) { Stop(); return; }

        if (gs != null && gs.Is2DRunning)
            y = Mathf.Min(maxY, y + riseSpeed * Time.deltaTime);
        transform.position = new Vector3(transform.position.x, Mathf.Round(y * 16f) / 16f, 0f);

        // Redraw the static ~12 times a second.
        redrawTimer -= Time.deltaTime;
        if (redrawTimer <= 0f)
        {
            redrawTimer = 0.08f;
            DrawEdge();
            DrawBody();
        }

        Leak();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!active || kip == null || other.gameObject != kip.gameObject) return;

        if (Juice.Instance != null)
            Juice.Instance.Feedback2D(Juice.Tier.Large, kip.transform.position, Palette[0]);
        AudioManager.Play("glitch");
        kip.Respawn();
        y = startY;   // give the player another go
    }

    // ------------------------------------------------------------ the "leak" into the real cabinet

    void Leak()
    {
        if (cabinetScreen == null || kip == null) return;

        leakEndTimer -= Time.deltaTime;
        if (leakEndTimer <= 0f) ResetScreen();

        // Closer wave = more frequent glitches.
        float distance = Mathf.Max(0f, kip.transform.position.y - y);
        leakTimer -= Time.deltaTime;
        if (leakTimer > 0f) return;
        leakTimer = Mathf.Lerp(0.25f, 2f, Mathf.Clamp01(distance / 8f)) * Random.Range(0.6f, 1.4f);

        Material m = cabinetScreen.material;
        m.SetTextureOffset("_BaseMap", new Vector2(Random.Range(-0.04f, 0.04f), Random.Range(-0.02f, 0.02f)));
        leakEndTimer = Random.Range(0.04f, 0.1f);
        if (Juice.Instance != null && Random.value < 0.4f)
        {
            Juice.Instance.FlashScreen(Palette[0], 0.12f);
            AudioManager.Play("glitch", 0.25f);
        }
    }

    void ResetScreen()
    {
        if (cabinetScreen != null) cabinetScreen.material.SetTextureOffset("_BaseMap", Vector2.zero);
    }

    // ------------------------------------------------------------ procedural glitch art

    void DrawEdge()
    {
        int w = edgeTex.width, h = edgeTex.height;
        var px = new Color[w * h];
        for (int x = 0; x < w; x++)
        {
            int top = h - 1 - Random.Range(0, 7) - (Random.value < 0.15f ? Random.Range(4, 10) : 0);
            for (int yy = 0; yy < h; yy++)
            {
                Color c = Color.clear;
                if (yy == top || yy == top - 1) c = Palette[Random.Range(0, Palette.Length)];
                else if (yy < top) c = Random.value < 0.15f ? Palette[Random.Range(0, Palette.Length)] : new Color(0.12f, 0.03f, 0.18f);
                px[yy * w + x] = c;
            }
        }
        edgeTex.SetPixels(px); edgeTex.Apply();
    }

    void DrawBody()
    {
        int w = bodyTex.width, h = bodyTex.height;
        var px = new Color[w * h];
        for (int i = 0; i < px.Length; i++) px[i] = Random.value < 0.06f ? Palette[Random.Range(0, Palette.Length)] * 0.6f : new Color(0.1f, 0.02f, 0.15f);
        for (int b = 0; b < 4; b++)   // horizontal "scan bars"
        {
            int row = Random.Range(0, h), len = Random.Range(6, 30), x0 = Random.Range(0, w);
            Color c = Palette[Random.Range(0, Palette.Length)];
            for (int x = 0; x < len; x++) px[row * w + (x0 + x) % w] = c;
        }
        bodyTex.SetPixels(px); bodyTex.Apply();
    }

    Texture2D MakeTexture(int w, int h) =>
        new Texture2D(w, h) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };

    SpriteRenderer MakeLayer(string name, Texture2D tex, Vector2 pivot, Vector2 size, float yOffset)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, yOffset, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, 16f, 0, SpriteMeshType.FullRect);
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = size;
        sr.sortingOrder = 30;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        return sr;
    }

    void SetVisible(bool v)
    {
        if (edge != null) edge.enabled = v;
        if (body != null) body.enabled = v;
    }
}
