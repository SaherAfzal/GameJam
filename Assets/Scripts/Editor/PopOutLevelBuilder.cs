#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Menu: POP OUT > Build 2D Level
///
/// Builds the whole pixel level at x = 1000 from the text MAP below.
/// Edit the map, run the menu again, and the level is rebuilt.
///
/// MAP LEGEND (1 character = 1 tile = 16 px)
///   .  empty            G  grass        D  dirt        R  rock       C  castle brick
///   ~  water (kills)    =  drawbridge   X  cracked wall              Q  final door
///   B  boulder (2x2)    F  checkpoint flag              K  Kip start
///   T  ticket           *  the Star     Z  castle zone trigger       f  flower
/// </summary>
public static class PopOutLevelBuilder
{
    const string ArtFolder  = "Assets/Art/Pixel/";
    const string TileFolder = "Assets/Art/Tiles/";
    const int OriginX = 1000;   // world x of map column 0
    const int TopY    = 9;      // world y of map row 0

    static readonly string[] MAP =
    {
        "..........................RRRRRRRRRRRR................CC.....C",
        "..........................RRRRRRRRRRRR................CC.....C",
        "..........................RRRRRRRRRRRR................CC.....C",
        "..........................RRRRRRRRRRRR................CC.....C",
        "..........................RRRRRRRRRRRR................CC.....C",
        "..........................RRRRRRRRRRXX................CC.....C",
        "..........................RRRRRRRRRRXX................CC.....C",
        "..........................RRRRRRRRRRXX...........T....CC.....C",
        "..........................RRRRRRRRRRXX..........CCC...QQ.....C",
        ".....T.T....................BB......XX................QQ..*..C",
        ".....GGG....................BB..T...XX.T...F.Z........QQ.....C",
        "........................RRRRRRRRRRRRRRRRRRCCCCCCCCCCCCCCCCCCCC",
        ".FfKT...T.T........f.F..RRRRRRRRRRRRRRRRRRCCCCCCCCCCCCCCCCCCCC",
        "GGGGGGGGGGGG=====GGGGGGGRRRRRRRRRRRRRRRRRRCCCCCCCCCCCCCCCCCCCC",
        "DDDDDDDDDDDD~~~~~DDDDDDDRRRRRRRRRRRRRRRRRRCCCCCCCCCCCCCCCCCCCC",
        "DDDDDDDDDDDD~~~~~DDDDDDDRRRRRRRRRRRRRRRRRRCCCCCCCCCCCCCCCCCCCC",
        "DDDDDDDDDDDD~~~~~DDDDDDDRRRRRRRRRRRRRRRRRRCCCCCCCCCCCCCCCCCCCC",
        "DDDDDDDDDDDD~~~~~DDDDDDDRRRRRRRRRRRRRRRRRRCCCCCCCCCCCCCCCCCCCC"
    };

