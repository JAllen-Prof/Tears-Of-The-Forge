using UnityEngine;
using UnityEngine.InputSystem;

/// Walks, sprints and jumps relative to where the camera is looking. Belts carry the player along,
/// and mobility items throw them around or change them for good.
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] InputActionAsset actions;
    [SerializeField] PlayerCamera playerCamera;
    [SerializeField] Factory factory;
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
    // Feet higher than this above a mobility item don't stand on it.
    const float MaxGadgetHeight = 0.8f;
    // The part of a mobility item, from its middle, that the player must stand on.
    const float GadgetReach = 0.75f;
    // How quickly the player slows down after a boost: more slowly than after a belt. Higher is shorter.
    const float SlideGrip = 2.2f;
    const float SlideEnd = 5f;
    // The same in the air, but not after a slingshot, which must reach as far as it says.
    const float AirGrip = 1.5f;
    // Added when the player walks straight against it.
    const float BrakeGrip = 5f;
    const float UpdraftSpeed = 9f;
    const float UpdraftPush = 70f;
    // On the ground the player is pushed down a little every frame, so a slow start would never lift off.
    const float UpdraftStart = 3f;
    const float BlinkHeight = 0.6f;

    CharacterController controller;
    InputAction move;
    InputAction sprint;
    InputAction jump;
    Vector3 spawnPoint;
    Vector3 horizontalVelocity;
    Vector3 carriedVelocity;
    PlacedItem belt;
    // The mobility item that was used last, until the player leaves its cells.
    PlacedItem usedGadget;
    bool isSliding;
    bool isThrown;
    float verticalVelocity;
    InputMode inputMode = InputMode.On;
    int enabledFrame = -1;

    /// Walking speed, without the push of a belt.
    public float Speed => horizontalVelocity.magnitude;
    public bool IsGrounded => controller.isGrounded;

    /// A short text for the player, when something changed them.
    public event System.Action<string> Noticed;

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
        float infused = PlayerData.SpeedFactor;
        float speed = (sprint.IsPressed() ? sprintSpeed : walkSpeed) * infused;
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, direction * speed, acceleration * infused * Time.deltaTime);

        if (belt == null)
        {
            float against = Mathf.Max(0f, -Vector3.Dot(direction, carriedVelocity.normalized));
            float air = controller.isGrounded || isThrown ? 0f : AirGrip;
            carriedVelocity *= Mathf.Exp(-(against * BrakeGrip + air) * Time.deltaTime);
        }
        if (controller.isGrounded)
        {
            isThrown = false;
            if (belt != null || carriedVelocity.sqrMagnitude < SlideEnd * SlideEnd) isSliding = false;
            if (belt != null) carriedVelocity = BeltMotion.OnBelt(carriedVelocity, belt.transform.forward, belt.Item.ConveyorSpeed.Value, Time.deltaTime);
            else if (isSliding) carriedVelocity *= Mathf.Exp(-SlideGrip * Time.deltaTime);
            else carriedVelocity = BeltMotion.OnFloor(carriedVelocity, Time.deltaTime);
            // A small downward push keeps the controller reporting grounded.
            // The gamepad button that closes a menu is also jump, so skip the frame it closed on.
            bool jumping = inputMode != InputMode.Off && Time.frameCount > enabledFrame + 1 && jump.WasPressedThisFrame()
                && (inputMode == InputMode.On || jump.activeControl?.device is not Gamepad);
            if (verticalVelocity < -LandingSpeed) GameAudio.Play(Sound.Land);
            verticalVelocity = jumping ? GetJumpSpeed(jumpHeight * PlayerData.JumpFactor) : -2f;
            if (jumping) GameAudio.Play(Sound.Jump);
        }
        verticalVelocity += gravity * Time.deltaTime;
        UseGadget();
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

    float GetJumpSpeed(float height) => Mathf.Sqrt(-2f * gravity * height);

    /// Mobility items: some work every time the player lands on them, others once per visit.
    void UseGadget()
    {
        PlacedItem gadget = factory.GetItemAt(transform.position);
        if (gadget == null || gadget.Item.MobilityKind is not MobilityKind kind)
        {
            usedGadget = null;
            return;
        }
        Vector3 feet = gadget.transform.InverseTransformPoint(transform.position);
        Vector2 reach = (Vector2)gadget.Item.Footprint * (0.5f * GadgetReach);
        float power = gadget.Item.MobilityPower;
        if (kind != MobilityKind.Boost && (Mathf.Abs(feet.x) > reach.x || Mathf.Abs(feet.z) > reach.y)) return;
        if (kind == MobilityKind.Updraft)
        {
            // Slower near the top, where the player hovers.
            if (feet.y > power + 2f) return;
            if (controller.isGrounded) verticalVelocity = UpdraftStart;
            verticalVelocity = Mathf.MoveTowards(verticalVelocity, Mathf.Clamp((power - feet.y) * 2f, -3f, UpdraftSpeed), UpdraftPush * Time.deltaTime);
            if (gadget != usedGadget) GameAudio.Play(Sound.Whoosh);
            usedGadget = gadget;
            return;
        }
        if (!controller.isGrounded || feet.y > MaxGadgetHeight) return;

        bool isNew = gadget != usedGadget;
        usedGadget = gadget;
        switch (kind)
        {
            case MobilityKind.Spring:
                verticalVelocity = GetJumpSpeed(power);
                ShowUse(gadget, Sound.Spring);
                break;
            case MobilityKind.Slingshot:
                // Up and forward equally fast, which goes furthest.
                verticalVelocity = Mathf.Sqrt(-gravity * power * 0.5f);
                carriedVelocity = gadget.transform.forward * verticalVelocity;
                isSliding = false;
                isThrown = true;
                ShowUse(gadget, Sound.Spring);
                break;
            case MobilityKind.Boost:
                carriedVelocity = gadget.transform.forward * power;
                isSliding = true;
                if (isNew) ShowUse(gadget, Sound.Whoosh);
                break;
            case MobilityKind.Blink when isNew:
                Blink(gadget);
                break;
            case MobilityKind.SpeedInfuser when isNew:
                Infuse(gadget, power, PlayerData.JumpFactor, $"Your speed is now ×{power:0.##}, for good.");
                break;
            case MobilityKind.JumpInfuser when isNew:
                Infuse(gadget, PlayerData.SpeedFactor, power, $"You now jump ×{power:0.##} as high, for good.");
                break;
            case MobilityKind.StillInfuser when isNew:
                Infuse(gadget, 1f, 1f, "Your speed and jump are back to normal.");
                break;
        }
    }

    void Infuse(PlacedItem infuser, float speedFactor, float jumpFactor, string text)
    {
        if (!PlayerData.TryInfuse(speedFactor, jumpFactor)) return;
        ShowUse(infuser, Sound.Infuse);
        Noticed?.Invoke(text);
    }

    /// To the next stone, in the order they were placed. After the last one comes the first.
    void Blink(PlacedItem from)
    {
        PlacedItem first = null, next = null;
        bool passed = false;
        foreach (PlacedItem placed in factory.Items)
        {
            if (placed == from) passed = true;
            else if (placed.Item.MobilityKind == MobilityKind.Blink)
            {
                if (first == null) first = placed;
                if (passed && next == null) next = placed;
            }
        }
        if (next == null) next = first;
        if (next == null)
        {
            Noticed?.Invoke($"Place a second {from.Item.DisplayName} to travel between them.");
            return;
        }
        ShowUse(from, Sound.Blink);
        MoveTo(next.transform.position + Vector3.up * BlinkHeight);
        // Or it would send the player on at once.
        usedGadget = next;
        next.GetComponentInParent<MachineMotion>().Work(next, transform.position);
    }

    void ShowUse(PlacedItem gadget, Sound sound)
    {
        GameAudio.Play(sound);
        gadget.GetComponentInParent<MachineMotion>().Work(gadget, transform.position);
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

    void Respawn() => MoveTo(FindSpawnPosition());

    /// Puts the player somewhere else, standing still.
    void MoveTo(Vector3 position)
    {
        // The controller overrides direct position changes while it is enabled.
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
        horizontalVelocity = Vector3.zero;
        carriedVelocity = Vector3.zero;
        verticalVelocity = 0f;
        isSliding = false;
        isThrown = false;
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
