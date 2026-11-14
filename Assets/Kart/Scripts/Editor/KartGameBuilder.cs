using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Steps B-F of TURBO TOKEN: karts (player + 3 AI), race manager, boost pads, item boxes, HUD,
/// cabinet puzzle parts, pop-out link, win sequence, audio and effects.
/// Called at the end of KartWorldBuilder.Build (menu POP OUT / Kart / A - Build Kart World + Cabinet).
/// Only adds objects under KartWorld and KartCabinet. Existing objects are only READ (for references).
/// </summary>
public static class KartGameBuilder
{
    static Sprite Spr(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);
    static Sprite Hud(string n) => Spr("Assets/Kart/HUD/" + n + ".png");
    static Sprite Old(string n) => Spr("Assets/Art/HUD/" + n + ".png");

    public static void Build(Transform world, Transform cab)
    {
        int layer = world.gameObject.layer;
        var path = world.GetComponentInChildren<WaypointPath>();
        Transform track = path.transform;
        int gapI = path.Closest(world.TransformPoint(KartWorldBuilder.GapAt));
        int tunI = path.Closest(world.TransformPoint(KartWorldBuilder.TunnelAt));
        int startI = (int)KartWorldBuilder.StartS;

        // ---------------- karts
        var grid = track.Find("StartGrid");
        var karts = new KartController[4]; var ais = new KartAI[4];
        string[] body = { "Amber", "Teal", "Magenta", "Cream" };
        float[] skill = { 0.96f, 0.93f, 0.97f, 1.0f }, lane = { 0f, -2f, 1.6f, 0f };
        var kartsRoot = new GameObject("Karts").transform; kartsRoot.SetParent(world, false);
        for (int k = 0; k < 4; k++)
        {
            karts[k] = KartFactory.Make(kartsRoot, k == 0 ? "PlayerKart" : "RivalKart" + k, body[k], k == 0, grid.GetChild(k));
            ais[k] = karts[k].gameObject.AddComponent<KartAI>();
            ais[k].kart = karts[k]; ais[k].myIndex = k; ais[k].skill = skill[k]; ais[k].laneOffset = lane[k];
        }

        // ---------------- race manager
        var mgr = new GameObject("Race");
        mgr.transform.SetParent(world, false);
        mgr.AddComponent<KartFreeze>();
        var lap = mgr.AddComponent<LapManager>();
        lap.path = path; lap.karts = karts; lap.ai = ais; lap.startIndex = startI;
        lap.gridSlots = new Transform[4]; for (int k = 0; k < 4; k++) lap.gridSlots[k] = grid.GetChild(k);
        lap.gapStart = gapI - (int)KartWorldBuilder.GapHalfLen; lap.gapEnd = gapI + (int)KartWorldBuilder.GapHalfLen;
        foreach (var a in ais) a.lap = lap;

        // ---------------- boost pads + item boxes
        var props = new GameObject("Pickups").transform; props.SetParent(track, false);
        foreach (int i in new[] { startI + 22, gapI + 22, tunI + 40 }) BoostPad(props, path, i);
        int boxI = tunI + 22;
        for (int b = -1; b <= 1; b++) ItemBox(props, path, boxI, b * 3f);

        // ---------------- camera follow + HUD
        var cam = world.Find("KartCam").GetComponent<Camera>();
        var kc = cam.GetComponent<KartCamera>(); kc.kart = karts[0];
        var hud = cam.gameObject.AddComponent<KartHUD>();
        hud.cam = cam;
        for (int d = 0; d < 10; d++) hud.digits[d] = Old("d_" + d);
        for (int p = 0; p < 4; p++) hud.places[p] = Hud("k_pos" + (p + 1));
        hud.countdown = new[] { Hud("k_cdgo"), Hud("k_cd1"), Hud("k_cd2"), Hud("k_cd3") };
        hud.lapLabel = Hud("k_lap"); hud.slash = Hud("k_slash"); hud.kmh = Hud("k_kmh"); hud.slot = Hud("k_slot");
        hud.item = Hud("k_item"); hud.keyE = Hud("k_keyE"); hud.qPop = Hud("k_qpop"); hud.keySpace = Hud("k_keySpace"); hud.tokHead = Old("tok_0");
        lap.hud = hud;

        // ---------------- cabinet parts (room side)
        Transform kip = GameObject.Find("Kip3D").transform;
        Material eMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/Room/KeyPrompt_key_e.mat");
        Material qMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/Room/KeyPrompt_key_q.mat");

        var gear = cab.Find("GearLeverPivot").gameObject.AddComponent<GearLever>();
        gear.pivot = gear.transform; Part(gear, kip, cab, new Vector3(0.62f, 1.4f, -1.25f), eMat, gear.transform.Find("Knob").GetComponent<Renderer>());

        var wheelT = cab.Find("SteeringWheel");
        var wheel = wheelT.gameObject.AddComponent<SteeringWheelPart>();
        wheel.wheel = wheelT; Part(wheel, kip, cab, new Vector3(0f, 1.65f, -0.95f), eMat, wheelT.Find("Ring").GetComponent<Renderer>());

        var swT = cab.Find("HeadlightSwitch");
        var sw = swT.gameObject.AddComponent<HeadlightSwitch>();
        sw.toggle = swT.Find("Toggle"); sw.lamp = swT.Find("Lamp").GetComponent<Renderer>(); sw.lampOn = KartWorldBuilder.Mat("Amber");
        Part(sw, kip, cab, new Vector3(0.5f, 1.55f, -0.45f), eMat, sw.toggle.GetComponent<Renderer>());

        // ---------------- puzzles
        var puz = mgr.AddComponent<KartPuzzleManager>();
        puz.lap = lap; puz.hud = hud; puz.gear = gear; puz.wheel = wheel; puz.lightSwitch = sw;
        puz.rampPivot = track.Find("GapRampPivot");
        var tl = track.Find("Tunnel/TunnelLights");
        puz.tunnelLights = tl.GetComponentsInChildren<Light>(true);
        puz.tunnelBulbs = tl.GetComponentsInChildren<Renderer>(true);
        puz.bulbOn = KartWorldBuilder.Mat("BulbOn");
        puz.bulbOn.EnableKeyword("_EMISSION"); puz.bulbOn.SetColor("_EmissionColor", new Color(1f, 0.75f, 0.4f) * 2f);
        puz.headlights = karts[0].model.GetComponentsInChildren<Light>(true);
        puz.tunnelStart = tunI - (int)KartWorldBuilder.TunnelHalfLen; puz.tunnelEnd = tunI + (int)KartWorldBuilder.TunnelHalfLen;
        puz.stuck = Old("tok_stuck"); puz.hopIn = Old("tok_hopin");
        puz.needWheel = Hud("tok_wheel"); puz.needLight = Hud("tok_light"); puz.awake = Hud("tok_awake");
        puz.roomBubble = Bubble(cab);

        // ---------------- pop-out link (reads the references of an existing MiniCabinet)
        var mini = Object.FindFirstObjectByType<MiniCabinet>();
        var mso = new SerializedObject(mini);
        var link = cab.gameObject.AddComponent<KartCabinetLink>();
        link.kip3D = kip; link.hopInPoint = cab.Find("HopInPoint");
        link.hopInPoint.localRotation = Quaternion.Euler(0f, 90f, 0f);
        link.mainCamera = (Camera)mso.FindProperty("mainCamera").objectReferenceValue;
        link.insideView = (RawImage)mso.FindProperty("insideView").objectReferenceValue;
        link.insideRoot = (GameObject)mso.FindProperty("insideRoot").objectReferenceValue;
        link.kartScreen = cam.targetTexture; link.lap = lap;
        var dive = new GameObject("KartDiveCam"); dive.transform.SetParent(cab, false);
        dive.transform.localPosition = new Vector3(0f, 1.62f, -0.55f); dive.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
        link.diveCamera = dive.AddComponent<CinemachineCamera>(); link.diveCamera.Priority = 0;
        var lens = link.diveCamera.Lens; lens.FieldOfView = 55f; link.diveCamera.Lens = lens;
        link.qPrompt = Prompt(cab, "Prompt_Q", new Vector3(0f, 3.05f, -0.4f), 0.34f, qMat);

        // ---------------- win
        var win = mgr.AddComponent<KartWinHandler>();
        win.lap = lap; win.hud = hud; win.link = link;
        win.youWin = Hud("k_youwin"); win.tryAgain = Hud("k_tryagain");
        win.marquee = cab.Find("Marquee").GetComponent<Renderer>();
        win.winLight = cab.Find("WinLight").GetComponent<Light>(); win.screenGlow = cab.Find("ScreenGlow").GetComponent<Light>();
        win.confetti = KartFactory.Particles(cab, "KartConfetti", new Vector3(0f, 3.2f, -0.6f), 0, true);
        lap.win = win;

        foreach (Transform t in world.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    static void Part(KartPart p, Transform kip, Transform cab, Vector3 promptPos, Material eMat, params Renderer[] glow)
    {
        p.kip3D = kip; p.glowRenderers = glow; p.useRange = 2.4f;   // reachable from where Kip pops out
        p.prompt = Prompt(cab, "Prompt_E_" + p.GetType().Name, promptPos, 0.24f, eMat);
    }

    static KeyPrompt Prompt(Transform cab, string name, Vector3 local, float size, Material m)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = name; Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(cab, false); q.transform.localPosition = local; q.transform.localScale = new Vector3(size, size, 1f);
        q.GetComponent<Renderer>().sharedMaterial = m;
        return q.AddComponent<KeyPrompt>();
    }

    static SpriteRenderer Bubble(Transform cab)
    {
        var b = new GameObject("TokBubble").AddComponent<SpriteRenderer>();
        b.transform.SetParent(cab, false); b.transform.localPosition = new Vector3(0.3f, 3.55f, -0.4f);
        b.transform.localScale = Vector3.one * 0.3f; b.enabled = false; b.sortingOrder = 50;
        var head = new GameObject("TokHead").AddComponent<SpriteRenderer>();
        head.transform.SetParent(b.transform, false); head.transform.localPosition = new Vector3(-4.2f, -0.6f, 0f);
        head.sprite = Old("tok_0"); head.sortingOrder = 51;
        return b;
    }

    static void BoostPad(Transform parent, WaypointPath path, int i)
    {
        var go = new GameObject("BoostPad"); go.transform.SetParent(parent, false);
        go.transform.position = path.Point(i) + Vector3.up * 0.05f;
        go.transform.rotation = Quaternion.LookRotation(path.Forward(i));
        var col = go.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(3.2f, 1.6f, 4f); col.center = Vector3.up * 0.6f;
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(go.transform, false); quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        quad.transform.localScale = new Vector3(3f, 4f, 1f);
        var m = KartWorldBuilder.Mat("BoostPad", "boost.png", 0.3f, true); m.mainTextureScale = new Vector2(1f, 2f);
        quad.GetComponent<Renderer>().sharedMaterial = m;
        var bp = go.AddComponent<BoostPad>(); bp.arrows = quad.GetComponent<Renderer>();
    }

    static void ItemBox(Transform parent, WaypointPath path, int i, float side)
    {
        var go = new GameObject("ItemBox"); go.transform.SetParent(parent, false);
        Vector3 f = path.Forward(i);
        go.transform.position = path.Point(i) + Vector3.Cross(Vector3.up, f) * side;
        var col = go.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = 1.1f; col.center = Vector3.up * 0.9f;
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(cube.GetComponent<Collider>());
        cube.name = "Box"; cube.transform.SetParent(go.transform, false); cube.transform.localScale = Vector3.one * 1.1f;
        var m = KartWorldBuilder.Mat("ItemBox", "itembox.png", 0.4f);
        m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap")); m.SetColor("_EmissionColor", Color.white * 0.5f);
        cube.GetComponent<Renderer>().sharedMaterial = m;
        go.AddComponent<ItemBox>().visual = cube.transform;
    }
}
