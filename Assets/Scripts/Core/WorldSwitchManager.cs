using System.Collections;
using UnityEngine;

public enum World { Real, Pixel }

public class WorldSwitchManager : MonoBehaviour
{
    public static WorldSwitchManager Instance { get; private set; }

    [Header("World Object Groups")]
    public GameObject[] realWorldOnly;
    public GameObject[] pixelWorldOnly;

    [Header("Transition")]
    public float switchCooldown = 1.2f;
    public float glitchDuration = 0.5f;

    [Header("Final Collision")]
    public float finalCollisionDuration = 15f;

    public World CurrentWorld { get; private set; } = World.Real;
    public bool IsSwitching { get; private set; } = false;
    public bool FinalCollisionActive { get; private set; } = false;

    public event System.Action<World> OnWorldChanged;
    public event System.Action OnGlitchStart;
    public event System.Action OnGlitchEnd;
    public event System.Action OnFinalCollisionStart;

    private float _lastSwitchTime = -999f;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        ApplyWorld(World.Real, instant: true);
    }

    void Update()
    {
        if (FinalCollisionActive) return;
        if (Input.GetKeyDown(KeyCode.Q))
            TrySwitch();
    }

    public void TrySwitch()
    {
        if (IsSwitching) return;
        if (Time.time - _lastSwitchTime < switchCooldown) return;
        StartCoroutine(SwitchCoroutine());
    }

    IEnumerator SwitchCoroutine()
    {
        IsSwitching = true;
        _lastSwitchTime = Time.time;

        OnGlitchStart?.Invoke();
        yield return new WaitForSeconds(glitchDuration * 0.5f);

        World next = CurrentWorld == World.Real ? World.Pixel : World.Real;
        ApplyWorld(next, instant: false);

        yield return new WaitForSeconds(glitchDuration * 0.5f);
        OnGlitchEnd?.Invoke();
        IsSwitching = false;
    }

    void ApplyWorld(World world, bool instant)
    {
        CurrentWorld = world;

        foreach (var obj in realWorldOnly)
            if (obj) obj.SetActive(world == World.Real);

        foreach (var obj in pixelWorldOnly)
            if (obj) obj.SetActive(world == World.Pixel);

        OnWorldChanged?.Invoke(world);
    }

    public void BeginFinalCollision()
    {
        StartCoroutine(FinalCollisionCoroutine());
    }

    IEnumerator FinalCollisionCoroutine()
    {
        FinalCollisionActive = true;
        OnFinalCollisionStart?.Invoke();

        // Both world object groups active simultaneously
        foreach (var obj in realWorldOnly)
            if (obj) obj.SetActive(true);
        foreach (var obj in pixelWorldOnly)
            if (obj) obj.SetActive(true);

        yield return new WaitForSeconds(finalCollisionDuration);
        GameManager.Instance.WinGame();
    }

    // Called by external triggers (e.g. puzzle switches)
    public void ForceWorld(World world)
    {
        if (IsSwitching) return;
        ApplyWorld(world, instant: true);
    }
}
