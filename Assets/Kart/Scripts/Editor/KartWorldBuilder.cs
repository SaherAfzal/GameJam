using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu: POP OUT / Kart / Build TURBO TOKEN (world, cabinet, race)
///
/// Builds (or rebuilds) ONLY two new root objects - nothing else in the scene is touched:
///   KartWorld    at x = 5000, layer "Kart": track, grass, walls, tunnel, gap + ramp, decor, sun, kart camera.
///   KartCabinet  a sit-down racing cabinet in the arcade room, showing the kart camera's 320x180 screen.
/// Everything it saves goes into Assets/Kart/... (Materials, Meshes, RenderTexture).
/// </summary>
public static class KartWorldBuilder
{
    const string Root = "Assets/Kart/";
    public const float HalfW = 5f;            // half road width
    const float Curb = 0.8f, Grass = 4f;      // curb width, grass between curb and wall
    static readonly Vector3 WorldPos = new Vector3(5000f, 0f, 0f);

    // Track shape: a closed loop through these points (local, metres). Kart drives in this order.
    static readonly Vector3[] Ctrl = {
        new Vector3(-40,0,0), new Vector3(0,0,0), new Vector3(40,0,0), new Vector3(56,0,8), new Vector3(62,0,32),
        new Vector3(56,0,56), new Vector3(40,0,64), new Vector3(20,0,64), new Vector3(5,0,70), new Vector3(-10,0,64),
        new Vector3(-40,0,64), new Vector3(-56,0,56), new Vector3(-60,0,40), new Vector3(-60,0,24), new Vector3(-56,0,8) };

    public static readonly Vector3 TunnelAt = new Vector3(30, 0, 64), GapAt = new Vector3(-60, 0, 32);
    public const float TunnelHalfLen = 9f, GapHalfLen = 4.5f, StartS = 30f;

    static Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static int kartLayer;

    [MenuItem("POP OUT/Kart/Build TURBO TOKEN (world, cabinet, race)")]
    public static void Build()
    {
        if (Application.isPlaying) { Debug.LogWarning("Stop Play mode first."); return; }
        foreach (var f in new[] { "Materials", "Meshes", "Prefabs", "Scripts" })
            if (!AssetDatabase.IsValidFolder(Root + f)) AssetDatabase.CreateFolder("Assets/Kart", f);
        kartLayer = EnsureLayer("Kart");
        mats.Clear();

        var old = GameObject.Find("KartWorld"); if (old) Object.DestroyImmediate(old);
        old = GameObject.Find("KartCabinet"); if (old) Object.DestroyImmediate(old);

        var world = new GameObject("KartWorld");
        world.transform.position = WorldPos;
        var rt = ScreenTexture();
        BuildTrack(world.transform);
        BuildSunAndCamera(world.transform, rt);
        SetLayer(world, kartLayer);
        KartCabinetBuilder.Build(rt, mats);
        KartGameBuilder.Build(world.transform, GameObject.Find("KartCabinet").transform);   // steps B-F

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(world.scene);
        Debug.Log("TURBO TOKEN: KartWorld + KartCabinet built.");
    }

    // ------------------------------------------------------------------ track

