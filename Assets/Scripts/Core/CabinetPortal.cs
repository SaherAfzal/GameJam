using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Put this on the arcade cabinet. It moves the player between the two worlds:
///
///   Hub / PoppedOut  --Q (near cabinet)-->  dive into the screen  -->  Inside (2D)
///   Inside           --Q-->                 pop out of the screen -->  PoppedOut (3D)
///
/// It also builds the 320x180 RenderTexture that the 2D camera draws into,
/// and puts that texture on the cabinet screen AND on the full-screen RawImage.
/// So the cabinet screen always shows the live pixel game.
///
/// Freezing the 2D world is handled by GameState (it stops stepping 2D physics).
/// </summary>
public class CabinetPortal : MonoBehaviour, IWarpCabinet
{
    [Header("3D side")]
    [Tooltip("The main 3D camera (the one with the CinemachineBrain).")]
    [SerializeField] private Camera mainCamera;

    [Tooltip("A CinemachineCamera placed right in front of the cabinet screen, looking at it.")]
    [SerializeField] private CinemachineCamera diveCamera;

    [Tooltip("The 3D Kip (Starter Assets PlayerArmature). Hidden while Inside.")]
    [SerializeField] private GameObject kip3D;

    [Tooltip("Where 3D Kip appears after popping out. Its blue arrow (Z) should point away from the cabinet.")]
    [SerializeField] private Transform popOutPoint;

    [Tooltip("How close (metres) 3D Kip must be to the cabinet to hop in.")]
    [SerializeField] private float useRange = 2.5f;

    [Tooltip("Floating [Q] key icon shown when Kip can hop in. Optional.")]
    [SerializeField] private GameObject hopInPrompt;

    [Header("2D side")]
    [Tooltip("The orthographic camera that looks at the 2D level at x = 1000.")]
    [SerializeField] private Camera pixelCamera;

    [Tooltip("The MeshRenderer of the cabinet's screen (e.g. a Quad).")]
    [SerializeField] private Renderer screenRenderer;

    [Tooltip("Full-screen UI RawImage that shows the pixel game while Inside.")]
    [SerializeField] private RawImage insideView;

    [Tooltip("Optional: the parent panel (black background) that is shown/hidden together with the view. Leave empty to toggle only the RawImage.")]
    [SerializeField] private GameObject insideRoot;


    [Header("Pixel screen")]
    [SerializeField] private int screenWidth = 320;
    [SerializeField] private int screenHeight = 180;

    [Tooltip("Above 1 makes the screen glow in the dark room (needs Bloom on the Global Volume).")]
    [SerializeField] private float screenBrightness = 1.6f;


    [Header("Transition")]
    [Tooltip("Seconds the camera takes to fly into / out of the screen.")]
    [SerializeField] private float blendTime = 1f;

    [Tooltip("Dive camera priority while diving. Must be higher than Kip's follow camera.")]
    [SerializeField] private int diveActivePriority = 50;

    [Tooltip("Dive camera priority the rest of the time. Must be lower than Kip's follow camera.")]
    [SerializeField] private int diveIdlePriority = 0;

    // Created at runtime so the settings are always right (320x180, Point filter).
    [Header("Warp (optional)")]
    [Tooltip("Floor pad + pixel pull-in / pop-out effect. Leave empty for the plain Q dive.")]
    [SerializeField] private CabinetWarp warp;

    private RenderTexture pixelTexture;

    // Q key (and the Y / Triangle button on a gamepad).
    private InputAction popAction;

    // True while the camera is flying, so Q can't be spammed mid-transition.
    private bool isBusy;

    void Awake()
    {
        popAction = new InputAction("PopOutHopIn", InputActionType.Button);
        popAction.AddBinding("<Keyboard>/q");
        popAction.AddBinding("<Gamepad>/buttonNorth");
    }

    void OnEnable()  => popAction.Enable();
    void OnDisable() => popAction.Disable();

    void Start()
    {
        SetUpRenderTexture();
        SetUpBlendTime();

        // Start in the 3D room.
        ShowInsideView(false);
        diveCamera.Priority = diveIdlePriority;
    }

    void OnDestroy()
    {
        popAction?.Dispose();
        if (pixelTexture != null) pixelTexture.Release();
    }

    void Update()
    {
        GameState.Mode mode = GameState.Instance.Current;

        // Show the floating [Q] icon only when Kip is standing at the cabinet.
        bool canHopIn = !isBusy && IsKipInRange() &&
                        (mode == GameState.Mode.Hub || mode == GameState.Mode.PoppedOut);
        if (hopInPrompt != null)
        {
            // Animated KeyPrompt if there is one, otherwise just switch it on/off.
            if (hopInPrompt.TryGetComponent(out KeyPrompt kp)) kp.SetVisible(canHopIn);
            else hopInPrompt.SetActive(canHopIn);
        }

        if (isBusy || !popAction.WasPressedThisFrame()) return;

        if (canHopIn)
            StartCoroutine(DiveIn());
        else if (mode == GameState.Mode.Inside)
            StartCoroutine(PopOut());
    }

