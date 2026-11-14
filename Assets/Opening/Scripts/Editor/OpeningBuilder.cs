using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Menu: POP OUT / Opening / Build Opening Scene (Title)
/// Creates the NEW scene Assets/Opening/Opening.unity (dusk street + abandoned arcade + title UI),
/// puts it at index 0 in Build Settings (main scene index 1) and re-opens the scene you had open.
/// The main scene is never opened for editing or changed.
/// </summary>
public static class OpeningBuilder
{
    const string R = "Assets/Opening/";
    const string ScenePath = R + "Opening.unity";
    const string MainScene = "Assets/Scenes/SampleScene.unity";

    [MenuItem("POP OUT/Opening/Build Opening Scene (Title)")]
    public static void Build()
    {
        if (Application.isPlaying) { Debug.LogWarning("Stop Play mode first."); return; }
        var cur = EditorSceneManager.GetActiveScene();
        if (cur.isDirty && !string.IsNullOrEmpty(cur.path)) EditorSceneManager.SaveScene(cur);   // no pop-ups
        string previous = string.IsNullOrEmpty(cur.path) ? MainScene : cur.path;
        foreach (var f in new[] { "Materials", "Prefabs" }) if (!AssetDatabase.IsValidFolder(R + f)) AssetDatabase.CreateFolder("Assets/Opening", f);
        ImportArt();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Lighting();
        var camCine = CameraRig(out Transform titleCam);
        Street();
        var flicker = Arcade();
        BuildUI(titleCam);
        OpeningWalkBuilder.Build();        // step 2: the walk
        OpeningCallBuilder.Build();        // step 3: the call
        OpeningPullBuilder.Build();        // step 4: enter and the pull
        EditorSceneManager.SaveScene(scene, ScenePath);

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true), new EditorBuildSettingsScene(MainScene, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Opening scene built: " + ScenePath + " (Build Settings: Opening = 0, SampleScene = 1)");
        if (!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous);
    }

    // ------------------------------------------------------------------ art import

    static void ImportArt()
    {
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { R + "Art" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            var imp = (TextureImporter)AssetImporter.GetAtPath(p);
            string n = System.IO.Path.GetFileNameWithoutExtension(p);
            bool world = n == "shutter" || n == "awning" || n.StartsWith("sign_") || n == "sky_pano";
            imp.textureType = world ? TextureImporterType.Default : TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true; imp.mipmapEnabled = world; imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.filterMode = n == "awning" ? FilterMode.Point : FilterMode.Bilinear;
            imp.wrapMode = world && !n.StartsWith("sign_") && n != "sky_pano" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (n.StartsWith("btn_")) imp.spriteBorder = new Vector4(32, 32, 32, 32);
            if (n.StartsWith("slider_")) imp.spriteBorder = new Vector4(16, 14, 16, 14);
            if (n == "panel") imp.spriteBorder = new Vector4(40, 40, 40, 40);
            imp.SaveAndReimport();
        }
    }

