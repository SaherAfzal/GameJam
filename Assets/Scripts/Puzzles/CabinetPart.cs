using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Base class for things you can use on the REAL cabinet while popped out
/// (the crank, the tilt lever). It handles the boring shared stuff:
///
///  - Is 3D Kip close enough?        -> show the floating [E] icon
///  - Glow: soft pulse while popped out, bright pulse when Kip is in range
///  - E pressed                      -> run Use() (written by the child class)
///  - OnUsed event                   -> other scripts (FinalDoor, Tok) can listen
///
/// Child classes only write Use().
/// </summary>
public abstract class CabinetPart : MonoBehaviour
{
    [Header("Using it")]
    [SerializeField] protected Transform kip3D;
    [SerializeField] private float useRange = 1.7f;
    [SerializeField] private float cooldown = 0.3f;

    [Header("Glow & prompt")]
    [SerializeField] private Renderer[] glowRenderers;
    [SerializeField] private Color glowColor = new Color(1f, 0.83f, 0.3f);
    [SerializeField] private KeyPrompt prompt;

    /// <summary>Fired the moment the part does its job.</summary>
    public event Action OnUsed;

    protected bool busy;
    private InputAction useAction;
    private Material[] glowMats;
    private float glow;

    protected virtual void Awake()
    {
        useAction = new InputAction("UsePart", InputActionType.Button);
        useAction.AddBinding("<Keyboard>/e");
        useAction.AddBinding("<Gamepad>/buttonWest");

        glowMats = new Material[glowRenderers.Length];
        for (int i = 0; i < glowRenderers.Length; i++)
        {
            glowMats[i] = glowRenderers[i].material;     // own copy, so only this part glows
            glowMats[i].EnableKeyword("_EMISSION");
        }
    }

    protected virtual void OnEnable()  => useAction.Enable();
    protected virtual void OnDisable() => useAction.Disable();
    protected virtual void OnDestroy() => useAction.Dispose();

    protected virtual void Update()
    {
        GameState gs = GameState.Instance;
        bool poppedOut = gs != null && gs.Current == GameState.Mode.PoppedOut;
        bool canUse = poppedOut && !busy && KipInRange();

        if (prompt != null) prompt.SetVisible(canUse);

        // Glow: dim while inside, gentle pulse when popped out, strong pulse when reachable.
        float wanted = canUse ? 1f : (poppedOut ? 0.4f : 0.12f);
        glow = Mathf.MoveTowards(glow, wanted, Time.deltaTime * 3f);
        float pulse = glow * (0.75f + 0.25f * Mathf.Sin(Time.time * 6f));
        foreach (Material m in glowMats) m.SetColor("_EmissionColor", glowColor * (pulse * 4f));

        if (canUse && useAction.WasPressedThisFrame())
            StartCoroutine(UseRoutine());
    }

    IEnumerator UseRoutine()
    {
        busy = true;
        yield return Use();
        yield return new WaitForSeconds(cooldown);
        busy = false;
    }

    /// <summary>What happens when the player presses E. Call RaiseUsed() at the key moment.</summary>
    protected abstract IEnumerator Use();

    protected void RaiseUsed() => OnUsed?.Invoke();

    bool KipInRange()
    {
        if (kip3D == null || !kip3D.gameObject.activeInHierarchy) return false;
        Vector3 d = kip3D.position - transform.position;
        d.y = 0f;
        return d.magnitude <= useRange;
    }

    // ------------------------------------------------------------ easing helpers for children

    protected static float EaseInOut(float t) => t * t * (3f - 2f * t);
    protected static float EaseIn(float t) => t * t * t;
    protected static float EaseOutBack(float t)
    {
        float k = t - 1f;
        return 1f + 2.70158f * k * k * k + 1.70158f * k * k;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = glowColor;
        Gizmos.DrawWireSphere(transform.position, useRange);
    }
#endif
}
