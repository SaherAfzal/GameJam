#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu: POP OUT > Build Mini Games
///
/// Turns three of the dead cabinets on the back wall into working machines:
///   Cab_StarHop  -> PUNCH PALACE  (fighting)        2D world at x = 2000
///   Cab_RaceX    -> ZOOM DASH     (speed runner)    2D world at x = 3000
///   Cab_MegaBlox -> MEGA BLOX     (tower stacker)   2D world at x = 4000
/// Each gets a lit marquee, a live screen (demo mode), a [Q] prompt, a dive camera and a MiniCabinet.
/// Run after the other builders. Safe to run again.
/// </summary>
public static class MiniArcadeBuilder
{
    const string Art = "Assets/Art/Mini/";

    [MenuItem("POP OUT/Build Mini Games")]
    public static void Build()
    {
        FixImports();
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        Material qMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/Room/KeyPrompt_key_q.mat");

        Transform kip3D = GameObject.Find("Kip3D").transform;
        Camera mainCam = Camera.main;
        RawImage insideView = Object.FindObjectsByType<RawImage>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(r => r.name == "InsideView");
        GameObject insideRoot = insideView.transform.parent.gameObject;
        var ambience = Object.FindFirstObjectByType<ArcadeAmbience>();
        var stillDead = new HashSet<Renderer>();   // renderers to take OUT of the "wake up at the win" lists

        Setup<PunchPalace>("Cab_StarHop", 2000f, "marquee_punch", "punch_bg", "card_punch", Hex("1c1430"), spriteMat, qMat, kip3D, mainCam, insideView, insideRoot, stillDead,
            (g, so) =>
            {
                Sprites(so, "p1Sprites", "fighter1_idle0", "fighter1_idle1", "fighter1_walk", "fighter1_punch", "fighter1_kick", "fighter1_block", "fighter1_hit", "fighter1_ko");
                Sprites(so, "p2Sprites", "fighter2_idle0", "fighter2_idle1", "fighter2_walk", "fighter2_punch", "fighter2_kick", "fighter2_block", "fighter2_hit", "fighter2_ko");
                Ref(so, "spark", S("spark")); Ref(so, "pixel", S("pixel_white"));
                Ref(so, "round1", S("txt_round1")); Ref(so, "fight", S("txt_fight")); Ref(so, "ko", S("txt_ko"));
                Ref(so, "youWin", S("txt_youwin")); Ref(so, "youLose", S("txt_youlose"));
            });

        Setup<ZoomDash>("Cab_RaceX", 3000f, "marquee_zoom", "zoom_bg", "card_zoom", Hex("5aaaff"), spriteMat, qMat, kip3D, mainCam, insideView, insideRoot, stillDead,
            (g, so) =>
            {
                Sprites(so, "runFrames", "zip_run0", "zip_run1", "zip_run2", "zip_run3");
                Ref(so, "ball", S("zip_ball")); Ref(so, "gem", S("gem")); Ref(so, "spike", S("spike"));
                Ref(so, "spring", S("spring")); Ref(so, "ground", S("zoom_ground")); Ref(so, "goalPost", S("goalpost"));
                Ref(so, "go", S("txt_go")); Ref(so, "goal", S("txt_goal")); Ref(so, "perfect", S("txt_perfect"));
                Ref(so, "background", g.transform.Find("Background").GetComponent<SpriteRenderer>());
            });

        Setup<MegaBlox>("Cab_MegaBlox", 4000f, "marquee_blox", "blox_bg", "card_blox", Hex("140d24"), spriteMat, qMat, kip3D, mainCam, insideView, insideRoot, stillDead,
            (g, so) =>
            {
                Sprites(so, "blockSprites", "blox_red", "blox_yellow", "blox_teal", "blox_pink", "blox_blue");
                Ref(so, "hook", S("crane_hook")); Ref(so, "gameOver", S("txt_gameover"));
                Ref(so, "youWin", S("txt_youwin")); Ref(so, "perfect", S("txt_perfect"));
                Ref(so, "background", g.transform.Find("Background").GetComponent<SpriteRenderer>());
            });

        // These cabinets are ALIVE from the start now - don't dim them / "wake" them at the win.
        if (ambience != null)
        {
            var aso = new SerializedObject(ambience);
            foreach (string list in new[] { "winNeons", "winScreens", "flickerNeons" })
            {
                var arr = aso.FindProperty(list);
                for (int i = arr.arraySize - 1; i >= 0; i--)
                {
                    var r = arr.GetArrayElementAtIndex(i).objectReferenceValue as Renderer;
                    if (r == null || stillDead.Contains(r)) arr.DeleteArrayElementAtIndex(i);
                }
                // Unity leaves a null slot on the first delete of an object reference - clean those too.
                for (int i = arr.arraySize - 1; i >= 0; i--)
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == null) arr.DeleteArrayElementAtIndex(i);
            }
            aso.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(kip3D.gameObject.scene);
        Debug.Log("[MiniArcadeBuilder] PUNCH PALACE, ZOOM DASH and MEGA BLOX are live.");
    }

