using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// The small menu beside a placed item: its own choices, and move, pick up, buy more, sell or look it up in the Index. For many
/// selected items it can move, pick up or turn around all of them.
public class PlacedItemMenu
{
    const float CursorGap = 14f;
    const float ScreenMargin = 16f;

    readonly VisualElement menu;
    readonly Label title;
    readonly Button move;
    readonly Button pickUp;
    readonly Button buy;
    readonly Button sell;
    readonly Button index;
    readonly Button swap;
    readonly PlacedItemOptions options;
    readonly (Label label, GameControl control)[] keys;
    Vector2 anchor;
    string tierClass;

    /// One item, or all the selected ones. Empty while closed.
    public IReadOnlyList<PlacedItem> Targets { get; private set; } = Array.Empty<PlacedItem>();
    /// Null when there are many.
    public PlacedItem Target => Targets.Count == 1 ? Targets[0] : null;
    public bool IsOpen { get; private set; }
    /// While a field has the focus, letters belong to it and not to the hotkeys.
    public bool IsTyping => IsOpen && menu.focusController?.focusedElement is TextField;

    /// Whether everything selected is a belt that can run both ways.
    public bool CanSwap
    {
        get
        {
            foreach (PlacedItem target in Targets)
            {
                if (target.Item.ConveyorKind != ConveyorKind.Reversible) return false;
            }
            return Targets.Count > 0;
        }
    }

    public PlacedItemMenu(VisualElement root, Action onMove, Action onPickUp, Action onBuy, Action onSell, Action onIndex,
        Action onSwap, Action<PlacedItem, Action<PlacedRecord>> onChange)
    {
        menu = root.Q("itemMenu");
        title = menu.Q<Label>("itemMenuTitle");
        move = menu.Q<Button>("menuMove");
        buy = menu.Q<Button>("menuBuy");
        sell = menu.Q<Button>("menuSell");
        index = menu.Q<Button>("menuIndex");
        swap = menu.Q<Button>("menuSwap");
        options = new PlacedItemOptions(menu.Q("menuOptions"), onChange);
        move.clicked += onMove;
        pickUp = menu.Q<Button>("menuPickUp");
        keys = new[]
        {
            (AddKey(move), GameControls.MenuMove),
            (AddKey(pickUp), GameControls.MenuPickUp),
            (AddKey(buy), GameControls.MenuBuyMore),
            (AddKey(sell), GameControls.MenuSell),
            (AddKey(index), GameControls.MenuIndex),
            (AddKey(swap), GameControls.MenuSwap),
        };
        pickUp.clicked += onPickUp;
        buy.clicked += onBuy;
        sell.clicked += onSell;
        index.clicked += onIndex;
        swap.clicked += onSwap;
        menu.RegisterCallback<GeometryChangedEvent>(_ => Reposition());
    }

    /// screenPosition is in pixels from the bottom left, like the mouse.
    public void Open(IReadOnlyList<PlacedItem> targets, Vector2 screenPosition)
    {
        Close();
        Targets = targets;
        IsOpen = true;
        anchor = RuntimePanelUtils.ScreenToPanel(menu.panel,
            new Vector2(screenPosition.x, UnityEngine.Screen.height - screenPosition.y));

        if (tierClass != null) menu.RemoveFromClassList(tierClass);
        tierClass = Target != null ? ItemText.TierClass(Target.Item.Tier) : "item-menu--many";
        menu.AddToClassList(tierClass);
        title.text = Target != null ? Target.Item.DisplayName : $"{targets.Count} items selected";
        move.text = Target != null ? "MOVE" : "MOVE ALL";
        pickUp.text = Target != null ? "PICK UP" : "PICK UP ALL";
        buy.EnableInClassList("hidden", Target == null || PlayerData.IsCreative);
        sell.EnableInClassList("hidden", Target == null || PlayerData.IsCreative);
        index.EnableInClassList("hidden", Target == null);
        swap.EnableInClassList("hidden", !CanSwap);
        swap.text = Target != null ? "SWAP DIRECTION" : "SWAP ALL";
        options.Show(Target);
        Refresh();
        UIMotion.SetShown(menu, true);
        Reposition();
    }

    /// Call every frame while open. Clicking beside a button clears the focus, including the
    /// click that opened the menu, and then the arrow keys and d-pad would do nothing.
    public void KeepFocus()
    {
        if (menu.focusController.focusedElement == null) move.Focus();
    }

    /// Shows which key or gamepad button does what.
    public void ShowKeys(bool gamepad)
    {
        foreach (var (label, control) in keys) label.text = GameControls.Name(control, gamepad);
    }

    public void Refresh()
    {
        if (!IsOpen || Target == null) return;
        ItemDefinition item = Target.Item;
        buy.SetEnabled(item.SoldInShop);
        buy.text = item.SoldInShop ? $"BUY MORE  {ItemText.Money(PlayerData.GetPrice(item))}" : "NOT SOLD";
        bool canSell = PlayerData.CanSell(item);
        sell.SetEnabled(canSell);
        sell.text = canSell ? $"SELL  +{ItemText.Money(PlayerData.GetSellPrice(item))}" : "KEEP YOUR LAST";
        buy.EnableInClassList("button--unavailable", item.SoldInShop && !PlayerData.CanAfford(PlayerData.GetPrice(item)));
    }

    /// Returns false if it was not open.
    public bool Close()
    {
        if (!IsOpen) return false;
        IsOpen = false;
        Targets = Array.Empty<PlacedItem>();
        // Otherwise Enter would still press the hidden button.
        (menu.focusController?.focusedElement as VisualElement)?.Blur();
        UIMotion.SetShown(menu, false);
        return true;
    }

    static Label AddKey(Button button)
    {
        var key = new Label { pickingMode = PickingMode.Ignore };
        key.AddToClassList("item-menu__key");
        button.Add(key);
        return key;
    }

    /// Beside the cursor, but always fully on screen.
    void Reposition()
    {
        if (!IsOpen || float.IsNaN(menu.layout.width)) return;
        Rect area = menu.parent.layout;
        float x = anchor.x + CursorGap;
        if (x + menu.layout.width > area.width - ScreenMargin) x = anchor.x - CursorGap - menu.layout.width;
        float y = Mathf.Min(anchor.y, area.height - ScreenMargin - menu.layout.height);
        menu.style.left = Mathf.Max(ScreenMargin, x);
        menu.style.top = Mathf.Max(ScreenMargin, y);
    }
}
