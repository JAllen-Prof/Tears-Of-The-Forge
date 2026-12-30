using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// One control the player can rebind. Binding indexes are -1 for a device that has no button for it.
public class GameControl
{
    public string Label { get; }
    public InputAction Action { get; }
    public int KeyboardIndex { get; }
    public int GamepadIndex { get; }

    public GameControl(string label, InputAction action, string part = null)
    {
        Label = label;
        Action = action;
        KeyboardIndex = FindBinding("Keyboard&Mouse", part);
        GamepadIndex = part == null ? FindBinding("Gamepad", null) : -1;
    }

    public int Index(bool gamepad) => gamepad ? GamepadIndex : KeyboardIndex;

    public string Path(bool gamepad) => Action.bindings[Index(gamepad)].effectivePath;

    int FindBinding(string group, string part)
    {
        for (int i = 0; i < Action.bindings.Count; i++)
        {
            InputBinding binding = Action.bindings[i];
            if (binding.isComposite || binding.groups == null || !binding.groups.Contains(group)) continue;
            if (part == null ? !binding.isPartOfComposite : binding.name == part) return i;
        }
        return -1;
    }
}

/// Loads, saves and changes the player's controls. Like GameSettings, it starts itself.
/// Escape, Enter, the arrow keys and the sticks are fixed, so the menus can always be used.
public static class GameControls
{
    const string SaveKey = "settings.bindings";
    const float ListenTime = 6f;

    static readonly Dictionary<string, string> Names = new()
    {
        ["<Mouse>/leftButton"] = "LEFT CLICK",
        ["<Mouse>/rightButton"] = "RIGHT CLICK",
        ["<Mouse>/middleButton"] = "MIDDLE CLICK",
        ["<Mouse>/forwardButton"] = "MOUSE FORWARD",
        ["<Mouse>/backButton"] = "MOUSE BACK",
        ["<Gamepad>/buttonSouth"] = "A",
        ["<Gamepad>/buttonEast"] = "B",
        ["<Gamepad>/buttonWest"] = "X",
        ["<Gamepad>/buttonNorth"] = "Y",
        ["<Gamepad>/leftShoulder"] = "LB",
        ["<Gamepad>/rightShoulder"] = "RB",
        ["<Gamepad>/leftTrigger"] = "LT",
        ["<Gamepad>/rightTrigger"] = "RT",
        ["<Gamepad>/leftStickPress"] = "LEFT STICK PRESS",
        ["<Gamepad>/rightStickPress"] = "RIGHT STICK PRESS",
        ["<Gamepad>/dpad/up"] = "D-PAD UP",
        ["<Gamepad>/dpad/down"] = "D-PAD DOWN",
        ["<Gamepad>/dpad/left"] = "D-PAD LEFT",
        ["<Gamepad>/dpad/right"] = "D-PAD RIGHT",
    };

    static InputActionAsset actions;
    static InputActionRebindingExtensions.RebindingOperation listening;
    static int lastListenFrame = -1;

    public static event Action Changed;

    public static IReadOnlyList<GameControl> All { get; private set; }
    public static GameControl MoveForward { get; private set; }
    public static GameControl MoveBack { get; private set; }
    public static GameControl MoveLeft { get; private set; }
    public static GameControl MoveRight { get; private set; }
    public static GameControl Jump { get; private set; }
    public static GameControl Sprint { get; private set; }
    public static GameControl Look { get; private set; }
    public static GameControl Select { get; private set; }
    /// Held to add single items to the selection, or take them out.
    public static GameControl SelectMore { get; private set; }
    public static GameControl Rotate { get; private set; }
    public static GameControl Cancel { get; private set; }
    /// Ctrl+Z and Ctrl+Y always work too, see FactoryControls.
    public static GameControl Undo { get; private set; }
    public static GameControl Redo { get; private set; }
    public static GameControl Inventory { get; private set; }
    public static GameControl Shop { get; private set; }
    public static GameControl Index { get; private set; }

