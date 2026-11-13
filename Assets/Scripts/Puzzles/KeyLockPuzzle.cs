using UnityEngine;

// Puzzle 2: Key exists only in real world. Lock/guard only in pixel world.
// Player picks up key in real world, switches to pixel world, uses key on lock.
public class KeyItem : MonoBehaviour, IInteractable
{
    public World pickupWorld = World.Real;
    public static bool HasKey { get; private set; }

    public static void ConsumeKey() { HasKey = false; }

    void Start() { HasKey = false; }

    public void Interact()
    {
        if (WorldSwitchManager.Instance.CurrentWorld != pickupWorld) return;
        HasKey = true;
        // Visual feedback handled by HUDManager listening to this event
        gameObject.SetActive(false);
        Debug.Log("[Key] Picked up");
    }
}

public class LockPuzzle : MonoBehaviour, IInteractable
{
    public World unlockWorld = World.Pixel;
    public GameObject lockedBarrier;
    public EnergyFragment fragmentToReveal;

    private bool _unlocked;

    public void Interact()
    {
        if (_unlocked) return;
        if (WorldSwitchManager.Instance.CurrentWorld != unlockWorld) return;
        if (!KeyItem.HasKey) return;

        _unlocked = true;
        KeyItem.ConsumeKey();
        if (lockedBarrier) lockedBarrier.SetActive(false);
        if (fragmentToReveal) fragmentToReveal.gameObject.SetActive(true);
        Debug.Log("[Lock] Unlocked");
    }
}
