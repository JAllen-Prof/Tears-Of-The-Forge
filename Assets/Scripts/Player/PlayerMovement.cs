using UnityEngine;
using UnityEngine.InputSystem;

/// Walks, sprints and jumps relative to where the camera is looking. Belts carry the player along.
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] InputActionAsset actions;
    [SerializeField] PlayerCamera playerCamera;
    [SerializeField] float walkSpeed = 5f;
    [SerializeField] float sprintSpeed = 8.5f;
    [SerializeField] float acceleration = 45f;
    [SerializeField] float turnSpeed = 720f;
    [SerializeField] float jumpHeight = 1.3f;
    [SerializeField] float gravity = -22f;
    [SerializeField] float respawnBelowY = -25f;

    // Slower landings, like stepping off a belt, make no sound.
    const float LandingSpeed = 5f;
    // Belts are lower than this. On top of an arch there is nothing to carry the player.
    const float MaxBeltHeight = 0.5f;
    const float BeltHalfWidth = 1f;

    CharacterController controller;
    InputAction move;
    InputAction sprint;
    InputAction jump;
    Vector3 spawnPoint;
    Vector3 horizontalVelocity;
    Vector3 carriedVelocity;
    PlacedItem belt;
    float verticalVelocity;
    InputMode inputMode = InputMode.On;
    int enabledFrame = -1;

    /// Walking speed, without the push of a belt.
    public float Speed => horizontalVelocity.magnitude;
    public bool IsGrounded => controller.isGrounded;

    /// When off, the player stops, but gravity keeps working.
    public InputMode InputMode
    {
        get => inputMode;
        set
        {
            if (value == InputMode.On && inputMode != InputMode.On) enabledFrame = Time.frameCount;
            inputMode = value;
        }
    }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        move = actions.FindAction("Player/Move", true);
        sprint = actions.FindAction("Player/Sprint", true);
        jump = actions.FindAction("Player/Jump", true);
        spawnPoint = transform.position;
        Physics.IgnoreLayerCollision(gameObject.layer, ItemColliders.OverhangLayer);
    }

    // Runs after the saved factory has been built.
    void Start() => Respawn();

    void OnEnable()
    {
        move.Enable();
        sprint.Enable();
        jump.Enable();
    }

    void OnDisable()
    {
        move.Disable();
        sprint.Disable();
        jump.Disable();
    }

    void Update()
    {
        Quaternion heading = Quaternion.Euler(0f, playerCamera.Yaw, 0f);
        Vector2 input = Vector2.ClampMagnitude(ReadMove(), 1f);
        Vector3 direction = heading * new Vector3(input.x, 0f, input.y);
        float speed = sprint.IsPressed() ? sprintSpeed : walkSpeed;
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, direction * speed, acceleration * Time.deltaTime);

        // In the air the player keeps the speed the belt gave.
        if (controller.isGrounded)
        {
            carriedVelocity = belt != null
                ? BeltMotion.OnBelt(carriedVelocity, belt.transform.forward, belt.Item.ConveyorSpeed.Value, Time.deltaTime)
                : BeltMotion.OnFloor(carriedVelocity, Time.deltaTime);
            // A small downward push keeps the controller reporting grounded.
            // The gamepad button that closes a menu is also jump, so skip the frame it closed on.
            bool jumping = inputMode != InputMode.Off && Time.frameCount > enabledFrame + 1 && jump.WasPressedThisFrame()
                && (inputMode == InputMode.On || jump.activeControl?.device is not Gamepad);
            if (verticalVelocity < -LandingSpeed) GameAudio.Play(Sound.Land);
            verticalVelocity = jumping ? Mathf.Sqrt(-2f * gravity * jumpHeight) : -2f;
            if (jumping) GameAudio.Play(Sound.Jump);
        }
        verticalVelocity += gravity * Time.deltaTime;
        belt = null; // Found again by OnControllerColliderHit during the move.
        controller.Move((horizontalVelocity + carriedVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);

        if (playerCamera.IsFirstPerson)
        {
            transform.rotation = heading;
        }
        else if (direction.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
        }

        if (transform.position.y < respawnBelowY) Respawn();
    }

    Vector2 ReadMove() => inputMode switch
    {
        InputMode.On => move.ReadValue<Vector2>(),
        InputMode.BesideMenu => GameControls.ReadMoveKeys(),
        _ => Vector2.zero,
    };

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.normal.y < 0.5f) return;
        var item = hit.collider.GetComponentInParent<PlacedItem>();
        if (item == null || item.Item.ConveyorSpeed == null) return;
        Vector3 local = item.transform.InverseTransformPoint(hit.point);
        if (local.y < MaxBeltHeight && Mathf.Abs(local.x) <= BeltHalfWidth) belt = item;
    }

    void Respawn()
    {
        // The controller overrides direct position changes while it is enabled.
        controller.enabled = false;
        transform.position = FindSpawnPosition();
        controller.enabled = true;
        horizontalVelocity = Vector3.zero;
        carriedVelocity = Vector3.zero;
        verticalVelocity = 0f;
    }

    /// Lands on top of anything built over the spawn point, instead of inside it.
    Vector3 FindSpawnPosition()
    {
        const float height = ForgeHall.ClearHeight;
        Physics.SyncTransforms();
        Vector3 position = spawnPoint;
        if (Physics.SphereCast(spawnPoint + Vector3.up * height, controller.radius, Vector3.down, out RaycastHit hit,
                height, Physics.DefaultRaycastLayers & ~(1 << ItemColliders.OverhangLayer), QueryTriggerInteraction.Ignore))
        {
            position.y = Mathf.Max(position.y, hit.point.y + controller.skinWidth);
        }
        return position;
    }
}