    // These six work only while the menu beside a placed item is open.
    public static GameControl MenuMove { get; private set; }
    public static GameControl MenuPickUp { get; private set; }
    public static GameControl MenuBuyMore { get; private set; }
    public static GameControl MenuSell { get; private set; }
    public static GameControl MenuIndex { get; private set; }
    public static GameControl MenuSwap { get; private set; }

    /// True while waiting for a new key, and for the rest of the frame it was pressed in.
    /// Menus must ignore Escape then, because it only cancels the rebind.
    public static bool IsListening => listening != null || Time.frameCount == lastListenFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        Changed = null;
        listening = null;
        lastListenFrame = -1;
        actions = InputSystem.actions;
        InputActionMap player = actions.FindActionMap("Player", true);
        InputAction move = player.FindAction("Move", true);
        All = new[]
        {
            MoveForward = new GameControl("Move Forward", move, "up"),
            MoveBack = new GameControl("Move Back", move, "down"),
            MoveLeft = new GameControl("Move Left", move, "left"),
            MoveRight = new GameControl("Move Right", move, "right"),
            Jump = new GameControl("Jump", player.FindAction("Jump", true)),
            Sprint = new GameControl("Sprint", player.FindAction("Sprint", true)),
            Look = new GameControl("Look Around (Hold)", player.FindAction("LookHold", true)),
            Inventory = new GameControl("Inventory", player.FindAction("Inventory", true)),
            Shop = new GameControl("Shop", player.FindAction("Shop", true)),
            Index = new GameControl("Index", player.FindAction("Index", true)),
            Select = new GameControl("Place / Select", player.FindAction("Select", true)),
            SelectMore = new GameControl("Add / Remove (Hold)", player.FindAction("SelectMore", true)),
            Rotate = new GameControl("Rotate Item", player.FindAction("Rotate", true)),
            Cancel = new GameControl("Cancel Placing", player.FindAction("CancelPlacement", true)),
            Undo = new GameControl("Undo", player.FindAction("Undo", true)),
            Redo = new GameControl("Redo", player.FindAction("Redo", true)),
            MenuMove = new GameControl("Item Menu: Move", player.FindAction("MenuMove", true)),
            MenuPickUp = new GameControl("Item Menu: Pick Up", player.FindAction("MenuPickUp", true)),
            MenuBuyMore = new GameControl("Item Menu: Buy More", player.FindAction("MenuBuyMore", true)),
            MenuSell = new GameControl("Item Menu: Sell", player.FindAction("MenuSell", true)),
            MenuIndex = new GameControl("Item Menu: Item Index", player.FindAction("MenuIndex", true)),
            MenuSwap = new GameControl("Item Menu: Swap Direction", player.FindAction("MenuSwap", true)),
        };

