using System.Collections;
using UnityEngine;

/// <summary>
/// Counts tickets and runs the timer (starts the first time you hop into the cabinet,
/// stops at the win). Shows both on the HUD in the pixel font.
/// </summary>
public class TicketCounter : MonoBehaviour
{
    public static TicketCounter Instance { get; private set; }

    [SerializeField] private GameObject hud;
    [SerializeField] private PixelNumber ticketText;
    [SerializeField] private PixelNumber timeText;
    [SerializeField] private RectTransform ticketIcon;

    public int Collected { get; private set; }
    public int Total { get; private set; }
    public float RunTime { get; private set; }

    private bool running;

    void Awake() => Instance = this;

    void Start()
    {
        Total = FindObjectsByType<Ticket>(FindObjectsSortMode.None).Length;
        Refresh();
    }

    void Update()
    {
        GameState gs = GameState.Instance;
        if (gs == null) return;

        if (!running && gs.Current != GameState.Mode.Hub && gs.Current != GameState.Mode.Win) running = true;
        if (gs.Current == GameState.Mode.Win) running = false;
        if (running) RunTime += Time.deltaTime;

        if (hud != null) hud.SetActive(gs.Current != GameState.Mode.Win);
        if (timeText != null) timeText.SetText(FormatTime(RunTime));
    }

    public void Add()
    {
        Collected++;
        Refresh();
        AudioManager.Play("ticket");
        if (ticketIcon != null) StartCoroutine(Pop(ticketIcon));
    }

    /// <summary>Bonus tickets from the mini-game cabinets.</summary>
    public void AddBonus(int amount)
    {
        Collected += amount;
        Refresh();
        AudioManager.Play("ticket");
        if (ticketIcon != null) StartCoroutine(Pop(ticketIcon));
    }

    void Refresh()
    {
        if (ticketText != null) ticketText.SetText("x" + Collected.ToString("00"));
    }

    public static string FormatTime(float seconds)
    {
        int s = Mathf.FloorToInt(seconds);
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }

    IEnumerator Pop(RectTransform t)
    {
        for (float e = 0f; e < 1f; e += Time.unscaledDeltaTime / 0.25f)
        {
            float k = e - 1f;
            float ease = 1f + 2.70158f * k * k * k + 1.70158f * k * k;
            t.localScale = Vector3.LerpUnclamped(Vector3.one * 1.6f, Vector3.one, ease);
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}
