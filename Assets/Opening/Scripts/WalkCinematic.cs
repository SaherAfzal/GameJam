using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The opening cinematic after START. Step 2 = THE WALK:
/// Kip (a copy of the 3D Kip prefab + big headphones) walks home along the sidewalk, music loud,
/// first filmed from behind, then from the side as the camera tracks him toward the arcade.
/// Later steps (Call, Pull) continue from here; until then it fades and loads the main scene.
/// KipLook on the prefab copy animates the walk by itself from his movement.
/// </summary>
public class WalkCinematic : MonoBehaviour
{
    [Header("Kip")]
    public Transform kip;
    public float walkSpeed = 1.7f;
    public float startZ = 20f, callZ = 39f;     // where he starts, where the arcade "calls" him
    public float sidewalkX = 1f, groundY = 0.18f;

    [Header("Cameras (Cinemachine)")]
    public CinemachineCamera followCam;         // behind Kip
    public CinemachineCamera sideCam;           // tracks from the road side
    public float followSeconds = 4.5f;
    public Vector3 followOffset = new Vector3(-0.7f, 1.9f, -3.6f);
    public Vector3 sideOffset = new Vector3(-3.4f, 1.3f, 1.6f);

    [Header("UI / audio / hand-off")]
    public CanvasGroup skipHint;
    public float skipHintAlpha = 0.4f;
    public AudioSource music;
    public TitleScreen title;
    public string mainSceneName = "SampleScene";
    public MonoBehaviour call;                  // CallCinematic (step 3)

    private float t;

    void OnEnable()
    {
        OpeningState.Flow = OpeningFlow.Walk;
        kip.gameObject.SetActive(true);
        kip.SetPositionAndRotation(new Vector3(sidewalkX, groundY, startZ), Quaternion.identity);
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        followCam.Priority = 30;                      // brain blends from the title camera
        StartCoroutine(FadeHint(skipHintAlpha));
        while (kip.position.z < callZ)
        {
            t += Time.deltaTime;
            kip.position += Vector3.forward * walkSpeed * Time.deltaTime;
            if (t > followSeconds && sideCam.Priority < 40) sideCam.Priority = 40;   // cut to side-tracking
            yield return null;
        }
        StartCoroutine(FadeHint(skipHintAlpha * 0.6f));
        if (call != null) { call.enabled = true; yield break; }   // step 3 takes over
        yield return Finish();
    }

    void LateUpdate()
    {
        if (kip == null || !kip.gameObject.activeInHierarchy) return;
        Vector3 head = kip.position + Vector3.up * 1.25f;
        followCam.transform.position = kip.position + followOffset;
        followCam.transform.rotation = Quaternion.LookRotation(head + Vector3.forward * 3f - followCam.transform.position);
        sideCam.transform.position = kip.position + sideOffset;
        sideCam.transform.rotation = Quaternion.LookRotation(head + Vector3.forward * 0.6f - sideCam.transform.position);
    }

    IEnumerator FadeHint(float to)
    {
        float from = skipHint.alpha;
        for (float k = 0f; k < 1f; k += Time.deltaTime / 0.6f) { skipHint.alpha = Mathf.Lerp(from, to, k); yield return null; }
        skipHint.alpha = to;
    }

    /// <summary>End of the opening (for now): fade out and start the real game.</summary>
    public IEnumerator Finish()
    {
        skipHint.alpha = 0f;
        float v = music != null ? music.volume : 0f;
        IEnumerator fade = title.Fade(0f, 1f, 1f);
        while (fade.MoveNext()) { if (music) music.volume = Mathf.MoveTowards(music.volume, 0f, v * Time.deltaTime); yield return fade.Current; }
        OpeningState.Finished = true;
        OpeningState.Flow = OpeningFlow.Done;
        SceneManager.LoadScene(mainSceneName);
    }
}
