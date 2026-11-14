using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Created at runtime (by OpeningState) when the main game loads right after the opening.
/// Tok makes an entrance: he pops out of the hero cabinet's coin slot, bounces, rolls across the
/// floor spinning like a coin, wobbles to a stop next to Kip and says "FINALLY! A HERO!".
/// Nothing is added to the main scene file and no existing script is changed.
/// </summary>
public class TokGreeting : MonoBehaviour
{
    public float holdSeconds = 3.2f;
    public Vector3 slotOffset = new Vector3(0f, 0.95f, -0.62f);     // coin slot, relative to the hero cabinet
    public Vector3 stopOffset = new Vector3(1.1f, 0f, 0.6f);        // where Tok stops, relative to Kip
    public float size = 0.75f;

    IEnumerator Start()
    {
        // Fade in from the opening's last frame.
        var canvasGo = new GameObject("TokGreetingFade");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 500;
        var fade = new GameObject("Fade", typeof(RectTransform)).AddComponent<Image>();
        fade.transform.SetParent(canvasGo.transform, false);
        var fr = fade.rectTransform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.sizeDelta = Vector2.zero;
        Color c0 = OpeningState.EndedWithFlash ? Color.white : new Color(0.05f, 0.02f, 0.08f);
        fade.color = c0; fade.raycastTarget = false;

        var cab = GameObject.Find("PlayableCabinet");
        var kip = GameObject.Find("Kip3D");
        Sprite headS = Resources.Load<Sprite>("OpeningTok/tok_head"), lineS = Resources.Load<Sprite>("OpeningTok/tok_finally");

        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.9f) { fade.color = new Color(c0.r, c0.g, c0.b, 1f - t); yield return null; }
        Destroy(canvasGo);
        if (cab == null || kip == null || headS == null) { Destroy(gameObject); yield break; }
        yield return new WaitForSeconds(0.4f);

        // Tok as a world-space sprite (always faces the camera).
        var tok = new GameObject("Tok_Entrance").AddComponent<SpriteRenderer>();
        tok.transform.SetParent(transform, false); tok.sprite = headS; tok.sortingOrder = 40;
        Vector3 slot = cab.transform.TransformPoint(slotOffset);
        Vector3 floorStop = kip.transform.position + stopOffset; floorStop.y = size * 0.5f;
        Vector3 landing = Vector3.Lerp(new Vector3(slot.x, size * 0.5f, slot.z), floorStop, 0.25f);

        // 1. Pops out of the coin slot with a "tok".
        if (AudioManager.Instance != null) AudioManager.Play("ticket");
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f) { Place(tok, slot, size * t, 0f); yield return null; }

        // 2. Arcs down to the floor and bounces once.
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
        {
            Vector3 p = Vector3.Lerp(slot, landing, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.35f;
            Place(tok, p, size, t * 6f); yield return null;
        }
        if (AudioManager.Instance != null) AudioManager.Play("land", 0.6f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f) { Place(tok, landing + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.18f, size, 6f + t * 3f); yield return null; }

        // 3. Rolls across the floor spinning like a coin, slowing down, then wobbles to a stop.
        float spin = 9f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f)
        {
            float e = 1f - (1f - t) * (1f - t);
            spin += Time.deltaTime * Mathf.Lerp(16f, 2f, t);
            Place(tok, Vector3.Lerp(landing, floorStop, e), size, spin); yield return null;
        }
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
        {
            float wob = Mathf.Sin(t * 30f) * (1f - t) * 12f;                          // wobble like a settling coin
            Place(tok, floorStop, size, 0f); tok.transform.Rotate(0f, 0f, wob, Space.Self); yield return null;
        }

        // 4. Hops up and says his line.
        var bubble = new GameObject("Tok_Bubble").AddComponent<SpriteRenderer>();
        bubble.transform.SetParent(transform, false); bubble.sprite = lineS; bubble.sortingOrder = 41;
        if (AudioManager.Instance != null) AudioManager.Play("tok");
        Vector3 up = floorStop + Vector3.up * 0.55f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
        {
            float k = t - 1f, e = 1f + 2.70158f * k * k * k + 1.70158f * k * k;        // pop with overshoot
            Place(tok, Vector3.Lerp(floorStop, up, t), size, 0f);
            PlaceBubble(bubble, tok.transform.position, 0.34f * e);
            yield return null;
        }
        for (float t = 0f; t < holdSeconds; t += Time.deltaTime)
        {
            Place(tok, up + Vector3.up * Mathf.Sin(t * 4f) * 0.06f, size, 0f);
            PlaceBubble(bubble, tok.transform.position, 0.34f);
            yield return null;
        }
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f) { Place(tok, up, size * (1f - t), 0f); PlaceBubble(bubble, tok.transform.position, 0.34f * (1f - t)); yield return null; }
        Destroy(gameObject);
    }

    /// <summary>Billboard toward the camera; the coin "spin" squashes it sideways like a turning coin.</summary>
    void Place(SpriteRenderer s, Vector3 pos, float scale, float spin)
    {
        var cam = Camera.main;
        s.transform.position = pos;
        if (cam != null) s.transform.rotation = cam.transform.rotation;
        float w = Mathf.Abs(Mathf.Cos(spin));
        s.transform.localScale = new Vector3(scale * Mathf.Max(0.12f, w), scale, scale) / (s.sprite.rect.height / s.sprite.pixelsPerUnit);
    }

    void PlaceBubble(SpriteRenderer b, Vector3 tokPos, float scale)
    {
        var cam = Camera.main;
        if (cam != null) b.transform.rotation = cam.transform.rotation;
        Vector3 right = cam != null ? cam.transform.right : Vector3.right;
        b.transform.position = tokPos + Vector3.up * 0.75f + right * 1.4f;
        b.transform.localScale = Vector3.one * scale;
    }
}
