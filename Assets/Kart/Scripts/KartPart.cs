using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Base for the real cabinet parts of TURBO TOKEN (gear lever, steering wheel, headlight switch).
/// Usable only when the player has POPPED OUT of the kart game and Kip stands close.
/// The part glows softly and shows a floating [E] while it is the current objective.
/// </summary>
public abstract class KartPart : MonoBehaviour
{
    public Transform kip3D;
    public float useRange = 1.7f;
    public KeyPrompt prompt;
    public Renderer[] glowRenderers;
    public Color glowColor = new Color(1f, 0.7f, 0.28f);

    [Header("State")]
    public bool isObjective;   // set by KartPuzzleManager
    public bool done;

    protected bool Usable { get; private set; }
    protected bool EHeld => Keyboard.current != null && Keyboard.current.eKey.isPressed;
    protected bool EPressed => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;

    private Material[] glowMats;

    protected virtual void Start()
    {
        glowMats = new Material[glowRenderers.Length];
        for (int i = 0; i < glowRenderers.Length; i++)
        {
            glowMats[i] = glowRenderers[i].material;              // own copy, so only this part glows
            glowMats[i].EnableKeyword("_EMISSION");
        }
    }

    void Update()
    {
        var link = KartCabinetLink.Instance;
        bool near = kip3D != null && kip3D.gameObject.activeInHierarchy &&
                    Vector3.Distance(kip3D.position, transform.position) <= useRange;
        Usable = !done && isObjective && link != null && link.PoppedOut && near;
        if (prompt != null) prompt.SetVisible(Usable);

        float pulse = !done && isObjective && link != null && link.PoppedOut ? 0.6f + 0.4f * Mathf.Sin(Time.time * 5f) : 0f;
        foreach (var m in glowMats) m.SetColor("_EmissionColor", glowColor * pulse * 1.6f);

        Tick();
    }

    /// <summary>Per-frame logic of the part (check Usable, EHeld / EPressed).</summary>
    protected abstract void Tick();
}
