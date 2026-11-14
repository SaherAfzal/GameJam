using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Connects TURBO TOKEN to the existing POP OUT! flow WITHOUT changing existing code:
/// it only uses GameState's public SetMode (Mini, like the other mini cabinets) and the same
/// full-screen InsideView the other cabinets use.
///   Q at the cabinet  -> dive in (fresh race, or resume after popping out)
///   Q inside          -> pop out: the kart world FREEZES, Kip stands next to the cabinet
///   walk away (>6 m)  -> leave TURBO TOKEN, everything goes back to normal
/// </summary>
public class KartCabinetLink : MonoBehaviour, IWarpCabinet
{
    public static KartCabinetLink Instance { get; private set; }

    public Transform kip3D;
    public Transform hopInPoint;
    public KeyPrompt qPrompt;
    public CinemachineCamera diveCamera;
    public Camera mainCamera;
    public RawImage insideView;
    public GameObject insideRoot;
    public RenderTexture kartScreen;
    public LapManager lap;
    public float useRange = 2.4f;
    public float leaveDistance = 6f;
    public float blendTime = 0.9f;
    public CabinetWarp warp;           // floor pad + pixel pull-in / pop-out (optional)

    enum S { Off, Inside, Popped }
    private S state = S.Off;
    private bool busy;
    private GameState.Mode returnMode;
    private Texture savedTexture;
    private InputAction q;

    public bool Active => state != S.Off;
    public bool Inside => state == S.Inside && !busy;
    public bool PoppedOut => state == S.Popped;

    /// <summary>Kart sounds: full inside, quiet + muffled feel when popped out, silent otherwise.</summary>
    public static float EngineVolume() => Instance == null ? 0f : Instance.state == S.Inside ? 1f : Instance.state == S.Popped ? 0.15f : 0f;

    void Awake() { Instance = this; q = new InputAction("KartQ", binding: "<Keyboard>/q"); q.Enable(); }
    void OnDestroy() { q.Dispose(); KartFreeze.Set(false); }

    void Update()
    {
        var gs = GameState.Instance;
        if (gs == null || busy) return;
        bool near = kip3D.gameObject.activeInHierarchy && Flat(kip3D.position - hopInPoint.position) <= useRange;
        bool canStart = state == S.Off && near && (gs.Current == GameState.Mode.Hub || gs.Current == GameState.Mode.PoppedOut);
        qPrompt.SetVisible(canStart || (state == S.Popped && near));

        if (q.WasPressedThisFrame())
        {
            if (canStart) StartCoroutine(DiveIn(true));
            else if (state == S.Popped && near) StartCoroutine(DiveIn(false));
            else if (state == S.Inside) StartCoroutine(PopOut());
        }
        if (state == S.Popped && Flat(kip3D.position - hopInPoint.position) > leaveDistance) EndSession();
    }

    // ---- IWarpCabinet: the floor pad starts a fresh race, or hops back in after popping out.
    public bool CanEnterNow
    {
        get
        {
            var gs = GameState.Instance;
            if (gs == null || busy || !kip3D.gameObject.activeInHierarchy) return false;
            return (state == S.Off && (gs.Current == GameState.Mode.Hub || gs.Current == GameState.Mode.PoppedOut)) || state == S.Popped;
        }
    }
    public void EnterFromPad() { if (CanEnterNow) StartCoroutine(DiveIn(state == S.Off)); }

    static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

    IEnumerator DiveIn(bool fresh)
    {
        busy = true;
        if (fresh) { returnMode = GameState.Instance.Current; GameState.Instance.SetMode(GameState.Mode.Mini); }
        if (warp != null) yield return warp.PullIn();
        diveCamera.Priority = 60;
        AudioManager.Play("pop_in");
        yield return new WaitForSeconds(blendTime);
        kip3D.gameObject.SetActive(false);
        if (warp != null) warp.Restore();
        savedTexture = insideView.texture;
        insideView.texture = kartScreen;
        insideView.rectTransform.localRotation = Quaternion.identity;
        insideRoot.SetActive(true); insideView.gameObject.SetActive(true);
        mainCamera.enabled = false;
        state = S.Inside;
        if (fresh) lap.BeginPlayerRace();
        KartFreeze.Set(false);
        busy = false;
    }

    IEnumerator PopOut()
    {
        busy = true;
        KartFreeze.Set(true);
        ShowRoom();
        state = S.Popped;
        AudioManager.Play("pop_out");
        if (Juice.Instance != null) Juice.Instance.Feedback(Juice.Tier.Small, hopInPoint.position);
        yield return new WaitForSeconds(blendTime);
        busy = false;
    }

    void ShowRoom()
    {
        insideRoot.SetActive(false);
        if (savedTexture != null) insideView.texture = savedTexture;
        mainCamera.enabled = true;
        kip3D.SetPositionAndRotation(hopInPoint.position, hopInPoint.rotation);
        kip3D.gameObject.SetActive(true);
        if (warp != null) StartCoroutine(warp.Assemble());
        diveCamera.Priority = 0;
    }

    /// <summary>Leave TURBO TOKEN (walked away, or the race is over). The kart screen goes back to demo.</summary>
    public void EndSession()
    {
        if (state == S.Off) return;
        StopAllCoroutines(); busy = false;
        if (state == S.Inside) { ShowRoom(); AudioManager.Play("pop_out"); }
        state = S.Off;
        KartFreeze.Set(false);
        GameState.Instance.SetMode(returnMode);
        lap.StartDemo();
    }
}