    static void BuildTrack(Transform world)
    {
        List<Vector3> P = Resample(Ctrl, 1f);
        var path = new GameObject("Track").AddComponent<WaypointPath>();
        path.transform.SetParent(world, false);
        path.points = P.ToArray(); path.halfWidth = HalfW;
        Transform track = path.transform;

        float[] S = new float[P.Count]; for (int i = 1; i < P.Count; i++) S[i] = S[i - 1] + Vector3.Distance(P[i - 1], P[i]);
        int gapI = Nearest(P, GapAt), tunI = Nearest(P, TunnelAt);
        System.Func<int, bool> inGap = i => Mathf.Abs(i - gapI) <= GapHalfLen;

        Strip(track, "Road", P, -HalfW, HalfW, 0.02f, Mat("Road", "road.png", 1f), 1f / 8f, inGap, true);
        Strip(track, "CurbL", P, -HalfW - Curb, -HalfW, 0.04f, Mat("Curb", "curb.png", 1f), 1f / 4f, inGap, false);
        Strip(track, "CurbR", P, HalfW, HalfW + Curb, 0.04f, Mat("Curb", "curb.png", 1f), 1f / 4f, inGap, false);
        float w = HalfW + Curb + Grass;
        Wall(track, "WallL", P, -w, inGap); Wall(track, "WallR", P, w, inGap);

        // Ground (grass) with a hole for the gap pit.
        var g = new GameObject("Ground").transform; g.SetParent(world, false);
        Material grass = Mat("Grass", "grass.png", 1f);
        Rect pit = new Rect(GapAt.x - 14f, GapAt.z - GapHalfLen, 28f, GapHalfLen * 2f);
        GroundBox(g, "A", -100, 90, pit.yMax, 100, grass);
        GroundBox(g, "B", -100, 90, -30, pit.yMin, grass);
        GroundBox(g, "C", -100, pit.xMin, pit.yMin, pit.yMax, grass);
        GroundBox(g, "D", pit.xMax, 90, pit.yMin, pit.yMax, grass);
        var pitFloor = Box(g, "PitFloor", new Vector3(pit.center.x, -12f, pit.center.y), new Vector3(60, 1, 40), Mat("Pit", "pit.png", 0f, true));
        pitFloor.GetComponent<Renderer>().sharedMaterial.mainTextureScale = new Vector2(15, 10);

        BuildTunnel(track, P, tunI);
        BuildRamp(track, P, gapI);
        BuildStart(track, P, Mathf.RoundToInt(StartS));
        Decor(world, P);
    }

    static void BuildTunnel(Transform track, List<Vector3> P, int c)
    {
        var t = new GameObject("Tunnel").transform; t.SetParent(track, false);
        var pts = P.GetRange(c - (int)TunnelHalfLen, (int)TunnelHalfLen * 2 + 1);
        Material dark = Mat("TunnelWall", "tunnel.png", 1f);
        float side = HalfW + 1.2f;
        Panel(t, "TunnelWallL", pts, -side, -side, 0f, 4f, dark);
        Panel(t, "TunnelWallR", pts, side, side, 4f, 0f, dark);
        Panel(t, "TunnelRoof", pts, side, -side, 4f, 4f, dark);
        Panel(t, "TunnelRoofTop", pts, -side - 0.6f, side + 0.6f, 4.6f, 4.6f, Mat("Plum", null, 0f));
        // Entrance frames + light bulbs (lights off until the headlight puzzle, step E).
        for (int e = 0; e < 2; e++)
        {
            int i = e == 0 ? 0 : pts.Count - 1;
            Vector3 f = FwdOpen(pts, i), r = Vector3.Cross(Vector3.up, f);
            Quaternion q = Quaternion.LookRotation(f);
            Box(t, "Frame" + e + "L", pts[i] - r * (side + 0.3f) + Vector3.up * 2.3f, new Vector3(0.8f, 4.6f, 0.8f), Mat("Magenta"), q);
            Box(t, "Frame" + e + "R", pts[i] + r * (side + 0.3f) + Vector3.up * 2.3f, new Vector3(0.8f, 4.6f, 0.8f), Mat("Magenta"), q);
            Box(t, "Frame" + e + "Top", pts[i] + Vector3.up * 4.7f, new Vector3(side * 2 + 1.4f, 0.8f, 0.8f), Mat("Magenta"), q);
        }
        var lights = new GameObject("TunnelLights").transform; lights.SetParent(t, false);
        for (int i = 2; i < pts.Count - 1; i += 4)
        {
            var bulb = Box(lights, "Bulb" + i, pts[i] + Vector3.up * 3.85f, new Vector3(0.5f, 0.2f, 0.5f), Mat("BulbOff"));
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(bulb.transform, false); l.transform.localPosition = Vector3.down * 0.6f;
            l.type = LightType.Point; l.range = 9f; l.intensity = 6f; l.color = new Color(1f, 0.75f, 0.4f);
            l.enabled = false;
        }
    }

