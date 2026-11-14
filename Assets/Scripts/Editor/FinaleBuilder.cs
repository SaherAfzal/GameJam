#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu: POP OUT > Build Finale
///
/// Adds and connects: AudioManager (music + all SFX), HUD (tickets + timer), tickets,
/// Tok in both worlds, the 3D Star, confetti, the win camera and the win screen.
/// Run after the other three builders. Safe to run again.
/// </summary>
public static class FinaleBuilder
{
    const string HUD = "Assets/Art/HUD/";
    const string SFX = "Assets/Audio/SFX/";
    const string MUSIC = "Assets/Audio/Music/";

    [MenuItem("POP OUT/Build Finale")]
    public static void Build()
    {
        FixImports();
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        Material particleMat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");

        GameObject cab = GameObject.Find("PlayableCabinet");
        GameObject kip3D = GameObject.Find("Kip3D");
        Transform level = GameObject.Find("Pixel2D_Level").transform;
        Transform objects = level.Find("Objects");
        Transform screen = cab.GetComponentsInChildren<Transform>(true).First(t => t.name == "Screen");
        foreach (string old in new[] { "AudioManager", "HUDCanvas", "WinCanvas", "TokGuide", "Tok3D", "Star3D", "WinCam", "Confetti", "StarHoverPoint" })
        { var o = GameObject.Find(old); if (o) Undo.DestroyObjectImmediate(o); }
        { var o = objects.Find("Tok2D"); if (o) Undo.DestroyObjectImmediate(o.gameObject); }
        foreach (string old in new[] { "TokSpot_Cabinet", "TokSpot_Crank", "TokSpot_Lever" })
        { var o = cab.transform.Find(old); if (o) Undo.DestroyObjectImmediate(o.gameObject); }
        { var o = screen.Find("CabinetSpeaker"); if (o) Undo.DestroyObjectImmediate(o.gameObject); }

        // ================= AUDIO
        var audioGo = New("AudioManager", null);
        var am = audioGo.AddComponent<AudioManager>();
        var vol = new Dictionary<string, float> { { "crank_tick", 0.45f }, { "land", 0.5f }, { "jump", 0.55f }, { "tok", 0.6f }, { "glitch", 0.7f }, { "win", 0.9f }, { "smash", 1f }, { "door", 0.9f } };
        var soundsProp = new SerializedObject(am).FindProperty("sounds");
        var clips = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio/SFX" }).Select(g => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).ToList();
        var so = new SerializedObject(am);
        soundsProp = so.FindProperty("sounds");
        soundsProp.arraySize = clips.Count;
        for (int i = 0; i < clips.Count; i++)
        {
            string n = clips[i].name.Replace("sfx_", "");
            var e = soundsProp.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("name").stringValue = n;
            e.FindPropertyRelative("clip").objectReferenceValue = clips[i];
            e.FindPropertyRelative("volume").floatValue = vol.TryGetValue(n, out float v) ? v : 0.8f;
            e.FindPropertyRelative("pitchJitter").floatValue = n == "win" || n == "star" ? 0f : 0.06f;
        }
        var waltz = Music(New("Waltz", audioGo.transform), MUSIC + "music_waltz.wav", 0f);
        var speaker = New("CabinetSpeaker", screen);
        speaker.transform.localPosition = Vector3.zero;
        var chip = Music(speaker, MUSIC + "music_chip.wav", 1f);
        chip.minDistance = 1.2f; chip.maxDistance = 16f; chip.rolloffMode = AudioRolloffMode.Logarithmic; chip.dopplerLevel = 0f;
        var lowpass = speaker.AddComponent<AudioLowPassFilter>();
        so.FindProperty("waltz").objectReferenceValue = waltz;
        so.FindProperty("chiptune").objectReferenceValue = chip;
        so.FindProperty("chipMuffle").objectReferenceValue = lowpass;
        so.ApplyModifiedPropertiesWithoutUndo();

        // ================= HUD
        var hudCanvas = Canvas("HUDCanvas", 10);
        var hud = UI("HUD", hudCanvas.transform, Vector2.zero, Vector2.zero);
        Stretch(hud);
        var ticketIcon = Img("TicketIcon", hud.transform, HUD.Replace("HUD/", "Pixel/") + "ticket.png", new Vector2(56, -50), new Vector2(96, 96), new Vector2(0, 1));
        var ticketNum = Num("TicketText", hud.transform, new Vector2(110, -50), 6f, "x00", new Color(1f, 0.83f, 0.31f));
        Img("ClockIcon", hud.transform, HUD + "icon_clock.png", new Vector2(56, -130), new Vector2(54, 54), new Vector2(0, 1));
        var timeNum = Num("TimeText", hud.transform, new Vector2(110, -130), 6f, "00:00", Color.white);
        var counter = hudCanvas.AddComponent<TicketCounter>();
        Set(counter, "hud", hud); Set(counter, "ticketText", ticketNum); Set(counter, "timeText", timeNum);
        Set(counter, "ticketIcon", ticketIcon.rectTransform);

        // How-to-play cards at the bottom of the screen
        var cards = UI("HowToPlay", hudCanvas.transform, Vector2.zero, Vector2.zero); Stretch(cards);
        CanvasGroup Card(string n, string sprite)
        {
            var img = Img(n, cards.transform, HUD + sprite + ".png", new Vector2(0f, 40f), PxSize(HUD + sprite + ".png", 3.5f), new Vector2(0.5f, 0f));
            var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0f); rt.anchoredPosition = new Vector2(0f, 40f);
            return img.gameObject.AddComponent<CanvasGroup>();
        }
        var how = cards.AddComponent<HowToPlay>();
        Set(how, "outsideCard", Card("OutsideCard", "card_outside"));
        Set(how, "insideCard", Card("InsideCard", "card_inside"));

