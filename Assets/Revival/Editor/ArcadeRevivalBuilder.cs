#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Adds the "arcade comes back to life" objects to the main scene, all under ONE new
/// parent called "ArcadeRevival". Existing objects are only REFERENCED (never moved,
/// renamed or deleted). Safe to run again: it rebuilds its own parent only.
/// </summary>
public static class ArcadeRevivalBuilder
{
    const string Root = "Assets/Revival";
    const string ArtDir = Root + "/Art";
    const string MatDir = Root + "/Materials";

    static readonly Color Pink = Hex("FF4FB0"), Teal = Hex("2FE0D6"), Amber = Hex("FFB347"),
                          Mint = Hex("7FE8D8"), Coral = Hex("FF6B5A"), Violet = Hex("A66BFF"), Warm = Hex("FFD9A0");

    [MenuItem("POP OUT/Revival/Build Arcade Revival")]
    public static void Build()
    {
        if (Application.isPlaying) { Debug.LogWarning("[Revival] Stop Play mode first."); return; }
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "SampleScene") { Debug.LogWarning("[Revival] Open SampleScene first."); return; }

        PrepareTextures();

        var old = GameObject.Find("ArcadeRevival");
        if (old != null) Object.DestroyImmediate(old);   // only our own generated parent

        var root = new GameObject("ArcadeRevival");
        var rev = root.AddComponent<ArcadeRevival>();
        rev.ambience = Object.FindFirstObjectByType<ArcadeAmbience>();

        // ---------------------------------------------------------- wake-up board (back wall, under ARCADE)
        var boardMat = TexMat("RevivalBoard", ArtDir + "/board_off.png", Color.white * 0.9f, false);
        var board = Quad("WakeUpBoard", root.transform, new Vector3(0f, 3.78f, 9.97f), new Vector2(2.4f, 0.45f), boardMat);
        string[] iconOrder = { "kart", "blox", "hat", "fist", "bolt" };
        Color[] iconCols = { Amber, Pink, Teal, Coral, Mint };
        var icons = new Dictionary<string, Renderer>();
        for (int i = 0; i < 5; i++)
        {
            float x = ((32f + 48f * i) / 256f - 0.5f) * 2.4f;
            var m = TexMat("Icon_" + iconOrder[i], ArtDir + "/icon_" + iconOrder[i] + ".png", iconCols[i] * 2.2f, true);
            icons[iconOrder[i]] = Quad("Icon_" + iconOrder[i], board.transform.parent, new Vector3(x, 3.78f, 9.955f), new Vector2(0.3f, 0.3f), m).GetComponent<Renderer>();
        }

        // ---------------------------------------------------------- games -> slots
        var slots = new List<ArcadeRevival.GameSlot>();
        var hero = GameObject.Find("PlayableCabinet");
        slots.Add(new ArcadeRevival.GameSlot { label = "Hero cabinet", isHero = true, icon = icons["hat"], accent = Accent(root.transform, "Accent_Hero", hero, Teal) });

