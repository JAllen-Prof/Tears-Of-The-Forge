using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

/// Opens and closes the Inventory (left), Shop (right) and Index (whole screen), and draws the money display.
/// The Inventory and Shop can be open together.
/// PauseMenu owns the Escape key and calls Close() here first.
[RequireComponent(typeof(UIDocument))]
public class GameScreens : MonoBehaviour
{
    public enum Screen { Inventory, Shop, Index }

    static readonly string[] LetterKeys = { "<Keyboard>/w", "<Keyboard>/a", "<Keyboard>/s", "<Keyboard>/d" };

    [SerializeField] InputActionAsset actions;
    [SerializeField] PlayerCamera playerCamera;
    [SerializeField] PlayerMovement playerMovement;
    [SerializeField] PauseMenu pauseMenu;
    [SerializeField] BaseplateUpgrades baseplate;

    InputAction inventoryAction;
    InputAction shopAction;
    InputAction indexAction;
    InputAction navigate;
    bool lettersNavigate = true;
    VisualElement root;
    InventoryScreen inventory;
    ShopScreen shop;
    IndexScreen index;
    bool holdInput;
    bool typing;
    readonly bool[] isOpen = new bool[3];

    public bool IsAnyOpen => isOpen[0] || isOpen[1] || isOpen[2];

    public bool IsOpen(Screen screen) => isOpen[(int)screen];

    /// Raised when the player wants to place an owned item, after the screen has closed.
    /// FactoryControls handles it. The Inventory's PLACE button is off while nothing listens.
    public event Action<ItemDefinition> PlaceRequested;

    /// Set while the placed-item menu is open: the player and camera stop, and the d-pad
    /// moves through the menu instead of opening screens.
    public bool HoldInput
    {
        get => holdInput;
        set
        {
            holdInput = value;
            UpdateInput();
        }
    }

    void Awake()
    {
        inventoryAction = actions.FindAction("Player/Inventory", true);
        shopAction = actions.FindAction("Player/Shop", true);
        indexAction = actions.FindAction("Player/Index", true);
        navigate = actions.FindAction("UI/Navigate", true);
    }

    void OnEnable()
    {
        root = GetComponent<UIDocument>().rootVisualElement;
        inventory = new InventoryScreen(root.Q("inventoryScreen"), root.Q<ScrollView>("inventoryFilters"), () => PlaceRequested != null, RequestPlace);
        shop = new ShopScreen(root.Q("shopScreen"), root.Q<ScrollView>("shopFilters"), baseplate, ShowInIndex);
        inventory.Filters.Opened += () => shop.Filters.SetOpen(false);
        shop.Filters.Opened += () => inventory.Filters.SetOpen(false);
        index = new IndexScreen(root.Q("indexScreen"));
        foreach (Screen screen in Enum.GetValues(typeof(Screen)))
        {
            GetPanel(screen).Q<Button>("close").clicked += () => Close(screen);
        }

        inventoryAction.Enable();
        shopAction.Enable();
        indexAction.Enable();
        PlayerData.Changed += Refresh;
        GameControls.Changed += ShowKeys;
        Refresh();
        ShowKeys();
    }

    void OnDisable()
    {
        inventoryAction.Disable();
        shopAction.Disable();
        indexAction.Disable();
        SetLettersNavigate(true);
        PlayerData.Changed -= Refresh;
        GameControls.Changed -= ShowKeys;
    }

    void Update()
    {
        // Letters typed into a search field must not open screens or walk.
        bool nowTyping = IsAnyOpen && root.focusController.focusedElement is TextField or IntegerField;
        if (nowTyping != typing)
        {
            typing = nowTyping;
            UpdateInput();
        }
        if (pauseMenu.IsPaused) return;
        if (!typing)
        {
            HandleKey(inventoryAction, Screen.Inventory);
            HandleKey(shopAction, Screen.Shop);
            HandleKey(indexAction, Screen.Index);
        }
        if (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame) Close();
    }

    public void Open(Screen screen)
    {
        if (pauseMenu.IsPaused) return;
        // The Index needs the whole screen.
        if (screen == Screen.Index)
        {
            SetOpen(Screen.Inventory, false);
            SetOpen(Screen.Shop, false);
        }
        else
        {
            SetOpen(Screen.Index, false);
        }
        SetOpen(screen, true);
        GameAudio.Play(Sound.Open);
        SelectIn(screen);
    }

    /// Closes the filters if they are popped out, or else every screen. Returns false if nothing was open.
    public bool Close()
    {
        if (!IsAnyOpen) return false;
        if (inventory.Filters.Close() || shop.Filters.Close()) GameAudio.Play(Sound.Close);
        else CloseAll();
        return true;
    }