    static void BuildRamp(Transform track, List<Vector3> P, int gapI)
    {
        // A hinged plate just before the gap. Flat (0 deg) = useless, the kart drops into the pit.
        // Tilted up = a launch ramp over the gap. Step E tilts it as you turn the real steering wheel.
        int i = gapI - (int)GapHalfLen - 6;
        var pivot = new GameObject("GapRampPivot").transform; pivot.SetParent(track, false);
        pivot.localPosition = P[i] + Vector3.up * 0.03f;
        pivot.localRotation = Quaternion.LookRotation(Fwd(P, i));
        var plate = Box(pivot, "Ramp", new Vector3(0f, -0.1f, 2.6f), new Vector3(2 * HalfW - 0.4f, 0.25f, 5.2f), Mat("RampStripes", "curb.png", 0.1f));
        plate.GetComponent<Renderer>().sharedMaterial.mainTextureScale = new Vector2(1f, 3f);
        // Warning stripes on the far edge of the gap.
        int j = gapI + (int)GapHalfLen + 1;
        var edge = Box(track, "GapEdgeStripe", P[j] + Vector3.up * 0.03f, new Vector3(2 * HalfW, 0.04f, 0.8f), Mat("Amber"), Quaternion.LookRotation(Fwd(P, j)));
        Object.DestroyImmediate(edge.GetComponent<Collider>());
    }

    static void BuildStart(Transform track, List<Vector3> P, int i)
    {
        Vector3 f = Fwd(P, i), r = Vector3.Cross(Vector3.up, f);
        Quaternion q = Quaternion.LookRotation(f);
        var line = Box(track, "StartLine", P[i] + Vector3.up * 0.035f, new Vector3(2 * HalfW, 0.02f, 1.6f), Mat("Checker", "checker.png", 0.1f), q);
        line.GetComponent<Renderer>().sharedMaterial.mainTextureScale = new Vector2(5, 1);
        Object.DestroyImmediate(line.GetComponent<Collider>());
        float x = HalfW + Curb + 0.6f;
        Box(track, "GatePostL", P[i] - r * x + Vector3.up * 2.6f, new Vector3(0.7f, 5.2f, 0.7f), Mat("Teal"), q);
        Box(track, "GatePostR", P[i] + r * x + Vector3.up * 2.6f, new Vector3(0.7f, 5.2f, 0.7f), Mat("Teal"), q);
        var banner = Box(track, "GateBanner", P[i] + Vector3.up * 5.4f, new Vector3(2 * x + 0.7f, 1.6f, 0.4f), Mat("Gate", "gate.png", 0.1f), q * Quaternion.Euler(0, 180, 0));
        Object.DestroyImmediate(banner.GetComponent<Collider>());
        var grid = new GameObject("StartGrid").transform; grid.SetParent(track, false);
        for (int k = 0; k < 4; k++)   // 4 grid slots behind the line (player = slot 0)
        {
            var s = new GameObject("Slot" + k).transform; s.SetParent(grid, false);
            s.localPosition = P[i - 4 - k * 4] + r * (k % 2 == 0 ? -2.2f : 2.2f) + Vector3.up * 0.6f;
            s.localRotation = Quaternion.LookRotation(Fwd(P, i - 4 - k * 4));
        }
    }