    [MenuItem("POP OUT/Build 2D Level")]
    public static void Build()
    {
        EnsureTag("Checkpoint"); EnsureTag("KillZone"); EnsureTag("Ticket"); EnsureTag("Star");
        int groundLayer = EnsureLayer("Ground2D");
        FixSpriteImports();

        // ---------- tiles
        Tile grass  = MakeTile("Grass",   "tile_grass",   Tile.ColliderType.Grid);
        Tile dirt   = MakeTile("Dirt",    "tile_dirt",    Tile.ColliderType.Grid);
        Tile rock   = MakeTile("Rock",    "tile_rock",    Tile.ColliderType.Grid);
        Tile brick  = MakeTile("Brick",   "tile_brick",   Tile.ColliderType.Grid);
        Tile water  = MakeTile("Water",   "tile_water",   Tile.ColliderType.Grid);
        Tile plank  = MakeTile("Bridge",  "tile_bridge",  Tile.ColliderType.Sprite);
        Tile crack  = MakeTile("Cracked", "tile_cracked", Tile.ColliderType.Grid);
        Tile door   = MakeTile("Door",    "tile_door",    Tile.ColliderType.Grid);
        Material spriteMat = AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");

        // ---------- clean old build
        foreach (string old in new[] { "Pixel2D_Level", "Pixel2D_Placeholder" })
        {
            GameObject o = GameObject.Find(old);
            if (o != null) Undo.DestroyObjectImmediate(o);
        }

        GameObject root = new GameObject("Pixel2D_Level");
        Undo.RegisterCreatedObjectUndo(root, "Build 2D Level");
        Grid grid = root.AddComponent<Grid>();

        Tilemap ground = MakeTilemap("Ground", root.transform, 0, spriteMat);
        ground.gameObject.layer = groundLayer;
        var groundBody = ground.gameObject.AddComponent<Rigidbody2D>();
        groundBody.bodyType = RigidbodyType2D.Static;
        var groundCol = ground.gameObject.AddComponent<TilemapCollider2D>();
        groundCol.compositeOperation = Collider2D.CompositeOperation.Merge;
        ground.gameObject.AddComponent<CompositeCollider2D>();

        Tilemap waterMap = MakeTilemap("Water", root.transform, 1, spriteMat);
        waterMap.gameObject.tag = "KillZone";
        waterMap.gameObject.AddComponent<TilemapCollider2D>().isTrigger = true;

        Tilemap wallMap = MakeTilemap("CrackedWall", root.transform, 0, spriteMat);
        wallMap.gameObject.layer = groundLayer;
        wallMap.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
        wallMap.gameObject.AddComponent<TilemapCollider2D>();

        Tilemap doorMap = MakeTilemap("FinalDoor", root.transform, -1, spriteMat);   // behind the bricks, so it slides INTO the wall
        doorMap.gameObject.layer = groundLayer;
        doorMap.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        doorMap.gameObject.AddComponent<TilemapCollider2D>();

        // Drawbridge: a hinge object (pivot) holding the planks. Starts RAISED.
        GameObject bridge = new GameObject("Drawbridge");
        bridge.transform.SetParent(root.transform, false);
        bridge.layer = groundLayer;
        bridge.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        Tilemap bridgeMap = MakeTilemap("Planks", bridge.transform, 2, spriteMat);
        bridgeMap.gameObject.layer = groundLayer;
        bridgeMap.gameObject.AddComponent<TilemapCollider2D>();

        // ---------- read the map
        var boulderCells = new List<Vector2>();
        var bridgeCells = new List<Vector3Int>();
        Vector2 kipStart = new Vector2(OriginX + 3.5f, -3.5f);
        var flags = new List<Vector2>(); var tickets = new List<Vector2>(); var flowers = new List<Vector2>();
        Vector2 star = Vector2.zero, castleZone = Vector2.zero;

        for (int row = 0; row < MAP.Length; row++)
        {
            for (int col = 0; col < MAP[row].Length; col++)
            {
                var cell = new Vector3Int(OriginX + col, TopY - row, 0);
                Vector2 center = new Vector2(cell.x + 0.5f, cell.y + 0.5f);
                switch (MAP[row][col])
                {
                    case 'G': ground.SetTile(cell, grass); break;
                    case 'D': ground.SetTile(cell, dirt);  break;
                    case 'R': ground.SetTile(cell, rock);  break;
                    case 'C': ground.SetTile(cell, brick); break;
                    case '~': waterMap.SetTile(cell, water); break;
                    case 'X': wallMap.SetTile(cell, crack); break;
                    case 'Q': doorMap.SetTile(cell, door);  break;
                    case '=': bridgeCells.Add(cell); break;
                    case 'B': boulderCells.Add(center); break;
                    case 'F': flags.Add(center); break;
                    case 'K': kipStart = center; break;
                    case 'T': tickets.Add(center); break;
                    case '*': star = center; break;
                    case 'Z': castleZone = center; break;
                    case 'f': flowers.Add(center); break;
                }
            }
        }
        ground.CompressBounds();

        // Drawbridge hinge sits at the right end of the planks (on the far bank), top edge.
        if (bridgeCells.Count > 0)
        {
            int maxX = int.MinValue; int y = bridgeCells[0].y;
            foreach (var c in bridgeCells) maxX = Mathf.Max(maxX, c.x);
            Vector3 hinge = new Vector3(maxX + 1, y + 1, 0);
            bridge.transform.position = hinge;
            bridgeMap.transform.localPosition = -hinge;          // keep tiles at their map spot
            foreach (var c in bridgeCells) bridgeMap.SetTile(c, plank);
            bridge.transform.rotation = Quaternion.Euler(0, 0, -90f); // raised
        }

        // ---------- objects
        Transform things = new GameObject("Objects").transform;
        things.SetParent(root.transform, false);

        // Boulder
        if (boulderCells.Count > 0)
        {
            Vector2 c = Vector2.zero; foreach (var b in boulderCells) c += b; c /= boulderCells.Count;
            GameObject boulder = Sprite2D("Boulder", "boulder", c, 4, things, spriteMat);
            boulder.layer = groundLayer;
            var body = boulder.AddComponent<Rigidbody2D>();
            body.mass = 200f; body.gravityScale = 3f;   // heavy: Kip cannot push it, you must TILT the machine
            boulder.AddComponent<CircleCollider2D>().radius = 0.92f;
        }

        foreach (var f in flags)
        {
            GameObject flag = Sprite2D("Flag", "flag", f + new Vector2(0, 0.5f), 3, things, spriteMat);
            flag.tag = "Checkpoint";
            var box = flag.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(1f, 2f);
        }
        foreach (var t in tickets)
        {
            GameObject ticket = Sprite2D("Ticket", "ticket", t, 5, things, spriteMat);
            ticket.tag = "Ticket";
            var col = ticket.AddComponent<CircleCollider2D>(); col.isTrigger = true; col.radius = 0.4f;
        }
        foreach (var fl in flowers) Sprite2D("Flower", "flower", fl, -1, things, spriteMat);

        GameObject starGo = Sprite2D("Star", "star", star, 6, things, spriteMat);
        starGo.tag = "Star";
        var starCol = starGo.AddComponent<CircleCollider2D>(); starCol.isTrigger = true; starCol.radius = 0.5f;

        GameObject zone = new GameObject("CastleZoneTrigger");
        zone.transform.SetParent(things, false);
        zone.transform.position = castleZone;
        var zoneBox = zone.AddComponent<BoxCollider2D>(); zoneBox.isTrigger = true; zoneBox.size = new Vector2(1f, 14f);

        // Kill zone under the whole level + invisible wall at the far left
        float levelWidth = MAP[0].Length;
        GameObject kill = new GameObject("KillZone");
        kill.transform.SetParent(things, false);
        kill.tag = "KillZone";
        kill.transform.position = new Vector3(OriginX + levelWidth / 2f, TopY - MAP.Length - 2f, 0);
        var killBox = kill.AddComponent<BoxCollider2D>(); killBox.isTrigger = true; killBox.size = new Vector2(levelWidth + 20f, 2f);

        GameObject leftWall = new GameObject("LeftEdge");
        leftWall.transform.SetParent(things, false);
        leftWall.layer = groundLayer;
        leftWall.transform.position = new Vector3(OriginX - 0.5f, 0, 0);
        leftWall.AddComponent<BoxCollider2D>().size = new Vector2(1f, 40f);

        // Clouds (decoration)
        var rnd = new System.Random(3);
        for (int i = 0; i < 9; i++)
            Sprite2D("Cloud", "cloud", new Vector2(OriginX + 4 + i * 10.5f + rnd.Next(0, 4), 4 + rnd.Next(0, 4)), -10, things, spriteMat);

        // ---------- Kip
        GameObject kip = Sprite2D("PixelKip", "kip_idle_0", kipStart, 10, root.transform, spriteMat);
        var rb = kip.AddComponent<Rigidbody2D>();
        rb.gravityScale = 2f; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.freezeRotation = true;
        var capsule = kip.AddComponent<CapsuleCollider2D>();
        capsule.size = new Vector2(0.6f, 0.95f);
        capsule.sharedMaterial = NoFriction();
        var controller = kip.AddComponent<PixelKipController>();
        var so = new SerializedObject(controller);
        so.FindProperty("groundLayer").intValue = 1 << groundLayer;
        so.FindProperty("spriteRenderer").objectReferenceValue = kip.GetComponent<SpriteRenderer>();
        SetSprites(so.FindProperty("idleFrames"), "kip_idle_0", "kip_idle_0", "kip_idle_0", "kip_idle_0", "kip_idle_0", "kip_idle_0", "kip_idle_1");
        SetSprites(so.FindProperty("runFrames"), "kip_run_0", "kip_run_1", "kip_run_2", "kip_run_3");
        so.FindProperty("jumpFrame").objectReferenceValue = LoadSprite("kip_jump");
        so.ApplyModifiedPropertiesWithoutUndo();

        // ---------- camera follow
        GameObject camGo = GameObject.Find("PixelCamera");
        if (camGo != null)
        {
            var follow = camGo.GetComponent<PixelCameraFollow>();
            if (follow == null) follow = Undo.AddComponent<PixelCameraFollow>(camGo);
            var fso = new SerializedObject(follow);
            fso.FindProperty("target").objectReferenceValue = kip.transform;
            fso.FindProperty("minX").floatValue = OriginX;
            fso.FindProperty("maxX").floatValue = OriginX + levelWidth;
            fso.FindProperty("minY").floatValue = TopY - MAP.Length + 1;
            fso.FindProperty("maxY").floatValue = TopY + 1;
            fso.ApplyModifiedProperties();
            camGo.transform.position = new Vector3(kipStart.x + 7f, kipStart.y + 3.5f, -10f);
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("[PopOutLevelBuilder] 2D level built.");
    }

    // ================================================================ helpers

    static GameObject Sprite2D(string name, string sprite, Vector2 pos, int order, Transform parent, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = LoadSprite(sprite);
        sr.sortingOrder = order;
        if (mat != null) sr.sharedMaterial = mat;
        return go;
    }

    static Tilemap MakeTilemap(string name, Transform parent, int order, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var map = go.AddComponent<Tilemap>();
        var r = go.AddComponent<TilemapRenderer>();
        r.sortingOrder = order;
        if (mat != null) r.sharedMaterial = mat;
        return map;
    }

    static Sprite LoadSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + name + ".png");

