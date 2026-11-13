using UnityEngine;

// Puzzle 1: A bridge platform that only exists in the pixel world.
// Drop the bridge GameObject into pixelWorldOnly on WorldSwitchManager.
// This script adds a visual hint in the real world (a floating ghost/outline).
public class BridgePuzzle : MonoBehaviour
{
    [Tooltip("Ghost/outline object shown in real world to hint the bridge exists")]
    public GameObject realWorldHint;

    void OnEnable()
    {
        WorldSwitchManager.Instance.OnWorldChanged += HandleWorldChanged;
        HandleWorldChanged(WorldSwitchManager.Instance.CurrentWorld);
    }

    void OnDisable()
    {
        if (WorldSwitchManager.Instance)
            WorldSwitchManager.Instance.OnWorldChanged -= HandleWorldChanged;
    }

    void HandleWorldChanged(World world)
    {
        if (realWorldHint)
            realWorldHint.SetActive(world == World.Real);
    }
}