    static void Setup<T>(string cabinetName, float worldX, string marquee, string bg, string card, Color camColor,
                         Material spriteMat, Material qMat, Transform kip3D, Camera mainCam, RawImage insideView, GameObject insideRoot,
                         HashSet<Renderer> alive, System.Action<T, SerializedObject> extra) where T : MiniGame
    {
        Transform cab = GameObject.Find("ArcadeRoom/DeadCabinets/" + cabinetName)?.transform;
        if (cab == null) { Debug.LogError("[MiniArcadeBuilder] Missing cabinet " + cabinetName); return; }
        Transform shell = cab.Find("Shell");
        string gameName = typeof(T).Name;

        // ---- clean a previous run
        { var o = GameObject.Find("Mini_" + gameName); if (o) Undo.DestroyObjectImmediate(o); }
        foreach (string child in new[] { "MiniDiveCam", "ExitPoint", "Prompt_Q" }) { var o = cab.Find(child); if (o) Undo.DestroyObjectImmediate(o.gameObject); }
        { var old = cab.GetComponent<MiniCabinet>(); if (old) Undo.DestroyObjectImmediate(old); }
        { var sign = shell.Find("OutOfOrderSign"); if (sign) Undo.DestroyObjectImmediate(sign.gameObject); }   // it works now!

        // ---- the cabinet comes alive: lit marquee, glowing stripes, live screen
        var marqueeR = shell.Find("Marquee").GetComponent<Renderer>();
        marqueeR.sharedMaterial = NeonTex("Marquee_" + marquee, Tex(marquee), 2.2f);
        alive.Add(marqueeR);
        foreach (Transform t in shell) if (t.name == "SideStripe") alive.Add(t.GetComponent<Renderer>());
        var screen = shell.Find("DeadScreen").GetComponent<Renderer>();
        screen.sharedMaterial = LoadOrCreate("MiniScreen_" + gameName, "Universal Render Pipeline/Unlit");
        alive.Add(screen);

        // ---- the little 2D world far away
        var root = new GameObject("Mini_" + gameName);
        Undo.RegisterCreatedObjectUndo(root, gameName);
        root.transform.position = new Vector3(worldX, 0f, 0f);

        var camGo = new GameObject("Cam");
        camGo.transform.SetParent(root.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 0f, -10f);
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 5.625f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = camColor;
        cam.nearClipPlane = 0.3f; cam.farClipPlane = 50f; cam.depth = -20;

        var bgSr = Sprite2D("Background", root.transform, S(bg), Vector2.zero, -10, spriteMat);
        var banner = Sprite2D("Banner", root.transform, null, new Vector2(0f, 1.5f), 50, spriteMat);
        var hint = Sprite2D("Hint", root.transform, S("txt_insertcoin"), new Vector2(0f, -4.9f), 50, spriteMat);
        hint.transform.SetParent(camGo.transform, true);     // hint + banner ride along with the camera
        banner.transform.SetParent(camGo.transform, true);
        hint.transform.localPosition = new Vector3(0f, -4.9f, 10f);
        banner.transform.localPosition = new Vector3(0f, 1.5f, 10f);
        var howTo = Sprite2D("HowToCard", camGo.transform, S(card), Vector2.zero, 60, spriteMat);
        howTo.transform.localPosition = new Vector3(0f, 0.4f, 10f);

        T game = root.AddComponent<T>();
        var so = new SerializedObject(game);
        Ref(so, "cam", cam); Ref(so, "cabinetScreen", screen);
        Ref(so, "banner", banner); Ref(so, "hint", hint);
        Ref(so, "pressQ", S("txt_insertcoin")); Ref(so, "qExit", S("txt_qexit"));
        Ref(so, "howToCard", howTo);
        extra(game, so);
        so.ApplyModifiedPropertiesWithoutUndo();

        // ---- 3D side: dive camera, exit point, [Q] prompt, MiniCabinet
        var diveGo = new GameObject("MiniDiveCam");
        diveGo.transform.SetParent(cab, false);
        diveGo.transform.localPosition = new Vector3(0f, 1.4f, -0.49f);
        diveGo.transform.localRotation = Quaternion.identity;
        var dive = diveGo.AddComponent<CinemachineCamera>();
        dive.Priority = 0;
        var lens = dive.Lens; lens.FieldOfView = 60f; dive.Lens = lens;
        diveGo.AddComponent<CinemachineImpulseListener>();

        var exit = new GameObject("ExitPoint").transform;
        exit.SetParent(cab, false);
        exit.localPosition = new Vector3(0f, 1f, -1.4f);
        exit.localRotation = Quaternion.Euler(0f, 180f, 0f);

        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = "Prompt_Q";
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(cab, false);
        q.transform.localPosition = new Vector3(0f, 2.7f, -0.15f);
        q.transform.localScale = new Vector3(0.34f, 0.34f, 1f);
        q.GetComponent<Renderer>().sharedMaterial = qMat;
        var prompt = q.AddComponent<KeyPrompt>();

        var mc = Undo.AddComponent<MiniCabinet>(cab.gameObject);
        var mso = new SerializedObject(mc);
        Ref(mso, "game", game); Ref(mso, "kip3D", kip3D); Ref(mso, "prompt", prompt);
        Ref(mso, "diveCamera", dive); Ref(mso, "mainCamera", mainCam);
        Ref(mso, "insideView", insideView); Ref(mso, "insideRoot", insideRoot); Ref(mso, "exitPoint", exit);
        mso.ApplyModifiedPropertiesWithoutUndo();
    }