    // ---------------------------------------------------------------- transitions

    // ---- IWarpCabinet: the floor pad in front of the cabinet starts the same dive as Q.
    public bool CanEnterNow
    {
        get { var m = GameState.Instance.Current; return !isBusy && kip3D.activeInHierarchy && (m == GameState.Mode.Hub || m == GameState.Mode.PoppedOut); }
    }
    public void EnterFromPad() { if (CanEnterNow) StartCoroutine(DiveIn()); }

    IEnumerator DiveIn()
    {
        isBusy = true;
        if (warp != null) yield return warp.PullIn();        // Kip breaks into pixels that stream into the screen

        // 1. Fly the 3D camera into the screen (CinemachineBrain blends to the higher priority).
        diveCamera.Priority = diveActivePriority;
        AudioManager.Play("pop_in");
        yield return new WaitForSeconds(blendTime);

        // 2. Swap to the 2D view: hide 3D Kip, turn off the 3D camera, show the RawImage.
        kip3D.SetActive(false);
        if (warp != null) warp.Restore();
        ShowInsideView(true);

        // 3. Un-freeze the 2D world (GameState starts stepping 2D physics again).
        GameState.Instance.SetMode(GameState.Mode.Inside);

        isBusy = false;
    }

    IEnumerator PopOut()
    {
        isBusy = true;

        // 1. Back to 3D view. The camera is still sitting at the screen (dive camera).
        ShowInsideView(false);
        AudioManager.Play("pop_out");
        if (Juice.Instance != null) Juice.Instance.Feedback(Juice.Tier.Small, popOutPoint.position);

        // 2. Put 3D Kip in front of the cabinet. (Kip is inactive, so moving him is safe
        //    even though he has a CharacterController.)
        kip3D.transform.SetPositionAndRotation(popOutPoint.position, popOutPoint.rotation);
        kip3D.SetActive(true);
        if (warp != null) StartCoroutine(warp.Assemble());    // pixels fly out of the screen and rebuild Kip

        // 3. Freeze the 2D world (unless we're in the final zone).
        GameState.Instance.SetMode(GameState.Mode.PoppedOut);

        // 4. Lower the dive camera so the brain blends back out to Kip's follow camera.
        diveCamera.Priority = diveIdlePriority;
        yield return new WaitForSeconds(blendTime);

        isBusy = false;
    }

    /// <summary>Used by the finale: throws Kip out of the screen no matter where he is.</summary>
    public void ForcePopOut()
    {
        if (GameState.Instance.Current == GameState.Mode.Inside && !isBusy)
            StartCoroutine(PopOut());
    }


    // ---------------------------------------------------------------- helpers

    bool IsKipInRange()
    {
        if (kip3D == null || !kip3D.activeInHierarchy) return false;
        return Vector3.Distance(kip3D.transform.position, transform.position) <= useRange;
    }

    /// <summary>true = show the 2D game full-screen. false = show the 3D room.</summary>
    /// <summary>true = show the 2D game full-screen. false = show the 3D room.</summary>
    void ShowInsideView(bool inside)
    {
        GameObject root = insideRoot != null ? insideRoot : insideView.gameObject;
        root.SetActive(inside);
        insideView.gameObject.SetActive(inside);
        mainCamera.enabled = !inside; // the AudioListener stays on, so 3D sound keeps working
    }

    void SetUpRenderTexture()
    {
        pixelTexture = new RenderTexture(screenWidth, screenHeight, 24)
        {
            name = "PixelScreenRT",
            filterMode = FilterMode.Point,          // crisp pixels, no blur
            wrapMode = TextureWrapMode.Clamp
        };
        pixelTexture.Create();

        // The 2D camera draws into the texture instead of the monitor.
        pixelCamera.orthographic = true;
        pixelCamera.targetTexture = pixelTexture;

        // Cabinet screen. ".material" makes a copy, so the original material asset is untouched.
        Material screenMat = screenRenderer.material;
        if (screenMat.HasProperty("_BaseMap")) screenMat.SetTexture("_BaseMap", pixelTexture); // URP shaders
        else screenMat.mainTexture = pixelTexture;
        if (screenMat.HasProperty("_BaseColor")) screenMat.SetColor("_BaseColor", Color.white * screenBrightness); // > 1 = glows with Bloom

        // Full-screen view used while Inside.
        insideView.texture = pixelTexture;
    }

    void SetUpBlendTime()
    {
        // Make the brain's default blend match blendTime, so the timing always lines up.
        if (mainCamera.TryGetComponent(out CinemachineBrain brain))
        {
            brain.DefaultBlend = new CinemachineBlendDefinition(
                CinemachineBlendDefinition.Styles.EaseInOut, blendTime);
        }
        else
        {
            Debug.LogWarning("[CabinetPortal] Main Camera has no CinemachineBrain. Add one!", mainCamera);
        }
    }

#if UNITY_EDITOR
    // Draw the hop-in range in the Scene view.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, useRange);
    }
#endif
}
