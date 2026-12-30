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
    // Where the cursor was when the drag began, while the settings keep it there.
    Vector2? heldCursor;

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
        if (inputMode == InputMode.Off)
        {
            DragDistance = 0f;
            return;
        }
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
            Vector2 turn = look.ReadValue<Vector2>() * (fromPointer ? mouseSensitivity * GameSettings.MouseSensitivityScale : stickSpeed * Time.deltaTime);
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
        Pose pose = GetPose();
        transform.SetPositionAndRotation(pose.position, pose.rotation);
        SetBodyHidden(Vector3.Distance(pose.position, target.position + Vector3.up * eyeHeight) < FirstPersonDistance);
    }

    /// Where the camera belongs now. Also used by the intro, which ends there.
    public Pose GetPose()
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

        return new Pose(eye + back * actual, rotation);
    }

    /// Keeps the cursor inside the window during a drag. It is never locked, because that would hide it.
    void SetDragging(bool dragging)
    {
        Cursor.lockState = dragging ? CursorLockMode.Confined : CursorLockMode.None;
        Cursor.visible = true;
        HoldCursor(dragging && GameSettings.HoldCursor.Value == 1);
    }

    /// Puts the cursor back every frame. Turning reads how far the mouse itself moves, so it goes on as usual.
    void HoldCursor(bool hold)
    {
        Mouse mouse = Mouse.current;
        if (!hold || mouse == null)
        {
            heldCursor = null;
            return;
        }
        Vector2 position = mouse.position.ReadValue();
        heldCursor ??= position;
        if ((position - heldCursor.Value).sqrMagnitude > 0.25f) mouse.WarpCursorPosition(heldCursor.Value);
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
