using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public int totalFragments = 3;
    private int _collected = 0;
    private float _startTime;

    public event System.Action<int> OnFragmentCollected;
    public event System.Action OnGameWon;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        _startTime = Time.time;
    }

    public void CollectFragment()
    {
        _collected++;
        OnFragmentCollected?.Invoke(_collected);
        if (_collected >= totalFragments)
            TriggerFinalCollision();
    }

    void TriggerFinalCollision()
    {
        WorldSwitchManager.Instance.BeginFinalCollision();
    }

    public void WinGame()
    {
        float elapsed = Time.time - _startTime;
        PlayerPrefs.SetFloat("LastRunTime", elapsed);
        OnGameWon?.Invoke();
        Invoke(nameof(LoadWinScreen), 2f);
    }

    void LoadWinScreen()
    {
        SceneManager.LoadScene("WinScene");
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public int GetCollected() => _collected;
    public float GetElapsedTime() => Time.time - _startTime;
}