    static void Decor(Transform world, List<Vector3> P)
    {
        var d = new GameObject("Decor").transform; d.SetParent(world, false);
        var rnd = new System.Random(7);
        Mesh cone = Save(ConeMesh(6), "Cone");
        float clear = HalfW + Curb + Grass + 2.5f;
        for (int n = 0; n < 70; n++)
        {
            Vector3 p = new Vector3(rnd.Next(-95, 85), 0, rnd.Next(-25, 95));
            if (DistToPath(P, p) < clear || (Mathf.Abs(p.x - GapAt.x) < 16 && Mathf.Abs(p.z - GapAt.z) < 7)) continue;
            float s = 1.2f + (float)rnd.NextDouble() * 1.6f;
            var tree = new GameObject("Tree").transform; tree.SetParent(d, false); tree.localPosition = p;
            Box(tree, "Trunk", Vector3.up * 0.5f * s, new Vector3(0.4f, 1f, 0.4f) * s, Mat("Trunk"));
            var top = new GameObject("Top"); top.transform.SetParent(tree, false);
            top.transform.localPosition = Vector3.up * 0.9f * s; top.transform.localScale = new Vector3(1.6f, 2.6f, 1.6f) * s;
            top.AddComponent<MeshFilter>().sharedMesh = cone;
            top.AddComponent<MeshRenderer>().sharedMaterial = Mat(n % 3 == 0 ? "Magenta" : "TreeTeal");
        }
        // Giant floating tokens and soft hills.
        Mesh coin = Save(CylMesh(16), "Token");
        Vector3[] tokens = { new Vector3(0, 9, 32), new Vector3(-25, 12, 34), new Vector3(28, 10, 30), new Vector3(75, 14, 70), new Vector3(-85, 13, 10) };
        foreach (var tp in tokens)
        {
            var t = new GameObject("GiantToken"); t.transform.SetParent(d, false);
            t.transform.localPosition = tp; t.transform.localRotation = Quaternion.Euler(90, 0, 0); t.transform.localScale = new Vector3(5, 0.6f, 5);
            t.AddComponent<MeshFilter>().sharedMesh = coin; t.AddComponent<MeshRenderer>().sharedMaterial = Mat("Amber");
        }
        Vector3[] hills = { new Vector3(-60, -6, 120), new Vector3(10, -10, 135), new Vector3(80, -8, 115), new Vector3(120, -8, 30), new Vector3(-125, -8, 40), new Vector3(30, -8, -70) };
        for (int h = 0; h < hills.Length; h++)
        {
            var hill = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(hill.GetComponent<Collider>());
            hill.name = "Hill"; hill.transform.SetParent(d, false); hill.transform.localPosition = hills[h];
            hill.transform.localScale = new Vector3(70, 40, 50);
            hill.GetComponent<Renderer>().sharedMaterial = Mat(h % 2 == 0 ? "HillPlum" : "HillMagenta");
        }
    }

