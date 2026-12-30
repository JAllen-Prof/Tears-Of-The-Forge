using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

/// Lets the player place items, and click placed ones, drag a box over many, or hold a key to add and remove single ones. PauseMenu owns Escape and calls
/// CloseMenu() and CancelPlacement() here before it closes a screen or pauses.
[RequireComponent(typeof(GameScreens))]
public class FactoryControls : MonoBehaviour
{
    const float ReachDistance = 500f;
    // A right-click that moves further than this many pixels was a camera drag, not a cancel.
    const float ClickTolerance = 8f;
    // Walking this many metres while Select is held also drags out a box. A click while walking stays below it.
    const float WalkTolerance = 1.5f;
    // The second click of a double-click comes this soon after the first one opened the menu, in seconds.
    const float DoubleClickTime = 0.35f;
    const float GamepadAimRadius = 0.25f;
    const long NoticeTime = 2500;
    const float FocusClickTime = 0.2f;

    [SerializeField] InputActionAsset actions;
    [SerializeField] PauseMenu pauseMenu;
    [SerializeField] PlayerCamera playerCamera;
    [SerializeField] Factory factory;
    [SerializeField] PlayerMovement player;
    [SerializeField] Material validMaterial;
    [SerializeField] Material invalidMaterial;
    [Tooltip("The sides of the box around the item under the cursor.")]
    [SerializeField] Material highlightMaterial;

    readonly RaycastHit[] hits = new RaycastHit[64];
    GameScreens screens;
    Camera view;
    InputAction select;
    InputAction selectMore;
    InputAction cancel;
    InputAction rotate;
    InputAction lookHold;
    InputAction undo;
    InputAction redo;
    (InputAction action, System.Action run)[] menuActions;
    VisualElement root;
    Label hint;
    Label notice;
    IVisualElementScheduledItem noticeTimer;
    PlacedItemMenu menu;
    ItemPlacer placer;
    PlacingTips tips;
    HitboxHighlight highlight;
    ItemSelection selection;
    // While Select is held down to select items. It is a click until the pointer moves away.
    bool isSelecting;
    bool isDragging;
    // While Select More is held: clicks add and remove items, and the menu waits until it is released.
    bool isAdding;
    // What the menu was open for, while the player turns the camera.
    IReadOnlyList<PlacedItem> lookTargets;
    PlacedItem pressedItem;
    Vector2 pressedAt;
    Vector2Int pressedCell;
    Vector3 pressedFrom;
    bool usingGamepad;
    bool hasFocus = true;
    // Set until Select is released: the click that brings the window back, opens or closes a menu, or starts a move does nothing else.
    bool ignoreSelect;
    float focusedAt;
    // Where the menu was opened, and the item to open it for again after a visit to the Index.
    Vector2 menuPosition;
    PlacedItem returnTo;
    float clickedAt;

    public bool IsPlacing => placer.IsActive;
    public bool IsMenuOpen => menu.IsOpen;

    void Awake()
    {
        screens = GetComponent<GameScreens>();
        view = playerCamera.GetComponent<Camera>();
        select = actions.FindAction("Player/Select", true);
        selectMore = actions.FindAction("Player/SelectMore", true);
        cancel = actions.FindAction("Player/CancelPlacement", true);
        rotate = actions.FindAction("Player/Rotate", true);
        lookHold = actions.FindAction("Player/LookHold", true);
        undo = actions.FindAction("Player/Undo", true);
        redo = actions.FindAction("Player/Redo", true);
        menuActions = new (InputAction, System.Action)[]
        {
            (actions.FindAction("Player/MenuMove", true), MoveTarget),
            (actions.FindAction("Player/MenuPickUp", true), PickUpTarget),
            (actions.FindAction("Player/MenuBuyMore", true), BuyMore),
            (actions.FindAction("Player/MenuSell", true), SellTarget),
            (actions.FindAction("Player/MenuIndex", true), ShowTargetInIndex),
            (actions.FindAction("Player/MenuSwap", true), SwapTargets),
        };
    }

