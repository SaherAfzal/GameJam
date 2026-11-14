using UnityEngine;

/// <summary>
/// One bool that freezes the whole kart world while the player is popped out of TURBO TOKEN.
/// Karts listen to Changed and make their Rigidbodies kinematic (velocity is kept and restored).
/// Time.timeScale is NOT touched, because the rest of POP OUT! uses it.
/// </summary>
public class KartFreeze : MonoBehaviour
{
    public static bool Frozen { get; private set; }
    public static event System.Action<bool> Changed;

    [Tooltip("Read-only: shows the current state in the Inspector.")]
    public bool frozenNow;

    public static void Set(bool frozen)
    {
        if (Frozen == frozen) return;
        Frozen = frozen;
        Changed?.Invoke(frozen);
    }

    void Update() => frozenNow = Frozen;
    void OnDestroy() { Frozen = false; Changed = null; }
}
