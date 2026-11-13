using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WinScreen : MonoBehaviour
{
    public TextMeshProUGUI timeText;
    public TextMeshProUGUI ratingText;
    public Button restartButton;

    void Start()
    {
        float t = PlayerPrefs.GetFloat("LastRunTime", 0);
        if (timeText) timeText.text = $"Time: {FormatTime(t)}";
        if (ratingText) ratingText.text = GetRating(t);
        if (restartButton) restartButton.onClick.AddListener(Restart);
    }

    string FormatTime(float seconds)
    {
        int m = Mathf.FloorToInt(seconds / 60);
        int s = Mathf.FloorToInt(seconds % 60);
        return $"{m:00}:{s:00}";
    }

    string GetRating(float seconds)
    {
        if (seconds < 120) return "S — GLITCH MASTER";
        if (seconds < 240) return "A — SIGNAL RESTORED";
        if (seconds < 360) return "B — STATIC CLEARED";
        return "C — SIGNAL LOST";
    }

    void Restart()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("GameScene");
    }
}
