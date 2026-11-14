using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Menu: POP OUT / Cabinets / Add Warp Pads
/// Adds a glowing floor pad + CabinetWarp to every playable cabinet (hero cabinet, the 3 mini cabinets,
/// TURBO TOKEN) and links it to the cabinet script. Safe to run again (replaces its own pads).
/// Re-run it after rebuilding the mini cabinets or TURBO TOKEN.
/// </summary>
public static class CabinetPadBuilder
{
    [MenuItem("POP OUT/Cabinets/Add Warp Pads")]
    public static void Build()
    {
        if (Application.isPlaying) { Debug.LogWarning("Stop Play mode first."); return; }
        var kip = GameObject.Find("Kip3D").transform;
        var mat = PadMaterial();

        var hero = Object.FindFirstObjectByType<CabinetPortal>();
        var hso = new SerializedObject(hero);
        var landing = (Transform)hso.FindProperty("popOutPoint").objectReferenceValue;
        var screen = ((Renderer)hso.FindProperty("screenRenderer").objectReferenceValue).transform;
        Add(hero, hero.transform, landing.position, screen.position, kip, mat, new Color(0.12f, 0.65f, 0.63f));

        foreach (var mc in Object.FindObjectsByType<MiniCabinet>(FindObjectsSortMode.None))
        {
            var so = new SerializedObject(mc);
            var exit = (Transform)so.FindProperty("exitPoint").objectReferenceValue;
            var dive = (Component)so.FindProperty("diveCamera").objectReferenceValue;
            Add(mc, mc.transform, exit.position, dive.transform.position + dive.transform.forward * 0.5f, kip, mat, new Color(0.91f, 0.28f, 0.61f));
        }

        var kart = Object.FindFirstObjectByType<KartCabinetLink>();
        if (kart != null)
            Add(kart, kart.transform, kart.hopInPoint.position, kart.transform.Find("Screen").position, kip, mat, new Color(1f, 0.7f, 0.28f));

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(kip.gameObject.scene);
        Debug.Log("Warp pads added.");
    }

    static void Add(MonoBehaviour cab, Transform root, Vector3 landing, Vector3 screen, Transform kip, Material mat, Color color)
    {
        var old = root.Find("WarpPad"); if (old) Object.DestroyImmediate(old.gameObject);
        old = root.Find("WarpTarget"); if (old) Object.DestroyImmediate(old.gameObject);

        var pad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        pad.name = "WarpPad"; Object.DestroyImmediate(pad.GetComponent<Collider>());
        pad.transform.SetParent(root, true);
        pad.transform.position = new Vector3(landing.x, 0.03f, landing.z);
        // Lie flat, chevrons pointing at the cabinet.
        Vector3 toCab = root.position - landing; toCab.y = 0f;
        pad.transform.rotation = Quaternion.LookRotation(Vector3.down, toCab.normalized);
        pad.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
        pad.GetComponent<Renderer>().sharedMaterial = mat;
        pad.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        var target = new GameObject("WarpTarget").transform; target.SetParent(root, true); target.position = screen;

        var warp = root.GetComponent<CabinetWarp>();
        if (warp == null) warp = root.gameObject.AddComponent<CabinetWarp>();
        warp.cabinet = cab; warp.kip3D = kip; warp.screenPoint = target; warp.pad = pad.GetComponent<Renderer>(); warp.padColor = color;

        var so = new SerializedObject(cab);
        so.FindProperty("warp").objectReferenceValue = warp;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Material PadMaterial()
    {
        const string p = "Assets/Material/Room/WarpPad.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, p); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Room/pad_ring.png"));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);                         // additive glow
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One); m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }
}
