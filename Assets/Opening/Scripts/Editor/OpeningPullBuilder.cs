using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Step 4 (ENTER AND THE PULL) for the Opening scene. Called by OpeningBuilder.Build after the call.
/// Furnishes the INSIDE of the hollow arcade building (dead cabinets + the one live cabinet), the light
/// beam, the camera that follows Kip through the door, the side camera for the pull, and PullCinematic.
/// Also prepares Tok's greeting sprites in Assets/Opening/Resources/OpeningTok (copies, originals untouched).
/// </summary>
public static class OpeningPullBuilder
{
    const string R = "Assets/Opening/";

    static Transform Find(Transform root, string n)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
        return null;
    }

    static Material M(string n, Color c, bool additive = false, Color? emission = null, bool unlit = false)
    {
        string p = R + "Materials/Op_" + n + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        var sh = Shader.Find(additive || unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); } else m.shader = sh;
        m.SetColor("_BaseColor", c);
        if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); }
        if (additive)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.One); m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
        }
        EditorUtility.SetDirty(m); return m;
    }

    static GameObject Box(Transform p, string n, Vector3 pos, Vector3 size, Material m, float yaw = 0f, PrimitiveType t = PrimitiveType.Cube)
    {
        var g = GameObject.CreatePrimitive(t); g.name = n; g.transform.SetParent(p, false);
        g.transform.position = pos; g.transform.localScale = size; g.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        g.GetComponent<Renderer>().sharedMaterial = m; Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    static CinemachineCamera Cam(string n, float fov, float fill, Color fillColor)
    {
        var c = new GameObject(n).AddComponent<CinemachineCamera>();
        c.Priority = 0; var lens = c.Lens; lens.FieldOfView = fov; c.Lens = lens;
        var l = new GameObject("FillLight").AddComponent<Light>(); l.transform.SetParent(c.transform, false);
        l.transform.localPosition = new Vector3(0.3f, 0.3f, 0f); l.type = LightType.Point; l.range = 6f; l.intensity = fill; l.color = fillColor;
        return c;
    }

    public static void Build()
    {
        PrepareTokSprites();
        var dir = GameObject.Find("OpeningDirector");
        var call = dir.GetComponent<CallCinematic>();
        var kip = call.kip;
        var arcade = GameObject.Find("AbandonedArcade").transform;

        // ---------------- inside the building (x -2.7..10.7, z 48.3..57.7, floor at y 0.18)
        var room = new GameObject("Interior").transform; room.SetParent(arcade, false);
        const float Y = 0.18f;
        Material deadBody = M("DeadCabinet", new Color(0.16f, 0.1f, 0.2f)), deadScreen = M("DeadScreen", new Color(0.03f, 0.02f, 0.05f));
        var dead = new System.Collections.Generic.List<Renderer>();
        void Dead(float x, float z, float yaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            var p = new Vector3(x, Y, z);
            Box(room, "DeadCabinet", p + Vector3.up * 1.05f, new Vector3(1.1f, 2.1f, 0.9f), deadBody, yaw);
            dead.Add(Box(room, "DeadScreen", p + Vector3.up * 1.45f + q * new Vector3(0f, 0f, -0.46f), new Vector3(0.8f, 0.6f, 0.02f), deadScreen, yaw).GetComponent<Renderer>());
        }
        Dead(-1.6f, 56.9f, 0f); Dead(3.6f, 56.9f, 0f); Dead(5.8f, 56.9f, 0f); Dead(8.2f, 56.9f, 0f);
        Dead(-2.15f, 50.6f, -90f); Dead(-2.15f, 52.7f, -90f); Dead(10.15f, 51.5f, 90f);   // screens face into the room
        Box(room, "SheetedCabinet", new Vector3(6.4f, Y + 1f, 52.2f), new Vector3(1.2f, 2f, 1f), M("DustSheet", new Color(0.55f, 0.5f, 0.58f)));

        Color teal = new Color(0.12f, 0.65f, 0.63f);
        Box(room, "LiveCabinet", new Vector3(1f, Y + 1.1f, 56.7f), new Vector3(1.3f, 2.2f, 1f), M("LiveCabinet", new Color(0.23f, 0.12f, 0.29f)));
        Box(room, "LiveMarquee", new Vector3(1f, Y + 2.3f, 56.18f), new Vector3(1.3f, 0.3f, 0.06f), M("LiveMarquee", new Color(0.91f, 0.28f, 0.61f), false, new Color(0.91f, 0.28f, 0.61f) * 0.8f));
        var screen = Box(room, "LiveScreen", new Vector3(1f, Y + 1.5f, 56.18f), new Vector3(0.95f, 0.7f, 0.02f), M("LiveScreen", teal * 1.5f, false, null, true));
        var sl = new GameObject("ScreenLight").AddComponent<Light>(); sl.transform.SetParent(room, false);
        sl.transform.position = new Vector3(1f, Y + 1.5f, 55.3f); sl.type = LightType.Point; sl.range = 7f; sl.intensity = 1.6f; sl.color = teal;

        var doorway = new GameObject("Doorway").transform; doorway.SetParent(room, false); doorway.position = new Vector3(1f, Y, 47.7f);
        var stop = new GameObject("InteriorStop").transform; stop.SetParent(room, false); stop.position = new Vector3(1f, Y, 54.3f);

        // Ceiling lamps: off until the arcade wakes up.
        Material bulbOff = M("LampBulbOff", new Color(0.18f, 0.14f, 0.2f)), bulbOn = M("LampBulbOn", new Color(1f, 0.85f, 0.7f), false, new Color(1f, 0.75f, 0.5f) * 3f);
        var lamps = new System.Collections.Generic.List<Light>(); var bulbs = new System.Collections.Generic.List<Renderer>();
        Vector3[] lampPos = { new Vector3(1f, 4.1f, 49.6f), new Vector3(-1f, 4.1f, 52.4f), new Vector3(3.2f, 4.1f, 52.4f), new Vector3(1f, 4.1f, 55.2f), new Vector3(6.6f, 4.1f, 51.4f), new Vector3(9f, 4.1f, 54.4f) };
        Color[] lampCol = { new Color(1f, 0.75f, 0.55f), new Color(0.95f, 0.45f, 0.75f), new Color(0.4f, 0.85f, 0.85f), new Color(1f, 0.75f, 0.55f), new Color(0.95f, 0.45f, 0.75f), new Color(0.4f, 0.85f, 0.85f) };
        for (int i = 0; i < lampPos.Length; i++)
        {
            bulbs.Add(Box(room, "LampBulb", lampPos[i], new Vector3(0.6f, 0.12f, 0.6f), bulbOff).GetComponent<Renderer>());
            var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(room, false);
            l.transform.position = lampPos[i] + Vector3.down * 0.4f; l.type = LightType.Point; l.range = 9f; l.intensity = 6f; l.color = lampCol[i];
            l.enabled = false; lamps.Add(l);
        }

        var entry = Cam("EntryCam", 50f, 1.1f, new Color(1f, 0.8f, 0.72f));
        var pullCam = Cam("PullCam", 50f, 0.9f, new Color(0.9f, 0.6f, 0.9f));
        pullCam.transform.position = new Vector3(-1.3f, 1.9f, 52.6f);
        pullCam.transform.rotation = Quaternion.LookRotation(new Vector3(1f, 1.3f, 55.6f) - pullCam.transform.position);

        // ---------------- cinematic
        var pull = dir.AddComponent<PullCinematic>();
        pull.kip = kip; pull.head = call.head; pull.headphones = call.headphones; pull.hat = Find(kip, "Hat");
        pull.doorway = doorway; pull.interiorStop = stop;
        pull.screen = screen.GetComponent<Renderer>(); pull.screenLight = sl; pull.deadScreens = dead.ToArray();
        pull.lamps = lamps.ToArray(); pull.lampBulbs = bulbs.ToArray(); pull.bulbOn = bulbOn;
        pull.screenColor = teal; pull.whisperText = call.whisperText;
        pull.entryCam = entry; pull.pullCam = pullCam;
        pull.sfx = GameObject.Find("CinematicSfx").GetComponent<AudioSource>();
        pull.lampOn = AssetDatabase.LoadAssetAtPath<AudioClip>(R + "Audio/lamp_on.wav");
        pull.clack = AssetDatabase.LoadAssetAtPath<AudioClip>(R + "Audio/headphones_clack.wav");
        pull.heartbeat = AssetDatabase.LoadAssetAtPath<AudioClip>(R + "Audio/screen_heartbeat.wav");
        pull.fade = GameObject.Find("TitleCanvas").transform.Find("Fade").GetComponent<Image>();
        pull.enabled = false;
        call.next = pull;
    }

    /// <summary>Tok's head (copied from the game's existing sprite) + the "FINALLY! A HERO!" bubble, loadable at runtime.</summary>
    static void PrepareTokSprites()
    {
        string dirPath = R + "Resources/OpeningTok";
        if (!AssetDatabase.IsValidFolder(R + "Resources")) AssetDatabase.CreateFolder("Assets/Opening", "Resources");
        if (!AssetDatabase.IsValidFolder(dirPath)) AssetDatabase.CreateFolder(R + "Resources", "OpeningTok");
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(dirPath + "/tok_head.png") == null)
            AssetDatabase.CopyAsset("Assets/Art/HUD/tok_0.png", dirPath + "/tok_head.png");
        foreach (var n in new[] { "tok_head", "tok_finally" })
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(dirPath + "/" + n + ".png");
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single;
            imp.filterMode = FilterMode.Point; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.mipmapEnabled = false;
            imp.spritePixelsPerUnit = 16; imp.SaveAndReimport();
        }
    }
}
