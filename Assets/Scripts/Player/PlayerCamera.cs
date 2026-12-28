using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// Orbits the player. Hold the look button (right mouse by default) and drag to look; the cursor always stays visible. Scroll to zoom; zooming all the way in becomes first person.
public class PlayerCamera : MonoBehaviour
{
    const float FirstPersonDistance = 0.6f;

    [SerializeField] InputActionAsset actions;
    [SerializeField] Transform target;
    [SerializeField] float eyeHeight = 1.6f;

    [Header("Look")]
    [SerializeField] float mouseSensitivity = 0.12f;
    [SerializeField] float stickSpeed = 160f;
    [SerializeField] float minPitch = -80f;
    [SerializeField] float maxPitch = 80f;

    [Header("Zoom")]
    [SerializeField] float distance = 6f;
    [SerializeField] float maxDistance = 14f;
    [SerializeField] float zoomStep = 1f;
    [SerializeField] float collisionRadius = 0.2f;

    InputAction look;
    InputAction lookHold;
    InputAction zoom;
    Renderer[] bodyRenderers;
    float pitch = 18f;
    bool bodyHidden;
    InputMode inputMode = InputMode.On;
    // Whether the look button went down beside the menus instead of on them.
    bool startedInWorld;

    public float Yaw { get; private set; }
    public bool IsFirstPerson => distance < FirstPersonDistance;

    /// How far the mouse has moved since the look button went down, in pixels.
    /// Lets a quick right-click mean something else than a drag.
    public float DragDistance { get; private set; }

    /// Tells whether the cursor is on a menu. Dragging from there never turns the camera.
    public Func<bool> IsPointerOverMenu { get; set; } = () => false;

    /// When off, looking and zooming stop.
    public InputMode InputMode
    {
        get => inputMode;
        set
        {
            inputMode = value;
            if (value != InputMode.Off) return;
            startedInWorld = false;
            SetDragging(false);
        }
    }

    void Awake()
    {
        look = actions.FindAction("Player/Look", true);
        lookHold = actions.FindAction("Player/LookHold", true);
        zoom = actions.FindAction("UI/ScrollWheel", true);
        bodyRenderers = target.GetComponentsInChildren<Renderer>();
        Yaw = target.eulerAngles.y;
    }

    void OnEnable()
    {
        look.Enable();
        lookHold.Enable();
        zoom.Enable();
        SetDragging(false);
    }

    void OnDisable()
    {
        // The scroll action is shared with the menus, so it stays enabled.
        look.Disable();
        lookHold.Disable();
        SetDragging(false);
    }

    void Update()
    {
        if (inputMode == InputMode.Off) return;
        // Kept on the frame of release, which is when a quick press counts as a click.
        if (lookHold.WasPressedThisFrame() || (!lookHold.IsPressed() && !lookHold.WasReleasedThisFrame()))
        {
            DragDistance = 0f;
        }
        if (lookHold.WasPressedThisFrame()) startedInWorld = inputMode == InputMode.On || !IsPointerOverMenu();
        bool dragging = lookHold.IsPressed() && (inputMode == InputMode.On || startedInWorld);
        SetDragging(dragging);

        bool fromPointer = look.activeControl?.device is Pointer;
        if (fromPointer ? dragging : inputMode == InputMode.On)
        {
            if (fromPointer) DragDistance += look.ReadValue<Vector2>().magnitude;

            // Mouse delta is already per frame; a stick is a rate, so it needs deltaTime.
            Vector2 turn = look.ReadValue<Vector2>() * (fromPointer ? mouseSensitivity : stickSpeed * Time.deltaTime);
            Yaw = Mathf.Repeat(Yaw + turn.x, 360f);
            pitch = Mathf.Clamp(pitch - turn.y, minPitch, maxPitch);
        }

        if (inputMode != InputMode.On) return;
        float scroll = zoom.ReadValue<Vector2>().y;
        if (scroll != 0f)
        {
            distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * zoomStep, 0f, maxDistance);
        }
    }

    void LateUpdate()
    {
        Quaternion rotation = Quaternion.Euler(pitch, Yaw, 0f);
        Vector3 eye = target.position + Vector3.up * eyeHeight;
        Vector3 back = rotation * Vector3.back;
        float actual = IsFirstPerson ? 0f : distance;

        // Pull in when something is between the player and the camera.
        if (actual > 0f && Physics.SphereCast(eye, collisionRadius, back, out RaycastHit hit, actual,
                Physics.DefaultRaycastLayers & ~(1 << ItemColliders.OverhangLayer), QueryTriggerInteraction.Ignore))
        {
            actual = hit.distance;
        }

        transform.SetPositionAndRotation(eye + back * actual, rotation);
        SetBodyHidden(actual < FirstPersonDistance);
    }

    /// Keeps the cursor inside the window during a drag. It is never locked, because that would hide it.
    static void SetDragging(bool dragging)
    {
        Cursor.lockState = dragging ? CursorLockMode.Confined : CursorLockMode.None;
        Cursor.visible = true;
    }

    void SetBodyHidden(bool hidden)
    {
        if (hidden == bodyHidden) return;
        bodyHidden = hidden;
        foreach (Renderer r in bodyRenderers)
        {
            r.shadowCastingMode = hidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }
    }
}
