using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Press Q during the opening cinematic to skip straight to the game (quick fade, then load).
/// Not active on the title screen itself.
/// </summary>
public class SkipHandler : MonoBehaviour
{
    public TitleScreen title;
    public AudioSource music;
    public string mainSceneName = "SampleScene";
    public float fadeSeconds = 0.5f;

    private bool skipping;

    void Update()
    {
        if (skipping || Keyboard.current == null) return;
        var flow = OpeningState.Flow;
        if (flow == OpeningFlow.Title || flow == OpeningFlow.Done) return;
        if (Keyboard.current.qKey.wasPressedThisFrame) StartCoroutine(Skip());
    }

    IEnumerator Skip()
    {
        skipping = true;
        OpeningState.Flow = OpeningFlow.Done;
        StartCoroutine(title.Fade(0f, 1f, fadeSeconds));
        float v = music != null ? music.volume : 0f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / fadeSeconds) { if (music) music.volume = v * (1f - t); yield return null; }
        OpeningState.Finished = true;
        SceneManager.LoadScene(mainSceneName);
    }
}
