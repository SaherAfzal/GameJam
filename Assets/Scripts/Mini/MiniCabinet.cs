using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Put on an extra arcade cabinet that holds a MiniGame.
/// Walk up, press Q: the camera dives into its screen and you play.
/// Press Q again (or finish the round) to pop back out. Bonus tickets go to the HUD.
/// While you play a mini-game, the main POP OUT! game is paused (GameState = Mini).
/// </summary>
public class MiniCabinet : MonoBehaviour, IWarpCabinet
{
    [SerializeField] private MiniGame game;
    [SerializeField] private Transform kip3D;
    [SerializeField] private float useRange = 1.8f;
    [SerializeField] private KeyPrompt prompt;

    [Header("Camera & screen")]
    [SerializeField] private CinemachineCamera diveCamera;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private RawImage insideView;
    [SerializeField] private GameObject insideRoot;
    [SerializeField] private Transform exitPoint;
    [SerializeField] private float blendTime = 1f;

    [Header("Warp (optional)")]
    [SerializeField] private CabinetWarp warp;

    private InputAction q;
    private bool busy, inside;
    private GameState.Mode returnMode;
    private Texture mainGameTexture;

    void Awake()
    {
        q = new InputAction("MiniQ", InputActionType.Button);
        q.AddBinding("<Keyboard>/q");
        q.AddBinding("<Gamepad>/buttonNorth");
    }

    void OnEnable()
    {
        q.Enable();
        if (game != null) game.Finished += HandleFinished;
    }

    void OnDisable()
    {
        q.Disable();
        if (game != null) game.Finished -= HandleFinished;
    }

    void OnDestroy() => q.Dispose();

    void Update()
    {
        GameState gs = GameState.Instance;
        if (gs == null) return;

        bool canEnter = !busy && !inside &&
                        (gs.Current == GameState.Mode.Hub || gs.Current == GameState.Mode.PoppedOut) &&
                        KipInRange();
        if (prompt != null) prompt.SetVisible(canEnter);

        if (!q.WasPressedThisFrame() || busy) return;
        if (canEnter) StartCoroutine(Enter());
        else if (inside) StartCoroutine(Exit(0f));
    }

    // ---- IWarpCabinet: stepping on the floor pad starts the same dive as Q.
    public bool CanEnterNow
    {
        get { var gs = GameState.Instance; return gs != null && !busy && !inside && kip3D.gameObject.activeInHierarchy && (gs.Current == GameState.Mode.Hub || gs.Current == GameState.Mode.PoppedOut); }
    }
    public void EnterFromPad() { if (CanEnterNow) StartCoroutine(Enter()); }

    bool KipInRange()
    {
        if (kip3D == null || !kip3D.gameObject.activeInHierarchy) return false;
        Vector3 d = kip3D.position - transform.position; d.y = 0f;
        return d.magnitude <= useRange;
    }

    void HandleFinished(int bonus)
    {
        if (TicketCounter.Instance != null && bonus > 0) TicketCounter.Instance.AddBonus(bonus);
        if (inside && !busy) StartCoroutine(Exit(2f));
    }

    IEnumerator Enter()
    {
        busy = true;
        returnMode = GameState.Instance.Current;
        if (warp != null) yield return warp.PullIn();
        diveCamera.Priority = 50;
        AudioManager.Play("pop_in");
        yield return new WaitForSeconds(blendTime);

        kip3D.gameObject.SetActive(false);
        if (warp != null) warp.Restore();
        mainGameTexture = insideView.texture;
        insideView.texture = game.ScreenTexture;
        insideView.rectTransform.localRotation = Quaternion.identity;
        insideRoot.SetActive(true);
        insideView.gameObject.SetActive(true);
        mainCamera.enabled = false;
        GameState.Instance.SetMode(GameState.Mode.Mini);
        game.Play();

        inside = true;
        busy = false;
    }

    IEnumerator Exit(float delay)
    {
        busy = true;
        yield return new WaitForSeconds(delay);

        game.StopToDemo();
        insideRoot.SetActive(false);
        insideView.texture = mainGameTexture;
        mainCamera.enabled = true;
        kip3D.SetPositionAndRotation(exitPoint.position, exitPoint.rotation);
        kip3D.gameObject.SetActive(true);
        if (warp != null) StartCoroutine(warp.Assemble());
        GameState.Instance.SetMode(returnMode);
        AudioManager.Play("pop_out");
        diveCamera.Priority = 0;
        yield return new WaitForSeconds(blendTime);

        inside = false;
        busy = false;
    }
}
