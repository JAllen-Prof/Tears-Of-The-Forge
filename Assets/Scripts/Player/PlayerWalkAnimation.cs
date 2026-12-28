using UnityEngine;

/// Swings the automaton's rigid limbs to match its speed.
public class PlayerWalkAnimation : MonoBehaviour
{
    [SerializeField] PlayerMovement movement;
    [SerializeField] Transform armL;
    [SerializeField] Transform armR;
    [SerializeField] Transform legL;
    [SerializeField] Transform legR;
    [SerializeField] float strideLength = 2.4f;
    [SerializeField] float maxSwing = 38f;
    [SerializeField] float bobHeight = 0.04f;

    const float FootstepSpeed = 1f;

    float phase;
    float blend;
    int lastStep;
    Vector3 restPosition;

    void Awake() => restPosition = transform.localPosition;

    void Update()
    {
        float target = movement.IsGrounded ? Mathf.Clamp01(movement.Speed / 5f) : 0.35f;
        blend = Mathf.MoveTowards(blend, target, 6f * Time.deltaTime);
        phase = Mathf.Repeat(phase + movement.Speed / strideLength * Mathf.PI * 2f * Time.deltaTime, Mathf.PI * 2f);

        // A foot lands each time the legs are furthest apart.
        int step = Mathf.FloorToInt(phase / Mathf.PI + 0.5f);
        if (step != lastStep && step != 0 && movement.IsGrounded && movement.Speed > FootstepSpeed) GameAudio.Play(Sound.Footstep);
        lastStep = step;

        float swing = Mathf.Sin(phase) * maxSwing * blend;
        legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
        legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
        armL.localRotation = Quaternion.Euler(-swing * 0.8f, 0f, 0f);
        armR.localRotation = Quaternion.Euler(swing * 0.8f, 0f, 0f);
        transform.localPosition = restPosition + Vector3.up * (Mathf.Abs(Mathf.Cos(phase)) * bobHeight * blend);
    }
}