    static Sprite S(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(R + "Art/" + n + ".png");
    static Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(R + "Art/" + n + ".png");
    static AudioClip A(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(R + "Audio/" + n + ".wav");
    static Color H(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

    static Material M(string name, Color c, Texture tex = null, Color? emission = null, bool unlitTransparent = false)
    {
        string p = R + "Materials/Op_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        var shader = Shader.Find(unlitTransparent ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, p); } else m.shader = shader;
        m.SetColor("_BaseColor", c);
        if (tex != null) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
        if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
        if (unlitTransparent)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material m, float yaw = 0f, PrimitiveType type = PrimitiveType.Cube)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name; if (parent) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localScale = size; go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        go.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Quad(Transform parent, string name, Vector3 pos, Vector2 size, Material m, float yaw)
    {
        var go = Box(parent, name, pos, new Vector3(size.x, size.y, 1f), m, yaw, PrimitiveType.Quad);
        return go;
    }

    // ------------------------------------------------------------------ scene pieces

    static void Lighting()
    {
        var sky = M("Sky", Color.white);
        sky.shader = Shader.Find("Skybox/Panoramic");                 // hand-made dusk gradient (plum -> magenta -> amber)
        sky.SetTexture("_MainTex", T("sky_pano")); sky.SetFloat("_Mapping", 1f); sky.SetFloat("_ImageType", 0f);
        sky.SetFloat("_Exposure", 1f); sky.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f));
        RenderSettings.skybox = sky;

        var sun = new GameObject("DuskSun").AddComponent<Light>();
        sun.type = LightType.Directional; sun.transform.rotation = Quaternion.Euler(5f, 170f, 0f);
        sun.color = H("FFB38A"); sun.intensity = 0.8f; sun.shadows = LightShadows.Soft;
        RenderSettings.sun = sun;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.5f, 0.38f, 0.68f);
        RenderSettings.ambientEquatorColor = new Color(0.62f, 0.34f, 0.5f);
        RenderSettings.ambientGroundColor = new Color(0.14f, 0.09f, 0.18f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.011f; RenderSettings.fogColor = new Color(0.62f, 0.36f, 0.48f);

        // Post: bloom for the neon, a soft vignette.
        var vol = new GameObject("PostFX").AddComponent<Volume>();
        vol.isGlobal = true;
        string pp = R + "Materials/OpeningPost.asset";
        var old = AssetDatabase.LoadAssetAtPath<VolumeProfile>(pp); if (old != null) AssetDatabase.DeleteAsset(pp);
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(prof, pp);
        var bloom = prof.Add<Bloom>(true); bloom.threshold.value = 0.95f; bloom.intensity.value = 1.3f; bloom.scatter.value = 0.7f;
        var vig = prof.Add<Vignette>(true); vig.intensity.value = 0.32f; vig.smoothness.value = 0.5f;
        var ca = prof.Add<ChromaticAberration>(true); ca.intensity.value = 0f;            // step 4 drives this
        var col = prof.Add<ColorAdjustments>(true); col.postExposure.value = 0.15f; col.saturation.value = 12f;
        foreach (var c in prof.components) AssetDatabase.AddObjectToAsset(c, prof);
        EditorUtility.SetDirty(prof);
        vol.sharedProfile = prof;
    }

    static CinemachineBrain CameraRig(out Transform titleCam)
    {
        var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.Skybox; cam.farClipPlane = 400f;
        camGo.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = true;
        var brain = camGo.AddComponent<CinemachineBrain>();

        var tc = new GameObject("TitleCam").AddComponent<CinemachineCamera>();
        tc.transform.position = new Vector3(0.6f, 2.0f, 6f);
        tc.transform.rotation = Quaternion.LookRotation(new Vector3(2.0f, 3.9f, 47f) - tc.transform.position);
        var lens = tc.Lens; lens.FieldOfView = 48f; tc.Lens = lens; tc.Priority = 10;
        camGo.transform.SetPositionAndRotation(tc.transform.position, tc.transform.rotation);
        titleCam = tc.transform;
        return brain;
    }

    static void Street()
    {
        var root = new GameObject("Street").transform;
        Material asphalt = M("Asphalt", H("2B2140")), walk = M("Sidewalk", H("6A5677")), curb = M("Curb", H("BFA9B8"));
        Material dash = M("RoadDash", H("FFF1D6"));
        Box(root, "Ground", new Vector3(0f, -0.5f, 40f), new Vector3(70f, 1f, 160f), asphalt);
        Box(root, "Sidewalk", new Vector3(1f, 0.09f, 16f), new Vector3(4f, 0.18f, 64f), walk);
        Box(root, "Curb", new Vector3(-1.05f, 0.1f, 16f), new Vector3(0.15f, 0.2f, 64f), curb);
        for (float z = -14f; z < 46f; z += 4f) Box(root, "Dash", new Vector3(-5f, 0.01f, z), new Vector3(0.18f, 0.02f, 1.8f), dash);

        // Shuttered shops on the right.
        Material shutter = M("Shutter", Color.white, T("shutter")), awning = M("Awning", Color.white, T("awning"));
        Material winLit = M("WindowLit", H("FFB347"), null, H("FFB347") * 1.6f), winDark = M("WindowDark", H("1D0F26"));
        string[] wall = { "4A2A5C", "3A2A52", "5A3060", "43284F", "523058", "3D2650" };
        float[] hgt = { 5.5f, 6.5f, 5f, 7f, 6f, 5.5f };
        for (int i = 0; i < 6; i++)
        {
            float z0 = -12f + i * 9f, zc = z0 + 4f;
            var shop = new GameObject("Shop" + i).transform; shop.SetParent(root, false);
            Box(shop, "Body", new Vector3(5.5f, hgt[i] / 2f, zc), new Vector3(5f, hgt[i], 8.6f), M("Wall" + i, H(wall[i])));
            var sh = Quad(shop, "Shutter", new Vector3(2.98f, 1.45f, zc), new Vector2(6.2f, 2.9f), shutter, 90f);
            sh.GetComponent<Renderer>().sharedMaterial.mainTextureScale = new Vector2(1f, 1f);
            var aw = Box(shop, "Awning", new Vector3(2.55f, 3.15f, zc), new Vector3(0.9f, 0.12f, 7f), awning);
            aw.transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            for (int w = 0; w < 3; w++)
                Quad(shop, "Window", new Vector3(2.98f, 4.3f, zc - 2.6f + w * 2.6f), new Vector2(1.1f, 0.9f), (i + w) % 3 == 0 ? winLit : winDark, 90f);
        }
        // Left side: low silhouettes across the road with a few lit windows.
        Material far = M("FarWall", H("2E1C3D"));
        for (int i = 0; i < 7; i++)
        {
            float zc = -8f + i * 9f, h = 4f + (i * 37 % 5);
            Box(root, "FarBuilding" + i, new Vector3(-12f, h / 2f, zc), new Vector3(6f, h, 8.4f), far);
            Quad(root, "FarWindow", new Vector3(-8.98f, h - 1.5f, zc + (i % 2 == 0 ? -1.5f : 1.8f)), new Vector2(1f, 0.8f), i % 2 == 0 ? winLit : winDark, -90f);
        }
        // Skyline behind the arcade.
        Material sil = M("Skyline", H("24152F"));
        for (int i = 0; i < 9; i++) Box(root, "Skyline", new Vector3(-28f + i * 8f, 6f + (i * 53 % 9), 85f + (i % 3) * 6f), new Vector3(7f, 12f + (i * 53 % 9) * 2f, 6f), sil);

        // Lamp posts with warm light.
        Material pole = M("Pole", H("1D0F26")), bulb = M("LampBulb", H("FFE0A0"), null, H("FFB347") * 3f);
        foreach (float z in new[] { -6f, 8f, 22f, 36f })
        {
            var lamp = new GameObject("LampPost").transform; lamp.SetParent(root, false); lamp.localPosition = new Vector3(-0.6f, 0f, z);
            Box(lamp, "Pole", new Vector3(0f, 2.1f, 0f), new Vector3(0.18f, 2.1f, 0.18f), pole, 0f, PrimitiveType.Cylinder);
            Box(lamp, "Arm", new Vector3(0.45f, 4.15f, 0f), new Vector3(0.9f, 0.1f, 0.1f), pole);
            Box(lamp, "Head", new Vector3(0.85f, 4.0f, 0f), new Vector3(0.45f, 0.22f, 0.3f), bulb);
            var l = new GameObject("Light").AddComponent<Light>(); l.transform.SetParent(lamp, false);
            l.transform.localPosition = new Vector3(0.85f, 3.7f, 0f); l.type = LightType.Point; l.range = 10f; l.intensity = 3f; l.color = H("FFB878");
        }
    }

    static SignFlicker Arcade()
    {
        var a = new GameObject("AbandonedArcade").transform;
        Material facade = M("ArcadeFacade", H("2A1838")), trim = M("NeonTrimTeal", H("1FA6A0"), null, H("1FA6A0") * 1.4f);
        Material door = M("ArcadeDoor", H("1A3A44")), boards = M("Boards", H("5A3A4A")), backing = M("SignBacking", H("140A1C"));
        // Hollow building: Kip walks in through the doorway (door opening x -0.45..2.45, height 3.08).
        Box(a, "FrontWallL", new Vector3(-1.725f, 4f, 48.15f), new Vector3(2.55f, 8f, 0.3f), facade);
        Box(a, "FrontWallR", new Vector3(6.725f, 4f, 48.15f), new Vector3(8.55f, 8f, 0.3f), facade);
        Box(a, "FrontWallTop", new Vector3(1f, 5.54f, 48.15f), new Vector3(2.9f, 4.92f, 0.3f), facade);
        Box(a, "BackWall", new Vector3(4f, 4f, 57.85f), new Vector3(14f, 8f, 0.3f), facade);
        Box(a, "SideWallL", new Vector3(-2.85f, 4f, 53f), new Vector3(0.3f, 8f, 10f), facade);
        Box(a, "SideWallR", new Vector3(10.85f, 4f, 53f), new Vector3(0.3f, 8f, 10f), facade);
        Box(a, "Roof", new Vector3(4f, 8f, 53f), new Vector3(14f, 0.3f, 10f), facade);
        Material inside = M("InteriorDark", H("140C1C"));
        Box(a, "InteriorFloor", new Vector3(4f, 0.09f, 53f), new Vector3(13.4f, 0.18f, 9.4f), M("InteriorFloor", H("1E1228")));   // same height as the sidewalk
        Box(a, "InteriorCeiling", new Vector3(4f, 4.2f, 53f), new Vector3(13.4f, 0.1f, 9.4f), inside);
        Box(a, "TrimTop", new Vector3(4f, 7.9f, 47.9f), new Vector3(14f, 0.12f, 0.12f), trim);
        Box(a, "TrimL", new Vector3(-3f, 4f, 47.9f), new Vector3(0.12f, 8f, 0.12f), trim);
        Box(a, "TrimR", new Vector3(11f, 4f, 47.9f), new Vector3(0.12f, 8f, 0.12f), trim);

        // Doorway: dark inside with a faint glow (one cabinet is still alive in there).
        Material frame = M("DoorFrame", H("E8479B"), null, H("E8479B") * 0.6f);
        Box(a, "DoorFrameL", new Vector3(-0.37f, 1.5f, 47.9f), new Vector3(0.16f, 3.1f, 0.12f), frame);
        Box(a, "DoorFrameR", new Vector3(2.37f, 1.5f, 47.9f), new Vector3(0.16f, 3.1f, 0.12f), frame);
        Box(a, "DoorFrameTop", new Vector3(1f, 3.0f, 47.9f), new Vector3(2.9f, 0.16f, 0.12f), frame);
        var glow = new GameObject("InsideGlow").AddComponent<Light>(); glow.transform.SetParent(a, false);
        glow.transform.localPosition = new Vector3(1f, 1.6f, 50.5f); glow.type = LightType.Point; glow.range = 6f; glow.intensity = 0.7f;   // spills out through the door glow.color = H("1FA6A0");
        foreach (int side in new[] { -1, 1 })
        {
            var hinge = new GameObject(side < 0 ? "DoorHingeL" : "DoorHingeR").transform; hinge.SetParent(a, false);
            hinge.localPosition = new Vector3(1f + side * 1.28f, 0f, 47.88f);
            Box(hinge, "Door", new Vector3(-side * 0.64f, 1.42f, 0f), new Vector3(1.26f, 2.84f, 0.08f), door);
            Box(hinge, "DoorWindow", new Vector3(-side * 0.64f, 1.9f, -0.05f), new Vector3(0.6f, 0.7f, 0.02f), M("DoorGlass", H("2A5A66"), null, H("1FA6A0") * 0.3f));
        }
        // Boarded-up windows.
        foreach (float x in new[] { -1.6f, 6.6f, 9.2f })
        {
            Box(a, "Window", new Vector3(x, 2.2f, 47.95f), new Vector3(2f, 1.8f, 0.05f), M("ArcadeWindow", H("150B1C"), null, H("E8479B") * 0.12f));
            var b1 = Box(a, "Board", new Vector3(x, 2.2f, 47.88f), new Vector3(2.3f, 0.22f, 0.06f), boards); b1.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            var b2 = Box(a, "Board", new Vector3(x, 2.4f, 47.86f), new Vector3(2.3f, 0.22f, 0.06f), boards); b2.transform.localRotation = Quaternion.Euler(0f, 0f, -14f);
        }

        // The broken sign: "ON ER ARC DE" (teal), with the magenta "A" flickering on its own.
        Box(a, "SignBacking", new Vector3(1.5f, 5.4f, 47.85f), new Vector3(7.2f, 1.3f, 0.15f), backing);
        float w = 6.6f, slot = w / 12f;
        var main = Quad(a, "Sign", new Vector3(1.5f, 5.4f, 47.7f), new Vector2(w, w * 80f / 576f), M("SignTeal", H("1FA6A0") * 2.6f, T("sign_main"), null, true), 0f);   // quads face the street (-Z)
        var letter = Quad(a, "SignLetterA", new Vector3(1.5f - w / 2f + slot * 6.5f, 5.4f, 47.69f), new Vector2(slot, w * 80f / 576f), M("SignMagenta", H("E8479B") * 3f, T("sign_letter"), null, true), 0f);
        var sl = new GameObject("SignGlow").AddComponent<Light>(); sl.transform.SetParent(a, false);
        sl.transform.localPosition = letter.transform.localPosition + new Vector3(0f, 0f, -0.8f);
        sl.type = LightType.Point; sl.range = 5f; sl.color = H("E8479B");
        var tl = new GameObject("SignTealGlow").AddComponent<Light>(); tl.transform.SetParent(a, false);
        tl.transform.localPosition = new Vector3(1.5f, 5.2f, 46.6f); tl.type = LightType.Point; tl.range = 7f; tl.intensity = 1.6f; tl.color = H("1FA6A0");

        var f = a.gameObject.AddComponent<SignFlicker>();
        f.letter = letter.GetComponent<Renderer>(); f.glow = sl; f.color = H("E8479B");
        return f;
    }

    // ------------------------------------------------------------------ UI

    static RectTransform UI(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform; r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos; r.sizeDelta = size; return r;
    }

    static Image Img(Transform parent, string name, Sprite s, Vector2 anchor, Vector2 pos, float scale = 1f)
    {
        var r = UI(parent, name, anchor, pos, s.rect.size * scale);
        var i = r.gameObject.AddComponent<Image>(); i.sprite = s; i.raycastTarget = false; return i;
    }

    static Button Btn(Transform parent, string name, string label, Vector2 pos, Vector2 size)
    {
        var r = UI(parent, name, new Vector2(0.5f, 0.5f), pos, size);
        var img = r.gameObject.AddComponent<Image>(); img.sprite = S("btn_idle"); img.type = Image.Type.Sliced;
        var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = img; b.transition = Selectable.Transition.None;
        Img(r, "Label", S("lbl_" + label), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), 0.85f);
        return b;
    }