    void OnEnable()
    {
        root = GetComponent<UIDocument>().rootVisualElement;
        hint = root.Q<Label>("placeHint");
        notice = root.Q<Label>("notice");
        noticeTimer = notice.schedule.Execute(() => UIMotion.SetShown(notice, false));
        noticeTimer.Pause();
        menu = new PlacedItemMenu(root, MoveTarget, PickUpTarget, BuyMore, SellTarget, ShowTargetInIndex, SwapTargets, ChangeTarget);
        placer = new ItemPlacer(factory, validMaterial, invalidMaterial);
        tips = new PlacingTips(root.Q("placeTips"));
        highlight = new HitboxHighlight(factory.transform, validMaterial, highlightMaterial);
        selection = new ItemSelection(factory, validMaterial);

        select.Enable();
        selectMore.Enable();
        cancel.Enable();
        rotate.Enable();
        undo.Enable();
        redo.Enable();
        foreach (var (action, _) in menuActions) action.Enable();
        screens.PlaceRequested += StartPlacing;
        PlayerData.Changed += menu.Refresh;
        PlayerData.WasReset += StopEverything;
        player.Noticed += ShowNotice;
    }

    void OnDisable()
    {
        select.Disable();
        selectMore.Disable();
        cancel.Disable();
        rotate.Disable();
        undo.Disable();
        redo.Disable();
        foreach (var (action, _) in menuActions) action.Disable();
        screens.PlaceRequested -= StartPlacing;
        PlayerData.Changed -= menu.Refresh;
        PlayerData.WasReset -= StopEverything;
        player.Noticed -= ShowNotice;
        placer.End();
        highlight.Destroy();
        selection.Destroy();
    }

    void Start()
    {
        int returned = factory.ReturnedOnLoad;
        if (returned == 0) return;
        string items = returned == 1 ? "1 item no longer fits" : $"{returned} items no longer fit";
        Notify($"{items} and went back to your inventory.");
    }

    /// The game keeps running in the background, where every button counts as released. Without this,
    /// a row that was being dragged out would be placed and a selection would open its menu.
    void OnApplicationFocus(bool focused)
    {
        hasFocus = focused;
        ignoreSelect = true;
        focusedAt = Time.unscaledTime;
        if (focused) return;
        placer.CancelRow();
        if (isSelecting || isAdding || lookTargets != null) CloseMenu();
        highlight.Hide();
    }

    bool WasSelected() => !ignoreSelect && select.WasPressedThisFrame();

    void Update()
    {
        if (ignoreSelect && hasFocus && !select.IsPressed() && Time.unscaledTime > focusedAt + FocusClickTime) ignoreSelect = false;
        UpdateDevice();
        if (pauseMenu.IsPaused || screens.IsAnyOpen)
        {
            StopEverything();
            return;
        }

        if (returnTo != null)
        {
            // From the next frame on, so the button that closed the Index doesn't also work this menu.
            OpenMenu(new[] { returnTo }, menuPosition);
            returnTo = null;
            return;
        }
        if (UpdateHistory()) return;
        if (menu.IsOpen) UpdateMenu();
        else if (placer.IsActive) UpdatePlacing();
        else if (lookTargets != null) UpdateLooking();
        else if (isSelecting) UpdateSelecting();
        else if (isAdding) UpdateAdding();
        else UpdateHover();
    }

    // After everything that starts or ends placing.
    void LateUpdate() => tips.Refresh(placer, factory.History, usingGamepad);

    /// Undo and redo. Returns true when one of the keys was used.
    bool UpdateHistory()
    {
        // In the menu, the d-pad moves through the buttons.
        if (!hasFocus || menu.IsTyping || isSelecting || placer.IsRow || (usingGamepad && menu.IsOpen)) return false;
        bool isUndo = WasUndoPressed(out bool isRedo);
        if (!isUndo && !isRedo) return false;
        if (placer.Moving.Count > 0)
        {
            // What was picked up to move is not done yet, so undo puts it back.
            if (isUndo) CancelPlacement();
            return true;
        }
        CloseMenu();
        highlight.Hide();
        bool worked = factory.TryUndo(isRedo, out string message);
        Notify(message, !worked);
        // Redo may have placed the last one.
        if (placer.Item != null && PlayerData.GetCount(placer.Item) == 0) StopPlacing();
        return true;
    }

