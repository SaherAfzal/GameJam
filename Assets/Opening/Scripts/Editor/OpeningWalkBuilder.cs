using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Step 2 (THE WALK) for the Opening scene. Called by OpeningBuilder.Build.
/// Adds: a COPY of the existing Kip3D_Visual prefab (the prefab asset itself is not changed)
/// wearing big headphones, a follow camera, a side-tracking camera, the "Press Q to skip" hint,
/// WalkCinematic + SkipHandler.
/// </summary>
public static class OpeningWalkBuilder
{
    const string R = "Assets/Opening/";

    public static void Build()
    {
        var dir = GameObject.Find("OpeningDirector");
        var title = dir.GetComponent<TitleScreen>();
        var canvas = GameObject.Find("TitleCanvas").transform;
        var music = GameObject.Find("LofiMusic").GetComponent<AudioSource>();
        var brain = GameObject.Find("Main Camera").GetComponent<CinemachineBrain>();
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.6f);

        // Kip copy (instance of the prefab; extra children are local to this scene only).
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Kip3D_Visual.prefab");
        var kip = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        kip.name = "OpeningKip";
        kip.transform.SetPositionAndRotation(new Vector3(1f, 0.18f, 13f), Quaternion.identity);
        Headphones(kip.transform.Find("Body/Head") ?? FindDeep(kip.transform, "Head"));
        kip.SetActive(false);

        CinemachineCamera Cam(string n, float fov)
        {
            var c = new GameObject(n).AddComponent<CinemachineCamera>();
            c.Priority = 0; var lens = c.Lens; lens.FieldOfView = fov; c.Lens = lens;
            var fill = new GameObject("KipFillLight").AddComponent<Light>();     // soft warm light on Kip's face
            fill.transform.SetParent(c.transform, false); fill.transform.localPosition = new Vector3(0.6f, 0.4f, 0f);
            fill.type = LightType.Point; fill.range = 7f; fill.intensity = 1.6f; fill.color = new Color(1f, 0.82f, 0.7f);
            return c;
        }
        var follow = Cam("WalkFollowCam", 46f);
        var side = Cam("WalkSideCam", 40f);

        // "Press Q to skip" - bottom right, low opacity.
        var hintGo = new GameObject("SkipHint", typeof(RectTransform)); hintGo.transform.SetParent(canvas, false);
        hintGo.transform.SetSiblingIndex(canvas.Find("Fade").GetSiblingIndex());
        var r = (RectTransform)hintGo.transform; r.anchorMin = r.anchorMax = new Vector2(1f, 0f);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(R + "Art/hint_skip.png");
        r.sizeDelta = sprite.rect.size; r.anchoredPosition = new Vector2(-sprite.rect.width / 2f - 40f, 50f);
        var img = hintGo.AddComponent<Image>(); img.sprite = sprite; img.raycastTarget = false;
        var hint = hintGo.AddComponent<CanvasGroup>(); hint.alpha = 0f;

        var walk = dir.AddComponent<WalkCinematic>();
        walk.kip = kip.transform; walk.followCam = follow; walk.sideCam = side;
        walk.skipHint = hint; walk.music = music; walk.title = title;
        walk.enabled = false;                      // TitleScreen enables it on START
        title.walkCinematic = walk;

        var skip = dir.AddComponent<SkipHandler>();
        skip.title = title; skip.music = music;
    }

    static Transform FindDeep(Transform t, string n)
    {
        foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == n) return c;
        return t;
    }

    /// <summary>Big chunky headphones: magenta cups, teal cushions, band tucked under the hat brim.</summary>
    static void Headphones(Transform head)
    {
        var root = new GameObject("Headphones").transform;
        root.SetParent(head, false); root.localPosition = Vector3.zero; root.localRotation = Quaternion.identity;
        Material cupM = Mat("Headphone_Cup", "E8479B"), padM = Mat("Headphone_Pad", "1FA6A0"), bandM = Mat("Headphone_Band", "2A1636");
        foreach (int s in new[] { -1, 1 })
        {
            Part(root, PrimitiveType.Cylinder, "Cup", new Vector3(s * 0.35f, 0.01f, 0f), new Vector3(0.3f, 0.06f, 0.3f), cupM, new Vector3(0f, 0f, 90f));
            Part(root, PrimitiveType.Cylinder, "Pad", new Vector3(s * 0.3f, 0.01f, 0f), new Vector3(0.24f, 0.03f, 0.24f), padM, new Vector3(0f, 0f, 90f));
            Part(root, PrimitiveType.Cube, "BandSide", new Vector3(s * 0.35f, 0.15f, -0.02f), new Vector3(0.06f, 0.22f, 0.08f), bandM, Vector3.zero);
        }
        Part(root, PrimitiveType.Cube, "BandTop", new Vector3(0f, 0.25f, -0.02f), new Vector3(0.76f, 0.06f, 0.08f), bandM, Vector3.zero);
    }

    static void Part(Transform p, PrimitiveType t, string n, Vector3 pos, Vector3 scale, Material m, Vector3 euler)
    {
        var g = GameObject.CreatePrimitive(t); Object.DestroyImmediate(g.GetComponent<Collider>());
        g.name = n; g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = scale;
        g.transform.localRotation = Quaternion.Euler(euler); g.GetComponent<Renderer>().sharedMaterial = m;
    }

    static Material Mat(string n, string hex)
    {
        string path = R + "Materials/Op_" + n + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
        ColorUtility.TryParseHtmlString("#" + hex, out var c); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.35f);
        EditorUtility.SetDirty(m);
        return m;
    }
}
