#if UNITY_EDITOR
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Menu: POP OUT > Build Puzzles
///
/// Adds the puzzle parts to the scene and connects every reference:
///  - real crank (right side) + tilt lever (left side) on the live cabinet, glowing
///  - a TiltPivot so the whole cabinet can tip onto its bottom-right edge
///  - floating [E] / [Q] key icons in 3D, [SPACE] / [Q] icons inside the pixel level
///  - drawbridge Animator (Raised -> Lowered with a bouncy slam)
///  - breakable cracked wall, castle zone, glitch wave, final door with two lamps
///  - the Juice object (shake / freeze frame / flash / dust)
///
/// Run it AFTER "Build 2D Level" and "Build Arcade Room". Safe to run again.
/// </summary>
public static class PuzzleBuilder
{
    const string UIArt = "Assets/Art/UI/";
    const string PixelArt = "Assets/Art/Pixel/";

    [MenuItem("POP OUT/Build Puzzles")]
    public static void Build()
    {
        FixSpriteImports();
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");

        // ---------- find what the other builders made
        GameObject cab = GameObject.Find("PlayableCabinet");
        GameObject kip3D = GameObject.Find("Kip3D");
        GameObject level = GameObject.Find("Pixel2D_Level");
        if (cab == null || kip3D == null || level == null)
        {
            Debug.LogError("[PuzzleBuilder] Run 'Build 2D Level' and 'Build Arcade Room' first.");
            return;
        }
        var portal = cab.GetComponent<CabinetPortal>();
        var pixelCam = Object.FindFirstObjectByType<PixelCameraFollow>();
        RawImage insideView = Object.FindObjectsByType<RawImage>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                                    .FirstOrDefault(r => r.name == "InsideView");
        Transform screen = FindDeep(cab.transform, "Screen");
        Light screenGlow = FindDeep(cab.transform, "ScreenGlow")?.GetComponent<Light>();
        GameObject diveCam = GameObject.Find("DiveCamera");
        GameObject roomCam = GameObject.Find("RoomCamera");

        Transform drawbridge = level.transform.Find("Drawbridge");
        Transform wall = level.transform.Find("CrackedWall");
        Transform door = level.transform.Find("FinalDoor");
        Transform objects = level.transform.Find("Objects");
        Transform boulder = objects.Find("Boulder");
        Transform castle = objects.Find("CastleZoneTrigger");
        Transform kip2D = level.transform.Find("PixelKip");

        // ---------- 1. tilt hinge at the cabinet's bottom-right edge
        Transform pivot = cab.transform.Find("TiltPivot");
        if (pivot == null)
        {
            pivot = new GameObject("TiltPivot").transform;
            Undo.RegisterCreatedObjectUndo(pivot.gameObject, "TiltPivot");
            pivot.SetParent(cab.transform, false);
            pivot.localPosition = new Vector3(0.63f, 0f, 0.4f);
        }
        foreach (string child in new[] { "Shell", "Screen", "ScreenGlow", "MarqueeGlow" })
        {
            Transform t = cab.transform.Find(child);
            if (t != null) Undo.SetTransformParent(t, pivot, "Tilt parts");
        }
        if (diveCam != null && diveCam.transform.parent != pivot) Undo.SetTransformParent(diveCam.transform, pivot, "Dive cam");

        // remove a previous run's parts
        foreach (string old in new[] { "Crank", "Lever" }) { var o = pivot.Find(old); if (o) Undo.DestroyObjectImmediate(o.gameObject); }
        { var o = cab.transform.Find("Prompt_Q"); if (o) Undo.DestroyObjectImmediate(o.gameObject); }

        // ---------- 2. materials
        Material metal = Lit("Part_Metal", Hex("4d4a5e"), 0.6f, 0.7f);
        Material chrome = Lit("Chrome", Hex("8c8aa0"), 0.7f, 0.8f);
        Material crankGlow = Glow("Part_CrankGlow", Hex("ffd34e"));
        Material leverGlow = Glow("Part_LeverGlow", Hex("3fd6c2"));

        // ---------- 3. the crank (right side, turns around X)
        Transform crank = Part("Crank", pivot, cab.transform, new Vector3(0.645f, 1.2f, 0.45f));
        Cyl("Hub", crank, new Vector3(0.02f, 0, 0), new Vector3(0.22f, 0.02f, 0.22f), metal, new Vector3(0, 0, 90));
        Cyl("Axle", crank, new Vector3(0.07f, 0, 0), new Vector3(0.05f, 0.05f, 0.05f), chrome, new Vector3(0, 0, 90));
        Transform handle = new GameObject("HandlePivot").transform;
        handle.SetParent(crank, false); handle.localPosition = new Vector3(0.12f, 0, 0);
        Box("Arm", handle, new Vector3(0, 0.13f, 0), new Vector3(0.04f, 0.3f, 0.06f), chrome);
        var knob = Cyl("Knob", handle, new Vector3(0.07f, 0.26f, 0), new Vector3(0.075f, 0.07f, 0.075f), crankGlow, new Vector3(0, 0, 90));
        var cap = Ball("Cap", handle, Vector3.zero, Vector3.one * 0.07f, crankGlow);
        KeyPrompt crankPrompt = Prompt("Prompt_E", crank, new Vector3(0.4f, 0.5f, 0f), "key_e", 0.26f);

        // ---------- 4. the tilt lever (left side, pulls around X)
        Transform lever = Part("Lever", pivot, cab.transform, new Vector3(-0.645f, 1.05f, 0.45f));
        Box("Base", lever, new Vector3(-0.02f, 0, 0), new Vector3(0.04f, 0.22f, 0.16f), metal);
        Transform leverPivot = new GameObject("LeverPivot").transform;
        leverPivot.SetParent(lever, false); leverPivot.localPosition = new Vector3(-0.05f, 0, 0);
        Cyl("Stick", leverPivot, new Vector3(0, 0.18f, 0), new Vector3(0.035f, 0.18f, 0.035f), chrome);
        var ball = Ball("Ball", leverPivot, new Vector3(0, 0.37f, 0), Vector3.one * 0.11f, leverGlow);
        KeyPrompt leverPrompt = Prompt("Prompt_E", lever, new Vector3(-0.4f, 0.55f, 0f), "key_e", 0.26f);

        // Big enough to read from the room camera (prompts keep their own size).
        foreach (var (part, prompt) in new[] { (crank, crankPrompt), (lever, leverPrompt) })
        {
            part.localScale = Vector3.one * 1.6f;
            prompt.transform.localScale /= 1.6f;
        }

        // ---------- 5. [Q] above the cabinet for hopping in
        KeyPrompt qPrompt = Prompt("Prompt_Q", cab.transform, new Vector3(0f, 2.7f, -0.15f), "key_q", 0.34f);
        Set(portal, "hopInPrompt", qPrompt.gameObject);

        // ---------- 6. drawbridge animator
        Animator bridgeAnim = drawbridge.GetComponent<Animator>();
        if (bridgeAnim == null) bridgeAnim = Undo.AddComponent<Animator>(drawbridge.gameObject);
        bridgeAnim.runtimeAnimatorController = MakeDrawbridgeController();

        // ---------- 7. the Juice object
        var oldJuice = GameObject.Find("Juice"); if (oldJuice) Undo.DestroyObjectImmediate(oldJuice);
        var juiceGo = new GameObject("Juice");
        Undo.RegisterCreatedObjectUndo(juiceGo, "Juice");
        var impulse = juiceGo.AddComponent<CinemachineImpulseSource>();
        impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
        impulse.ImpulseDefinition.ImpulseDuration = 0.25f;
        var dust = MakeDustBurst(juiceGo.transform);
        var juice = juiceGo.AddComponent<Juice>();
        Set(juice, "impulse", impulse);
        Set(juice, "dust3D", dust);
        Set(juice, "cabinetScreen", screen.GetComponent<Renderer>());
        Set(juice, "screenGlow", screenGlow);
        Set(juice, "pixelCamera", pixelCam);
        Set(juice, "pixelSpriteMaterial", spriteMat);
        foreach (var cam in new[] { roomCam, diveCam })
            if (cam != null && cam.GetComponent<CinemachineImpulseListener>() == null) Undo.AddComponent<CinemachineImpulseListener>(cam);

        // ---------- 8. connect the parts
        var crankPart = crank.gameObject.AddComponent<CrankPart>();
        Set(crankPart, "kip3D", kip3D.transform);
        SetArray(crankPart, "glowRenderers", knob.GetComponent<Renderer>(), cap.GetComponent<Renderer>());
        SetColor(crankPart, "glowColor", Hex("ffd34e"));
        Set(crankPart, "prompt", crankPrompt);
        Set(crankPart, "handlePivot", handle);
        Set(crankPart, "drawbridge", bridgeAnim);
        Set(crankPart, "pixelCamera", pixelCam);

        var tiltPart = lever.gameObject.AddComponent<TiltPart>();
        Set(tiltPart, "kip3D", kip3D.transform);
        SetArray(tiltPart, "glowRenderers", ball.GetComponent<Renderer>());
        SetColor(tiltPart, "glowColor", Hex("3fd6c2"));
        Set(tiltPart, "prompt", leverPrompt);
        Set(tiltPart, "leverPivot", leverPivot);
        Set(tiltPart, "tiltPivot", pivot);
        Set(tiltPart, "insideView", insideView != null ? insideView.rectTransform : null);
        Set(tiltPart, "pixelCamera", pixelCam);
        Set(tiltPart, "lookAtWhenTilted", boulder);

        // ---------- 9. 2D side
        // Kip: put the sprite on a child so squash & stretch never touches the collider.
        var rootSr = kip2D.GetComponent<SpriteRenderer>();
        if (rootSr != null)
        {
            var visual = new GameObject("Visual");
            visual.transform.SetParent(kip2D, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = rootSr.sprite; sr.sortingOrder = rootSr.sortingOrder; sr.sharedMaterial = rootSr.sharedMaterial;
            Object.DestroyImmediate(rootSr);
            Set(kip2D.GetComponent<PixelKipController>(), "spriteRenderer", sr);
        }

        // Boulder: very heavy, so Kip can't just push it - you have to tilt the machine.
        var boulderBody = boulder.GetComponent<Rigidbody2D>();
        boulderBody.mass = 200f; boulderBody.gravityScale = 3f;

        // Cracked wall
        var bw = wall.GetComponent<BreakableWall>();
        if (bw == null) bw = wall.gameObject.AddComponent<BreakableWall>();
        Set(bw, "wallChunk", Sprite(PixelArt + "tile_cracked.png"));
        Set(bw, "boulderChunk", Sprite(PixelArt + "boulder.png"));
        Set(bw, "spriteMaterial", spriteMat);

        // Glitch wave (castle only)
        var oldWave = objects.Find("GlitchWave"); if (oldWave) Undo.DestroyObjectImmediate(oldWave.gameObject);
        var waveGo = new GameObject("GlitchWave");
        waveGo.transform.SetParent(objects, false);
        // Center the wave on the castle (from the zone trigger to the right wall).
        waveGo.transform.position = new Vector3(castle.position.x + 8f, -10f, 0f);
        var wave = waveGo.AddComponent<GlitchWave>();
        { var wso = new SerializedObject(wave); wso.FindProperty("width").floatValue = 24f; wso.FindProperty("riseSpeed").floatValue = 0.22f; wso.ApplyModifiedPropertiesWithoutUndo(); }
        Set(wave, "kip", kip2D.GetComponent<PixelKipController>());
        Set(wave, "spriteMaterial", spriteMat);
        Set(wave, "cabinetScreen", screen.GetComponent<Renderer>());

        var zone = castle.GetComponent<CastleZone>();
        if (zone == null) zone = castle.gameObject.AddComponent<CastleZone>();
        Set(zone, "glitchWave", wave);

        // Final door + lamps
        foreach (string old in new[] { "DoorLamp_Crank", "DoorLamp_Tilt" }) { var o = objects.Find(old); if (o) Undo.DestroyObjectImmediate(o.gameObject); }
        Transform center = door.Find("DoorCenter");
        if (center == null) { center = new GameObject("DoorCenter").transform; center.SetParent(door, false); }
        Vector2 doorMid = TilemapCenter(door.GetComponent<Tilemap>());
        center.position = doorMid;
        var crankLamp = Sprite2D("DoorLamp_Crank", objects, new Vector2(doorMid.x - 0.5f, 2.7f), UIArt + "lamp_crank_off.png", 6, spriteMat);
        var tiltLamp = Sprite2D("DoorLamp_Tilt", objects, new Vector2(doorMid.x + 0.5f, 2.7f), UIArt + "lamp_tilt_off.png", 6, spriteMat);
        var fd = door.GetComponent<FinalDoor>();
        if (fd == null) fd = door.gameObject.AddComponent<FinalDoor>();
        Set(fd, "crank", crankPart); Set(fd, "tilt", tiltPart);
        Set(fd, "crankLamp", crankLamp); Set(fd, "tiltLamp", tiltLamp);
        Set(fd, "crankOff", Sprite(UIArt + "lamp_crank_off.png")); Set(fd, "crankOn", Sprite(UIArt + "lamp_crank_on.png"));
        Set(fd, "tiltOff", Sprite(UIArt + "lamp_tilt_off.png"));   Set(fd, "tiltOn", Sprite(UIArt + "lamp_tilt_on.png"));
        Set(fd, "pixelCamera", pixelCam); Set(fd, "doorCenter", center);

        // Floating key icons inside the pixel level (no text tutorials!)
        foreach (Transform t in objects.Cast<Transform>().Where(t => t.name.StartsWith("KeyIcon")).ToList()) Undo.DestroyObjectImmediate(t.gameObject);
        var water = level.transform.Find("Water").GetComponent<Tilemap>(); water.CompressBounds();
        float riverLeft = water.CellToWorld(water.cellBounds.min).x;
        KeyIcon2D("KeyIcon_Space", objects, (Vector2)kip2D.position + new Vector2(-0.5f, 1.9f), "key_space", spriteMat);
        KeyIcon2D("KeyIcon_Q_River", objects, new Vector2(riverLeft - 1.5f, -1.2f), "key_q", spriteMat);
        KeyIcon2D("KeyIcon_Q_Boulder", objects, (Vector2)boulder.position + new Vector2(-4.5f, 1.6f), "key_q", spriteMat);
        KeyIcon2D("KeyIcon_Q_Castle", objects, doorMid + new Vector2(-3.5f, 0.7f), "key_q", spriteMat);

        EditorSceneManager.MarkSceneDirty(cab.scene);
        Debug.Log("[PuzzleBuilder] Puzzles built and connected.");
    }

    // ================================================================ drawbridge animation

    static RuntimeAnimatorController MakeDrawbridgeController()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Animation")) AssetDatabase.CreateFolder("Assets", "Animation");
        string cPath = "Assets/Animation/Drawbridge.controller";
        AssetDatabase.DeleteAsset(cPath);
        AssetDatabase.DeleteAsset("Assets/Animation/Drawbridge_Raised.anim");
        AssetDatabase.DeleteAsset("Assets/Animation/Drawbridge_Lower.anim");

        var raised = new AnimationClip { name = "Drawbridge_Raised" };
        raised.SetCurve("", typeof(Transform), "localEulerAnglesRaw.z", AnimationCurve.Constant(0f, 0.1f, -90f));
        AssetDatabase.CreateAsset(raised, "Assets/Animation/Drawbridge_Raised.anim");

        // Falls slowly at first, then faster (like gravity), SLAMS flat, bounces twice.
        var curve = new AnimationCurve(
            new Keyframe(0f, -90f), new Keyframe(0.1f, -86f), new Keyframe(0.2f, -74f), new Keyframe(0.3f, -50f),
            new Keyframe(0.4f, 0f), new Keyframe(0.5f, -9f), new Keyframe(0.58f, 0f), new Keyframe(0.64f, -2.5f), new Keyframe(0.7f, 0f));
        for (int i = 0; i < curve.length; i++)
        {
            AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
            AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear);
        }
        var lower = new AnimationClip { name = "Drawbridge_Lower" };
        lower.SetCurve("", typeof(Transform), "localEulerAnglesRaw.z", curve);
        AssetDatabase.CreateAsset(lower, "Assets/Animation/Drawbridge_Lower.anim");

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(cPath);
        ctrl.AddParameter("Lowered", AnimatorControllerParameterType.Bool);
        var sm = ctrl.layers[0].stateMachine;
        var sRaised = sm.AddState("Raised"); sRaised.motion = raised;
        var sLowered = sm.AddState("Lowered"); sLowered.motion = lower;
        sm.defaultState = sRaised;
        var tr = sRaised.AddTransition(sLowered);
        tr.hasExitTime = false; tr.duration = 0f;
        tr.AddCondition(AnimatorConditionMode.If, 0f, "Lowered");
        return ctrl;
    }

    // ================================================================ helpers

    static Transform Part(string name, Transform parent, Transform cabinet, Vector3 cabinetLocal)
    {
        var t = new GameObject(name).transform;
        Undo.RegisterCreatedObjectUndo(t.gameObject, name);
        t.SetParent(parent, true);
        t.SetPositionAndRotation(cabinet.TransformPoint(cabinetLocal), cabinet.rotation);
        return t;
    }

    static KeyPrompt Prompt(string name, Transform parent, Vector3 local, string tex, float size)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.name = name;
        Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.SetParent(parent, false);
        q.transform.localPosition = local;
        float aspect = tex == "key_space" ? 1.8f : 1f;
        q.transform.localScale = new Vector3(size * aspect, size, 1f);
        var m = LoadOrCreate("KeyPrompt_" + tex, "Universal Render Pipeline/Unlit");
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(UIArt + tex + ".png"));
        m.SetColor("_BaseColor", Color.white * 1.3f);
        m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON");
        m.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(m);
        q.GetComponent<Renderer>().sharedMaterial = m;
        return q.AddComponent<KeyPrompt>();
    }

    static void KeyIcon2D(string name, Transform parent, Vector2 pos, string tex, Material mat)
    {
        var sr = Sprite2D(name, parent, pos, UIArt + tex + ".png", 8, mat);
        var kp = sr.gameObject.AddComponent<KeyPrompt>();
        var so = new SerializedObject(kp);
        so.FindProperty("alwaysVisible").boolValue = true;
        so.FindProperty("faceCamera").boolValue = false;
        so.FindProperty("bobHeight").floatValue = 0.12f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static SpriteRenderer Sprite2D(string name, Transform parent, Vector2 pos, string path, int order, Material mat)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite(path); sr.sortingOrder = order;
        if (mat != null) sr.sharedMaterial = mat;
        return sr;
    }

    static ParticleSystem MakeDustBurst(Transform parent)
    {
        var go = new GameObject("DustBurst3D");
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true; main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        main.startColor = new Color(0.85f, 0.78f, 0.68f, 0.85f);
        main.gravityModifier = 0.25f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 0f;
        var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.15f;
        var fade = ps.colorOverLifetime; fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                  new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
        fade.color = g;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");
        return ps;
    }

    static GameObject Prim(PrimitiveType type, string n, Transform p, Vector3 pos, Vector3 s, Material m, Vector3 rot)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = n;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos; g.transform.localScale = s; g.transform.localEulerAngles = rot;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }
    static GameObject Box(string n, Transform p, Vector3 pos, Vector3 s, Material m) => Prim(PrimitiveType.Cube, n, p, pos, s, m, Vector3.zero);
    static GameObject Cyl(string n, Transform p, Vector3 pos, Vector3 s, Material m, Vector3 rot = default) => Prim(PrimitiveType.Cylinder, n, p, pos, s, m, rot);
    static GameObject Ball(string n, Transform p, Vector3 pos, Vector3 s, Material m) => Prim(PrimitiveType.Sphere, n, p, pos, s, m, Vector3.zero);

    static Material Lit(string name, Color c, float smooth, float metal)
    {
        var m = LoadOrCreate(name, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Glow(string name, Color c)
    {
        var m = LoadOrCreate(name, "Universal Render Pipeline/Lit");
        m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.7f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * 2f);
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

    static Sprite Sprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

    static void FixSpriteImports()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/UI" }))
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

    /// <summary>World-space centre of all tiles in a tilemap.</summary>
    static Vector2 TilemapCenter(Tilemap map)
    {
        map.CompressBounds();
        Vector3 min = map.CellToWorld(map.cellBounds.min);
        Vector3 max = map.CellToWorld(map.cellBounds.max);
        return (min + max) / 2f;
    }

    static Transform FindDeep(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        return null;
    }

    static void Set(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError($"[PuzzleBuilder] {target.GetType().Name} has no field '{field}'"); return; }
        p.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetColor(Object target, string field, Color c)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).colorValue = c;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray(Object target, string field, params Object[] values)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        p.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out Color c); return c; }
}
#endif