    void CloseAll()
    {
        foreach (Screen screen in Enum.GetValues(typeof(Screen))) SetOpen(screen, false);
        GameAudio.Play(Sound.Close);
    }

    void Close(Screen screen)
    {
        SetOpen(screen, false);
        GameAudio.Play(Sound.Close);
        // The keyboard and gamepad carry on in the one that is still open.
        if (IsOpen(Screen.Inventory)) SelectIn(Screen.Inventory);
        else if (IsOpen(Screen.Shop)) SelectIn(Screen.Shop);
    }

    void SelectIn(Screen screen)
    {
        switch (screen)
        {
            case Screen.Inventory: inventory.Open(); break;
            case Screen.Shop: shop.Open(); break;
            case Screen.Index: index.Open(); break;
        }
    }

    void HandleKey(InputAction action, Screen screen)
    {
        if (!action.WasPressedThisFrame()) return;
        // An open screen uses the d-pad to move around, so a gamepad can only open screens here.
        if ((IsAnyOpen || holdInput) && action.activeControl?.device is Gamepad) return;
        if (IsOpen(screen)) Close(screen);
        else Open(screen);
    }

    void SetOpen(Screen screen, bool open)
    {
        isOpen[(int)screen] = open;
        if (!open && screen == Screen.Inventory) inventory.Filters.SetOpen(false);
        if (!open && screen == Screen.Shop) shop.Filters.SetOpen(false);
        VisualElement panel = GetPanel(screen);
        // A hidden field would go on taking the keys.
        if (!open && root.focusController.focusedElement is VisualElement focused && panel.Contains(focused)) focused.Blur();
        UIMotion.SetShown(panel, open);
        root.Q("keyHints").EnableInClassList("hidden", IsAnyOpen);
        UpdateInput();
    }

    VisualElement GetPanel(Screen screen) => root.Q(screen switch
    {
        Screen.Inventory => "inventoryScreen",
        Screen.Shop => "shopScreen",
        _ => "indexScreen",
    });

    /// The world keeps running behind a screen, so only input stops. Beside the Inventory and Shop
    /// the player can walk on, if chosen in the settings.
    void UpdateInput()
    {
        bool walk = GameSettings.MenuKeys.Value == 1 && IsAnyOpen && !IsOpen(Screen.Index) && !holdInput && !typing;
        InputMode mode = walk ? InputMode.BesideMenu : IsAnyOpen || holdInput ? InputMode.Off : InputMode.On;
        playerMovement.InputMode = mode;
        playerCamera.InputMode = mode;
        SetLettersNavigate(!walk);
    }

    /// Takes W, A, S and D away from the menus while they walk. The arrow keys always work.
    /// Settings can't be open at the same time, so this never ends up in the saved controls.
    void SetLettersNavigate(bool on)
    {
        if (lettersNavigate == on) return;
        lettersNavigate = on;
        for (int i = 0; i < navigate.bindings.Count; i++)
        {
            if (Array.IndexOf(LetterKeys, navigate.bindings[i].path) < 0) continue;
            if (on) navigate.RemoveBindingOverride(i);
            else navigate.ApplyBindingOverride(i, "");
        }
    }

    void Refresh()
    {
        root.Q<Label>("money").text = ItemText.Money(PlayerData.Money);
        if (IsOpen(Screen.Inventory)) inventory.Refresh();
        if (IsOpen(Screen.Shop)) shop.Refresh();
        if (IsOpen(Screen.Index)) index.Refresh();
    }

    void ShowKeys()
    {
        root.Q<Label>("inventoryKey").text = $"{GameControls.Name(GameControls.Inventory)}   INVENTORY";
        root.Q<Label>("shopKey").text = $"{GameControls.Name(GameControls.Shop)}   SHOP";
        root.Q<Label>("indexKey").text = $"{GameControls.Name(GameControls.Index)}   INDEX";
        root.Q<Label>("lookKey").text = $"HOLD {GameControls.Name(GameControls.Look)}   LOOK";
        root.Q("inventoryScreen").Q<Label>("empty").text = "Your inventory is empty. Press "
            + $"{GameControls.Name(GameControls.Shop)} to open the shop and buy your first machine.";
    }

    void ShowInIndex(ItemDefinition item)
    {
        index.Preselect(item);
        Open(Screen.Index);
    }

    void RequestPlace(ItemDefinition item)
    {
        CloseAll();
        PlaceRequested?.Invoke(item);
    }

    [ContextMenu("Reset Saved Progress")]
    void ResetSavedProgress() => PlayerData.ResetSave();
}
