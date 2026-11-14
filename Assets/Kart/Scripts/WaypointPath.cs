using UnityEngine;

/// <summary>
/// The centre line of the TURBO TOKEN track (a closed loop), in this object's local space.
/// Filled in by the KartWorld builder. Used by checkpoints/respawn (step B) and the AI (step D).
/// </summary>
public class WaypointPath : MonoBehaviour
{
    [Tooltip("Centre-line points, about 1 m apart, local space. The last point connects back to the first.")]
    public Vector3[] points = new Vector3[0];
    public float halfWidth = 5f;

    public int Count => points.Length;

    /// <summary>World position of point i (wraps around).</summary>
    public Vector3 Point(int i)
    {
        int n = points.Length;
        return transform.TransformPoint(points[((i % n) + n) % n]);
    }

    /// <summary>World direction of travel at point i.</summary>
    public Vector3 Forward(int i) => (Point(i + 1) - Point(i)).normalized;

    /// <summary>Index of the point closest to a world position.</summary>
    public int Closest(Vector3 world)
    {
        Vector3 local = transform.InverseTransformPoint(world);
        int best = 0; float bestD = float.MaxValue;
        for (int i = 0; i < points.Length; i++)
        {
            float d = (points[i] - local).sqrMagnitude;
            if (d < bestD) { bestD = d; best = i; }
        }
        return best;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        for (int i = 0; i < points.Length; i++) Gizmos.DrawLine(Point(i), Point(i + 1));
    }
}