    static void BuildSunAndCamera(Transform world, RenderTexture rt)
    {
        var sun = new GameObject("KartSun").AddComponent<Light>();
        sun.transform.SetParent(world, false);
        sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        sun.type = LightType.Directional; sun.color = new Color(1f, 0.93f, 0.82f); sun.intensity = 1.4f;
        sun.shadows = LightShadows.Soft; sun.cullingMask = 1 << kartLayer;

        var fill = new GameObject("KartFill").AddComponent<Light>();
        fill.transform.SetParent(world, false);
        fill.transform.rotation = Quaternion.Euler(30f, 150f, 0f);
        fill.type = LightType.Directional; fill.color = new Color(0.55f, 0.75f, 1f); fill.intensity = 0.45f;
        fill.shadows = LightShadows.None; fill.cullingMask = 1 << kartLayer;

        var camGo = new GameObject("KartCam");
        camGo.transform.SetParent(world, false);
        var cam = camGo.AddComponent<Camera>();
        cam.targetTexture = rt; cam.cullingMask = 1 << kartLayer; cam.fieldOfView = 62f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(1f, 0.8f, 0.66f);
        cam.nearClipPlane = 0.3f; cam.farClipPlane = 260f;
        var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam);
        data.renderPostProcessing = false; data.renderShadows = true;
        var kc = camGo.AddComponent<KartCamera>();
        kc.fogColor = cam.backgroundColor;
        // Attract view: behind the start line looking down the straight.
        var path = world.GetComponentInChildren<WaypointPath>();
        int s = (int)StartS - 14;
        Vector3 f = path.Forward(s);
        camGo.transform.position = path.Point(s) - f * 2f + Vector3.up * 3.2f;
        camGo.transform.rotation = Quaternion.LookRotation(path.Point(s + 22) - camGo.transform.position);
    }

    // ------------------------------------------------------------------ mesh helpers

    static List<Vector3> Resample(Vector3[] c, float step)
    {
        var dense = new List<Vector3>(); int n = c.Length;
        for (int i = 0; i < n; i++)
            for (int k = 0; k < 40; k++)
                dense.Add(CatmullRom(c[(i - 1 + n) % n], c[i], c[(i + 1) % n], c[(i + 2) % n], k / 40f));
        var outp = new List<Vector3> { dense[0] }; float acc = 0f;
        for (int i = 1; i <= dense.Count; i++)
        {
            Vector3 a = dense[i - 1], b = dense[i % dense.Count]; float d = Vector3.Distance(a, b);
            while (acc + d >= step) { float t = (step - acc) / d; a = Vector3.Lerp(a, b, t); d -= step - acc; acc = 0f; outp.Add(a); }
            acc += d;
        }
        if (Vector3.Distance(outp[outp.Count - 1], outp[0]) < step * 0.5f) outp.RemoveAt(outp.Count - 1);
        return outp;
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t) =>
        0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t);

    /// <summary>Direction along an OPEN piece of the path (no wrap-around at the ends).</summary>
    static Vector3 FwdOpen(List<Vector3> P, int i) => (P[Mathf.Min(i + 1, P.Count - 1)] - P[Mathf.Max(i - 1, 0)]).normalized;
    static Vector3 Fwd(List<Vector3> P, int i) { int n = P.Count; return (P[(i + 1) % n] - P[((i - 1) % n + n) % n]).normalized; }
    static int Nearest(List<Vector3> P, Vector3 p) { int b = 0; for (int i = 1; i < P.Count; i++) if ((P[i] - p).sqrMagnitude < (P[b] - p).sqrMagnitude) b = i; return b; }
    static float DistToPath(List<Vector3> P, Vector3 p) { float b = float.MaxValue; foreach (var q in P) b = Mathf.Min(b, Vector3.Distance(q, p)); return b; }

    /// <summary>Flat ribbon from offset a to offset b (metres right of centre), looping.</summary>
    static void Strip(Transform parent, string name, List<Vector3> P, float a, float b, float y, Material m, float vScale, System.Func<int, bool> skip, bool collider)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        int n = P.Count; float s = 0f;
        for (int i = 0; i <= n; i++)
        {
            Vector3 p = P[i % n], r = Vector3.Cross(Vector3.up, Fwd(P, i % n));
            if (i > 0) s += Vector3.Distance(P[(i - 1) % n], p);
            v.Add(p + r * a + Vector3.up * y); v.Add(p + r * b + Vector3.up * y);
            uv.Add(new Vector2(0, s * vScale)); uv.Add(new Vector2(1, s * vScale));
            if (i > 0 && !skip(i - 1) && !skip(i % n)) { int k = v.Count - 4; tri.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }   // faces up
        }
        MakeObj(parent, name, v, uv, tri, m, collider);
    }

    static void Wall(Transform parent, string name, List<Vector3> P, float off, System.Func<int, bool> skip)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        int n = P.Count; const float h = 1.1f, th = 0.5f;
        float sign = Mathf.Sign(off);
        for (int i = 0; i <= n; i++)
        {
            Vector3 p = P[i % n], r = Vector3.Cross(Vector3.up, Fwd(P, i % n));
            Vector3 inner = p + r * off, outer = p + r * (off + sign * th);
            v.Add(inner); v.Add(inner + Vector3.up * h); v.Add(outer + Vector3.up * h); v.Add(outer);
            for (int k = 0; k < 4; k++) uv.Add(new Vector2(k / 3f, i / 2f));
            if (i > 0 && !skip(i - 1) && !skip(i % n))
            {
                int c = v.Count - 4, pr = c - 4;
                for (int f = 0; f < 3; f++) Quad(tri, pr + f, pr + f + 1, c + f + 1, c + f, sign < 0);
            }
        }
        MakeObj(parent, name, v, uv, tri, Mat("Wall", "curb.png", 0.1f), true);
    }

    /// <summary>A surface between two lines along the path (offset/height at each end of the cross-section).</summary>
    static void Panel(Transform parent, string name, List<Vector3> P, float offA, float offB, float yA, float yB, Material m)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        for (int i = 0; i < P.Count; i++)
        {
            Vector3 r = Vector3.Cross(Vector3.up, FwdOpen(P, i));
            v.Add(P[i] + r * offA + Vector3.up * yA); v.Add(P[i] + r * offB + Vector3.up * yB);
            uv.Add(new Vector2(0, i / 2f)); uv.Add(new Vector2(1, i / 2f));
            if (i > 0) { int k = v.Count - 4; tri.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 }); }
        }
        MakeObj(parent, name, v, uv, tri, m, true);
    }

    static void Quad(List<int> t, int a, int b, int c, int d, bool flip)
    { if (flip) t.AddRange(new[] { a, c, b, a, d, c }); else t.AddRange(new[] { a, b, c, a, c, d }); }

    static void MakeObj(Transform parent, string name, List<Vector3> v, List<Vector2> uv, List<int> tri, Material m, bool collider)
    {
        var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        mesh = Save(mesh, name + "_" + parent.name);
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    static Mesh ConeMesh(int sides)
    {
        var v = new List<Vector3> { Vector3.up }; var t = new List<int>();
        for (int i = 0; i < sides; i++) { float a = i * Mathf.PI * 2f / sides; v.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0, Mathf.Sin(a) * 0.5f)); }
        for (int i = 0; i < sides; i++) t.AddRange(new[] { 0, 1 + (i + 1) % sides, 1 + i });
        var m = new Mesh { name = "Cone" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); return m;
    }

    static Mesh CylMesh(int sides)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        var m = Object.Instantiate(g.GetComponent<MeshFilter>().sharedMesh); Object.DestroyImmediate(g);
        m.name = "Token"; return m;
    }

    static Mesh Save(Mesh m, string name)
    {
        string p = Root + "Meshes/" + name + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(p) != null) AssetDatabase.DeleteAsset(p);
        AssetDatabase.CreateAsset(m, p);
        return m;
    }

    // ------------------------------------------------------------------ objects, materials, layer

    public static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material m, Quaternion? rot = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name; go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos; go.transform.localRotation = rot ?? Quaternion.identity; go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m;
        return go;
    }

    static void GroundBox(Transform parent, string name, float x0, float x1, float z0, float z1, Material grass)
    {
        var b = Box(parent, "Ground" + name, new Vector3((x0 + x1) / 2f, -0.5f, (z0 + z1) / 2f), new Vector3(x1 - x0, 1f, z1 - z0), grass);
        var mat = b.GetComponent<Renderer>();
        // Tile grass in world metres: one tile per 4 m (each ground box gets its own material instance).
        var inst = new Material(grass) { name = "Grass_" + name, mainTextureScale = new Vector2((x1 - x0) / 4f, (z1 - z0) / 4f) };
        string p = Root + "Materials/Grass_" + name + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(p) != null) AssetDatabase.DeleteAsset(p);
        AssetDatabase.CreateAsset(inst, p);
        mat.sharedMaterial = inst;
    }

    static readonly Dictionary<string, Color> Palette = new Dictionary<string, Color> {
        { "Plum", Hex("3B1F4A") }, { "Teal", Hex("1FA6A0") }, { "Amber", Hex("FFB347") }, { "Magenta", Hex("E8479B") },
        { "Cream", Hex("FFF1D6") }, { "Trunk", Hex("5A3A4A") }, { "TreeTeal", Hex("1FA6A0") }, { "HillPlum", Hex("8E5A9E") },
        { "HillMagenta", Hex("C76BA8") }, { "BulbOff", Hex("4A3A40") }, { "Dark", Hex("140A1C") } };

    public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

    /// <summary>Get or create a material in Assets/Kart/Materials. tex = file in Assets/Kart/Art.</summary>
    public static Material Mat(string name, string tex = null, float smooth = 0.15f, bool unlit = false)
    {
        if (mats.TryGetValue(name, out var cached)) return cached;
        string p = Root + "Materials/Kart_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null)
        {
            m = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, p);
        }
        m.SetColor("_BaseColor", Palette.TryGetValue(name, out var c) ? c : Color.white);
        if (tex != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Art/" + tex));
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (name == "Wall" || name == "TunnelWall" || name == "Plum" || name == "RampStripes")
        { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }   // visible from both sides
        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    static RenderTexture ScreenTexture()
    {
        string p = Root + "Materials/KartScreen.renderTexture";
        var rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(p);
        if (rt == null)
        {
            rt = new RenderTexture(320, 180, 24) { filterMode = FilterMode.Point, name = "KartScreen", antiAliasing = 1 };
            AssetDatabase.CreateAsset(rt, p);
        }
        return rt;
    }

    static int EnsureLayer(string name)
    {
        int l = LayerMask.NameToLayer(name);
        if (l >= 0) return l;
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tm.FindProperty("layers");
        for (int i = 8; i < 32; i++)
        {
            var e = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(e.stringValue)) { e.stringValue = name; tm.ApplyModifiedProperties(); return i; }
        }
        Debug.LogError("No free layer for " + name); return 0;
    }

    static void SetLayer(GameObject g, int layer) { g.layer = layer; foreach (Transform c in g.transform) SetLayer(c.gameObject, layer); }
}