        var cabinets = Object.FindObjectsByType<MiniCabinet>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var mini in Object.FindObjectsByType<MiniGame>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string key = mini.GetType().Name == "PunchPalace" ? "fist" : mini.GetType().Name == "ZoomDash" ? "bolt" : mini.GetType().Name == "MegaBlox" ? "blox" : null;
            if (key == null) continue;
            GameObject cab = null;
            foreach (var c in cabinets)
                if (new SerializedObject(c).FindProperty("game").objectReferenceValue == mini) cab = c.gameObject;
            int ci = System.Array.IndexOf(iconOrder, key);
            slots.Add(new ArcadeRevival.GameSlot { label = mini.GetType().Name, mini = mini, icon = icons[key], accent = Accent(root.transform, "Accent_" + mini.GetType().Name, cab, iconCols[ci]) });
        }
        var kartWin = Object.FindFirstObjectByType<KartWinHandler>(FindObjectsInactive.Include);
        if (kartWin != null)
            slots.Add(new ArcadeRevival.GameSlot { label = "TURBO TOKEN", kart = kartWin, icon = icons["kart"], accent = Accent(root.transform, "Accent_Kart", GameObject.Find("KartCabinet"), Amber) });
        rev.games = slots.ToArray();

        // ---------------------------------------------------------- 5 stages of neon + light
        var stagesRoot = new GameObject("Stages").transform; stagesRoot.SetParent(root.transform, false);
        var stages = new ArcadeRevival.Stage[5];
        const float y = 4.9f, t = 0.07f;
        stages[0] = Stage(stagesRoot, 1,
            new[] { Tube("Ceil_Back", Pink, new Vector3(0, y, 9.85f), new Vector3(15.6f, t, t)) },
            new[] { PointL("Glow_Back", Pink, new Vector3(0, 4.2f, 7.5f), 5f, 11f) });
        stages[1] = Stage(stagesRoot, 2,
            new[] { Tube("Ceil_Left", Teal, new Vector3(-7.85f, y, 0), new Vector3(t, t, 19.6f)) },
            new[] { PointL("Glow_Left", Teal, new Vector3(-6f, 4.1f, 2f), 5f, 11f) });
        stages[2] = Stage(stagesRoot, 3,
            new[] { Tube("Ceil_Right", Amber, new Vector3(7.85f, y, 0), new Vector3(t, t, 19.6f)) },
            new[] { PointL("Glow_Right", Amber, new Vector3(6f, 4.1f, 2f), 5f, 11f) });
        stages[3] = Stage(stagesRoot, 4,
            new[] { Tube("Ceil_Front", Mint, new Vector3(0, y, -9.85f), new Vector3(15.6f, t, t)),
                    Tube("Floor_AisleL", Violet * 0.7f, new Vector3(-1.7f, 0.012f, -2.5f), new Vector3(0.06f, 0.01f, 12.5f)),
                    Tube("Floor_AisleR", Violet * 0.7f, new Vector3(1.7f, 0.012f, -2.5f), new Vector3(0.06f, 0.01f, 12.5f)) },
            new[] { PointL("Glow_Front", Warm, new Vector3(0, 4.2f, -6f), 4.5f, 12f) });
        var corners = new List<Renderer>();
        Color[] cc = { Pink, Teal, Amber, Mint };
        Vector3[] cp = { new Vector3(-7.85f, 2.5f, 9.85f), new Vector3(7.85f, 2.5f, 9.85f), new Vector3(-7.85f, 2.5f, -9.85f), new Vector3(7.85f, 2.5f, -9.85f) };
        for (int i = 0; i < 4; i++) corners.Add(Tube("Corner_" + i, cc[i], cp[i], new Vector3(t, 4.8f, t)));
        corners.Add(Tube("Ceil_Center", Violet, new Vector3(0, y, 0), new Vector3(t, t, 17f)));
        stages[4] = Stage(stagesRoot, 5, corners.ToArray(),
            new[] { PointL("Glow_Center", Violet, new Vector3(0, 4.3f, 2f), 4f, 14f) });
        rev.stages = stages;

        // ---------------------------------------------------------- finale: OPEN sign, unsheeted cabinets, clean-up
        var show = new List<GameObject>();
        var hide = new List<GameObject>();
        var screens = new List<Renderer>();

        var closed = Quad("Sign_CLOSED", root.transform, new Vector3(4.3f, 3.9f, 9.97f), new Vector2(1.5f, 0.7f), TexMat("SignClosed", ArtDir + "/sign_closed.png", Color.white, true));
        hide.Add(closed);
        var open = Quad("Sign_OPEN", root.transform, new Vector3(4.3f, 3.9f, 9.965f), new Vector2(1.4f, 0.75f), TexMat("SignOpen", ArtDir + "/sign_open.png", Pink * 2.6f, true));
        var openLight = PointL("OpenGlow", Pink, new Vector3(4.3f, 3.9f, 9.3f), 1.8f, 4f);
        openLight.transform.SetParent(open.transform, true);
        show.Add(open);

        foreach (var pair in new[] { new[] { "Cab_Sheeted_A", "Cab_R1" }, new[] { "Cab_Sheeted_B", "Cab_L1" } })
        {
            var sheeted = GameObject.Find(pair[0]);
            var model = GameObject.Find(pair[1]);
            if (sheeted == null || model == null) continue;
            foreach (Transform c in sheeted.transform) hide.Add(c.gameObject);   // the dust sheet comes off
            var copy = Object.Instantiate(model, sheeted.transform.position, model.transform.rotation, root.transform);
            copy.name = "Revived_" + pair[0].Replace("Cab_Sheeted_", "");
            foreach (var mb in copy.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
                if (r.name.ToLower().Contains("screen")) screens.Add(r);
            show.Add(copy);
        }

        // Cobwebs, floor litter and the room's dust go away (disabled at the end, never deleted).
        var props = GameObject.Find("Props");
        if (props != null)
            foreach (Transform c in props.transform)
                if (c.name == "Cobweb" || c.name == "Ticket") hide.Add(c.gameObject);
        var dust = GameObject.Find("DustMotes_Room");
        if (dust != null) hide.Add(dust);

        rev.showAtEnd = show.ToArray();
        rev.hideAtEnd = hide.ToArray();
        rev.endScreens = screens.ToArray();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Revival] Built: " + rev.games.Length + " games, " + stages.Length + " stages, show " + show.Count + ", hide " + hide.Count + ", screens " + screens.Count);
    }

    // ------------------------------------------------------------------ helpers
    static ArcadeRevival.Stage Stage(Transform parent, int n, Renderer[] neons, Light[] lights)
    {
        var s = new GameObject("Stage" + n).transform;
        s.SetParent(parent, false);
        foreach (var r in neons) r.transform.SetParent(s, true);
        foreach (var l in lights) l.transform.SetParent(s, true);
        return new ArcadeRevival.Stage { neons = neons, lights = lights };
    }

    static Renderer Tube(string name, Color c, Vector3 pos, Vector3 size)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Neon_" + name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.position = pos;
        go.transform.localScale = size;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = ColorMat("Neon_" + ColorUtility.ToHtmlStringRGB(c), c * 1.25f);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    static Light PointL(string name, Color c, Vector3 pos, float intensity, float range)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    static Light Accent(Transform parent, string name, GameObject cab, Color c)
    {
        if (cab == null) return null;
        Vector3 target = new Vector3(cab.transform.position.x, 1.4f, cab.transform.position.z);
        Vector3 toRoom = new Vector3(-target.x, 0f, 1f - target.z);
        toRoom = toRoom.sqrMagnitude > 0.01f ? toRoom.normalized : Vector3.back;
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = target + toRoom * 1.8f + Vector3.up * 3.2f;
        go.transform.rotation = Quaternion.LookRotation(target - go.transform.position);
        var l = go.AddComponent<Light>();
        l.type = LightType.Spot; l.color = c; l.intensity = 16f; l.range = 8f; l.spotAngle = 55f; l.innerSpotAngle = 25f;
        l.shadows = LightShadows.None;
        return l;
    }

    static GameObject Quad(string name, Transform parent, Vector3 pos, Vector2 size, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.identity;   // a Unity quad already faces the room (-Z side)
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    static Shader Unlit() { return Shader.Find("Universal Render Pipeline/Unlit"); }

    static Material ColorMat(string name, Color c)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Unlit()); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material TexMat(string name, string texPath, Color tint, bool cutout)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Unlit()); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        m.SetColor("_BaseColor", tint);
        if (cutout)
        {
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static void PrepareTextures()
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Root, "Materials");
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtDir }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            ti.textureType = TextureImporterType.Default;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
    }

    static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }
}
#endif