        foreach (Transform t in objects.Cast<Transform>().Where(t => t.name == "Ticket"))
            if (t.GetComponent<Ticket>() == null) t.gameObject.AddComponent<Ticket>();

        // ================= WIN SCREEN
        var winCanvas = Canvas("WinCanvas", 20);
        var group = UI("Group", winCanvas.transform, Vector2.zero, Vector2.zero); Stretch(group);
        var cg = group.AddComponent<CanvasGroup>();
        var dim = group.AddComponent<Image>(); dim.color = new Color(0.05f, 0.02f, 0.1f, 0.55f); dim.raycastTarget = false;
        var panelImg = Img("Panel", group.transform, HUD + "panel.png", Vector2.zero, new Vector2(800, 660), new Vector2(0.5f, 0.5f));
        panelImg.type = Image.Type.Sliced; panelImg.pixelsPerUnitMultiplier = 1.5f;
        var panel = panelImg.rectTransform;
        Img("Title", panel, HUD + "win_title.png", new Vector2(0, 230), PxSize(HUD + "win_title.png", 4), new Vector2(0.5f, 0.5f));
        Img("TimeLabel", panel, HUD + "win_time.png", new Vector2(-300, 100), PxSize(HUD + "win_time.png", 5), new Vector2(0f, 0.5f));
        var winTime = Num("TimeValue", panel, new Vector2(60, 100), 6f, "00:00", Color.white, new Vector2(0.5f, 0.5f));
        Img("TicketsLabel", panel, HUD + "win_tickets.png", new Vector2(-300, 10), PxSize(HUD + "win_tickets.png", 5), new Vector2(0f, 0.5f));
        var winTickets = Num("TicketsValue", panel, new Vector2(60, 10), 6f, "00", new Color(1f, 0.83f, 0.31f), new Vector2(0.5f, 0.5f));
        Img("RankLabel", panel, HUD + "win_rank.png", new Vector2(-300, -110), PxSize(HUD + "win_rank.png", 5), new Vector2(0f, 0.5f));
        var rankImg = Img("Rank", panel, HUD + "rank_S.png", new Vector2(130, -110), PxSize(HUD + "rank_S.png", 5), new Vector2(0.5f, 0.5f));
        var again = Img("Again", panel, HUD + "win_again.png", new Vector2(0, -255), PxSize(HUD + "win_again.png", 4), new Vector2(0.5f, 0.5f));
        var win = winCanvas.AddComponent<WinScreen>();
        Set(win, "group", cg); Set(win, "panel", panel); Set(win, "timeText", winTime); Set(win, "ticketText", winTickets);
        Set(win, "rankImage", rankImg); Set(win, "againLabel", again.gameObject);
        Set(win, "rankS", S(HUD + "rank_S.png")); Set(win, "rankA", S(HUD + "rank_A.png"));
        Set(win, "rankB", S(HUD + "rank_B.png")); Set(win, "rankC", S(HUD + "rank_C.png"));

