using UnityEngine;

// Attach to an empty GameObject and hit Play — it builds the entire room.
// After you're happy with it, right-click the generated room in Hierarchy -> Unpack Prefab,
// then remove this script.
[ExecuteInEditMode]
public class RoomBuilder : MonoBehaviour
{
    [Header("Room Size")]
    public float width = 16f;
    public float height = 5f;
    public float depth = 20f;

    [Header("Materials")]
    public Material realWallMat;
    public Material realFloorMat;
    public Material pixelWallMat;
    public Material pixelFloorMat;

    void Start() { BuildRoom(); }

    public void BuildRoom()
    {
        // Clear previous build
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);

        GameObject realRoot = new GameObject("RealWorld");
        realRoot.transform.SetParent(transform);

        GameObject pixelRoot = new GameObject("PixelWorld");
        pixelRoot.transform.SetParent(transform);

        // --- REAL WORLD ---
        // Floor (with pit gap in the middle)
        MakeCube("Floor_Left",  realRoot, realFloorMat,
            new Vector3(-width * 0.3f, 0, 0),
            new Vector3(width * 0.4f, 0.3f, depth));
        MakeCube("Floor_Right", realRoot, realFloorMat,
            new Vector3(width * 0.3f, 0, 0),
            new Vector3(width * 0.4f, 0.3f, depth));

        // Walls
        MakeCube("Wall_Left",   realRoot, realWallMat, new Vector3(-width / 2f, height / 2f, 0), new Vector3(0.3f, height, depth));
        MakeCube("Wall_Right",  realRoot, realWallMat, new Vector3(width / 2f,  height / 2f, 0), new Vector3(0.3f, height, depth));
        MakeCube("Wall_Back",   realRoot, realWallMat, new Vector3(0, height / 2f, depth / 2f),  new Vector3(width, height, 0.3f));
        MakeCube("Wall_Front",  realRoot, realWallMat, new Vector3(0, height / 2f, -depth / 2f), new Vector3(width, height, 0.3f));
        MakeCube("Ceiling",     realRoot, realWallMat, new Vector3(0, height, 0),                new Vector3(width, 0.3f, depth));

        // Arcade cabinets (real world)
        MakeCube("Cabinet_WorldError", realRoot, realWallMat, new Vector3(0, 1f, depth / 2f - 1.5f),  new Vector3(1.2f, 2f, 0.6f));
        MakeCube("Cabinet_Left1",      realRoot, realWallMat, new Vector3(-4f, 1f, depth / 2f - 1.5f), new Vector3(1f, 2f, 0.6f));
        MakeCube("Cabinet_Right1",     realRoot, realWallMat, new Vector3(4f,  1f, depth / 2f - 1.5f), new Vector3(1f, 2f, 0.6f));
        MakeCube("Cabinet_Left2",      realRoot, realWallMat, new Vector3(-6f, 1f, 0),                 new Vector3(1f, 2f, 0.6f));
        MakeCube("Cabinet_Right2",     realRoot, realWallMat, new Vector3(6f,  1f, 0),                 new Vector3(1f, 2f, 0.6f));

        // --- PIXEL WORLD ---
        // Floor (solid — no pit, the bridge fills it)
        MakeCube("Floor_Solid", pixelRoot, pixelFloorMat,
            new Vector3(0, 0, 0),
            new Vector3(width, 0.3f, depth));

        // Walls (same positions, pixel material)
        MakeCube("PxWall_Left",  pixelRoot, pixelWallMat, new Vector3(-width / 2f, height / 2f, 0), new Vector3(0.3f, height, depth));
        MakeCube("PxWall_Right", pixelRoot, pixelWallMat, new Vector3(width / 2f,  height / 2f, 0), new Vector3(0.3f, height, depth));
        MakeCube("PxWall_Back",  pixelRoot, pixelWallMat, new Vector3(0, height / 2f, depth / 2f),  new Vector3(width, height, 0.3f));
        MakeCube("PxWall_Front", pixelRoot, pixelWallMat, new Vector3(0, height / 2f, -depth / 2f), new Vector3(width, height, 0.3f));
        MakeCube("PxCeiling",    pixelRoot, pixelWallMat, new Vector3(0, height, 0),                new Vector3(width, 0.3f, depth));

        // Extra pixel platforms
        MakeCube("Platform_1", pixelRoot, pixelWallMat, new Vector3(-3f, 1.5f, 2f),  new Vector3(2f, 0.3f, 2f));
        MakeCube("Platform_2", pixelRoot, pixelWallMat, new Vector3(3f,  2.5f, -2f), new Vector3(2f, 0.3f, 2f));
        MakeCube("Platform_3", pixelRoot, pixelWallMat, new Vector3(0f,  3.5f, -5f), new Vector3(2f, 0.3f, 2f));

        Debug.Log("[RoomBuilder] Room built. Assign RealWorld and PixelWorld roots to WorldSwitchManager.");
    }

    GameObject MakeCube(string objName, GameObject parent, Material mat, Vector3 pos, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = objName;
        go.transform.SetParent(parent.transform);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (mat) go.GetComponent<Renderer>().material = mat;
        return go;
    }
}
