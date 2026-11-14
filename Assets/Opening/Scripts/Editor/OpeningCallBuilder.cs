using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Step 3 (THE CALL) for the Opening scene. Called by OpeningBuilder.Build after the walk.
/// Adds the face push-in camera, the over-the-shoulder door camera, whisper audio + text,
/// and CallCinematic (enabled by WalkCinematic when Kip reaches the arcade).
/// </summary>
public static class OpeningCallBuilder
{
    const string R = "Assets/Opening/";

    static Transform Find(Transform root, string n)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
        return null;
    }

    static CinemachineCamera Cam(string n, float fov, float fill)
    {
        var c = new GameObject(n).AddComponent<CinemachineCamera>();
        c.Priority = 0; var lens = c.Lens; lens.FieldOfView = fov; c.Lens = lens;
        var l = new GameObject("FillLight").AddComponent<Light>();
        l.transform.SetParent(c.transform, false); l.transform.localPosition = new Vector3(0.3f, 0.3f, 0f);
        l.type = LightType.Point; l.range = 6f; l.intensity = fill; l.color = new Color(1f, 0.82f, 0.72f);
        return c;
    }

    public static void Build()
    {
        var dir = GameObject.Find("OpeningDirector");
        var walk = dir.GetComponent<WalkCinematic>();
        var kip = walk.kip.gameObject;          // hidden until the walk starts, so take it from WalkCinematic
        var arcade = GameObject.Find("AbandonedArcade").transform;
        var audio = GameObject.Find("Audio").transform;
        var canvas = GameObject.Find("TitleCanvas").transform;

        AudioSource Src(string n)
        {
            var a = new GameObject(n).AddComponent<AudioSource>(); a.transform.SetParent(audio, false);
            a.playOnAwake = false; return a;
        }

        // Faint whisper lines on screen (legacy UI Text: TMP essentials aren't imported in this project).
        var tGo = new GameObject("WhisperText", typeof(RectTransform)); tGo.transform.SetParent(canvas, false);
        tGo.transform.SetSiblingIndex(canvas.Find("Fade").GetSiblingIndex());
        var r = (RectTransform)tGo.transform; r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.84f); r.sizeDelta = new Vector2(1400f, 120f);
        var text = tGo.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 54; text.fontStyle = FontStyle.Italic; text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(1f, 0.95f, 0.85f, 0f); text.raycastTarget = false; text.text = "";
        var shadow = tGo.AddComponent<Shadow>(); shadow.effectColor = new Color(0.55f, 0.1f, 0.4f, 0.8f); shadow.effectDistance = new Vector2(3f, -3f);

        var call = dir.AddComponent<CallCinematic>();
        call.kip = kip.transform; call.head = Find(kip.transform, "Head"); call.headphones = Find(kip.transform, "Headphones");
        call.sign = arcade.GetComponent<SignFlicker>();
        call.doorL = arcade.Find("DoorHingeL"); call.doorR = arcade.Find("DoorHingeR");
        call.insideGlow = arcade.Find("InsideGlow").GetComponent<Light>();
        call.faceCam = Cam("CallFaceCam", 40f, 1.3f);
        call.doorCam = Cam("CallDoorCam", 44f, 1.2f);
        call.music = GameObject.Find("LofiMusic").GetComponent<AudioSource>();
        call.whispers = Src("Whispers"); call.sfx = Src("CinematicSfx");
        call.faintWhispers = AssetDatabase.LoadAssetAtPath<AudioClip>(R + "Audio/whispers_faint.wav");
        call.clearWhispers = AssetDatabase.LoadAssetAtPath<AudioClip>(R + "Audio/whispers_clear.wav");
        call.doorCreak = AssetDatabase.LoadAssetAtPath<AudioClip>(R + "Audio/door_creak.wav");
        call.whisperText = text; call.walk = walk;
        call.enabled = false;
        walk.call = call;
    }
}
