using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Step 4 - ENTER (one continuous shot, Kip walks in on his own):
///  1. Kip walks up to the open door, the camera following behind him.
///  2. On the threshold the world dims; he looks left, then right, into the dark.
///  3. Deep inside, one cabinet's screen pulses like a heartbeat - "...over here...".
///  4. He walks in; the dead cabinets flicker awake for a moment as he passes them.
///  5. His headphones slip off his neck and clack to the floor (he doesn't notice).
///     The ceiling lamps flicker on one by one - the arcade wakes up - "...welcome, hero...".
///  6. Soft fade -> the main game (where the cabinets pull him into their worlds).
/// </summary>
public class PullCinematic : MonoBehaviour
{
    [Header("Kip")]
    public Transform kip, head, headphones, hat;
    public Transform doorway, interiorStop;
    public float walkSpeed = 2f, insideSpeed = 1.5f;

    [Header("Inside the arcade")]
    public Renderer screen;                 // the one live cabinet screen (Unlit, HDR colour)
    public Light screenLight;
    public Renderer[] deadScreens;          // flicker awake as Kip passes
    public Light[] lamps;                   // ceiling lamps, off until the arcade wakes up
    public Renderer[] lampBulbs;
    public Material bulbOn;
    public Color screenColor = new Color(0.12f, 0.65f, 0.63f);
    public Text whisperText;
    public string insideLine = "...over here...";
    public string welcomeLine = "...welcome, hero...";

    [Header("Camera / post")]
    public CinemachineCamera entryCam, pullCam;
    public Vector3 entryOffset = new Vector3(-0.7f, 1.7f, -3f);

    [Header("Audio / hand-off")]
    public AudioSource sfx;
    public AudioClip clack, heartbeat, lampOn;
    public Image fade;
    public string mainSceneName = "SampleScene";

    private bool follow;
    private Material screenMat;

    void OnEnable() { OpeningState.Flow = OpeningFlow.Pull; screenMat = screen.material; StartCoroutine(Run()); }

    void LateUpdate()
    {
        if (!follow) return;                                                             // camera glued behind Kip
        Vector3 p = kip.position + entryOffset;
        entryCam.transform.position = Vector3.Lerp(entryCam.transform.position, p, 1f - Mathf.Exp(-4f * Time.deltaTime));
        entryCam.transform.rotation = Quaternion.LookRotation(kip.position + Vector3.up * 1.2f + Vector3.forward * 3f - entryCam.transform.position);
    }

    IEnumerator Run()
    {
        // 1. Up to the doorway.
        entryCam.transform.position = kip.position + entryOffset; follow = true; entryCam.Priority = 95;
        yield return WalkTo(doorway.position, walkSpeed);

        // 2. Threshold: the light fades around him, he peers left and right into the dark.
        StartCoroutine(DimTheWorld(1.6f));
        yield return new WaitForSeconds(0.5f);
        yield return Look(35f, 0.6f); yield return new WaitForSeconds(0.25f);
        yield return Look(-35f, 0.8f); yield return new WaitForSeconds(0.25f);

        // 3. The live screen pulses twice, a whisper calls.
        StartCoroutine(Line(insideLine, 2.2f));
        for (int i = 0; i < 2; i++)
        {
            if (heartbeat) sfx.PlayOneShot(heartbeat, 0.8f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f) { SetScreen(1f + 2.5f * Mathf.Sin(t * Mathf.PI)); yield return null; }
        }
        yield return Look(0f, 0.4f);

        // 4. Walk in; dead cabinets flicker awake as he passes.
        StartCoroutine(WakeDeadScreens());
        yield return WalkTo(interiorStop.position, insideSpeed);
        follow = false;
        pullCam.Priority = 99;
        yield return new WaitForSeconds(0.5f);

        // 5. His headphones slip off and clack to the floor; the arcade wakes up around him.
        headphones.SetParent(null, true);
        var col = headphones.gameObject.AddComponent<BoxCollider>(); col.size = new Vector3(0.8f, 0.3f, 0.4f);
        var rb = headphones.gameObject.AddComponent<Rigidbody>(); rb.mass = 0.3f;
        rb.AddTorque(new Vector3(2f, 0f, 1.5f), ForceMode.VelocityChange);
        StartCoroutine(After(0.45f, () => sfx.PlayOneShot(clack)));
        yield return new WaitForSeconds(0.9f);
        for (int i = 0; i < lamps.Length; i++)
        {
            StartCoroutine(LampOn(i));
            yield return new WaitForSeconds(0.45f);
        }
        foreach (var r in deadScreens) StartCoroutine(Flicker(r));
        StartCoroutine(Brighten(1.2f));
        StartCoroutine(Line(welcomeLine, 2.4f));
        yield return Look(30f, 0.7f); yield return Look(-25f, 0.9f); yield return Look(0f, 0.5f);
        yield return new WaitForSeconds(0.8f);

        // 6. Into the game.
        yield return Fade(new Color(0.05f, 0.02f, 0.08f, 0f), new Color(0.05f, 0.02f, 0.08f, 1f), 1.1f);
        OpeningState.Finished = true; OpeningState.EndedWithFlash = false; OpeningState.Flow = OpeningFlow.Done;
        SceneManager.LoadScene(mainSceneName);
    }

