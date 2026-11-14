using UnityEngine;

/// <summary>
/// Flickers the broken magenta letter of the arcade sign (and its little glow light).
/// intensity 0 = an occasional stutter, 1 = frantic (the arcade "calling" Kip in step 3).
/// </summary>
public class SignFlicker : MonoBehaviour
{
    public Renderer letter;
    public Light glow;
    public Color color = new Color(0.91f, 0.28f, 0.61f);
    [Range(0f, 1f)] public float intensity = 0.15f;
    public float brightness = 3f;

    private Material mat;
    private float timer;
    private bool on = true;

    void Start() { mat = letter.material; }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            on = !on;
            // Mostly ON with short dropouts; more and faster dropouts at higher intensity.
            timer = on ? Random.Range(Mathf.Lerp(1.2f, 0.08f, intensity), Mathf.Lerp(3f, 0.25f, intensity))
                       : Random.Range(0.04f, Mathf.Lerp(0.12f, 0.2f, intensity));
        }
        float k = on ? 1f : 0.08f;
        Color c = color * Mathf.Lerp(0.25f, brightness, k);   // HDR colour -> bloom glow when ON
        c.a = 1f;
        mat.SetColor("_BaseColor", c);
        if (glow != null) glow.intensity = 2.2f * k;
    }
}
