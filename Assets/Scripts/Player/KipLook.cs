using UnityEngine;

/// <summary>
/// Makes 3D Kip feel alive without an animation file:
/// arms and legs swing while walking, the body bobs, the big hat wobbles,
/// and Kip gently "breathes" when standing still.
/// Put it on Kip's visual root and drag in the body parts.
/// </summary>
public class KipLook : MonoBehaviour
{
    [Header("Body parts (pivots)")]
    [SerializeField] private Transform body;
    [SerializeField] private Transform hat;
    [SerializeField] private Transform leftArm;
    [SerializeField] private Transform rightArm;
    [SerializeField] private Transform leftLeg;
    [SerializeField] private Transform rightLeg;

    [Header("Feel")]
    [SerializeField] private float fullSpeed = 4f;      // speed (m/s) that counts as "running"
    [SerializeField] private float stepRate = 11f;
    [SerializeField] private float limbSwing = 40f;     // degrees
    [SerializeField] private float bobHeight = 0.06f;
    [SerializeField] private float hatWobble = 8f;      // degrees
    [SerializeField] private float breatheAmount = 0.015f;

    private Vector3 lastPosition;
    private float stepPhase;
    private Vector3 bodyStartPos;
    private Quaternion hatStart, lArmStart, rArmStart, lLegStart, rLegStart;

    void Start()
    {
        lastPosition = transform.position;
        bodyStartPos = body.localPosition;
        hatStart = hat.localRotation;
        lArmStart = leftArm.localRotation;
        rArmStart = rightArm.localRotation;
        lLegStart = leftLeg.localRotation;
        rLegStart = rightLeg.localRotation;
    }

    void LateUpdate()
    {
        // How fast is Kip moving across the floor?
        Vector3 delta = transform.position - lastPosition;
        delta.y = 0f;
        lastPosition = transform.position;
        float speed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;
        float run = Mathf.Clamp01(speed / fullSpeed);   // 0 = standing, 1 = running

        stepPhase += Time.deltaTime * stepRate * run;
        float swing = Mathf.Sin(stepPhase) * limbSwing * run;

        // Arms and legs swing opposite to each other.
        leftArm.localRotation  = lArmStart * Quaternion.Euler(-swing, 0f, 0f);
        rightArm.localRotation = rArmStart * Quaternion.Euler( swing, 0f, 0f);
        leftLeg.localRotation  = lLegStart * Quaternion.Euler( swing, 0f, 0f);
        rightLeg.localRotation = rLegStart * Quaternion.Euler(-swing, 0f, 0f);

        // Bounce on every step + slow breathing when idle.
        float bob = Mathf.Abs(Mathf.Sin(stepPhase)) * bobHeight * run;
        float breathe = Mathf.Sin(Time.time * 2.2f) * breatheAmount * (1f - run);
        body.localPosition = bodyStartPos + Vector3.up * (bob + breathe);

        // Floppy hat.
        float wobble = Mathf.Sin(stepPhase * 0.5f + 0.6f) * hatWobble * run
                     + Mathf.Sin(Time.time * 1.7f) * 2f * (1f - run);
        hat.localRotation = hatStart * Quaternion.Euler(wobble * 0.4f, 0f, wobble);
    }
}
