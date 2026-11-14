using UnityEngine;

/// <summary>
/// Shows a small "HOW TO PLAY" card at the bottom of the screen at the right moments:
///  - In the arcade room until you first hop into the cabinet (WASD / Q / E).
///  - The first time you are inside the screen (A D / SPACE / Q), for a few seconds.
///  - The first time you pop out, the room card again (so you see E = use crank/lever).
/// Cards fade in and out by themselves. No text tutorials needed.
/// </summary>
public class HowToPlay : MonoBehaviour
{
    [SerializeField] private CanvasGroup outsideCard;
    [SerializeField] private CanvasGroup insideCard;
    [SerializeField] private float showSeconds = 7f;

    private bool seenInside, seenPoppedOut;
    private float insideTimer, outsideTimer;
    private GameState.Mode lastMode = GameState.Mode.Hub;

    void Start()
    {
        outsideCard.alpha = 0f;
        insideCard.alpha = 0f;
    }

    void Update()
    {
        GameState gs = GameState.Instance;
        if (gs == null) return;
        GameState.Mode mode = gs.Current;

        if (mode != lastMode)
        {
            if (mode == GameState.Mode.Inside && !seenInside) { seenInside = true; insideTimer = showSeconds; }
            if (mode == GameState.Mode.PoppedOut && !seenPoppedOut) { seenPoppedOut = true; outsideTimer = showSeconds; }
            lastMode = mode;
        }
        insideTimer -= Time.unscaledDeltaTime;
        outsideTimer -= Time.unscaledDeltaTime;

        bool showOutside = (mode == GameState.Mode.Hub && !seenInside) ||
                           (mode == GameState.Mode.PoppedOut && outsideTimer > 0f);
        bool showInside = mode == GameState.Mode.Inside && insideTimer > 0f;

        Fade(outsideCard, showOutside);
        Fade(insideCard, showInside);
    }

    static void Fade(CanvasGroup g, bool show)
    {
        g.alpha = Mathf.MoveTowards(g.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 3f);
    }
}
