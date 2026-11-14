using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Builds "KartCabinet": a sit-down racing cabinet for TURBO TOKEN, standing on the open floor
/// to the left of the hero cabinet. Called by KartWorldBuilder (menu POP OUT / Kart / A).
///
/// Front of the cabinet = local -Z (screen and seat face the room camera).
/// Named parts used by later steps:
///   SteeringWheel (rotates around its local Z), GearLeverPivot (tilts around local X),
///   HeadlightSwitch/Toggle, WinLight (off), KartSpeaker, PromptAnchor, HopInPoint.
/// </summary>
public static class KartCabinetBuilder
{
    static readonly Vector3 Pos = new Vector3(-4.2f, 0f, 5.0f);
    const float Yaw = -20f;   // turned a little toward the middle of the room

    public static void Build(RenderTexture rt, Dictionary<string, Material> unused)
    {
        var root = new GameObject("KartCabinet").transform;
        root.position = Pos; root.rotation = Quaternion.Euler(0f, Yaw, 0f);

        Material plum = KartWorldBuilder.Mat("Plum"), teal = KartWorldBuilder.Mat("Teal"), amber = KartWorldBuilder.Mat("Amber");
        Material mag = KartWorldBuilder.Mat("Magenta"), cream = KartWorldBuilder.Mat("Cream"), dark = KartWorldBuilder.Mat("Dark");

        // Body
        Part(root, "Base", new Vector3(0f, 0.075f, -0.75f), new Vector3(1.6f, 0.15f, 3.1f), plum, true);
        Part(root, "Tower", new Vector3(0f, 1.15f, 0.45f), new Vector3(1.5f, 2.3f, 0.9f), plum, true);
        Part(root, "StripeL", new Vector3(-0.765f, 1.15f, 0.45f), new Vector3(0.03f, 2.1f, 0.7f), teal, false);
        Part(root, "StripeR", new Vector3(0.765f, 1.15f, 0.45f), new Vector3(0.03f, 2.1f, 0.7f), teal, false);
        Part(root, "Trim", new Vector3(0f, 0.16f, -0.75f), new Vector3(1.62f, 0.04f, 3.12f), amber, false);

        // Screen (shows the kart camera) inside a bezel, tilted back a little.
        Quaternion tilt = Quaternion.Euler(-8f, 0f, 0f);
        Part(root, "Bezel", new Vector3(0f, 1.62f, -0.02f), new Vector3(1.3f, 0.86f, 0.06f), dark, false, tilt);
        var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
        screen.name = "Screen"; Object.DestroyImmediate(screen.GetComponent<Collider>());
        screen.transform.SetParent(root, false);
        screen.transform.localPosition = new Vector3(0f, 1.62f, -0.056f); screen.transform.localRotation = tilt;
        screen.transform.localScale = new Vector3(1.16f, 0.6525f, 1f);
        screen.GetComponent<Renderer>().sharedMaterial = ScreenMat(rt);

        // Marquee (dark until the race is won - step F turns its emission on).
        Part(root, "MarqueeBox", new Vector3(0f, 2.48f, 0.3f), new Vector3(1.5f, 0.38f, 1.2f), plum, false);
        var marquee = GameObject.CreatePrimitive(PrimitiveType.Quad);
        marquee.name = "Marquee"; Object.DestroyImmediate(marquee.GetComponent<Collider>());
        marquee.transform.SetParent(root, false);
        marquee.transform.localPosition = new Vector3(0f, 2.48f, -0.305f);
        marquee.transform.localScale = new Vector3(1.4f, 0.35f, 1f);
        marquee.GetComponent<Renderer>().sharedMaterial = MarqueeMat();

        // Dashboard, steering wheel, headlight switch, pedals.
        Part(root, "Dash", new Vector3(0f, 1.0f, -0.28f), new Vector3(1.4f, 0.3f, 0.7f), plum, true, Quaternion.Euler(15f, 0f, 0f));
        Part(root, "DashTrim", new Vector3(0f, 1.12f, -0.62f), new Vector3(1.4f, 0.04f, 0.06f), amber, false, Quaternion.Euler(15f, 0f, 0f));
        Part(root, "Column", new Vector3(0f, 1.06f, -0.66f), new Vector3(0.09f, 0.09f, 0.36f), dark, false, Quaternion.Euler(35f, 0f, 0f));
        var wheel = new GameObject("SteeringWheel").transform;
        wheel.SetParent(root, false); wheel.localPosition = new Vector3(0f, 1.13f, -0.82f);
        wheel.localRotation = Quaternion.Euler(-35f, 0f, 0f);       // faces the seat; step E spins it around local Z
        var ring = new GameObject("Ring"); ring.transform.SetParent(wheel, false);
        ring.AddComponent<MeshFilter>().sharedMesh = Torus(0.24f, 0.035f, 20, 6);
        ring.AddComponent<MeshRenderer>().sharedMaterial = mag;
        Part(wheel, "SpokeH", Vector3.zero, new Vector3(0.46f, 0.04f, 0.03f), cream, false);
        Part(wheel, "SpokeV", new Vector3(0f, -0.11f, 0f), new Vector3(0.04f, 0.22f, 0.03f), cream, false);
        Part(wheel, "Hub", Vector3.zero, new Vector3(0.1f, 0.1f, 0.06f), amber, false);

        var sw = new GameObject("HeadlightSwitch").transform;
        sw.SetParent(root, false); sw.localPosition = new Vector3(0.5f, 1.15f, -0.45f); sw.localRotation = Quaternion.Euler(15f, 0f, 0f);
        Part(sw, "Plate", Vector3.zero, new Vector3(0.16f, 0.03f, 0.12f), dark, false);
        Part(sw, "Toggle", new Vector3(0f, 0.04f, 0.02f), new Vector3(0.03f, 0.09f, 0.03f), cream, false, Quaternion.Euler(-30f, 0f, 0f));
        Part(sw, "Lamp", new Vector3(-0.1f, 0.02f, 0f), new Vector3(0.04f, 0.04f, 0.04f), KartWorldBuilder.Mat("BulbOff"), false);
        Part(root, "PedalL", new Vector3(-0.16f, 0.24f, -0.55f), new Vector3(0.12f, 0.04f, 0.2f), amber, false, Quaternion.Euler(-30f, 0f, 0f));
        Part(root, "PedalR", new Vector3(0.16f, 0.24f, -0.55f), new Vector3(0.12f, 0.04f, 0.2f), amber, false, Quaternion.Euler(-30f, 0f, 0f));

        // Seat + gear lever on the right of the seat.
        Part(root, "SeatBase", new Vector3(0f, 0.4f, -1.45f), new Vector3(0.85f, 0.5f, 0.8f), plum, true);
        Part(root, "Cushion", new Vector3(0f, 0.69f, -1.45f), new Vector3(0.8f, 0.1f, 0.75f), mag, false);
        Part(root, "SeatBack", new Vector3(0f, 1.05f, -1.88f), new Vector3(0.85f, 0.95f, 0.15f), mag, true, Quaternion.Euler(-12f, 0f, 0f));
        Part(root, "Headrest", new Vector3(0f, 1.62f, -1.98f), new Vector3(0.5f, 0.22f, 0.15f), plum, false, Quaternion.Euler(-12f, 0f, 0f));
        Part(root, "GearConsole", new Vector3(0.62f, 0.38f, -1.25f), new Vector3(0.26f, 0.6f, 0.6f), plum, true);
        Part(root, "GearGate", new Vector3(0.62f, 0.685f, -1.25f), new Vector3(0.2f, 0.02f, 0.45f), dark, false);
        var lever = new GameObject("GearLeverPivot").transform;
        lever.SetParent(root, false); lever.localPosition = new Vector3(0.62f, 0.7f, -1.25f);
        lever.localRotation = Quaternion.Euler(-25f, 0f, 0f);       // P (back). Step E tilts it to D (forward).
        Part(lever, "Stick", new Vector3(0f, 0.18f, 0f), new Vector3(0.04f, 0.36f, 0.04f), cream, false);
        var knob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        knob.name = "Knob"; Object.DestroyImmediate(knob.GetComponent<Collider>());
        knob.transform.SetParent(lever, false); knob.transform.localPosition = new Vector3(0f, 0.38f, 0f); knob.transform.localScale = Vector3.one * 0.12f;
        knob.GetComponent<Renderer>().sharedMaterial = amber;

        // Lights, sound and anchors for later steps.
        var glow = new GameObject("ScreenGlow").AddComponent<Light>();
        glow.transform.SetParent(root, false); glow.transform.localPosition = new Vector3(0f, 1.6f, -0.7f);
        glow.type = LightType.Point; glow.range = 2.6f; glow.intensity = 0.9f; glow.color = new Color(1f, 0.8f, 0.62f);
        var win = new GameObject("WinLight").AddComponent<Light>();
        win.transform.SetParent(root, false); win.transform.localPosition = new Vector3(0f, 2.7f, -0.9f);
        win.type = LightType.Point; win.range = 5f; win.intensity = 3f; win.color = KartWorldBuilder.Hex("FFB347"); win.enabled = false;
        Anchor(root, "KartSpeaker", new Vector3(0f, 1.6f, 0f));
        Anchor(root, "PromptAnchor", new Vector3(0f, 2.95f, -0.3f));
        Anchor(root, "HopInPoint", new Vector3(-1.15f, 1.0f, -1.3f));
    }