    /// <summary>With the lamps on, the gloom lifts: less fog, a little more ambient light.</summary>
    IEnumerator Brighten(float seconds)
    {
        float d0 = RenderSettings.fogDensity; Color s0 = RenderSettings.ambientSkyColor, e0 = RenderSettings.ambientEquatorColor;
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
        {
            RenderSettings.fogDensity = Mathf.Lerp(d0, 0.015f, t);
            RenderSettings.ambientSkyColor = Color.Lerp(s0, new Color(0.55f, 0.42f, 0.66f), t);
            RenderSettings.ambientEquatorColor = Color.Lerp(e0, new Color(0.5f, 0.32f, 0.5f), t);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.03f, 0.02f, 0.05f), new Color(0.2f, 0.13f, 0.24f), t);
            yield return null;
        }
    }

    IEnumerator LampOn(int i)
    {
        if (lampOn) sfx.PlayOneShot(lampOn, 0.7f);
        Material off = lampBulbs[i].sharedMaterial;
        for (int k = 0; k < 5; k++)                                                      // buzz-flicker, then stay on
        {
            bool on = k % 2 == 0;
            lamps[i].enabled = on; lampBulbs[i].sharedMaterial = on ? bulbOn : off;
            yield return new WaitForSeconds(Random.Range(0.04f, 0.1f));
        }
        lamps[i].enabled = true; lampBulbs[i].sharedMaterial = bulbOn;
    }

    // ------------------------------------------------------------------ beats

    IEnumerator WalkTo(Vector3 target, float speed)
    {
        target.y = kip.position.y;
        while ((kip.position - target).sqrMagnitude > 0.0025f)
        {
            kip.position = Vector3.MoveTowards(kip.position, target, speed * Time.deltaTime);
            yield return null;
        }
    }

    IEnumerator Look(float yaw, float seconds)
    {
        Quaternion a = head.localRotation, b = Quaternion.Euler(-6f, yaw, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { head.localRotation = Quaternion.Slerp(a, b, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
        head.localRotation = b;
    }

    /// <summary>Stepping out of the dusk into the dark arcade: ambient light and fog close in.</summary>
    IEnumerator DimTheWorld(float seconds)
    {
        Color s0 = RenderSettings.ambientSkyColor, e0 = RenderSettings.ambientEquatorColor, g0 = RenderSettings.ambientGroundColor, f0 = RenderSettings.fogColor;
        float d0 = RenderSettings.fogDensity;
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
        {
            RenderSettings.ambientSkyColor = Color.Lerp(s0, new Color(0.1f, 0.07f, 0.18f), t);
            RenderSettings.ambientEquatorColor = Color.Lerp(e0, new Color(0.09f, 0.05f, 0.13f), t);
            RenderSettings.ambientGroundColor = Color.Lerp(g0, new Color(0.03f, 0.02f, 0.05f), t);
            RenderSettings.fogColor = Color.Lerp(f0, new Color(0.04f, 0.02f, 0.07f), t);
            RenderSettings.fogDensity = Mathf.Lerp(d0, 0.045f, t);
            yield return null;
        }
    }

    IEnumerator WakeDeadScreens()
    {
        var done = new bool[deadScreens.Length];
        while (true)
        {
            bool all = true;
            for (int i = 0; i < deadScreens.Length; i++)
            {
                if (done[i]) continue; all = false;
                if (Vector3.Distance(kip.position, deadScreens[i].transform.position) < 3.2f) { done[i] = true; StartCoroutine(Flicker(deadScreens[i])); }
            }
            if (all || OpeningState.Flow == OpeningFlow.Done) yield break;
            yield return null;
        }
    }

    IEnumerator Flicker(Renderer r)
    {
        var m = r.material; m.EnableKeyword("_EMISSION");
        Color c = Random.value < 0.5f ? new Color(0.91f, 0.28f, 0.61f) : new Color(0.12f, 0.65f, 0.63f);
        for (int i = 0; i < 6; i++)
        {
            m.SetColor("_EmissionColor", (i % 2 == 0 ? c * Random.Range(0.8f, 1.6f) : Color.black));
            yield return new WaitForSeconds(Random.Range(0.04f, 0.12f));
        }
        m.SetColor("_EmissionColor", c * 0.15f);                                       // stays faintly awake
    }

    void SetScreen(float k) => screenMat.SetColor("_BaseColor", screenColor * 1.5f * k);

    IEnumerator Line(string text, float seconds)
    {
        whisperText.text = text;
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { Color c = whisperText.color; c.a = 0.85f * Mathf.Sin(t * Mathf.PI); whisperText.color = c; yield return null; }
        whisperText.text = "";
    }

    IEnumerator After(float s, System.Action a) { yield return new WaitForSeconds(s); a(); }

    IEnumerator Fade(Color from, Color to, float s)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / s) { fade.color = Color.Lerp(from, to, t); yield return null; }
        fade.color = to;
    }
}
