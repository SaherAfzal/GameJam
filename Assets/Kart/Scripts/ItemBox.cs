using UnityEngine;

/// <summary>
/// Spinning "?" box. Drive through it to get one TURBO token (press E to use = speed boost).
/// It vanishes for a few seconds, then pops back.
/// </summary>
public class ItemBox : MonoBehaviour
{
    public Transform visual;
    public float respawnSeconds = 4f;

    private Collider trigger;
    private float hiddenTimer;

    void Awake() => trigger = GetComponent<Collider>();

    void Update()
    {
        if (KartFreeze.Frozen) return;
        visual.Rotate(20f * Time.deltaTime, 90f * Time.deltaTime, 0f, Space.Self);
        visual.localPosition = Vector3.up * (0.9f + Mathf.Sin(Time.time * 3f) * 0.15f);
        if (hiddenTimer > 0f)
        {
            hiddenTimer -= Time.deltaTime;
            float s = hiddenTimer > 0f ? 0f : 1f;
            visual.localScale = Vector3.one * s;
            trigger.enabled = hiddenTimer <= 0f;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        var kart = other.GetComponentInParent<KartController>();
        if (kart == null || kart.hasItem) return;
        kart.hasItem = true;
        hiddenTimer = respawnSeconds;
        visual.localScale = Vector3.zero;
        trigger.enabled = false;
        if (kart.isPlayer) AudioManager.Play("gem");
    }
}