        actions.RemoveAllBindingOverrides();
        string json = PlayerPrefs.GetString(SaveKey, "");
        if (json != "") actions.LoadBindingOverridesFromJson(json);
        Application.quitting -= Restore;
        Application.quitting += Restore;
    }

    /// The name of the key or button, for example "SPACE", "LEFT CLICK" or "RB".
    public static string Name(GameControl control, bool gamepad = false)
    {
        if (control.Index(gamepad) < 0) return "—";
        string path = control.Path(gamepad);
        if (Names.TryGetValue(path, out string name)) return name;
        // Passing the device gives the letter printed on the player's own keyboard layout.
        InputDevice device = gamepad ? Gamepad.current : Keyboard.current;
        return InputControlPath.ToHumanReadableString(path,
            InputControlPath.HumanReadableStringOptions.OmitDevice, device).ToUpperInvariant();
    }

    /// The four rebindable movement keys only, without the arrow keys and sticks that also walk.
    public static Vector2 ReadMoveKeys()
    {
        static bool IsPressed(InputDevice device, string path) =>
            device != null && InputControlPath.TryFindControl(device, path) is ButtonControl { isPressed: true };
        static float Read(GameControl control)
        {
            string path = control.Path(false);
            return IsPressed(Keyboard.current, path) || IsPressed(Mouse.current, path) ? 1f : 0f;
        }
        return new Vector2(Read(MoveRight) - Read(MoveLeft), Read(MoveForward) - Read(MoveBack));
    }

    /// Waits for the player to press a new key or button. onDone runs when it is set or cancelled.
    public static void Listen(GameControl control, bool gamepad, Action onDone)
    {
        if (listening != null || control.Index(gamepad) < 0) return;
        InputAction action = control.Action;
        bool wasEnabled = action.enabled;
        string oldPath = control.Path(gamepad);
        action.Disable();

        void Finish(bool changed)
        {
            listening.Dispose();
            listening = null;
            lastListenFrame = Time.frameCount;
            if (changed)
            {
                SwapConflicts(control, gamepad, oldPath);
                Save();
            }
            if (wasEnabled) action.Enable();
            onDone();
        }

        listening = action.PerformInteractiveRebinding(control.Index(gamepad))
            .WithExpectedControlType<ButtonControl>()
            .WithCancelingThrough("<Keyboard>/escape")
            .WithTimeout(ListenTime)
            .OnMatchWaitForAnother(0f)
            .OnComplete(_ => Finish(true))
            .OnCancel(_ => Finish(false));
        if (gamepad)
        {
            listening.WithControlsHavingToMatchPath("<Gamepad>")
                .WithControlsExcluding("<Gamepad>/leftStick/*")
                .WithControlsExcluding("<Gamepad>/rightStick/*");
            // While that menu is open, this button presses the highlighted choice.
            if (IsMenuControl(control) || control == Cancel) listening.WithControlsExcluding("<Gamepad>/buttonSouth");
        }
        else
        {
            listening.WithControlsHavingToMatchPath("<Keyboard>")
                .WithControlsHavingToMatchPath("<Mouse>")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithControlsExcluding("<Keyboard>/enter")
                .WithControlsExcluding("<Keyboard>/numpadEnter")
                .WithControlsExcluding("<Keyboard>/upArrow")
                .WithControlsExcluding("<Keyboard>/downArrow")
                .WithControlsExcluding("<Keyboard>/leftArrow")
                .WithControlsExcluding("<Keyboard>/rightArrow")
                .WithControlsExcluding("<Mouse>/press")
                .WithControlsExcluding("<Mouse>/scroll/*")
                .WithControlsExcluding("<Mouse>/delta/*");
        }
        listening.Start();
    }

    public static void StopListening() => listening?.Cancel();

    public static void ResetAll()
    {
        actions.RemoveAllBindingOverrides();
        Save();
    }

    /// Anything else on the new key gets the old one, so no two controls clash.
    static void SwapConflicts(GameControl changed, bool gamepad, string oldPath)
    {
        string path = changed.Path(gamepad);
        foreach (GameControl other in All)
        {
            if (other == changed || other.Index(gamepad) < 0 || other.Path(gamepad) != path) continue;
            if (CanShare(changed, other, gamepad)) continue;
            other.Action.ApplyBindingOverride(other.Index(gamepad), oldPath);
        }
    }

    static bool CanShare(GameControl a, GameControl b, bool gamepad)
    {
        // A quick press cancels and a drag looks around, so these two work on one button.
        if ((a == Look && b == Cancel) || (a == Cancel && b == Look)) return true;
        return IsMenuControl(a) != IsMenuControl(b) && !WorksInItemMenu(IsMenuControl(a) ? b : a, gamepad);
    }

    static bool IsMenuControl(GameControl control) =>
        control == MenuMove || control == MenuPickUp || control == MenuBuyMore || control == MenuSell
        || control == MenuIndex || control == MenuSwap;

    /// Whether a normal control still does something while the menu beside a placed item is open. The player can walk then.
    static bool WorksInItemMenu(GameControl control, bool gamepad) => control == Cancel
        || (!gamepad && (control == MoveForward || control == MoveBack || control == MoveLeft || control == MoveRight
            || control == Jump || control == Sprint || control == Undo || control == Redo
            || control == Look || control == Select || control == SelectMore || control == Inventory || control == Shop || control == Index));

    static void Save()
    {
        PlayerPrefs.SetString(SaveKey, actions.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    // In the Editor the actions are a project asset that outlives Play mode.
    static void Restore()
    {
        listening?.Dispose();
        listening = null;
        actions.RemoveAllBindingOverrides();
    }
}
