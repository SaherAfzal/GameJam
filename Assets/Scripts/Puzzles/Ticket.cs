using System.Collections;
using UnityEngine;

/// <summary>
/// A ticket in the pixel level. Bobs and glints; when 2D Kip touches it,
/// it pops up, sparkles and adds to the TicketCounter.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Ticket : MonoBehaviour
{
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float bobSpeed = 3f;

    private Vector3 start;
    private bool taken;
    private float phase;

    void Start()
    {
        start = transform.position;
        phase = start.x * 0.7f;   // neighbours bob out of step - looks livelier
    }

    void Update()
    {
        if (taken) return;
        float y = Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight;
        transform.position = start + new Vector3(0f, Mathf.Round(y * 16f) / 16f, 0f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken || other.GetComponent<PixelKipController>() == null) return;
        taken = true;
        GetComponent<Collider2D>().enabled = false;
        if (TicketCounter.Instance != null) TicketCounter.Instance.Add();
        if (Juice.Instance != null) Juice.Instance.Puff2D(transform.position, new Color(1f, 0.83f, 0.31f), 8);
        StartCoroutine(Collect());
    }

    IEnumerator Collect()
    {
        var sr = GetComponent<SpriteRenderer>();
        Vector3 from = transform.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
        {
            transform.position = from + Vector3.up * (1.2f * (1f - (1f - t) * (1f - t)));
            transform.localScale = Vector3.one * (1f + 0.6f * t);
            if (sr != null) sr.color = new Color(1f, 1f, 1f, 1f - t);
            yield return null;
        }
        Destroy(gameObject);
    }
}