    static Slider MakeSlider(Transform parent, string name, Vector2 pos)
    {
        var r = UI(parent, name, new Vector2(0.5f, 0.5f), pos, new Vector2(440f, 40f));
        var bg = UI(r, "Background", Vector2.zero, Vector2.zero, Vector2.zero); bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one; bg.sizeDelta = Vector2.zero;
        var bgi = bg.gameObject.AddComponent<Image>(); bgi.sprite = S("slider_track"); bgi.type = Image.Type.Sliced;
        var fa = UI(r, "Fill Area", Vector2.zero, Vector2.zero, Vector2.zero); fa.anchorMin = new Vector2(0f, 0f); fa.anchorMax = new Vector2(1f, 1f); fa.offsetMin = new Vector2(8f, 6f); fa.offsetMax = new Vector2(-8f, -6f);
        var fill = UI(fa, "Fill", Vector2.zero, Vector2.zero, Vector2.zero); fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0f, 1f); fill.sizeDelta = Vector2.zero;
        var fi = fill.gameObject.AddComponent<Image>(); fi.sprite = S("slider_fill"); fi.type = Image.Type.Sliced;
        var ha = UI(r, "Handle Slide Area", Vector2.zero, Vector2.zero, Vector2.zero); ha.anchorMin = Vector2.zero; ha.anchorMax = Vector2.one; ha.offsetMin = new Vector2(20f, 0f); ha.offsetMax = new Vector2(-20f, 0f);
        var h = UI(ha, "Handle", Vector2.zero, Vector2.zero, new Vector2(56f, 56f)); h.anchorMin = new Vector2(0f, 0.5f); h.anchorMax = new Vector2(0f, 0.5f);
        var hi = h.gameObject.AddComponent<Image>(); hi.sprite = S("slider_knob");
        var s = r.gameObject.AddComponent<Slider>();
        s.fillRect = fill; s.handleRect = h; s.targetGraphic = hi; s.direction = Slider.Direction.LeftToRight; s.minValue = 0f; s.maxValue = 1f; s.value = 0.8f;
        var colors = s.colors; colors.highlightedColor = colors.selectedColor = new Color(1f, 0.85f, 0.6f); s.colors = colors;
        return s;
    }

    static void BuildUI(Transform titleCam)
    {
        var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        var canvasGo = new GameObject("TitleCanvas"); var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
        var scaler = canvasGo.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        Transform c = canvasGo.transform;

        // Title letters "POP 90" (gap between the words). Files title_0..title_{N-1}.
        const int N = 5;
        var titleR = UI(c, "Title", new Vector2(0.5f, 1f), new Vector2(0f, -200f), new Vector2(1400f, 300f));
        var titleGroup = titleR.gameObject.AddComponent<CanvasGroup>();
        const float scale = 0.95f, kern = -14f, space = 70f;
        float total = 0f;
        for (int i = 0; i < N; i++) total += S("title_" + i).rect.width * scale + kern + (i == 2 ? space : 0f);
        float x = -total / 2f;
        var glow = Img(titleR, "CoinGlow", S("coin_glow"), new Vector2(0.5f, 0.5f), Vector2.zero, 1.25f);
        var letters = new RectTransform[N];
        for (int i = 0; i < N; i++)
        {
            Sprite s = S("title_" + i); float w = s.rect.width * scale;
            var img = Img(titleR, "Letter" + i, s, new Vector2(0.5f, 0.5f), new Vector2(x + w / 2f, 0f), scale);
            letters[i] = img.rectTransform;
            x += w + kern + (i == 2 ? space : 0f);
        }
        glow.rectTransform.anchoredPosition = letters[1].anchoredPosition + new Vector2(-6f, -6f);
        var sub = Img(titleR, "Subtitle", S("subtitle"), new Vector2(0.5f, 0.5f), new Vector2(0f, -200f));
        var subGroup = sub.gameObject.AddComponent<CanvasGroup>();
        var pak = Img(c, "PressAnyKey", S("press_any_key"), new Vector2(0.5f, 0f), new Vector2(0f, 150f));
        var pakGroup = pak.gameObject.AddComponent<CanvasGroup>();

        // Menu
        var menuR = UI(c, "Menu", new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(500f, 400f));
        var menu = menuR.gameObject.AddComponent<CanvasGroup>();
        var bStart = Btn(menuR, "StartButton", "start", new Vector2(0f, 80f), new Vector2(420f, 96f));
        var bSet = Btn(menuR, "SettingsButton", "settings", new Vector2(0f, -40f), new Vector2(420f, 96f));
        var bQuit = Btn(menuR, "QuitButton", "quit", new Vector2(0f, -160f), new Vector2(420f, 96f));

        // Settings panel
        var setR = UI(c, "SettingsPanel", new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(940f, 620f));
        var setImg = setR.gameObject.AddComponent<Image>(); setImg.sprite = S("panel"); setImg.type = Image.Type.Sliced;
        var setGroup = setR.gameObject.AddComponent<CanvasGroup>();
        Img(setR, "Heading", S("settings_title"), new Vector2(0.5f, 1f), new Vector2(0f, -90f));
        Img(setR, "MusicLabel", S("lbl_music"), new Vector2(0.5f, 0.5f), new Vector2(-270f, 70f));
        var music = MakeSlider(setR, "MusicSlider", new Vector2(140f, 70f));
        Img(setR, "SfxLabel", S("lbl_sfx"), new Vector2(0.5f, 0.5f), new Vector2(-270f, -50f));
        var sfxS = MakeSlider(setR, "SfxSlider", new Vector2(140f, -50f));
        var back = Btn(setR, "BackButton", "back", new Vector2(0f, -200f), new Vector2(320f, 90f));
        back.image.sprite = S("btn_selected");

        // Fade (on top of everything)
        var fadeR = UI(c, "Fade", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero); fadeR.anchorMin = Vector2.zero; fadeR.anchorMax = Vector2.one; fadeR.sizeDelta = Vector2.zero;
        var fade = fadeR.gameObject.AddComponent<Image>(); fade.color = new Color(0.05f, 0.02f, 0.08f, 1f);

        // Audio
        var audio = new GameObject("Audio").transform;
        var musicSrc = new GameObject("LofiMusic").AddComponent<AudioSource>(); musicSrc.transform.SetParent(audio, false);
        musicSrc.clip = A("opening_lofi"); musicSrc.loop = true; musicSrc.playOnAwake = true; musicSrc.volume = 0.8f;
        var sfx = new GameObject("UISfx").AddComponent<AudioSource>(); sfx.transform.SetParent(audio, false);
        sfx.playOnAwake = false; sfx.clip = A("ui_move");

        // Scripts
        var dir = new GameObject("OpeningDirector");
        var ts = dir.AddComponent<TitleScreen>();
        ts.letters = letters; ts.bangLetter = N - 1; ts.coinGlow = glow; ts.subtitle = subGroup; ts.pressAnyKey = pakGroup; ts.titleGroup = titleGroup;
        ts.menu = menu; ts.startButton = bStart; ts.settingsButton = bSet; ts.quitButton = bQuit;
        ts.idleSprite = S("btn_idle"); ts.selectedSprite = S("btn_selected");
        ts.titleCamera = titleCam; ts.sfx = sfx; ts.popClip = A("ui_pop"); ts.moveClip = A("ui_move"); ts.confirmClip = A("ui_confirm");
        ts.fade = fade;
        var sp = setR.gameObject.AddComponent<SettingsPanel>();
        sp.group = setGroup; sp.musicSlider = music; sp.sfxSlider = sfxS; sp.backButton = back; sp.music = musicSrc; sp.sfxPreview = sfx; sp.title = ts;
        ts.settings = sp;
    }
}