    static GameObject Part(Transform parent, string name, Vector3 pos, Vector3 size, Material m, bool collider, Quaternion? rot = null)
    {
        var go = KartWorldBuilder.Box(parent, name, pos, size, m, rot);
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static void Anchor(Transform parent, string name, Vector3 pos)
    { var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = pos; }

    static Material ScreenMat(RenderTexture rt)
    {
        string p = "Assets/Kart/Materials/Kart_Screen.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, p); }
        m.SetTexture("_BaseMap", rt); m.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MarqueeMat()
    {
        string p = "Assets/Kart/Materials/Kart_Marquee.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, p); }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Kart/Art/marquee_turbo.png");
        m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", new Color(0.35f, 0.35f, 0.35f));   // unpowered: dim
        m.SetTexture("_EmissionMap", tex); m.SetColor("_EmissionColor", Color.black);
        m.EnableKeyword("_EMISSION"); m.SetFloat("_Smoothness", 0.2f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Mesh Torus(float r, float tube, int seg, int sides)
    {
        string p = "Assets/Kart/Meshes/WheelRing.asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(p); if (old != null) AssetDatabase.DeleteAsset(p);
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i <= seg; i++)
            for (int j = 0; j <= sides; j++)
            {
                float a = i * Mathf.PI * 2f / seg, b = j * Mathf.PI * 2f / sides;
                Vector3 c = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                v.Add(c * (r + tube * Mathf.Cos(b)) + Vector3.forward * tube * Mathf.Sin(b));
            }
        for (int i = 0; i < seg; i++)
            for (int j = 0; j < sides; j++)
            {
                int a = i * (sides + 1) + j, b = a + sides + 1;
                t.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 });
            }
        var m = new Mesh { name = "WheelRing" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals();
        AssetDatabase.CreateAsset(m, p);
        return m;
    }
}
