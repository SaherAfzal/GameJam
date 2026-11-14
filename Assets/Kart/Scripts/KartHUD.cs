using System.Collections;
using UnityEngine;

/// <summary>
/// Pixel HUD drawn INSIDE the kart screen (sprites parked just in front of KartCam).
/// Positions are given in screen pixels (320x180, top-left = 0,0) and kept pixel-sized
/// even when the FOV widens during a boost.
/// </summary>
public class KartHUD : MonoBehaviour
{
    public Camera cam;
    [Header("Sprites")]
    public Sprite[] digits = new Sprite[10];
    public Sprite[] places = new Sprite[4];      // 1ST 2ND 3RD 4TH
    public Sprite[] countdown = new Sprite[4];   // GO 1 2 3
    public Sprite lapLabel, slash, kmh, slot, item, keyE, qPop, keySpace, tokHead;
    [Header("Built at start")]
    public SpriteRenderer center, tokBubble, tok;

    private SpriteRenderer lapL, lapA, lapS, lapB, pos, slotR, itemR, keyER, qR, spaceR, kmhR;
    private SpriteRenderer[] speed = new SpriteRenderer[3];
    private readonly System.Collections.Generic.List<(SpriteRenderer sr, Vector2 px)> all = new System.Collections.Generic.List<(SpriteRenderer, Vector2)>();
    private const float Dist = 1f;
    private Coroutine bannerCo;

    void Awake()
    {
        lapL = Make(lapLabel, 8, 8); lapA = Make(digits[1], 28, 8); lapS = Make(slash, 35, 8); lapB = Make(digits[2], 42, 8);
        pos = Make(places[0], 268, 8);
        slotR = Make(slot, 149, 6); itemR = Make(item, 152, 9); keyER = Make(keyE, 166, 18);
        for (int i = 0; i < 3; i++) speed[i] = Make(digits[0], 272 + i * 7, 166);
        kmhR = Make(kmh, 294, 166);
        qR = Make(qPop, 8, 166); spaceR = Make(keySpace, 8, 152);
        center = Make(null, 160, 70); tok = Make(tokHead, 8, 128); tokBubble = Make(null, 26, 120);
        center.enabled = tok.enabled = tokBubble.enabled = false;
        ShowRace(false);
    }

    SpriteRenderer Make(Sprite s, float x, float y)
    {
        var go = new GameObject("HUD"); go.layer = gameObject.layer;
        go.transform.SetParent(cam.transform, false);
        var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.sortingOrder = 100;
        all.Add((sr, new Vector2(x, y)));
        return sr;
    }

    void LateUpdate()
    {
        // World size of one screen pixel at distance Dist, for the current FOV.
        float u = 2f * Dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / 180f;
        foreach (var (sr, px) in all)
        {
            if (sr.sprite == null) continue;
            Vector2 size = sr.sprite.rect.size;
            float cx = sr == center ? px.x - size.x / 2f : px.x;      // centre banner is centred
            Vector2 c = new Vector2(cx + size.x / 2f, px.y + size.y / 2f);
            sr.transform.localPosition = new Vector3((c.x - 160f) * u, (90f - c.y) * u, Dist);
            sr.transform.localRotation = Quaternion.identity;
            sr.transform.localScale = Vector3.one * u * sr.sprite.pixelsPerUnit;
        }
    }

    public void ShowRace(bool on)
    {
        foreach (var r in new[] { lapL, lapA, lapS, lapB, pos, slotR, kmhR, qR, spaceR, speed[0], speed[1], speed[2] }) r.enabled = on;
        itemR.enabled = keyER.enabled = false;
        if (!on) { center.enabled = false; SetTok(null); }
        else SetSpeed(0f);
    }

    public void SetLap(int lap, int total) { lapA.sprite = digits[Mathf.Clamp(lap, 0, 9)]; lapB.sprite = digits[Mathf.Clamp(total, 0, 9)]; }
    public void SetPosition(int place) => pos.sprite = places[Mathf.Clamp(place, 1, 4) - 1];
    public void SetItem(bool has) { itemR.enabled = keyER.enabled = has && slotR.enabled; }

    public void SetSpeed(float kmh)
    {
        int v = Mathf.Clamp(Mathf.RoundToInt(kmh), 0, 999);
        for (int i = 0; i < 3; i++) { int d = v / (int)Mathf.Pow(10, 2 - i) % 10; speed[i].sprite = digits[d]; speed[i].enabled = slotR.enabled && (d > 0 || i == 2 || v >= Mathf.Pow(10, 2 - i)); }
    }

    /// <summary>3, 2, 1 or 0 (= GO!).</summary>
    public void Countdown(int c) => Banner(countdown[Mathf.Clamp(c, 0, 3)], c == 0 ? 0.7f : 0.75f);

    public void Banner(Sprite s, float seconds)
    {
        if (bannerCo != null) StopCoroutine(bannerCo);
        bannerCo = StartCoroutine(BannerCo(s, seconds));
    }

    IEnumerator BannerCo(Sprite s, float seconds)
    {
        center.sprite = s; center.enabled = true;
        yield return new WaitForSeconds(seconds);
        center.enabled = false;
    }

    /// <summary>Tok's line on the kart screen (null hides Tok).</summary>
    public void SetTok(Sprite line)
    {
        tokBubble.sprite = line;
        tok.enabled = tokBubble.enabled = line != null;
    }
}
