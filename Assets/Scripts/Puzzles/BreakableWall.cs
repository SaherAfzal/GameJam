using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// The cracked wall in the Cliffs. When the rolling boulder hits it fast enough,
/// the wall AND the boulder smash into pixel chunks (big shake, freeze frame,
/// the real cabinet rattles too).
/// </summary>
[RequireComponent(typeof(Tilemap))]
public class BreakableWall : MonoBehaviour
{
    [SerializeField] private string breakerName = "Boulder";
    [SerializeField] private float minImpactSpeed = 1.5f;
    [SerializeField] private Sprite wallChunk;
    [SerializeField] private Sprite boulderChunk;
    [SerializeField] private Material spriteMaterial;
    [SerializeField] private int chunksPerTile = 3;

    private bool broken;

    /// <summary>True once the boulder has smashed through.</summary>
    public bool IsBroken => broken;

    void OnCollisionEnter2D(Collision2D hit)
    {
        if (broken || hit.gameObject.name != breakerName) return;
        if (hit.relativeVelocity.magnitude < minImpactSpeed) return;
        Smash(hit.gameObject);
    }

    /// <summary>Break the wall right now (used by the presenter shortcut F1).</summary>
    public void ForceBreak()
    {
        if (broken) return;
        GameObject boulder = GameObject.Find(breakerName);
        if (boulder != null) { Smash(boulder); return; }
        broken = true;
        GetComponent<TilemapRenderer>().enabled = false;
        foreach (var col in GetComponents<Collider2D>()) col.enabled = false;
    }

    void Smash(GameObject boulder)
    {
        broken = true;
        Tilemap map = GetComponent<Tilemap>();
        Vector3 center = boulder.transform.position;

        // Wall chunks from every tile.
        foreach (Vector3Int cell in map.cellBounds.allPositionsWithin)
        {
            if (!map.HasTile(cell)) continue;
            Vector3 p = map.GetCellCenterWorld(cell);
            for (int i = 0; i < chunksPerTile; i++)
                SpawnChunk(wallChunk, p, (Vector2)(p - center).normalized * Random.Range(4f, 8f) + Vector2.up * 4f);
        }
        // Boulder chunks.
        for (int i = 0; i < 6; i++)
            SpawnChunk(boulderChunk, center, Random.insideUnitCircle * 6f + Vector2.up * 5f);

        AudioManager.Play("smash");
        if (Juice.Instance != null)
            Juice.Instance.Feedback2D(Juice.Tier.Large, transform.position + Vector3.up, new Color(0.67f, 0.65f, 0.77f));

        Destroy(boulder);
        // Hide the wall (but keep this object alive so the chunk fade-outs can finish).
        GetComponent<TilemapRenderer>().enabled = false;
        foreach (var col in GetComponents<Collider2D>()) col.enabled = false;
    }

    void SpawnChunk(Sprite sprite, Vector3 pos, Vector2 velocity)
    {
        var go = new GameObject("Chunk");
        go.transform.position = pos + (Vector3)Random.insideUnitCircle * 0.3f;
        go.transform.localScale = Vector3.one * Random.Range(0.25f, 0.45f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite; sr.sortingOrder = 15;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        var rb = go.AddComponent<Rigidbody2D>();    // no collider: chunks fly through everything
        rb.gravityScale = 2.5f;
        rb.linearVelocity = velocity;
        rb.angularVelocity = Random.Range(-720f, 720f);
        StartCoroutine(FadeAndDie(sr));
    }

    IEnumerator FadeAndDie(SpriteRenderer sr)
    {
        yield return new WaitForSeconds(0.8f);
        for (float t = 0f; t < 1f && sr != null; t += Time.deltaTime / 0.4f)
        {
            sr.color = new Color(1f, 1f, 1f, 1f - t);
            yield return null;
        }
        if (sr != null) Destroy(sr.gameObject);
    }
}
