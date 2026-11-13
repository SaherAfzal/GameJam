using System.Collections;
using UnityEngine;

public class EnergyFragment : MonoBehaviour
{
    [Header("Settings")]
    public World requiredWorld = World.Real;
    public float bobHeight = 0.3f;
    public float bobSpeed = 2f;
    public float rotateSpeed = 90f;

    private Vector3 _startPos;
    private bool _collected;

    void Start()
    {
        _startPos = transform.position;
    }

    void Update()
    {
        if (_collected) return;
        float y = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        transform.position = _startPos + Vector3.up * y;
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (_collected) return;
        if (!other.CompareTag("Player")) return;
        if (WorldSwitchManager.Instance.CurrentWorld != requiredWorld) return;

        _collected = true;
        GameManager.Instance.CollectFragment();
        StartCoroutine(CollectAnim());
    }

    IEnumerator CollectAnim()
    {
        float t = 0f;
        Vector3 start = transform.localScale;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(start, Vector3.zero, t / 0.3f);
            transform.position += Vector3.up * 2f * Time.deltaTime;
            yield return null;
        }
        Destroy(gameObject);
    }
}
