using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Step 3 - THE CALL (the emotional beat). Runs after WalkCinematic:
///  1. The sign flickers hard, the music glitches (pitch wobble + stutter), faint whispers slip in.
///  2. Kip stops and looks up at the arcade; the camera slowly pushes in on his face.
///  3. He pulls his headphones off -> THE MUSIC CUTS TO SILENCE. Hold.
///  4. The whispers become clear, the arcade door creaks open by itself.
/// Then hands over to the Pull (step 4) - until it exists, WalkCinematic.Finish() loads the game.
/// </summary>
public class CallCinematic : MonoBehaviour
{
    [Header("Kip")]
    public Transform kip, head, headphones;
    public float lookUpAngle = -14f;

    [Header("Arcade")]
    public SignFlicker sign;
    public Transform doorL, doorR;
    public float doorOpenAngle = 100f;
    public Light insideGlow;

    [Header("Cameras")]
    public CinemachineCamera faceCam, doorCam;
    public float pushInSeconds = 4f;
    public Vector3 faceStart = new Vector3(0.7f, 1.45f, 3.6f), faceEnd = new Vector3(0.35f, 1.4f, 2.3f);

    [Header("Audio")]
    public AudioSource music, whispers, sfx;
    public AudioClip faintWhispers, clearWhispers, doorCreak;
    public float glitchSeconds = 2.6f, silenceSeconds = 1f;

    [Header("Whisper lines (shown faintly on screen)")]
    public Text whisperText;
    public string[] faintLines = { "...hello?", "...anyone there?" };
    public string[] clearLines = { "...hello?", "...anyone there?", "...come in..." };

    [Header("Hand-off")]
    public WalkCinematic walk;
    public MonoBehaviour next;            // PullCinematic (step 4)

    private Vector3 phonesHome;
    private Quaternion phonesRot;

    void OnEnable()
    {
        OpeningState.Flow = OpeningFlow.Call;
        phonesHome = headphones.localPosition; phonesRot = headphones.localRotation;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        // 1. The arcade calls: sign goes frantic, faint whispers creep into the music.
        sign.intensity = 1f;
        whispers.clip = faintWhispers; whispers.volume = 0f; whispers.loop = true; whispers.Play();
        faceCam.Priority = 60;
        StartCoroutine(PushIn());
        StartCoroutine(Lines(faintLines, 0.35f, 1.2f));
        float pitch = music.pitch, vol = music.volume;
        for (float t = 0f; t < glitchSeconds; t += Time.deltaTime)
        {
            float k = t / glitchSeconds;
            music.pitch = pitch + Mathf.Sin(t * 9f) * 0.12f * k - 0.15f * k;              // wobble + sag
            music.volume = vol * (Mathf.Repeat(t * 6f, 1f) < 0.25f * k ? 0.05f : 1f);       // stutters, more and more
            whispers.volume = Mathf.Lerp(0f, 0.35f, k);
            head.localRotation = Quaternion.Euler(Mathf.Lerp(0f, lookUpAngle, Mathf.SmoothStep(0f, 1f, k)), 0f, 0f);
            yield return null;
        }

        // 2. Headphones off -> SILENCE.
        Vector3 off = phonesHome + new Vector3(0f, -0.4f, -0.04f);                      // down around his neck,
        Quaternion offRot = phonesRot * Quaternion.Euler(-80f, 0f, 0f);                  // band tipped back (DJ style)
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
        {
            float e = Mathf.SmoothStep(0f, 1f, t);
            headphones.localPosition = Vector3.Lerp(phonesHome, off, e);
            headphones.localRotation = Quaternion.Slerp(phonesRot, offRot, e);
            yield return null;
        }
        headphones.localPosition = off; headphones.localRotation = offRot;
        music.Stop(); whispers.Stop(); music.pitch = pitch; music.volume = vol;
        whisperText.text = "";
        yield return new WaitForSeconds(silenceSeconds);

        // 3. Clear whispers, the door creaks open by itself.
        whispers.clip = clearWhispers; whispers.loop = false; whispers.volume = 0.9f; whispers.Play();
        StartCoroutine(Lines(clearLines, 0.85f, 1.1f));
        yield return new WaitForSeconds(1.2f);
        Vector3 door = (doorL.position + doorR.position) / 2f + Vector3.up * 1.4f;
        doorCam.transform.position = kip.position + new Vector3(-1.1f, 1.6f, -3.2f);    // over Kip's shoulder
        doorCam.transform.rotation = Quaternion.LookRotation(door - doorCam.transform.position);
        doorCam.Priority = 70;
        sfx.PlayOneShot(doorCreak, 0.9f);
        Quaternion lHome = doorL.localRotation, rHome = doorR.localRotation;
        float glow = insideGlow.intensity;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 2f)
        {
            float e = 1f - Mathf.Pow(1f - t, 3f);                                            // ease out
            doorL.localRotation = lHome * Quaternion.Euler(0f, -doorOpenAngle * e, 0f);
            doorR.localRotation = rHome * Quaternion.Euler(0f, doorOpenAngle * e, 0f);
            insideGlow.intensity = Mathf.Lerp(glow, glow * 3f, e);
            yield return null;
        }
        yield return new WaitForSeconds(1.2f);

        if (next != null) next.enabled = true;
        else yield return walk.Finish();
    }

    IEnumerator PushIn()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / pushInSeconds)
        {
            Vector3 p = kip.position + Vector3.Lerp(faceStart, faceEnd, Mathf.SmoothStep(0f, 1f, t));
            faceCam.transform.position = p;
            faceCam.transform.rotation = Quaternion.LookRotation(kip.position + Vector3.up * 1.25f - p);
            yield return null;
        }
    }

    /// <summary>Shows whisper lines one after another, softly fading in and out.</summary>
    IEnumerator Lines(string[] lines, float alpha, float each)
    {
        foreach (var line in lines)
        {
            whisperText.text = line;
            for (float t = 0f; t < 1f; t += Time.deltaTime / each)
            {
                if (whisperText.text != line) yield break;                                   // interrupted (silence)
                Color c = whisperText.color; c.a = alpha * Mathf.Sin(t * Mathf.PI); whisperText.color = c;
                yield return null;
            }
        }
        whisperText.text = "";
    }
}