    /// The rebindable keys, and Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z as in other programs.
    bool WasUndoPressed(out bool isRedo)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.ctrlKey.isPressed || keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed))
        {
            // By letter, because Y and Z trade places on some keyboards.
            bool z = keyboard.FindKeyOnCurrentKeyboardLayout("z")?.wasPressedThisFrame ?? false;
            bool y = keyboard.FindKeyOnCurrentKeyboardLayout("y")?.wasPressedThisFrame ?? false;
            isRedo = y || (z && keyboard.shiftKey.isPressed);
            if (z || y) return !isRedo;
        }
        isRedo = redo.WasPressedThisFrame();
        return !isRedo && undo.WasPressedThisFrame();
    }

    /// Also drops the selection. Returns false if there was no menu and nothing was being selected.
    public bool CloseMenu()
    {
        bool wasSelecting = isSelecting || lookTargets != null || (isAdding && selection.Items.Count > 0);
        if (isSelecting || isAdding) UIMotion.SetShown(hint, false);
        isSelecting = false;
        isAdding = false;
        lookTargets = null;
        selection.Clear();
        if (!menu.Close()) return wasSelecting;
        screens.HoldInput = false;
        return true;
    }

    /// Drops a row that is being dragged out, or else stops placing. Moved items go back to where they were.
    /// Returns false if nothing was being placed.
    public bool CancelPlacement()
    {
        if (!placer.IsActive) return false;
        if (!placer.CancelRow()) StopPlacing();
        return true;
    }

    void StopPlacing()
    {
        if (!placer.IsActive) return;
        placer.End();
        UIMotion.SetShown(hint, false);
    }

    void StopEverything()
    {
        CloseMenu();
        StopPlacing();
        highlight.Hide();
        returnTo = null;
    }

    void StartPlacing(ItemDefinition item)
    {
        StopEverything();
        placer.Begin(item);
        UIMotion.SetShown(hint, true);
    }

    bool WasCancelled() => cancel.WasPerformedThisFrame()
        && (usingGamepad || playerCamera.DragDistance < ClickTolerance);

    void UpdatePlacing()
    {
        if (WasCancelled())
        {
            CancelPlacement();
            return;
        }

        if (rotate.WasPressedThisFrame())
        {
            placer.Rotate();
            GameAudio.Play(Sound.Rotate);
        }
        placer.Aim(view.ScreenPointToRay(PointerPosition()));
        if (WasSelected() && !IsPointerOverUI())
        {
            // A row, even of one, is placed when the button is released.
            bool isRow = GameSettings.DragPlace.Value == 1 && placer.StartRow();
            if (!isRow) Confirm();
        }
        if (placer.IsRow && !select.IsPressed()) Confirm();
        if (placer.IsActive) UpdateHint();
    }

    void Confirm()
    {
        ItemDefinition item = placer.Item;
        int wanted = placer.Count;
        // After moving one item, go on with more of the same from the inventory.
        PlacedItem moved = placer.Moving.Count == 1 ? placer.Moving[0] : null;
        int placed = placer.Confirm();
        // When nothing fits, the hint already says why.
        if (placed == 0)
        {
            GameAudio.Play(Sound.Error);
            return;
        }
        if (placed < wanted) Notify($"Placed {placed} of {wanted}. The rest didn't fit and stayed in your inventory.");
        // Keep going while there are more to place.
        if (item != null && PlayerData.GetCount(item) > 0) return;
        if (moved != null && PlayerData.GetCount(moved.Item) > 0)
        {
            placer.Begin(moved.Item, moved.Record.rotation);
            return;
        }
        placer.End();
        UIMotion.SetShown(hint, false);
    }

    void UpdateHint()
    {
        ItemDefinition item = placer.Item;
        string title = item == null
            ? placer.Moving.Count == 1 ? placer.Moving[0].Item.DisplayName : $"{placer.Moving.Count} items"
            : placer.IsRow ? $"{item.DisplayName}  {placer.FitCount} of {ItemText.Count(item)}"
            : $"{item.DisplayName}  x{ItemText.Count(item)}";
        // PlacingTips shows the keys.
        hint.text = placer.Problem == null ? title : $"{title}\n{placer.Problem}";
        hint.EnableInClassList("message--error", placer.Problem != null);
    }

    void UpdateHover()
    {
        if (!hasFocus || IsPointerOverUI() || lookHold.IsPressed())
        {
            highlight.Hide();
            return;
        }
        if (selectMore.IsPressed())
        {
            BeginAdding(System.Array.Empty<PlacedItem>());
            return;
        }
        PlacedItem hovered = FindItem(out Vector2Int? cell);
        if (hovered == null) highlight.Hide();
        else highlight.Show(hovered, factory);
        if (WasSelected()) Press(hovered, cell);
    }

    /// Select went down on the world, on an item or beside one.
    void Press(PlacedItem item, Vector2Int? cell)
    {
        if (GameSettings.DragSelect.Value == 0 || cell == null)
        {
            if (item != null) OpenMenuHere(new[] { item });
            return;
        }
        isSelecting = true;
        isDragging = false;
        pressedItem = item;
        pressedAt = PointerPosition();
        pressedCell = cell.Value;
        pressedFrom = view.transform.position;
        selection.Begin(pressedCell, isAdding);
    }

    /// The outlines show what is selected, so the box around the item under the cursor makes way for them.
    void BeginAdding(IReadOnlyList<PlacedItem> selected)
    {
        CloseMenu();
        highlight.Hide();
        selection.Set(selected);
        isAdding = true;
    }

    void UpdateAdding()
    {
        if (WasCancelled())
        {
            CloseMenu();
            return;
        }
        if (!selectMore.IsPressed())
        {
            isAdding = false;
            UIMotion.SetShown(hint, false);
            OpenMenuForSelection();
            return;
        }
        PlacedItem hovered = null;
        Vector2Int? cell = null;
        if (!IsPointerOverUI() && !lookHold.IsPressed()) hovered = FindItem(out cell);
        ShowAddingHint(hovered);
        if (cell == null || !WasSelected()) return;
        if (GameSettings.DragSelect.Value == 1) Press(hovered, cell);
        else if (hovered != null) ToggleItem(hovered);
    }

    void ToggleItem(PlacedItem item) => GameAudio.Play(selection.Toggle(item) ? Sound.Click : Sound.Close);

    void ShowAddingHint(PlacedItem hovered)
    {
        int count = selection.Items.Count;
        UIMotion.SetShown(hint, count > 0 || hovered != null);
        hint.RemoveFromClassList("message--error");
        string action = hovered == null ? "" : $"{GameControls.Name(GameControls.Select, usingGamepad)}  "
            + (selection.Contains(hovered) ? "REMOVE " : "ADD ") + hovered.Item.DisplayName;
        hint.text = count == 0 ? action : action == "" ? SelectedCount() : $"{SelectedCount()}\n{action}";
    }

    string SelectedCount() => selection.Items.Count == 1 ? "1 item selected" : $"{selection.Items.Count} items selected";

    /// Above the middle of what is selected, because the cursor may be anywhere by now.
    void OpenMenuForSelection()
    {
        if (selection.Items.Count == 0) return;
        var targets = new List<PlacedItem>(selection.Items);
        if (targets.Count == 1) selection.Clear();
        OpenMenu(targets, GetMiddle(targets));
        GameAudio.Play(Sound.Open);
    }

    Vector2 GetMiddle(IReadOnlyList<PlacedItem> targets)
    {
        Vector3 sum = Vector3.zero;
        foreach (PlacedItem target in targets) sum += target.transform.position;
        Vector3 point = view.WorldToScreenPoint(sum / targets.Count);
        return point.z > 0f ? point : new Vector2(UnityEngine.Screen.width * 0.5f, UnityEngine.Screen.height * 0.5f);
    }

    /// Turning the camera keeps the selection. A right-click without moving drops it.
    void UpdateLooking()
    {
        if (lookHold.IsPressed()) return;
        IReadOnlyList<PlacedItem> targets = lookTargets;
        lookTargets = null;
        if (playerCamera.DragDistance < ClickTolerance)
        {
            CloseMenu();
            return;
        }
        OpenMenu(targets, GetMiddle(targets));
    }

    void UpdateSelecting()
    {
        if (WasCancelled())
        {
            CloseMenu();
            return;
        }
        FindItem(out Vector2Int? cell);
        if (!isDragging && cell != null)
        {
            // A gamepad aims with the camera, so its pointer never moves on the screen.
            bool walked = (view.transform.position - pressedFrom).sqrMagnitude > WalkTolerance * WalkTolerance;
            bool pointed = !usingGamepad && (PointerPosition() - pressedAt).sqrMagnitude > ClickTolerance * ClickTolerance;
            isDragging = pointed || ((usingGamepad || walked) && cell.Value != pressedCell);
            if (isDragging)
            {
                highlight.Hide();
                UIMotion.SetShown(hint, true);
                hint.RemoveFromClassList("message--error");
            }
        }
        if (isDragging)
        {
            if (cell != null) selection.DragTo(cell.Value);
            hint.text = SelectedCount();
        }
        if (select.IsPressed()) return;

        isSelecting = false;
        selection.HideArea();
        if (isAdding)
        {
            // UpdateAdding goes on from here, and opens the menu once the key is released.
            if (!isDragging && pressedItem != null) ToggleItem(pressedItem);
            return;
        }
        UIMotion.SetShown(hint, false);
        if (!isDragging && pressedItem != null) OpenMenuHere(new[] { pressedItem });
        else if (selection.Items.Count > 0) OpenMenuHere(new List<PlacedItem>(selection.Items));
    }

    void UpdateMenu()
    {
        if (menu.IsTyping)
        {
            menu.ShowKeys(usingGamepad);
            // A click in the world still closes the menu, which also takes over what was typed.
            if (!usingGamepad && WasSelected() && !IsPointerOverUI())
            {
                CloseMenu();
                ignoreSelect = true;
            }
            else if (usingGamepad && cancel.WasPerformedThisFrame()) CloseMenu();
            return;
        }
        // On a gamepad this button may belong to the menu.
        if (!usingGamepad && selectMore.IsPressed())
        {
            BeginAdding(menu.Targets);
            return;
        }
        if (lookHold.WasPressedThisFrame())
        {
            lookTargets = menu.Targets;
            menu.Close();
            screens.HoldInput = false;
            return;
        }
        if (cancel.WasPerformedThisFrame())
        {
            CloseMenu();
            return;
        }
        foreach (var (action, run) in menuActions)
        {
            if (!action.WasPressedThisFrame()) continue;
            run();
            return;
        }
        menu.ShowKeys(usingGamepad);
        menu.KeepFocus();
        if (!WasSelected() || usingGamepad || IsPointerOverUI()) return;

        PlacedItem clicked = FindItem(out Vector2Int? cell);
        if (clicked != null && clicked == menu.Target && GameSettings.DoubleClickMove.Value == 1
            && Time.unscaledTime - clickedAt <= DoubleClickTime)
        {
            MoveTarget();
            return;
        }
        // Clicking the same item again later only closes its menu.
        if (clicked != null && clicked == menu.Target) clicked = null;
        CloseMenu();
        Press(clicked, cell);
        // The same press must not open the menu again.
        ignoreSelect = true;
    }

    void OpenMenuHere(IReadOnlyList<PlacedItem> targets)
    {
        OpenMenu(targets, PointerPosition());
        clickedAt = Time.unscaledTime;
        ignoreSelect = true;
        GameAudio.Play(Sound.Open);
    }

    void OpenMenu(IReadOnlyList<PlacedItem> targets, Vector2 position)
    {
        menuPosition = position;
        if (targets.Count == 1) highlight.Show(targets[0], factory);
        screens.HoldInput = true;
        menu.ShowKeys(usingGamepad);
        menu.Open(targets, position);
    }

    // Each choice can come from its button or its key. If both arrive together, the second finds the menu closed.
    void MoveTarget()
    {
        if (!menu.IsOpen) return;
        IReadOnlyList<PlacedItem> targets = menu.Targets;
        GameAudio.Play(Sound.PickUp);
        StopEverything();
        placer.BeginMove(targets);
        ignoreSelect = true;
        UIMotion.SetShown(hint, true);
    }

    void PickUpTarget()
    {
        if (!menu.IsOpen) return;
        IReadOnlyList<PlacedItem> targets = menu.Targets;
        CloseMenu();
        GameAudio.Play(Sound.PickUp);
        factory.ReturnToInventory(targets);
        ItemDefinition item = targets[0].Item;
        Notify(targets.Count > 1
            ? $"{targets.Count} items are back in your inventory."
            : $"{item.DisplayName} is back in your inventory. You own {ItemText.Count(item)}.");
    }

    void SellTarget()
    {
        if (menu.Target == null || PlayerData.IsCreative) return;
        PlacedItem target = menu.Target;
        if (!factory.TrySell(target))
        {
            Notify($"This is your last {target.Item.DisplayName}. You need it to earn money, so it can't be sold.", true);
            return;
        }
        CloseMenu();
        GameAudio.Play(Sound.Sell);
        Notify($"Sold {target.Item.DisplayName} for {ItemText.Money(PlayerData.GetSellPrice(target.Item))}.");
    }

    /// The menu stays open, so the player sees the belt turn and can swap it back.
    void SwapTargets()
    {
        if (!menu.IsOpen || !menu.CanSwap) return;
        factory.Reverse(menu.Targets);
        GameAudio.Play(Sound.Rotate);
    }

    void ChangeTarget(PlacedItem target, System.Action<PlacedRecord> change)
    {
        factory.Change(target, change);
        GameAudio.Play(Sound.Rotate);
    }

    /// Does nothing for many selected items, because none of them is the main one.
    void ShowTargetInIndex()
    {
        if (menu.Target == null) return;
        PlacedItem target = menu.Target;
        CloseMenu();
        screens.ShowInIndex(target.Item, () => returnTo = target);
    }

    void BuyMore()
    {
        if (menu.Target == null || PlayerData.IsCreative) return;
        ItemDefinition item = menu.Target.Item;
        if (!item.SoldInShop) return;
        if (!PlayerData.TryBuy(item))
        {
            Notify(ItemText.Shortfall(PlayerData.GetPrice(item)), true);
            return;
        }
        CloseMenu();
        GameAudio.Play(Sound.Buy);
        Notify($"Bought {item.DisplayName}. You own {PlayerData.GetCount(item)}.");
    }

    void ShowNotice(string text) => Notify(text);

    void Notify(string text, bool isError = false)
    {
        notice.text = text;
        notice.EnableInClassList("message--error", isError);
        UIMotion.SetShown(notice, true);
        if (isError) GameAudio.Play(Sound.Error);
        noticeTimer.ExecuteLater(NoticeTime);
    }

    /// The nearest placed item under the pointer. The player never blocks it. `cell` is the grid cell the
    /// pointer is over: one of the item's own, or else the closest on the plate. Null above the horizon.
    PlacedItem FindItem(out Vector2Int? cell)
    {
        Ray ray = view.ScreenPointToRay(PointerPosition());
        int layers = Physics.DefaultRaycastLayers;
        // A gamepad can't nudge a cursor, so its aim is thicker.
        int count = usingGamepad
            ? Physics.SphereCastNonAlloc(ray, GamepadAimRadius, hits, ReachDistance, layers, QueryTriggerInteraction.Ignore)
            : Physics.RaycastNonAlloc(ray, hits, ReachDistance, layers, QueryTriggerInteraction.Ignore);
        PlacedItem nearest = null;
        Vector3 point = default;
        float distance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (hits[i].distance >= distance || hits[i].collider is CharacterController) continue;
            distance = hits[i].distance;
            point = hits[i].point;
            nearest = hits[i].collider.GetComponentInParent<PlacedItem>();
        }
        cell = null;
        Baseplate baseplate = factory.Baseplate;
        if (nearest != null)
        {
            // Parts such as a mine's nozzle hang over the cells of its neighbour.
            cell = Clamp(factory.GetCell(point), nearest.Cells.min, nearest.Cells.max);
        }
        else if (new Plane(Vector3.up, baseplate.transform.position).Raycast(ray, out float floor))
        {
            Vector2Int half = Vector2Int.one * (baseplate.Size / 2);
            cell = Clamp(factory.GetCell(ray.GetPoint(floor)), -half, half);
        }
        return nearest;
    }

    /// max is the first cell outside.
    static Vector2Int Clamp(Vector2Int cell, Vector2Int min, Vector2Int max) =>
        Vector2Int.Max(min, Vector2Int.Min(cell, max - Vector2Int.one));

    void UpdateDevice()
    {
        Mouse mouse = Mouse.current;
        Gamepad gamepad = Gamepad.current;
        if (mouse != null && (mouse.delta.ReadValue() != Vector2.zero || mouse.leftButton.wasPressedThisFrame))
        {
            usingGamepad = false;
        }
        else if (gamepad != null && (gamepad.leftStick.IsActuated(0.2f) || gamepad.rightStick.IsActuated(0.2f)
            || AnyButtonPressed(gamepad)))
        {
            usingGamepad = true;
        }
    }

    static bool AnyButtonPressed(Gamepad gamepad)
    {
        foreach (InputControl control in gamepad.allControls)
        {
            if (control is ButtonControl button && !button.synthetic && button.wasPressedThisFrame) return true;
        }
        return false;
    }

    /// A gamepad has no cursor, so it aims with the middle of the screen.
    Vector2 PointerPosition() => usingGamepad || Mouse.current == null
        ? new Vector2(UnityEngine.Screen.width * 0.5f, UnityEngine.Screen.height * 0.5f)
        : Mouse.current.position.ReadValue();

    bool IsPointerOverUI() => !usingGamepad && screens.IsOverUI(PointerPosition());
}
