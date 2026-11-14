using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows numbers like "x07" or "01:23" in the game's own pixel font (UI).
/// Give it the glyph sprites for "0123456789:x" in that order, then call SetText().
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class PixelNumber : MonoBehaviour
{
    private const string Chars = "0123456789:x";

    [SerializeField] private Sprite[] glyphs;            // same order as Chars
    [SerializeField] private float pixelScale = 5f;      // 1 font pixel = 5 UI pixels
    [SerializeField] private Color color = Color.white;
    [SerializeField] private string startText = "0";
    [SerializeField] private Color shadowColor = new Color(0.17f, 0.11f, 0.18f, 1f);   // readable on bright and dark

    private readonly List<Image> images = new List<Image>();
    private string current;

    void Awake() => SetText(startText);

    public void SetText(string text)
    {
        if (text == current) return;
        current = text;

        while (images.Count < text.Length)
        {
            var go = new GameObject("Glyph", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = shadowColor;
            shadow.effectDistance = new Vector2(pixelScale, -pixelScale);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            images.Add(img);
        }

        for (int i = 0; i < images.Count; i++)
        {
            bool used = i < text.Length;
            images[i].gameObject.SetActive(used);
            if (!used) continue;
            int index = Chars.IndexOf(text[i]);
            images[i].sprite = index >= 0 ? glyphs[index] : null;
            images[i].color = index >= 0 ? color : Color.clear;
            images[i].rectTransform.sizeDelta = new Vector2(6f, 8f) * pixelScale;
            images[i].rectTransform.anchoredPosition = new Vector2(i * 6f * pixelScale, 0f);
        }
    }
}