        // ================= TOK (both worlds)
        var tok3D = New("Tok3D", null);
        var face3D = SpriteObj("Face", tok3D.transform, HUD + "tok_0.png", Vector3.zero, 5, spriteMat);
        var bubble3D = SpriteObj("Bubble", tok3D.transform, HUD + "tok_hopin.png", new Vector3(0.35f, 0.45f, 0f), 6, spriteMat);
        tok3D.transform.position = cab.transform.TransformPoint(new Vector3(-0.9f, 2.3f, -0.4f));

        var tok2D = New("Tok2D", objects);
        var face2D = SpriteObj("Face", tok2D.transform, HUD + "tok_0.png", Vector3.zero, 40, spriteMat);
        var bubble2D = SpriteObj("Bubble", tok2D.transform, HUD + "tok_stuck.png", new Vector3(0.35f, 0.45f, 0f), 41, spriteMat);

        Transform Spot(string n, Vector3 local) { var g = New(n, cab.transform); g.transform.localPosition = local; return g.transform; }
        var spotCab = Spot("TokSpot_Cabinet", new Vector3(-0.95f, 2.35f, -0.4f));
        var spotCrank = Spot("TokSpot_Crank", new Vector3(1.35f, 1.9f, -0.2f));
        var spotLever = Spot("TokSpot_Lever", new Vector3(-1.35f, 1.9f, -0.2f));

        var guide = New("TokGuide", null).AddComponent<TokGuide>();
        Set(guide, "tok3D", tok3D.transform); Set(guide, "face3D", face3D); Set(guide, "bubble3D", bubble3D);
        Set(guide, "tok2D", tok2D.transform); Set(guide, "face2D", face2D); Set(guide, "bubble2D", bubble2D);
        Set(guide, "faceOpen", S(HUD + "tok_0.png")); Set(guide, "faceBlink", S(HUD + "tok_1.png"));
        Set(guide, "hopIn", S(HUD + "tok_hopin.png")); Set(guide, "stuck", S(HUD + "tok_stuck.png"));
        Set(guide, "crank", S(HUD + "tok_crank.png")); Set(guide, "tilt", S(HUD + "tok_tilt.png"));
        Set(guide, "hurry", S(HUD + "tok_hurry.png")); Set(guide, "newHero", S(HUD + "tok_newhero.png"));
        Set(guide, "cabinetSpot", spotCab); Set(guide, "crankSpot", spotCrank); Set(guide, "leverSpot", spotLever);
        Set(guide, "kip3D", kip3D.transform); Set(guide, "kip2D", level.Find("PixelKip"));
        Set(guide, "drawbridge", level.Find("Drawbridge").GetComponent<Animator>());
        Set(guide, "crackedWall", level.Find("CrackedWall").GetComponent<BreakableWall>());
        // Tok's "where is Kip?" checkpoints, read from the level so they follow any map edits.
        var water = level.Find("Water").GetComponent<UnityEngine.Tilemaps.Tilemap>(); water.CompressBounds();
        var wallMap = level.Find("CrackedWall").GetComponent<UnityEngine.Tilemaps.Tilemap>(); wallMap.CompressBounds();
        var gso = new SerializedObject(guide);
        gso.FindProperty("riverX").floatValue = water.CellToWorld(water.cellBounds.min).x;
        gso.FindProperty("bridgeEndX").floatValue = water.CellToWorld(water.cellBounds.max).x;
        gso.FindProperty("boulderX").floatValue = objects.Find("Boulder").position.x - 2f;
        gso.FindProperty("wallX").floatValue = wallMap.CellToWorld(wallMap.cellBounds.min).x + 1f;
        gso.ApplyModifiedPropertiesWithoutUndo();

