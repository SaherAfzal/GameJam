using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Put on a CinemachineCamera that frames the arcade cabinet up close.
/// When 3D Kip walks near the cabinet (and isn't inside the screen), this camera
/// takes over so the crank, the lever and the screen are big and readable.
/// Walk away and the view eases back to the room camera.
/// </summary>
[RequireComponent(typeof(CinemachineCamera))]
public class ProximityCamera : MonoBehaviour
{
    [SerializeField] private Transform kip3D;
    [SerializeField] private Transform center;          // usually the cabinet
    [SerializeField] private float enterRadius = 3.2f;
    [SerializeField] private float exitRadius = 4f;     // a bit bigger, so it doesn't flicker at the edge
    [SerializeField] private int activePriority = 20;   // above the room camera, below the dive camera

    private CinemachineCamera cam;
    private bool close;

    void Awake()
    {
        cam = GetComponent<CinemachineCamera>();
        cam.Priority = 0;
    }

    void Update()
    {
        if (kip3D == null || center == null) return;

        bool kipVisible = kip3D.gameObject.activeInHierarchy;
        Vector3 d = kip3D.position - center.position; d.y = 0f;
        float dist = d.magnitude;

        if (!close && kipVisible && dist < enterRadius) close = true;
        else if (close && (!kipVisible || dist > exitRadius)) close = false;

        cam.Priority = close ? activePriority : 0;
    }
}
