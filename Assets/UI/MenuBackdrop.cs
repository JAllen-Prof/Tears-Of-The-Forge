using UnityEngine;

/// The living picture behind the main menu: the camera drifts, the automaton looks around and the belts run.
public class MenuBackdrop : MonoBehaviour
{
    [SerializeField] Transform view;
    [Tooltip("How far the camera drifts, in metres.")]
    [SerializeField] Vector3 drift = new(0.35f, 0.12f, 0.2f);
    [Tooltip("A point that stays in the middle of the drift.")]
    [SerializeField] Vector3 lookAt;
    [SerializeField] Transform head;
    [SerializeField] Transform body;
    [Tooltip("Models of belts, which run at this speed.")]
    [SerializeField] GameObject[] belts;
    [SerializeField] float beltSpeed = 2f;

    Vector3 viewRest, bodyRest;
    Quaternion turnRest, headRest;

    void Awake()
    {
        view.GetPositionAndRotation(out viewRest, out turnRest);
        headRest = head.localRotation;
        bodyRest = body.localPosition;
        foreach (GameObject belt in belts) BeltSurface.Apply(belt, beltSpeed);
    }

    void Update()
    {
        BeltSurface.Run(Time.deltaTime);
        float time = Time.time;
        Vector3 offset = view.rotation * new Vector3(Mathf.Sin(time * 0.17f) * drift.x, Mathf.Sin(time * 0.23f) * drift.y, Mathf.Sin(time * 0.11f) * drift.z);
        // Turns a little against the drift, so the forge stays in place and the near things move.
        Quaternion before = Quaternion.LookRotation(lookAt - viewRest), after = Quaternion.LookRotation(lookAt - viewRest - offset);
        view.SetPositionAndRotation(viewRest + offset, after * Quaternion.Inverse(before) * turnRest);
        // Looks somewhere else every few seconds, with a firm stop.
        float step = Mathf.Floor(time / 3.5f), into = Mathf.SmoothStep(0f, 1f, (time / 3.5f - step) * 5f);
        head.localRotation = headRest * Quaternion.Euler(0f, Mathf.Lerp(LookAngle(step - 1f), LookAngle(step), into), 0f);
        body.localPosition = bodyRest + Vector3.up * (Mathf.Sin(time * 1.6f) * 0.008f);
    }

    static float LookAngle(float step) => (Mathf.PerlinNoise(step * 3.71f, 0.5f) - 0.5f) * 90f;
}
