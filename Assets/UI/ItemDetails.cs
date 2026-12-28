using System;
using UnityEngine.UIElements;

/// The part of the Shop and Inventory that describes the selected item.
public class ItemDetails
{
    readonly VisualElement content;
    readonly Label placeholder;
    readonly TierPicture icon;
    readonly Label count;
    readonly Label itemName;
    readonly Label tier;
    readonly Label tag;
    readonly Label size;
    readonly Label speed;
    readonly VisualElement stats;
    readonly Label description;
    readonly Label message;
    string tierClass;

    public Button Action { get; }

    public ItemDetails(VisualElement root)
    {
        content = root.Q("detailsContent");
        placeholder = root.Q<Label>("detailsPlaceholder");
        icon = root.Q<TierPicture>("detailsIcon");
        count = root.Q<Label>("detailsCount");
        itemName = root.Q<Label>("detailsName");
        tier = root.Q<Label>("detailsTier");
        UIMotion.Flow(tier);
        tag = root.Q<Label>("detailsTag");
        size = root.Q<Label>("detailsSize");
        speed = root.Q<Label>("detailsSpeed");
        stats = root.Q("detailsStats");
        description = root.Q<Label>("detailsDescription");
        message = root.Q<Label>("detailsMessage");
        Action = root.Q<Button>("detailsAction");
    }

    /// Makes one direction on the action button go back to the selected card, for keyboard and gamepad.
    public void ReturnOn(NavigationMoveEvent.Direction direction, Func<VisualElement> getTarget)
    {
        Action.RegisterCallback<NavigationMoveEvent>(evt =>
        {
            if (evt.direction != direction) return;
            getTarget()?.Focus();
            Action.focusController.IgnoreEvent(evt);
            evt.StopPropagation();
        });
    }

    public void Show(ItemDefinition item)
    {
        content.EnableInClassList("hidden", item == null);
        placeholder.EnableInClassList("hidden", item != null);
        if (item == null) return;

        if (tierClass != null) content.RemoveFromClassList(tierClass);
        tierClass = ItemText.TierClass(item.Tier);
        content.AddToClassList(tierClass);

        icon.Image = item.Icon;
        count.text = "x" + PlayerData.GetCount(item);
        itemName.text = item.DisplayName;
        tier.text = ItemText.Tier(item.Tier);
        // The Shop leaves these three to the Index, but shows the speed of a conveyor below.
        if (tag != null) tag.text = ItemText.Tag(item.Tag);
        if (size != null) size.text = ItemText.Size(item.Footprint);
        if (speed != null) speed.text = ItemText.Speed(item);
        description.text = item.Description;

        stats.Clear();
        if (speed == null && item.Tag == ItemTag.Conveyor) AddStat("Speed", ItemText.Speed(item));
        foreach ((string label, string value) in ItemText.Stats(item)) AddStat(label, value);
        stats.EnableInClassList("stats--empty", stats.childCount == 0);
    }

    void AddStat(string label, string value)
    {
        var row = new VisualElement();
        row.AddToClassList("stat");
        var name = new Label(label);
        name.AddToClassList("stat__label");
        row.Add(name);
        var text = new Label(value);
        text.AddToClassList("stat__value");
        row.Add(text);
        stats.Add(row);
    }

    public void SetMessage(string text, bool isError = false)
    {
        message.text = text;
        message.EnableInClassList("message--error", isError);
    }
}