        // ================= 3D STAR, CONFETTI, WIN CAMERA
        var star3D = BuildStar3D(particleMat);
        star3D.transform.position = screen.position;
        star3D.SetActive(false);
        var hover = New("StarHoverPoint", null); hover.transform.position = new Vector3(0f, 3.0f, 6.0f);

        var confettiRoot = New("Confetti", null);
        var confetti = new List<ParticleSystem>
        {
            Confetti(confettiRoot.transform, new Vector3(-3f, 4.7f, 6f), particleMat),
            Confetti(confettiRoot.transform, new Vector3(3f, 4.7f, 6f), particleMat),
            Confetti(confettiRoot.transform, new Vector3(0f, 4.8f, 3.5f), particleMat),
        };

        var winCamGo = New("WinCam", null);
        Vector3 camPos = new Vector3(0.7f, 1.6f, 2.7f), look = new Vector3(0f, 2.5f, 7.5f);
        winCamGo.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(look - camPos));
        var winCam = winCamGo.AddComponent<CinemachineCamera>();
        winCam.Priority = 0;
        var lens = winCam.Lens; lens.FieldOfView = 58f; winCam.Lens = lens;
        winCamGo.AddComponent<CinemachineImpulseListener>();

        Transform star2D = objects.Find("Star");
        var collector = star2D.GetComponent<StarCollector>();
        if (collector == null) collector = star2D.gameObject.AddComponent<StarCollector>();
        Set(collector, "portal", cab.GetComponent<CabinetPortal>());
        Set(collector, "cabinetScreen", screen);
        Set(collector, "star3D", star3D.transform);
        Set(collector, "hoverPoint", hover.transform);
        Set(collector, "winCamera", winCam);
        Set(collector, "winScreen", win);
        Set(collector, "kip3D", kip3D.transform);
        var cso = new SerializedObject(collector);
        var arr = cso.FindProperty("confetti"); arr.arraySize = confetti.Count;
        for (int i = 0; i < confetti.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = confetti[i];
        cso.ApplyModifiedPropertiesWithoutUndo();

        // ================= HIDDEN PRESENTER SHORTCUTS (F1 skip step, F2 restart)
        { var o = GameObject.Find("DemoShortcuts"); if (o) Undo.DestroyObjectImmediate(o); }
        var demo = New("DemoShortcuts", null).AddComponent<DemoShortcuts>();
        Set(demo, "kip2D", level.Find("PixelKip").GetComponent<PixelKipController>());
        Set(demo, "drawbridge", level.Find("Drawbridge").GetComponent<Animator>());
        Set(demo, "crackedWall", level.Find("CrackedWall").GetComponent<BreakableWall>());
        Set(demo, "finalDoor", level.Find("FinalDoor").GetComponent<FinalDoor>());
        Set(demo, "doorCenter", level.Find("FinalDoor/DoorCenter"));
        Set(demo, "star", star2D);

        EditorSceneManager.MarkSceneDirty(cab.scene);
        Debug.Log("[FinaleBuilder] Finale built and connected.");
    }

    // ================================================================ 3D star

    static GameObject BuildStar3D(Material particleMat)
    {
        var go = New("Star3D", null);
        string meshPath = "Assets/Art/Room/Meshes/Star3D.asset";
        AssetDatabase.DeleteAsset(meshPath);
        var mesh = StarMesh(1f, 0.45f, 0.32f);
        AssetDatabase.CreateAsset(mesh, meshPath);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;

        string matPath = "Assets/Material/Room/Star_Gold.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, matPath); }
        mat.SetColor("_BaseColor", new Color(1f, 0.83f, 0.31f)); mat.SetFloat("_Smoothness", 0.8f); mat.SetFloat("_Metallic", 0.6f);
        mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", new Color(1f, 0.75f, 0.25f) * 3f);
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;

        var lightGo = New("Glow", go.transform);
        var l = lightGo.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.85f, 0.45f); l.intensity = 4f; l.range = 5f;

        var trail = go.AddComponent<TrailRenderer>();
        trail.time = 0.6f; trail.minVertexDistance = 0.05f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0, 0.35f), new Keyframe(1, 0f));
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.5f), 0), new GradientColorKey(new Color(1f, 0.4f, 0.8f), 1) },
                  new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0f, 1) });
        trail.colorGradient = g;
        trail.sharedMaterial = particleMat;

        var sparkGo = New("Sparkles", go.transform);
        var ps = sparkGo.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f); main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f); main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.6f), Color.white);
        var em = ps.emission; em.rateOverTime = 25f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
        sparkGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMat;
        return go;
    }

    /// <summary>A chunky 5-point star, extruded so it has thickness (front, back and sides).</summary>
    static Mesh StarMesh(float outer, float inner, float depth)
    {
        var ring = new List<Vector3>();
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float r = i % 2 == 0 ? outer : inner;
            ring.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
        }
        var v = new List<Vector3>(); var tris = new List<int>();
        float hz = depth / 2f;
        // front & back (fan around a raised centre for a slightly puffy look)
        foreach (float side in new[] { -1f, 1f })
        {
            int c = v.Count; v.Add(new Vector3(0, 0, side * hz * 1.6f));
            for (int i = 0; i < 10; i++) v.Add(ring[i] + new Vector3(0, 0, side * hz));
            for (int i = 0; i < 10; i++)
            {
                int a = c + 1 + i, b = c + 1 + (i + 1) % 10;
                if (side < 0) { tris.Add(c); tris.Add(a); tris.Add(b); } else { tris.Add(c); tris.Add(b); tris.Add(a); }
            }
        }
        // sides
        for (int i = 0; i < 10; i++)
        {
            Vector3 p0 = ring[i], p1 = ring[(i + 1) % 10];
            int s = v.Count;
            v.Add(p0 + Vector3.back * hz); v.Add(p1 + Vector3.back * hz); v.Add(p1 + Vector3.forward * hz); v.Add(p0 + Vector3.forward * hz);
            tris.Add(s); tris.Add(s + 2); tris.Add(s + 1); tris.Add(s); tris.Add(s + 3); tris.Add(s + 2);
        }
        var m = new Mesh { name = "Star3D" };
        m.SetVertices(v); m.SetTriangles(tris, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    static ParticleSystem Confetti(Transform parent, Vector3 pos, Material mat)
    {
        var go = New("ConfettiBurst", parent);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false; main.loop = false; main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
        main.startSize3D = true;
        main.startSizeX = new ParticleSystem.MinMaxCurve(0.06f, 0.1f);
        main.startSizeY = new ParticleSystem.MinMaxCurve(0.03f, 0.05f);
        main.startSizeZ = 0.01f;
        main.startRotation3D = true;
        main.gravityModifier = 0.35f;
        main.maxParticles = 300;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.31f, 0.85f), 0f), new GradientColorKey(new Color(0.25f, 0.84f, 0.76f), 0.33f),
                             new GradientColorKey(new Color(1f, 0.83f, 0.31f), 0.66f), new GradientColorKey(new Color(0.36f, 0.56f, 1f), 1f) },
                     new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(grad) { mode = ParticleSystemGradientMode.RandomColor };
        var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 120), new ParticleSystem.Burst(0.4f, 60) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.3f;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);   // shoot upward, then flutter down
        var rot = ps.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
        rot.x = new ParticleSystem.MinMaxCurve(-6f, 6f); rot.y = new ParticleSystem.MinMaxCurve(-6f, 6f); rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
        var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.5f;
        var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 1.2f; drag.limit = 100f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        r.sharedMaterial = mat;
        return ps;
    }

    // ================================================================ UI helpers

    static GameObject Canvas(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(go, name);
        var c = go.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
        var s = go.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 0.5f;
        return go;
    }

    static GameObject UI(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform; rt.anchoredPosition = pos; rt.sizeDelta = size;
        return go;
    }

    static void Stretch(GameObject go)
    {
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static Image Img(string name, Transform parent, string sprite, Vector2 pos, Vector2 size, Vector2 anchorPivot)
    {
        var go = UI(name, parent, pos, size);
        var rt = (RectTransform)go.transform;
        bool corner = anchorPivot == new Vector2(0, 1);
        rt.anchorMin = rt.anchorMax = corner ? new Vector2(0, 1) : new Vector2(0.5f, 0.5f);
        rt.pivot = corner ? new Vector2(0.5f, 0.5f) : anchorPivot;
        rt.anchoredPosition = pos;
        var img = go.AddComponent<Image>();
        img.sprite = S(sprite); img.raycastTarget = false; img.preserveAspect = false;
        return img;
    }

    static PixelNumber Num(string name, Transform parent, Vector2 pos, float scale, string text, Color color, Vector2? anchor = null)
    {
        var go = UI(name, parent, pos, new Vector2(400, 8 * scale));
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor ?? new Vector2(0, 1);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = pos;
        var n = go.AddComponent<PixelNumber>();
        var so = new SerializedObject(n);
        var g = so.FindProperty("glyphs");
        string[] names = { "d_0", "d_1", "d_2", "d_3", "d_4", "d_5", "d_6", "d_7", "d_8", "d_9", "d_colon", "d_x" };
        g.arraySize = names.Length;
        for (int i = 0; i < names.Length; i++) g.GetArrayElementAtIndex(i).objectReferenceValue = S(HUD + names[i] + ".png");
        so.FindProperty("pixelScale").floatValue = scale;
        so.FindProperty("color").colorValue = color;
        so.FindProperty("startText").stringValue = text;
        so.ApplyModifiedPropertiesWithoutUndo();
        return n;
    }

    static Vector2 PxSize(string path, float scale) { var s = S(path); return s == null ? Vector2.one * 50 : s.rect.size * scale; }

    // ================================================================ misc helpers

    static GameObject New(string name, Transform parent)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        if (parent != null) go.transform.SetParent(parent, false);
        return go;
    }

    static SpriteRenderer SpriteObj(string name, Transform parent, string sprite, Vector3 local, int order, Material mat)
    {
        var go = New(name, parent);
        go.transform.localPosition = local;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = S(sprite); sr.sortingOrder = order;
        if (mat != null) sr.sharedMaterial = mat;
        return sr;
    }

    static AudioSource Music(GameObject go, string clipPath, float spatial)
    {
        var a = go.AddComponent<AudioSource>();
        a.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
        a.loop = true; a.playOnAwake = true; a.volume = 0f; a.spatialBlend = spatial;
        return a;
    }

    static Sprite S(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

    static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError($"[FinaleBuilder] {target.GetType().Name} has no field '{field}'"); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void FixImports()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/HUD" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 16;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            bool bubble = path.Contains("/tok_") && !path.Contains("tok_0") && !path.Contains("tok_1");
            settings.spriteAlignment = bubble ? (int)SpriteAlignment.BottomLeft : (int)SpriteAlignment.Center;
            imp.SetTextureSettings(settings);
            if (path.EndsWith("panel.png")) imp.spriteBorder = new Vector4(6, 6, 6, 6);
            imp.SaveAndReimport();
        }
        // Music: stream long files, keep SFX in memory.
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio/Music" }))
        {
            var imp = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            var s = imp.defaultSampleSettings; s.loadType = AudioClipLoadType.Streaming; imp.defaultSampleSettings = s;
            imp.SaveAndReimport();
        }
    }
}
#endif
