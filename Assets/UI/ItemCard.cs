using System;
using UnityEngine;
using UnityEngine.UIElements;

/// One item in the Shop or Inventory grid.
public class ItemCard : Button
{
    const float DoubleClickTime = 0.4f;
    // A right-click that moves further is a drag, and does nothing here.
    const float ClickTolerance = 8f;

    static ItemCard lastClicked;
    static float lastClickTime;

    readonly Label badge;

    public ItemDefinition Item { get; }

    /// onConfirm runs when the card is confirmed with the keyboard or a gamepad.
    /// onDoubleClick runs on the second click only; the first one just selects.
    public ItemCard(ItemDefinition item, Action<ItemDefinition> onSelect, Action onConfirm, Action onDoubleClick, Action onRightClick = null)
    {
        Item = item;
        name = item.Id;
        AddToClassList("card");
        AddToClassList(ItemText.TierClass(item.Tier));

        var picture = new TierPicture(false) { Image = item.Icon };
        picture.AddToClassList("card__picture");
        Add(picture);
        badge = AddLabel("", "card__badge");
        AddLabel(item.DisplayName, "card__name");
        AddLabel(ItemText.Tag(item.Tag), "card__tag").AddToClassList("tier-fill");

        clicked += () => onSelect(item);
        // Moving with the keyboard or a gamepad selects too.
        RegisterCallback<FocusInEvent>(_ => onSelect(item));
        RegisterCallback<NavigationSubmitEvent>(_ => onConfirm());
        RegisterCallback<ClickEvent>(_ =>
        {
            // Timed here because ClickEvent.clickCount sometimes misses a double-click.
            bool isSecond = lastClicked == this && Time.realtimeSinceStartup - lastClickTime < DoubleClickTime;
            lastClicked = isSecond ? null : this;
            lastClickTime = Time.realtimeSinceStartup;
            if (isSecond) onDoubleClick();
        });
        if (onRightClick != null) ListenForRightClick(onRightClick);
    }

    void ListenForRightClick(Action onRightClick)
    {
        const int right = 1;
        Vector2? pressedAt = null;
        RegisterCallback<PointerDownEvent>(evt => pressedAt = evt.button == right ? evt.position : null);
        RegisterCallback<PointerLeaveEvent>(_ => pressedAt = null);
        RegisterCallback<PointerUpEvent>(evt =>
        {
            bool isClick = evt.button == right && pressedAt is Vector2 start
                && ((Vector2)evt.position - start).sqrMagnitude <= ClickTolerance * ClickTolerance;
            pressedAt = null;
            if (isClick) onRightClick();
        });
    }

    public void SetBadge(string text) => badge.text = text;

    public void SetSelected(bool selected) => EnableInClassList("card--selected", selected);

    public void SetAffordable(bool affordable) => EnableInClassList("card--unaffordable", !affordable);

    Label AddLabel(string text, string className)
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(className);
        Add(label);
        return label;
    }
}
