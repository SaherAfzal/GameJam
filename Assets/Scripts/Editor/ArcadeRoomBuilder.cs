#if UNITY_EDITOR
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Menu: POP OUT > Build Arcade Room
///
/// Builds the ABANDONED ARCADE around the playable cabinet:
/// dusty carpet, dead cabinets (cracked screens, dust sheets, "out of order"),
/// one living cabinet that glows, flickering neon, a moonlight beam with dust,
/// fog and post-processing. Everything that should switch on at the win is
/// registered on the ArcadeAmbience component.
///
/// Safe to run again: it deletes its own previous build first.
/// The old grey room (RoomBuilder/RealWorld) is only hidden, not deleted.
/// </summary>
public static class ArcadeRoomBuilder
{
    const string Art = "Assets/Art/Room/";
    const string MatFolder = "Assets/Material/Room/";
    const string MeshFolder = "Assets/Art/Room/Meshes/";

    // Room size (matches the old room): x -8..8, z -10..10, y 0..5
    static Transform root;
    static readonly List<Light> flickerLights = new List<Light>(), winLights = new List<Light>();
    static readonly List<Renderer> flickerNeons = new List<Renderer>(), winNeons = new List<Renderer>(), winScreens = new List<Renderer>();

    [MenuItem("POP OUT/Build Arcade Room")]
    public static void Build()
    {
        Folder("Assets/Material", "Room"); Folder("Assets/Art/Room", "Meshes");
        FixTextureImports();
        flickerLights.Clear(); winLights.Clear(); flickerNeons.Clear(); winNeons.Clear(); winScreens.Clear();

        var old = GameObject.Find("ArcadeRoom");
        if (old) Undo.DestroyObjectImmediate(old);
        HideOldRoom();

        root = new GameObject("ArcadeRoom").transform;
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Arcade Room");

        BuildShell();
        BuildLiveCabinet();
        BuildDeadCabinets();
        BuildProps();
        BuildNeon();
        BuildLights();
        BuildDust();
        SetUpPostProcessing();
        SetUpCamera();

        // Mood controller
        var amb = root.gameObject.AddComponent<ArcadeAmbience>();
        var so = new SerializedObject(amb);
        Fill(so.FindProperty("flickerLights"), flickerLights);
        Fill(so.FindProperty("winLights"), winLights);
        Fill(so.FindProperty("flickerNeons"), flickerNeons);
        Fill(so.FindProperty("winNeons"), winNeons);
        Fill(so.FindProperty("winScreens"), winScreens);
        so.ApplyModifiedPropertiesWithoutUndo();

        // Edit-mode preview of the dark mood
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.3f, 0.25f, 0.42f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.1f, 0.08f, 0.16f);
        RenderSettings.fogDensity = 0.03f;

        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Debug.Log("[ArcadeRoomBuilder] Abandoned arcade built.");
    }

    // ================================================================ room shell

    static void HideOldRoom()
    {
        var rb = GameObject.Find("RoomBuilder");
        if (rb) { var real = rb.transform.Find("RealWorld"); if (real) real.gameObject.SetActive(false); }
        var plane = GameObject.Find("Plane");
        if (plane) plane.SetActive(false);
        var sun = GameObject.Find("Directional Light");
        if (sun)
        {
            var l = sun.GetComponent<Light>();
            l.intensity = 0.12f; l.color = new Color(0.55f, 0.6f, 1f);
            sun.transform.rotation = Quaternion.Euler(55f, 120f, 0f);
        }
    }

    static void BuildShell()
    {
        var shell = Group("Shell", root);
        Material carpet = Lit("Carpet", Hex("ffffff"), 0.05f, Tex("carpet"));
        carpet.SetTextureScale("_BaseMap", new Vector2(6f, 7.5f));
        Material wall = Lit("Wall", Hex("3a2f52"), 0.1f);
        Material wainscot = Lit("Wainscot", Hex("231c33"), 0.25f);
        Material ceiling = Lit("Ceiling", Hex("17121f"), 0.05f);
        Material trim = Neon("TrimNeon", Hex("3fd6c2"), 2.5f);

        Box("Floor", shell, new Vector3(0, -0.1f, 0), new Vector3(16, 0.2f, 20), carpet, true);
        Box("Ceiling", shell, new Vector3(0, 5.1f, 0), new Vector3(16, 0.2f, 20), ceiling, true);
        Box("Wall_Back", shell, new Vector3(0, 2.5f, 10.1f), new Vector3(16, 5, 0.2f), wall, true);
        Box("Wall_Front", shell, new Vector3(0, 2.5f, -10.1f), new Vector3(16, 5, 0.2f), wall, true);
        Box("Wall_Left", shell, new Vector3(-8.1f, 2.5f, 0), new Vector3(0.2f, 5, 20), wall, true);
        Box("Wall_Right", shell, new Vector3(8.1f, 2.5f, 0), new Vector3(0.2f, 5, 20), wall, true);

        // Dark lower panels + a neon trim line (dead now, glows at the win)
        Box("Wainscot_Back", shell, new Vector3(0, 0.55f, 9.95f), new Vector3(16, 1.1f, 0.1f), wainscot);
        Box("Wainscot_Left", shell, new Vector3(-7.95f, 0.55f, 0), new Vector3(0.1f, 1.1f, 20), wainscot);
        Box("Wainscot_Right", shell, new Vector3(7.95f, 0.55f, 0), new Vector3(0.1f, 1.1f, 20), wainscot);
        winNeons.Add(Box("TrimNeon_Back", shell, new Vector3(0, 1.12f, 9.9f), new Vector3(16, 0.04f, 0.04f), trim).GetComponent<Renderer>());
        winNeons.Add(Box("TrimNeon_Left", shell, new Vector3(-7.9f, 1.12f, 0), new Vector3(0.04f, 0.04f, 20), trim).GetComponent<Renderer>());
        winNeons.Add(Box("TrimNeon_Right", shell, new Vector3(7.9f, 1.12f, 0), new Vector3(0.04f, 0.04f, 20), trim).GetComponent<Renderer>());
    }

    // ================================================================ cabinets

    /// <summary>
    /// One arcade cabinet. The root is at the FRONT-BOTTOM-CENTRE; the screen faces local -Z.
    /// </summary>
    static Transform Cabinet(string name, Transform parent, Vector3 pos, float yaw, Color body, Color accent,
                             string marquee, bool alive, string screen, Transform existingRoot = null)
    {
        Transform cab = existingRoot != null ? existingRoot : Group(name, parent);
        if (existingRoot == null) { cab.position = pos; cab.rotation = Quaternion.Euler(0, yaw, 0); }
        Transform s = Group("Shell", cab);
        s.localPosition = Vector3.zero; s.localRotation = Quaternion.identity;

        Material bodyMat = Lit("Cab_Body_" + ColorUtility.ToHtmlStringRGB(body), body, 0.3f);
        Material dark = Lit("Cab_Dark", Hex("15111c"), 0.4f);
        Material metal = Lit("Cab_Metal", Hex("5a5668"), 0.6f, null, 0.6f);
        // Dead cabinets get the same glowing stripe - ArcadeAmbience keeps it dark until the win.
        Material accentMat = Neon("Cab_Accent_" + ColorUtility.ToHtmlStringRGB(accent), accent, 3f);

        Box("LowerBody", s, new Vector3(0, 0.5f, 0.4f), new Vector3(1.2f, 1f, 0.8f), bodyMat);
        Box("Kick", s, new Vector3(0, 0.05f, 0.4f), new Vector3(1.24f, 0.1f, 0.84f), dark);
        Box("Panel", s, new Vector3(0, 1.03f, 0.02f), new Vector3(1.2f, 0.1f, 0.46f), dark, false, new Vector3(-14, 0, 0));
        Box("UpperBody", s, new Vector3(0, 1.45f, 0.33f), new Vector3(1.2f, 0.8f, 0.6f), bodyMat);
        Box("Bezel_Top", s, new Vector3(0, 1.72f, 0.01f), new Vector3(1.14f, 0.06f, 0.03f), dark);
        Box("Bezel_Bottom", s, new Vector3(0, 1.08f, 0.01f), new Vector3(1.14f, 0.06f, 0.03f), dark);
        Box("Bezel_L", s, new Vector3(-0.54f, 1.4f, 0.01f), new Vector3(0.06f, 0.7f, 0.03f), dark);
        Box("Bezel_R", s, new Vector3(0.54f, 1.4f, 0.01f), new Vector3(0.06f, 0.7f, 0.03f), dark);
        Box("MarqueeBox", s, new Vector3(0, 2.0f, 0.3f), new Vector3(1.2f, 0.36f, 0.55f), dark);
        Box("Top", s, new Vector3(0, 2.2f, 0.33f), new Vector3(1.26f, 0.05f, 0.62f), bodyMat);
        foreach (float x in new[] { -0.62f, 0.62f })
        {
            Box("Side", s, new Vector3(x, 1.1f, 0.4f), new Vector3(0.05f, 2.2f, 0.86f), bodyMat);
            var stripe = Box("SideStripe", s, new Vector3(x, 1.1f, -0.03f), new Vector3(0.055f, 2.1f, 0.03f), accentMat);
            if (!alive) winNeons.Add(stripe.GetComponent<Renderer>());
        }

        // Joystick + buttons
        Cyl("Stick", s, new Vector3(-0.3f, 1.12f, -0.02f), new Vector3(0.03f, 0.06f, 0.03f), metal);
        Material red = alive ? Neon("Btn_Red", Hex("ff4a5a"), 2f) : Lit("Btn_RedDead", Hex("7a2a32"), 0.5f);
        Ball("StickBall", s, new Vector3(-0.3f, 1.2f, -0.02f), Vector3.one * 0.08f, red);
        string[] btn = { "ffd34e", "3fd6c2", "ff6ec7" };
        for (int i = 0; i < 3; i++)
        {
            Color c = Hex(btn[i]);
            Material m = alive ? Neon("Btn_" + btn[i], c, 2.2f) : Lit("BtnDead_" + btn[i], c * 0.35f, 0.5f);
            Cyl("Button", s, new Vector3(0.02f + i * 0.16f, 1.1f, 0.0f), new Vector3(0.07f, 0.012f, 0.07f), m, new Vector3(-14, 0, 0));
        }

        // Coin door
        Box("CoinDoor", s, new Vector3(0, 0.5f, -0.005f), new Vector3(0.32f, 0.36f, 0.02f), metal);
        Material coin = alive ? Neon("CoinGlow", Hex("ff9a3a"), 3f) : Lit("CoinDead", Hex("4a3020"), 0.3f);
        Box("CoinSlotL", s, new Vector3(-0.07f, 0.56f, -0.02f), new Vector3(0.05f, 0.09f, 0.01f), coin);
        Box("CoinSlotR", s, new Vector3(0.07f, 0.56f, -0.02f), new Vector3(0.05f, 0.09f, 0.01f), coin);

        // Marquee (lit sign on top)
        Material mq = alive ? NeonTex("Marquee_" + marquee, Tex(marquee), 2.2f)
                            : NeonTex("Marquee_" + marquee, Tex(marquee), 1.4f);
        var mqQuad = Quad("Marquee", s, new Vector3(0, 2.0f, 0.02f), new Vector2(1.12f, 0.3f), mq);
        if (!alive) winNeons.Add(mqQuad.GetComponent<Renderer>());

        // Screen (the live cabinet keeps its real RenderTexture screen)
        if (!alive)
        {
            Material scr = Lit("Screen_" + screen, Color.white, 0.9f, Tex(screen));
            var q = Quad("DeadScreen", s, new Vector3(0, 1.4f, -0.005f), new Vector2(1.0f, 0.5625f), scr);
            winScreens.Add(q.GetComponent<Renderer>());
        }

        // One simple collider for the whole cabinet
        var col = cab.gameObject.GetComponent<BoxCollider>();
        if (col == null) col = cab.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 1.1f, 0.4f); col.size = new Vector3(1.26f, 2.2f, 0.86f);
        return cab;
    }

    static void BuildLiveCabinet()
    {
        var live = GameObject.Find("PlayableCabinet");
        if (live == null) { Debug.LogError("PlayableCabinet not found"); return; }
        var oldShell = live.transform.Find("Shell"); if (oldShell) Undo.DestroyObjectImmediate(oldShell.gameObject);
        var oldBody = live.transform.Find("Body"); if (oldBody) Undo.DestroyObjectImmediate(oldBody.gameObject);
        foreach (Transform t in live.GetComponentsInChildren<Transform>(true))   // old glow lights from a previous run
            if (t != null && (t.name == "ScreenGlow" || t.name == "MarqueeGlow")) Undo.DestroyObjectImmediate(t.gameObject);
        // If the puzzle builder already added a TiltPivot, the shell lives under it.
        var pivotShell = live.transform.Find("TiltPivot/Shell"); if (pivotShell) Undo.DestroyObjectImmediate(pivotShell.gameObject);
        Cabinet("PlayableCabinet", null, Vector3.zero, 0, Hex("3b2a72"), Hex("ff4fd8"), "marquee", true, null, live.transform);

        // Glow spilling out of the screen onto the floor and Kip
        var glow = MakeLight("ScreenGlow", live.transform, new Vector3(0, 1.4f, -0.6f), LightType.Point, new Color(0.45f, 0.75f, 1f), 3f, 5f);
        glow.transform.SetParent(live.transform, true);
        MakeLight("MarqueeGlow", live.transform, new Vector3(0, 2.15f, -0.4f), LightType.Point, new Color(1f, 0.55f, 0.35f), 1.6f, 3f);
    }

    static void BuildDeadCabinets()
    {
        var cabs = Group("DeadCabinets", root);
        Color[] bodies = { Hex("3a3346"), Hex("2e3a3c"), Hex("45303a"), Hex("343a4a") };

        // Back wall row (facing the room)
        Cabinet("Cab_MegaBlox", cabs, new Vector3(-5.6f, 0, 8.7f), 0, bodies[0], Hex("5b62d6"), "marquee_dead1", false, "screen_cracked");
        Sheeted("Cab_Sheeted_A", cabs, new Vector3(-3.3f, 0, 8.7f), 0);
        var oo = Cabinet("Cab_StarHop", cabs, new Vector3(3.3f, 0, 8.7f), 0, bodies[2], Hex("b8448f"), "marquee_dead2", false, "screen_dead");
        Sign(oo, new Vector3(0.05f, 1.42f, -0.02f), 6f);
        var lean = Cabinet("Cab_RaceX", cabs, new Vector3(5.6f, 0, 8.7f), -8, bodies[1], Hex("2fa5b8"), "marquee_dead3", false, "screen_cracked");
        lean.Rotate(0, 0, 3.5f, Space.Self);

        // Left wall (facing +x)
        Cabinet("Cab_L1", cabs, new Vector3(-7.15f, 0, 4f), -90, bodies[3], Hex("c9a440"), "marquee_dead3", false, "screen_dead");
        Sheeted("Cab_Sheeted_B", cabs, new Vector3(-7.15f, 0, 1.5f), -90);
        var l3 = Cabinet("Cab_L3", cabs, new Vector3(-7.15f, 0, -1f), -90, bodies[0], Hex("b8448f"), "marquee_dead1", false, "screen_cracked");
        Sign(l3, new Vector3(-0.1f, 1.38f, -0.02f), -8f);

        // Right wall (facing -x)
        Cabinet("Cab_R1", cabs, new Vector3(7.15f, 0, 4.5f), 90, bodies[2], Hex("2fa5b8"), "marquee_dead2", false, "screen_dead");
        var r2 = Cabinet("Cab_R2", cabs, new Vector3(7.15f, 0, 2f), 96, bodies[1], Hex("5b62d6"), "marquee_dead1", false, "screen_cracked");
        r2.Rotate(0, 0, -2.5f, Space.Self);
    }

    /// <summary>A cabinet hidden under a dusty sheet.</summary>
    static void Sheeted(string name, Transform parent, Vector3 pos, float yaw)
    {
        var cab = Group(name, parent);
        cab.position = pos; cab.rotation = Quaternion.Euler(0, yaw, 0);
        Material sheet = Lit("DustSheet", Hex("8f8a99"), 0.05f);
        Box("Sheet", cab, new Vector3(0, 1.1f, 0.4f), new Vector3(1.32f, 2.25f, 0.92f), sheet, true);
        Box("SheetHem", cab, new Vector3(0, 0.12f, 0.4f), new Vector3(1.48f, 0.24f, 1.06f), sheet, false, new Vector3(0, 4, 0));
        Ball("SheetTop", cab, new Vector3(0.1f, 2.22f, 0.4f), new Vector3(1.3f, 0.18f, 0.9f), sheet);
    }

    static void Sign(Transform cab, Vector3 local, float tilt)
    {
        Material m = Lit("OutOfOrder", Color.white, 0.1f, Tex("outoforder"));
        var q = Quad("OutOfOrderSign", cab.Find("Shell"), local, new Vector2(0.5f, 0.33f), m);
        q.transform.localRotation = Quaternion.Euler(0, 0, tilt);
        q.transform.localPosition += new Vector3(0, 0, -0.01f);
    }

    // ================================================================ props

    static void BuildProps()
    {
        var props = Group("Props", root);
        Material wood = Lit("WoodDark", Hex("4a3022"), 0.3f);
        Material card = Lit("Cardboard", Hex("8a6a45"), 0.05f);
        Material chrome = Lit("Chrome", Hex("8c8aa0"), 0.7f, null, 0.8f);
        Material seat = Lit("SeatRed", Hex("7a2a3a"), 0.4f);
        Material glass = Lit("CounterTop", Hex("2a2a3a"), 0.9f);

        // Prize counter (right wall, front half)
        Box("PrizeCounter", props, new Vector3(7.0f, 0.55f, -4.5f), new Vector3(1.2f, 1.1f, 4.2f), wood, true);
        Box("CounterTop", props, new Vector3(6.95f, 1.13f, -4.5f), new Vector3(1.3f, 0.06f, 4.3f), glass);
        Box("PrizeShelf1", props, new Vector3(7.85f, 2.0f, -4.5f), new Vector3(0.3f, 0.05f, 4f), wood);
        Box("PrizeShelf2", props, new Vector3(7.85f, 2.8f, -4.5f), new Vector3(0.3f, 0.05f, 4f), wood);
        string[] plush = { "b8448f", "2fa5b8", "c9a440", "6a9a4a", "e8553f", "5b62d6" };
        var rnd = new System.Random(5);
        for (int i = 0; i < 10; i++)
        {
            Color c = Hex(plush[i % plush.Length]) * 0.75f;
            float y = i < 5 ? 2.2f : 3.0f;
            float z = -6.2f + (i % 5) * 0.85f + (float)rnd.NextDouble() * 0.2f;
            Ball("Plush", props, new Vector3(7.8f, y, z), new Vector3(0.32f, 0.3f, 0.3f), Lit("Plush_" + plush[i % plush.Length], c, 0.05f));
            Ball("PlushHead", props, new Vector3(7.78f, y + 0.22f, z), Vector3.one * 0.2f, Lit("Plush_" + plush[i % plush.Length], c, 0.05f));
        }

        // Cardboard boxes (front-left corner)
        Box("Box1", props, new Vector3(-6.8f, 0.35f, -8.4f), new Vector3(0.8f, 0.7f, 0.8f), card, true, new Vector3(0, 12, 0));
        Box("Box2", props, new Vector3(-6.0f, 0.3f, -8.8f), new Vector3(0.6f, 0.6f, 0.6f), card, true, new Vector3(0, -20, 0));
        Box("Box3", props, new Vector3(-6.7f, 0.95f, -8.4f), new Vector3(0.55f, 0.5f, 0.55f), card, true, new Vector3(0, 35, 0));
        Box("Box4", props, new Vector3(6.6f, 0.3f, 8.9f), new Vector3(0.6f, 0.6f, 0.6f), card, true, new Vector3(0, 8, 0));

        // Stools - one standing, one knocked over
        Stool(props, new Vector3(-1.6f, 0, 6.6f), false, chrome, seat);
        Stool(props, new Vector3(2.0f, 0, 5.4f), true, chrome, seat);

        // Litter: old tickets on the carpet
        Material ticket = Lit("FloorTicket", Hex("c9a440"), 0.1f);
        for (int i = 0; i < 40; i++)
        {
            float x = (float)(rnd.NextDouble() * 13 - 6.5);
            float z = (float)(rnd.NextDouble() * 15 - 6);
            var t = Quad("Ticket", props, new Vector3(x, 0.006f, z), new Vector2(0.14f, 0.07f), ticket);
            t.transform.rotation = Quaternion.Euler(90, rnd.Next(0, 360), 0);
        }

        // Posters
        Material p1 = Lit("Poster_StarHop", Color.white, 0.05f, Tex("poster_starhop"));
        Material p2 = Lit("Poster_MegaBlox", Color.white, 0.05f, Tex("poster_megablox"));
        Quad("Poster_StarHop", props, new Vector3(-7.98f, 2.6f, 6.6f), new Vector2(0.9f, 1.35f), p1).transform.rotation = Quaternion.Euler(0, -90, 3);
        Quad("Poster_MegaBlox", props, new Vector3(7.98f, 2.5f, 6.4f), new Vector2(0.9f, 1.35f), p2).transform.rotation = Quaternion.Euler(0, 90, -4);
        Quad("Poster_Back", props, new Vector3(-1.9f, 2.7f, 9.98f), new Vector2(0.8f, 1.2f), p2).transform.rotation = Quaternion.Euler(0, 0, 5);

        // Cobwebs in the corners and on a dead cabinet
        Material web = Cutout("Cobweb", Tex("cobweb"));
        Web(props, new Vector3(-7.9f, 4.9f, 9.9f), Quaternion.Euler(0, 0, 180), 1.4f, web);
        Web(props, new Vector3(7.9f, 4.9f, 9.9f), Quaternion.Euler(0, 180, 180), 1.4f, web);
        Web(props, new Vector3(-7.9f, 4.9f, -9.9f), Quaternion.Euler(0, 0, 180), 1.2f, web);
        Web(props, new Vector3(-6.2f, 2.25f, 8.95f), Quaternion.Euler(0, 0, 90), 0.6f, web);

        // Broken window on the left wall (moonlight source)
        Material window = Neon("Moonlight", new Color(0.55f, 0.65f, 1f), 1.4f);
        var win = Quad("Window", props, new Vector3(-7.98f, 3.7f, -3f), new Vector2(1.6f, 1.0f), window);
        win.transform.rotation = Quaternion.Euler(0, -90, 0);
        Box("WindowBar", props, new Vector3(-7.96f, 3.7f, -3f), new Vector3(0.04f, 1.0f, 0.05f), Lit("Cab_Dark", Hex("15111c"), 0.4f));
        Box("WindowBarH", props, new Vector3(-7.96f, 3.7f, -3f), new Vector3(0.04f, 0.05f, 1.6f), Lit("Cab_Dark", Hex("15111c"), 0.4f));
    }

    static void Stool(Transform parent, Vector3 pos, bool knocked, Material chrome, Material seat)
    {
        var st = Group("Stool", parent);
        st.position = pos;
        Cyl("Leg", st, new Vector3(0, 0.35f, 0), new Vector3(0.06f, 0.35f, 0.06f), chrome);
        Cyl("Base", st, new Vector3(0, 0.02f, 0), new Vector3(0.4f, 0.02f, 0.4f), chrome);
        Cyl("Seat", st, new Vector3(0, 0.74f, 0), new Vector3(0.42f, 0.06f, 0.42f), seat);
        if (knocked) { st.rotation = Quaternion.Euler(0, 35, 88); st.position += new Vector3(0, 0.22f, 0); }
    }

    static void Web(Transform parent, Vector3 pos, Quaternion rot, float size, Material m)
    {
        var w = Quad("Cobweb", parent, pos, new Vector2(size, size), m);
        w.transform.rotation = rot;
    }

    // ================================================================ neon signs

    static void BuildNeon()
    {
        var neon = Group("NeonSigns", root);

        // "ARCADE" sign above the back wall: "ARC" buzzes, "ADE" is dead until the win.
        string word = "ARCADE";
        float px = 0.11f;
        float startX = -(word.Length * 6 - 1) * px / 2f;
        for (int i = 0; i < word.Length; i++)
        {
            var parts = new List<Matrix4x4>();
            string[] g = Glyph(word[i]);
            for (int r = 0; r < 7; r++)
                for (int c = 0; c < 5; c++)
                    if (g[r][c] == '1')
                        parts.Add(Matrix4x4.TRS(new Vector3(c * px, -r * px, 0), Quaternion.identity, new Vector3(px * 0.8f, px * 0.8f, 0.04f)));
            bool buzzing = i < 3;
            Color col = buzzing ? Hex("ff4fd8") : Hex("3fd6c2");
            var letter = CombinedNeon("Neon_" + word[i] + i, neon, parts, Neon("NeonSign_" + (buzzing ? "Pink" : "Teal"), col, 4f));
            letter.transform.position = new Vector3(startX + i * 6 * px, 4.35f, 9.95f);
            if (buzzing) flickerNeons.Add(letter.GetComponent<Renderer>());
            else winNeons.Add(letter.GetComponent<Renderer>());
        }
        flickerLights.Add(MakeLight("ArcadeSignGlow", neon, new Vector3(0, 4.1f, 9.3f), LightType.Point, new Color(1f, 0.35f, 0.85f), 1.6f, 4.5f));

        // Lightning bolt on the left wall (buzzing)
        var bolt = new List<Matrix4x4>();
        Vector2[] pts = { new Vector2(0, 0), new Vector2(-0.35f, -0.6f), new Vector2(0.05f, -0.6f), new Vector2(-0.3f, -1.3f) };
        for (int i = 0; i < pts.Length - 1; i++) bolt.Add(Tube(pts[i], pts[i + 1]));
        var boltGo = CombinedNeon("Neon_Bolt", neon, bolt, Neon("NeonSign_Yellow", Hex("ffd34e"), 4f));
        boltGo.transform.position = new Vector3(-7.92f, 3.9f, 1.5f);
        boltGo.transform.rotation = Quaternion.Euler(0, -90, 0);
        flickerNeons.Add(boltGo.GetComponent<Renderer>());

        // Star ring on the right wall (dead until the win)
        var ring = new List<Matrix4x4>();
        for (int i = 0; i < 20; i++)
        {
            float a0 = i * Mathf.PI * 2 / 20, a1 = (i + 1) * Mathf.PI * 2 / 20;
            ring.Add(Tube(new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.6f, new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 0.6f));
        }
        var ringGo = CombinedNeon("Neon_Ring", neon, ring, Neon("NeonSign_Teal", Hex("3fd6c2"), 4f));
        ringGo.transform.position = new Vector3(7.92f, 3.6f, 1.0f);
        ringGo.transform.rotation = Quaternion.Euler(0, 90, 0);
        winNeons.Add(ringGo.GetComponent<Renderer>());
    }

    static Matrix4x4 Tube(Vector2 a, Vector2 b)
    {
        Vector2 mid = (a + b) / 2f; Vector2 d = b - a;
        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        return Matrix4x4.TRS(mid, Quaternion.Euler(0, 0, ang), new Vector3(d.magnitude + 0.04f, 0.06f, 0.06f));
    }

    static GameObject CombinedNeon(string name, Transform parent, List<Matrix4x4> parts, Material mat)
    {
        Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var combine = new CombineInstance[parts.Count];
        for (int i = 0; i < parts.Count; i++) combine[i] = new CombineInstance { mesh = cube, transform = parts[i] };
        string path = MeshFolder + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        var mesh = new Mesh { name = name };
        mesh.CombineMeshes(combine, true, true);
        AssetDatabase.CreateAsset(mesh, path);

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // ================================================================ lights & dust

    static void BuildLights()
    {
        var lights = Group("Lights", root);

        // Moonlight beam from the broken window
        var moon = MakeLight("MoonBeam", lights, new Vector3(-7.6f, 3.7f, -3f), LightType.Spot, new Color(0.55f, 0.65f, 1f), 14f, 14f);
        moon.transform.rotation = Quaternion.LookRotation(new Vector3(1f, -0.9f, 0.35f));
        moon.spotAngle = 38f; moon.shadows = LightShadows.Soft;

        // Soft fill so Kip and the crank/lever are always readable
        MakeLight("PlayAreaFill", lights, new Vector3(0, 2.8f, 4.5f), LightType.Point, new Color(1f, 0.75f, 0.6f), 2.6f, 10f);

        // Hanging lamps: one buzzing, two dead until the win
        Material shade = Lit("LampShade", Hex("2a3a2e"), 0.5f, null, 0.4f);
        Material cord = Lit("Cab_Dark", Hex("15111c"), 0.4f);
        Vector3[] lampPos = { new Vector3(-3f, 0, 3f), new Vector3(3f, 0, -2f), new Vector3(-2f, 0, -6f) };
        for (int i = 0; i < lampPos.Length; i++)
        {
            var lamp = Group("HangingLamp", lights);
            lamp.position = new Vector3(lampPos[i].x, 0, lampPos[i].z);
            Cyl("Cord", lamp, new Vector3(0, 4.6f, 0), new Vector3(0.02f, 0.4f, 0.02f), cord);
            Cyl("Shade", lamp, new Vector3(0, 4.12f, 0), new Vector3(0.6f, 0.1f, 0.6f), shade);
            var bulb = Ball("Bulb", lamp, new Vector3(0, 4.0f, 0), Vector3.one * 0.14f, Neon("Bulb", Hex("ffcf8a"), 3f));
            var light = MakeLight("LampLight", lamp, new Vector3(0, 3.85f, 0), LightType.Point, new Color(1f, 0.8f, 0.55f), 2.2f, 7f);
            if (i == 0) { flickerLights.Add(light); flickerNeons.Add(bulb.GetComponent<Renderer>()); }
            else { winLights.Add(light); winNeons.Add(bulb.GetComponent<Renderer>()); }
        }

        // Extra lights for the "arcade comes back to life" moment
        winLights.Add(MakeLight("WinWash_Pink", lights, new Vector3(-4f, 3.5f, 6f), LightType.Point, new Color(1f, 0.4f, 0.8f), 3f, 9f));
        winLights.Add(MakeLight("WinWash_Teal", lights, new Vector3(4f, 3.5f, 6f), LightType.Point, new Color(0.3f, 0.9f, 1f), 3f, 9f));
        winLights.Add(MakeLight("WinWash_Warm", lights, new Vector3(0f, 4f, -3f), LightType.Point, new Color(1f, 0.85f, 0.6f), 3f, 11f));
    }

    static void BuildDust()
    {
        Material dustMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");

        Dust("DustMotes_Room", new Vector3(0, 2.2f, 1f), new Vector3(14f, 4f, 17f), 18, new Color(1f, 0.92f, 0.8f, 0.35f), dustMat);
        var beam = Dust("DustMotes_MoonBeam", new Vector3(-5.2f, 2f, -2.4f), new Vector3(4f, 3.5f, 2.5f), 30, new Color(0.75f, 0.85f, 1f, 0.6f), dustMat);
        beam.transform.rotation = Quaternion.Euler(0, 0, -40);
    }

    static GameObject Dust(string name, Vector3 pos, Vector3 box, float rate, Color color, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 10f; main.startSpeed = 0.03f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.04f);
        main.startColor = color; main.maxParticles = 400; main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = rate;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box;
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.08f; noise.frequency = 0.2f;
        var fade = ps.colorOverLifetime; fade.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                     new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
        fade.color = grad;
        var r = go.GetComponent<ParticleSystemRenderer>();
        if (mat != null) r.sharedMaterial = mat;
        return go;
    }

    // ================================================================ post & camera

    static void SetUpPostProcessing()
    {
        var volGo = GameObject.Find("Global Volume");
        if (volGo == null) return;
        var vol = volGo.GetComponent<Volume>();
        VolumeProfile p = vol.sharedProfile;
        if (p == null) return;

        Bloom bloom = Get<Bloom>(p);
        bloom.threshold.Override(0.85f); bloom.intensity.Override(1.3f); bloom.scatter.Override(0.7f);
        Vignette vig = Get<Vignette>(p);
        vig.intensity.Override(0.38f); vig.smoothness.Override(0.45f); vig.color.Override(new Color(0.05f, 0.02f, 0.08f));
        Tonemapping tm = Get<Tonemapping>(p);
        tm.mode.Override(TonemappingMode.ACES);
        ColorAdjustments ca = Get<ColorAdjustments>(p);
        ca.postExposure.Override(0.75f); ca.contrast.Override(12f); ca.saturation.Override(-6f);
        FilmGrain fg = Get<FilmGrain>(p);
        fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(0.22f);
        EditorUtility.SetDirty(p);
    }

    static T Get<T>(VolumeProfile p) where T : VolumeComponent
    {
        if (!p.TryGet(out T c)) c = p.Add<T>(true);
        c.active = true;
        return c;
    }

    static void SetUpCamera()
    {
        var cam = Camera.main;
        if (cam != null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            EditorUtility.SetDirty(data);
        }
        // A lower, closer room camera that frames Kip and the live cabinet.
        var room = GameObject.Find("RoomCamera");
        if (room != null)
        {
            room.transform.SetPositionAndRotation(new Vector3(0f, 3.4f, -4.5f), Quaternion.Euler(18f, 0f, 0f));
            var cm = room.GetComponent<CinemachineCamera>();
            if (cm != null) { var lens = cm.Lens; lens.FieldOfView = 55f; cm.Lens = lens; }
        }
    }

    // ================================================================ building helpers

    static Transform Group(string name, Transform parent)
    {
        var g = new GameObject(name);
        if (parent != null) g.transform.SetParent(parent, false);
        return g.transform;
    }

    static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material m, bool keepCollider, Vector3 rot)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = rot;
        if (!keepCollider) Object.DestroyImmediate(g.GetComponent<Collider>());
        g.GetComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    static GameObject Box(string n, Transform p, Vector3 pos, Vector3 s, Material m, bool collider = false, Vector3 rot = default)
        => Prim(PrimitiveType.Cube, n, p, pos, s, m, collider, rot);
    static GameObject Cyl(string n, Transform p, Vector3 pos, Vector3 s, Material m, Vector3 rot = default)
        => Prim(PrimitiveType.Cylinder, n, p, pos, s, m, false, rot);
    static GameObject Ball(string n, Transform p, Vector3 pos, Vector3 s, Material m)
        => Prim(PrimitiveType.Sphere, n, p, pos, s, m, false, Vector3.zero);
    static GameObject Quad(string n, Transform p, Vector3 pos, Vector2 size, Material m)
        => Prim(PrimitiveType.Quad, n, p, pos, new Vector3(size.x, size.y, 1), m, false, Vector3.zero);

    static Light MakeLight(string name, Transform parent, Vector3 localPos, LightType type, Color c, float intensity, float range)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = parent != null ? parent.TransformPoint(localPos) : localPos; // position is relative to the parent
        var l = g.AddComponent<Light>();
        l.type = type; l.color = c; l.intensity = intensity; l.range = range;
        return l;
    }

    // ---------------- materials

    static Material Lit(string name, Color c, float smooth, Texture tex = null, float metal = 0f)
    {
        var m = LoadOrCreate(name, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Neon(string name, Color c, float intensity)
    {
        var m = LoadOrCreate(name, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", c * 0.4f); m.SetFloat("_Smoothness", 0.6f);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        m.SetColor("_EmissionColor", c * intensity);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material NeonTex(string name, Texture tex, float intensity)
    {
        var m = Neon(name, Color.white, intensity);
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseMap", tex);
        m.SetTexture("_EmissionMap", tex);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Cutout(string name, Texture tex)
    {
        var m = LoadOrCreate(name, "Universal Render Pipeline/Unlit");
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.85f, 1f));
        m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.3f); m.EnableKeyword("_ALPHATEST_ON");
        m.SetFloat("_Cull", 0f);
        m.renderQueue = (int)RenderQueue.AlphaTest;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material LoadOrCreate(string name, string shader)
    {
        string path = MatFolder + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        else if (m.shader.name != shader) m.shader = Shader.Find(shader);
        return m;
    }

    static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name + ".png");

    static void FixTextureImports()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Room" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Default;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = path.EndsWith("carpet.png");
            imp.wrapMode = path.EndsWith("carpet.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
    }

    static void Folder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out Color c); return c; }

    static void Fill<T>(SerializedProperty arr, List<T> items) where T : Object
    {
        arr.arraySize = items.Count;
        for (int i = 0; i < items.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    static string[] Glyph(char ch)
    {
        switch (ch)
        {
            case 'A': return new[] { "01110", "10001", "10001", "11111", "10001", "10001", "10001" };
            case 'R': return new[] { "11110", "10001", "10001", "11110", "10100", "10010", "10001" };
            case 'C': return new[] { "01111", "10000", "10000", "10000", "10000", "10000", "01111" };
            case 'D': return new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" };
            case 'E': return new[] { "11111", "10000", "11110", "10000", "10000", "10000", "11111" };
            default:  return new[] { "00000", "00000", "00000", "00000", "00000", "00000", "00000" };
        }
    }
}
#endif