    static void SetSprites(SerializedProperty array, params string[] names)
    {
        array.arraySize = names.Length;
        for (int i = 0; i < names.Length; i++)
            array.GetArrayElementAtIndex(i).objectReferenceValue = LoadSprite(names[i]);
    }

    static Tile MakeTile(string name, string sprite, Tile.ColliderType collider)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art/Tiles")) AssetDatabase.CreateFolder("Assets/Art", "Tiles");
        string path = TileFolder + name + ".asset";
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
        tile.sprite = LoadSprite(sprite);
        tile.colliderType = collider;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    static PhysicsMaterial2D NoFriction()
    {
        string path = "Assets/Art/Tiles/NoFriction2D.asset";
        var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (m == null) { m = new PhysicsMaterial2D("NoFriction2D") { friction = 0f, bounciness = 0f }; AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    /// <summary>Pixel-perfect import: 16 px per unit, Point filter, no compression.</summary>
    static void FixSpriteImports()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Pixel" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp.textureType == TextureImporterType.Sprite && imp.spritePixelsPerUnit == 16 &&
                imp.filterMode == FilterMode.Point) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 16;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
    }

    static void EnsureTag(string tag)
    {
        var mgr = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var tags = mgr.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == tag) return;
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        mgr.ApplyModifiedProperties();
    }

    static int EnsureLayer(string layer)
    {
        int existing = LayerMask.NameToLayer(layer);
        if (existing >= 0) return existing;
        var mgr = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = mgr.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++)
        {
            var p = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(p.stringValue)) { p.stringValue = layer; mgr.ApplyModifiedProperties(); return i; }
        }
        Debug.LogError("No free layer slot for " + layer);
        return 0;
    }
}
#endif
