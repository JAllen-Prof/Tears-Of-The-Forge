using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

/// Shows the items the player owns, stacked by type.
public class InventoryScreen
{
    readonly List<ItemCard> cards = new();
    readonly ItemDetails details;
    readonly VisualElement container;
    readonly Label empty;
    readonly Label noMatch;
    readonly Func<bool> canPlace;
    readonly Action<ItemDefinition> onPlace;
    ItemDefinition selected;

    public ItemFilters Filters { get; }

    /// canPlace says whether anything is ready to handle onPlace.
    public InventoryScreen(VisualElement root, ScrollView popout, Func<bool> canPlace, Action<ItemDefinition> onPlace,
        Action<ItemDefinition> onShowInIndex)
    {
        this.canPlace = canPlace;
        this.onPlace = onPlace;
        details = new ItemDetails(root);
        details.ReturnOn(NavigationMoveEvent.Direction.Up, () => FindCard(selected));
        details.Action.text = "PLACE";
        details.Action.clicked += PlaceSelected;
        empty = root.Q<Label>("empty");
        noMatch = root.Q<Label>("noMatch");

        // One card per item, hidden while none are owned. Keeping them means that a change
        // in money or counts never drops the focus or the scroll position.
        var grid = root.Q<ScrollView>("grid");
        container = root.Q("cards");
        foreach (ItemDefinition item in ItemCatalog.All)
        {
            var card = new ItemCard(item, Select, details.Action.Focus, PlaceSelected, () => onShowInIndex(item));
            UIMotion.ScrollToOnNavigate(grid, card);
            cards.Add(card);
            container.Add(card);
        }
        Filters = new ItemFilters(popout, root.Q<Button>("filters"), ItemCatalog.All.ToList(),
            new[] { ItemSort.Tier, ItemSort.Name, ItemSort.Amount, ItemSort.Mpu }, Refresh);
    }

    public void Open()
    {
        Refresh();
        FindCard(selected)?.Focus();
    }

    public void Refresh()
    {
        Filters.Arrange(cards, container);
        bool ownsAny = false;
        ItemDefinition first = null;
        foreach (ItemCard card in container.Children().Cast<ItemCard>())
        {
            int count = PlayerData.GetCount(card.Item);
            bool visible = count > 0 && Filters.Matches(card.Item);
            card.EnableInClassList("hidden", !visible);
            card.SetBadge("x" + ItemText.Count(card.Item));
            ownsAny |= count > 0;
            if (visible && first == null) first = card.Item;
        }

        empty.EnableInClassList("hidden", ownsAny);
        noMatch.EnableInClassList("hidden", !ownsAny || first != null);
        if (selected == null || PlayerData.GetCount(selected) == 0 || !Filters.Matches(selected)) selected = first;
        ShowSelection();
    }

    ItemCard FindCard(ItemDefinition item) => cards.Find(c => c.Item == item);

    void Select(ItemDefinition item)
    {
        selected = item;
        ShowSelection();
    }

    void ShowSelection()
    {
        foreach (ItemCard card in cards) card.SetSelected(card.Item == selected);
        details.Show(selected);
        details.Action.SetEnabled(canPlace());
    }

    void PlaceSelected()
    {
        if (selected != null && canPlace() && PlayerData.GetCount(selected) > 0) onPlace(selected);
    }
}
