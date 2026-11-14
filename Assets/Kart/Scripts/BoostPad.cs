using UnityEngine;

/// <summary>Drive over it for a speed boost. Needs a trigger collider. The arrows scroll forward.</summary>
public class BoostPad : MonoBehaviour
{
    public float boostSeconds = 0.8f;
    public Renderer arrows;
    public float scrollSpeed = 2f;

    void Update()
    {
        if (arrows != null) arrows.material.mainTextureOffset = new Vector2(0f, -Time.time * scrollSpeed);
    }

    void OnTriggerEnter(Collider other)
    {
        var kart = other.GetComponentInParent<KartController>();
        if (kart == null) return;
        kart.Boost(boostSeconds);
        if (kart.isPlayer) { AudioManager.Play("whoosh", 0.8f); KartCamera.Shake(0.2f); }
    }
}
