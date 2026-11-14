using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>A cabinet that Kip can be pulled into (CabinetPortal, MiniCabinet, KartCabinetLink).</summary>
public interface IWarpCabinet
{
    bool CanEnterNow { get; }
    void EnterFromPad();
}

/// <summary>
/// "Between two worlds" transition for every cabinet:
///  - A glowing PAD on the floor in front of the cabinet. Step on it -> you get pulled in (no key needed).
///    After popping out you land on the pad, so it only re-arms once you've stepped off it.
///  - PullIn: Kip breaks into blocky pixels that stream into the screen (feet first, hat LAST).
///  - Assemble: when popping out, pixels fly out of the screen and snap back together into Kip.
/// Q still works too, exactly as before.
/// </summary>
public class CabinetWarp : MonoBehaviour
{
    public MonoBehaviour cabinet;            // must implement IWarpCabinet
    public Transform kip3D;
    public Transform screenPoint;            // centre of the cabinet screen
    public Renderer pad;
    public float padRadius = 0.75f;
    public Color padColor = new Color(0.91f, 0.28f, 0.61f);
    public float pullSeconds = 1.1f, assembleSeconds = 0.9f, voxelSize = 0.07f;

    private bool armed = true;
    private Material padMat;
    private readonly List<Renderer> hidden = new List<Renderer>();
    private Behaviour controller;

    IWarpCabinet Cab => cabinet as IWarpCabinet;

    void Start()
    {
        if (pad != null) padMat = pad.material;
        controller = kip3D != null ? kip3D.GetComponent("PlayerController") as Behaviour : null;
    }

    void Update()
    {
        if (Cab == null || kip3D == null) return;
        bool on = false;
        if (kip3D.gameObject.activeInHierarchy && pad != null)
        {
            Vector3 d = kip3D.position - pad.transform.position; d.y = 0f;
            on = d.magnitude < padRadius;
        }
        if (!on && kip3D.gameObject.activeInHierarchy) armed = true;          // stepped off -> ready again
        bool ready = armed && Cab.CanEnterNow;
        if (on && ready) { armed = false; Cab.EnterFromPad(); }

        if (padMat != null)
        {
            float glow = ready ? 1.2f + 0.8f * Mathf.Sin(Time.time * 4f) : 0.25f;
            Color c = padColor * glow; c.a = ready ? 0.9f : 0.35f;
            padMat.SetColor("_BaseColor", c);
            pad.transform.Rotate(0f, 0f, 30f * Time.deltaTime, Space.Self);
        }
    }

    // ------------------------------------------------------------------ into the screen

    /// <summary>Kip turns into pixels that stream into the screen. Call Restore() after hiding Kip.</summary>
    public IEnumerator PullIn()
    {
        if (controller != null) controller.enabled = false;
        AudioManager.Play("whoosh");
        var parts = Parts();
        float step = pullSeconds * 0.7f / Mathf.Max(1, parts.Count);
        foreach (var r in parts)
        {
            Spawn(r.bounds, r.sharedMaterial, true);
            r.enabled = false; hidden.Add(r);
            yield return new WaitForSeconds(step);
        }
        yield return new WaitForSeconds(pullSeconds * 0.35f);
    }

    /// <summary>Turn Kip's renderers back on (while he's hidden inside the cabinet) for next time.</summary>
    public void Restore()
    {
        foreach (var r in hidden) if (r != null) r.enabled = true;
        hidden.Clear();
        if (controller != null) controller.enabled = true;
    }

    // ------------------------------------------------------------------ out of the screen

    /// <summary>Kip was just placed in front of the cabinet: rebuild him from pixels flying out of the screen.</summary>
    public IEnumerator Assemble()
    {
        armed = false;                                                          // he lands on the pad: don't pull him straight back
        if (controller != null) controller.enabled = false;
        var parts = Parts();
        var bounds = new List<Bounds>();
        foreach (var r in parts) { bounds.Add(r.bounds); r.enabled = false; }
        float step = assembleSeconds * 0.6f / Mathf.Max(1, parts.Count);
        for (int i = 0; i < parts.Count; i++)
        {
            Spawn(bounds[i], parts[i].sharedMaterial, false);
            StartCoroutine(ShowLater(parts[i], 0.45f));
            yield return new WaitForSeconds(step);
        }
        yield return new WaitForSeconds(0.5f);
        foreach (var r in parts) r.enabled = true;
        if (controller != null) controller.enabled = true;
    }

    IEnumerator ShowLater(Renderer r, float s) { yield return new WaitForSeconds(s); if (r != null) r.enabled = true; }

    // ------------------------------------------------------------------ pixels

    /// <summary>Kip's visible parts, bottom to top, hat (and anything under it) last.</summary>
    List<Renderer> Parts()
    {
        var list = new List<Renderer>();
        foreach (var r in kip3D.GetComponentsInChildren<Renderer>()) if (r.enabled && !(r is ParticleSystemRenderer)) list.Add(r);
        Transform hat = null;
        foreach (var t in kip3D.GetComponentsInChildren<Transform>()) if (t.name == "Hat") { hat = t; break; }
        list.Sort((a, b) =>
        {
            bool ha = hat != null && a.transform.IsChildOf(hat), hb = hat != null && b.transform.IsChildOf(hat);
            if (ha != hb) return ha ? 1 : -1;
            return a.bounds.center.y.CompareTo(b.bounds.center.y);
        });
        return list;
    }

    void Spawn(Bounds b, Material m, bool intoScreen)
    {
        Vector3 s = b.size;
        int n = Mathf.Clamp(Mathf.RoundToInt(s.x * s.y * s.z * 900f), 3, 22);
        for (int i = 0; i < n; i++)
        {
            Vector3 p = b.center + Vector3.Scale(s, new Vector3(Random.value - 0.5f, Random.value - 0.5f, Random.value - 0.5f));
            StartCoroutine(intoScreen ? Fly(p, screenPoint.position, m, true) : Fly(screenPoint.position, p, m, false));
        }
    }

    IEnumerator Fly(Vector3 from, Vector3 to, Material m, bool accelerate)
    {
        var v = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(v.GetComponent<Collider>());
        v.GetComponent<Renderer>().sharedMaterial = m;
        v.transform.localScale = Vector3.one * voxelSize;
        float spin = Random.Range(-1f, 1f) * 5f, dur = Random.Range(0.4f, 0.6f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / dur)
        {
            float e = accelerate ? t * t * t : 1f - Mathf.Pow(1f - t, 3f);      // into the screen: speed up; out: slow down
            Vector3 swirl = Quaternion.AngleAxis(spin * t * 120f, to - from) * (Vector3.up * 0.3f * Mathf.Sin(t * Mathf.PI));
            v.transform.position = Vector3.Lerp(from, to, e) + swirl;
            v.transform.localScale = Vector3.one * voxelSize * (accelerate ? Mathf.Lerp(1f, 0.3f, t) : Mathf.Lerp(0.3f, 1f, t));
            yield return null;
        }
        Destroy(v);
    }
}
