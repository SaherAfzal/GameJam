using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// POP OUT! title screen (Opening scene).
///  1. Letters bounce in one by one, the "O" glows like a coin, the "!" flashes once.
///  2. Subtitle fades in, "PRESS ANY KEY" blinks.
///  3. Any key -> START / SETTINGS / QUIT (START selected, gentle pulse).
/// START hands over to WalkCinematic (step 2). If there is none yet, it loads the main scene.
/// The title camera slowly drifts toward the arcade the whole time.
/// </summary>
public class TitleScreen : MonoBehaviour
{
    [Header("Title")]
    public RectTransform[] letters;
    public int coinLetter = 1;            // the "O" in POP
    public Image coinGlow;
    public int bangLetter = 6;            // "!"
    public CanvasGroup subtitle, pressAnyKey, titleGroup;
    public float letterDelay = 0.12f, letterDrop = 0.5f;

    [Header("Menu")]
    public CanvasGroup menu;
    public Button startButton, settingsButton, quitButton;
    public Sprite idleSprite, selectedSprite;
    public SettingsPanel settings;

    [Header("Camera, audio, hand-off")]
    public Transform titleCamera;          // the Cinemachine camera that drifts
    public float driftSpeed = 0.35f, driftDistance = 14f;
    public AudioSource sfx;
    public AudioClip popClip, moveClip, confirmClip;
    public Image fade;
    public MonoBehaviour walkCinematic;    // WalkCinematic (step 2) - optional
    public string mainSceneName = "SampleScene";

    private bool menuShown, starting, introDone;
    private float drifted;
    private GameObject lastSelected;
    private Vector3[] letterHome;

    void Start()
    {
        OpeningState.Flow = OpeningFlow.Title;
        letterHome = new Vector3[letters.Length];
        for (int i = 0; i < letters.Length; i++) { letterHome[i] = letters[i].anchoredPosition; letters[i].localScale = Vector3.zero; }
        coinGlow.color = new Color(1f, 1f, 1f, 0f);
        subtitle.alpha = pressAnyKey.alpha = 0f;
        SetMenu(false);
        startButton.onClick.AddListener(OnStart);
        settingsButton.onClick.AddListener(() => { Play(confirmClip); settings.Open(); SetMenu(false); });
        quitButton.onClick.AddListener(Quit);
        StartCoroutine(Intro());
    }

    IEnumerator Intro()
    {
        yield return Fade(1f, 0f, 1.2f);
        for (int i = 0; i < letters.Length; i++)
        {
            StartCoroutine(BounceIn(letters[i], letterHome[i]));
            Play(popClip, 0.6f + 0.05f * i);
            yield return new WaitForSeconds(letterDelay);
        }
        yield return new WaitForSeconds(letterDrop);
        StartCoroutine(FlashBang());
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { subtitle.alpha = t; yield return null; }
        subtitle.alpha = 1f;
        introDone = true;
    }

    /// <summary>Drop in from above with an overshoot (ease-out-back) and a squash.</summary>
    IEnumerator BounceIn(RectTransform r, Vector3 home)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / letterDrop)
        {
            float k = t - 1f, e = 1f + 2.70158f * k * k * k + 1.70158f * k * k;
            r.anchoredPosition = Vector2.LerpUnclamped((Vector2)home + Vector2.up * 260f, home, e);
            float squash = 1f + 0.18f * Mathf.Sin(t * Mathf.PI);
            r.localScale = new Vector3(e * squash, e / squash, 1f);
            yield return null;
        }
        r.anchoredPosition = home; r.localScale = Vector3.one;
    }

    /// <summary>The "!" flashes white once and punches bigger.</summary>
    IEnumerator FlashBang()
    {
        var img = letters[bangLetter].GetComponent<Image>();
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
        {
            img.color = Color.Lerp(new Color(2f, 2f, 2f), Color.white, t);
            letters[bangLetter].localScale = Vector3.one * (1f + 0.35f * (1f - t));
            yield return null;
        }
        img.color = Color.white; letters[bangLetter].localScale = Vector3.one;
    }

    void Update()
    {
        // Camera drift toward the arcade.
        if (titleCamera != null && drifted < driftDistance)
        {
            float step = driftSpeed * Time.deltaTime;
            titleCamera.position += titleCamera.forward * step; drifted += step;
        }
        if (starting) return;

        // Coin glow on the "O" + a little coin spin wobble.
        if (introDone)
        {
            coinGlow.color = new Color(1f, 1f, 1f, 0.55f + 0.35f * Mathf.Sin(Time.time * 3f));
            letters[coinLetter].localScale = new Vector3(Mathf.Abs(Mathf.Cos(Time.time * 1.6f)) * 0.25f + 0.75f, 1f, 1f);
        }

        if (!menuShown && !settings.IsOpen)
        {
            pressAnyKey.alpha = subtitle.alpha >= 1f ? (Mathf.Sin(Time.time * 4f) > 0f ? 1f : 0.15f) : 0f;
            bool any = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) ||
                       (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
            if (any && subtitle.alpha >= 1f) { Play(confirmClip); SetMenu(true); }
            return;
        }

        // Selected button: magenta pill + gentle pulse.
        var sel = EventSystem.current.currentSelectedGameObject;
        if (menuShown && sel == null) EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        if (sel != lastSelected && sel != null && menuShown) { Play(moveClip); lastSelected = sel; }
        foreach (var b in new[] { startButton, settingsButton, quitButton })
        {
            bool on = b.gameObject == sel;
            b.image.sprite = on ? selectedSprite : idleSprite;
            b.transform.localScale = Vector3.one * (on ? 1.06f + 0.04f * Mathf.Sin(Time.time * 5f) : 1f);
        }
    }

    void SetMenu(bool on)
    {
        menuShown = on;
        menu.alpha = on ? 1f : 0f;
        menu.interactable = menu.blocksRaycasts = on;
        if (on) { pressAnyKey.alpha = 0f; lastSelected = startButton.gameObject; EventSystem.current.SetSelectedGameObject(startButton.gameObject); }
    }

    public void BackFromSettings() { Play(confirmClip); SetMenu(true); }

    void OnStart()
    {
        if (starting) return;
        starting = true;
        Play(confirmClip);
        StartCoroutine(BeginGame());
    }

    IEnumerator BeginGame()
    {
        // Fade the whole title UI away.
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { titleGroup.alpha = menu.alpha = 1f - t; yield return null; }
        titleGroup.alpha = menu.alpha = 0f; menu.interactable = false;
        if (walkCinematic != null) { walkCinematic.enabled = true; yield break; }   // step 2 takes over
        yield return Fade(0f, 1f, 0.8f);
        OpeningState.Finished = true; OpeningState.Flow = OpeningFlow.Done;
        SceneManager.LoadScene(mainSceneName);
    }

    void Quit()
    {
        Play(confirmClip);
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public IEnumerator Fade(float from, float to, float seconds)
    {
        fade.gameObject.SetActive(true);
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { fade.color = new Color(0.05f, 0.02f, 0.08f, Mathf.Lerp(from, to, t)); yield return null; }
        fade.color = new Color(0.05f, 0.02f, 0.08f, to);
        fade.raycastTarget = to > 0.5f;
    }

    void Play(AudioClip c, float pitch = 1f)
    {
        if (sfx == null || c == null) return;
        sfx.pitch = pitch; sfx.volume = OpeningState.SfxVolume; sfx.PlayOneShot(c);
    }
}
