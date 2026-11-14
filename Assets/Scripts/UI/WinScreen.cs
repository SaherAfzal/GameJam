using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The results panel: slides in, counts up your time and tickets, then SLAMS down a rank.
///
/// Rank rules (change them in the Inspector):
///   S = every ticket AND time under S Time
///   A = at least 70% of tickets AND time under A Time
///   B = at least 40% of tickets OR time under B Time
///   C = you still popped out - well done!
///
/// Press R to play again.
/// </summary>
public class WinScreen : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform panel;
    [SerializeField] private PixelNumber timeText;
    [SerializeField] private PixelNumber ticketText;
    [SerializeField] private Image rankImage;
    [SerializeField] private GameObject againLabel;
    [SerializeField] private Sprite rankS, rankA, rankB, rankC;

    [Header("Rank rules (seconds)")]
    [SerializeField] private float sTime = 150f;
    [SerializeField] private float aTime = 240f;
    [SerializeField] private float bTime = 360f;

    private InputAction restart;
    private bool canRestart;

    void Awake()
    {
        restart = new InputAction("Restart", InputActionType.Button);
        restart.AddBinding("<Keyboard>/r");
        restart.AddBinding("<Gamepad>/start");
        group.alpha = 0f;
        group.gameObject.SetActive(false);
    }

    void OnEnable() => restart.Enable();
    void OnDisable() => restart.Disable();
    void OnDestroy() => restart.Dispose();

    void Update()
    {
        if (canRestart && restart.WasPressedThisFrame())
        {
            Time.timeScale = 1f;
            Physics2D.gravity = new Vector2(0f, -9.81f);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    public string RankFor(float time, int tickets, int total)
    {
        float share = total > 0 ? (float)tickets / total : 1f;
        if (tickets >= total && time <= sTime) return "S";
        if (share >= 0.7f && time <= aTime) return "A";
        if (share >= 0.4f || time <= bTime) return "B";
        return "C";
    }

    public void Show(float time, int tickets, int total)
    {
        group.gameObject.SetActive(true);
        StartCoroutine(Sequence(time, tickets, total));
    }

    IEnumerator Sequence(float time, int tickets, int total)
    {
        rankImage.enabled = false;
        againLabel.SetActive(false);
        timeText.SetText("00:00");
        ticketText.SetText("00");

        // Fade + slide up with overshoot.
        Vector2 end = panel.anchoredPosition;
        Vector2 start = end + Vector2.down * 900f;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.5f)
        {
            float k = t - 1f;
            float ease = 1f + 2.70158f * k * k * k + 1.70158f * k * k;
            panel.anchoredPosition = Vector2.LerpUnclamped(start, end, ease);
            group.alpha = Mathf.Clamp01(t * 2f);
            yield return null;
        }
        panel.anchoredPosition = end;
        group.alpha = 1f;

        // Count up (with little ticks).
        yield return CountUp(f => timeText.SetText(TicketCounter.FormatTime(time * f)), 0.9f);
        yield return CountUp(f => ticketText.SetText(Mathf.RoundToInt(tickets * f).ToString("00")), 0.6f);
        yield return new WaitForSecondsRealtime(0.3f);

        // RANK - slams down from huge.
        string rank = RankFor(time, tickets, total);
        rankImage.sprite = rank == "S" ? rankS : rank == "A" ? rankA : rank == "B" ? rankB : rankC;
        rankImage.enabled = true;
        RectTransform r = rankImage.rectTransform;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.22f)
        {
            r.localScale = Vector3.one * Mathf.Lerp(4f, 1f, t * t);
            r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-25f, -8f, t));
            yield return null;
        }
        r.localScale = Vector3.one;
        AudioManager.Play("thud");
        AudioManager.Play(rank == "S" ? "star" : "ticket");
        if (Juice.Instance != null) Juice.Instance.Feedback(Juice.Tier.Medium, Camera.main != null ? Camera.main.transform.position : Vector3.zero);
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)   // panel jolt
        {
            panel.anchoredPosition = end + Random.insideUnitCircle * 12f * (1f - t / 0.25f);
            yield return null;
        }
        panel.anchoredPosition = end;

        yield return new WaitForSecondsRealtime(0.5f);
        canRestart = true;
        while (true)   // blinking "[R] PLAY AGAIN"
        {
            againLabel.SetActive(!againLabel.activeSelf);
            yield return new WaitForSecondsRealtime(0.5f);
        }
    }

    IEnumerator CountUp(System.Action<float> set, float duration)
    {
        float nextTick = 0f;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
        {
            set(t);
            if (t >= nextTick) { AudioManager.Play("crank_tick", 0.5f); nextTick += 0.08f; }
            yield return null;
        }
        set(1f);
    }
}