    // ================================================================ helpers

    static SpriteRenderer Sprite2D(string n, Transform parent, Sprite s, Vector2 pos, int order, Material mat)
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = s; sr.sortingOrder = order;
        if (mat != null) sr.sharedMaterial = mat;
        return sr;
    }

    static Sprite S(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
    static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name + ".png");

    static void Ref(SerializedObject so, string field, Object value)
    {
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError("[MiniArcadeBuilder] Missing field " + field + " on " + so.targetObject.GetType().Name); return; }
        p.objectReferenceValue = value;
    }

    static void Sprites(SerializedObject so, string field, params string[] names)
    {
        var p = so.FindProperty(field);
        p.arraySize = names.Length;
        for (int i = 0; i < names.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = S(names[i]);
    }

    static Material NeonTex(string name, Texture tex, float intensity)
    {
        var m = LoadOrCreate(name, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseMap", tex);
        m.SetTexture("_EmissionMap", tex);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", Color.white * intensity);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material LoadOrCreate(string name, string shader)
    {
        string path = "Assets/Material/Room/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out Color c); return c; }

    static void FixImports()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Mini" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp.textureType == TextureImporterType.Sprite && imp.filterMode == FilterMode.Point && imp.spritePixelsPerUnit == 16) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 16;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
    }
}
#endif
