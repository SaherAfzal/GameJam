using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Three story cards: shown at start, after 1st fragment, and at win.
// Drop this on a Canvas panel and assign the text field.
public class TextCardUI : MonoBehaviour
{
    public static TextCardUI Instance { get; private set; }

    [TextArea(3, 6)]
    public string[] cards = new string[]
    {
        "\"No entrance. No record. Still powered.\"\n— Idris field journal, page 47",
        "The viewfinder turns the room into a game.\nThe game is not finished.",
        "Some places don't want to be forgotten."
    };

    public CanvasGroup panel;
    public TextMeshProUGUI bodyText;
    public float fadeTime = 0.5f;
    public float displayTime = 3f;

    private int _cardIndex = 0;

    void Awake()
    {
        Instance = this;
        if (panel) panel.alpha = 0;
        gameObject.SetActive(false);
    }

    public void ShowNextCard(System.Action onComplete = null)
    {
        if (_cardIndex >= cards.Length) { onComplete?.Invoke(); return; }
        StartCoroutine(ShowCard(cards[_cardIndex++], onComplete));
    }

    public void ShowCard(int index, System.Action onComplete = null)
    {
        if (index >= cards.Length) { onComplete?.Invoke(); return; }
        StartCoroutine(ShowCard(cards[index], onComplete));
    }

    IEnumerator ShowCard(string text, System.Action onComplete)
    {
        gameObject.SetActive(true);
        if (bodyText) bodyText.text = text;

        // Fade in
        yield return Fade(0, 1);
        yield return new WaitForSeconds(displayTime);
        // Fade out
        yield return Fade(1, 0);

        gameObject.SetActive(false);
        onComplete?.Invoke();
    }

    IEnumerator Fade(float from, float to)
    {
        float t = 0;
        while (t < fadeTime)
        {
            t += Time.deltaTime;
            if (panel) panel.alpha = Mathf.Lerp(from, to, t / fadeTime);
            yield return null;
        }
        if (panel) panel.alpha = to;
    }
}
