using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// A catalogue of every item in the game: a list to pick from, and all there is to know about the picked item.
public class IndexScreen
{
    const int MaxRelated = 8;

    readonly List<ItemCard> cards = new();
    readonly VisualElement inspect;
    readonly ScrollView stats;
    readonly TextField search;
    readonly Label empty;
    readonly Label progress;
    readonly Label status;
    ItemTag? tagFilter;
    ItemTier? tierFilter;
    ItemDefinition selected;
    readonly VisualElement screen;
    readonly Label textSize;
    string tierClass;
    string sizeClass;
    // These two change while the screen is open.
    Label inInventory;
    Label onBaseplate;

    public IndexScreen(VisualElement root)
    {
        screen = root;
        VisualElement size = root.Q("textSize");
        textSize = size.Q<Label>("value");
        size.Q<Button>("previous").clicked += () => StepTextSize(-1);
        size.Q<Button>("next").clicked += () => StepTextSize(1);
        inspect = root.Q("inspect");
        UIMotion.Flow(inspect.Q("inspectTier"));
        stats = root.Q<ScrollView>("stats");
        empty = root.Q<Label>("empty");
        progress = root.Q<Label>("progress");
        status = root.Q<Label>("inspectStatus");
        search = root.Q<TextField>("search");
        UIMotion.PrepareTyping(search, FocusSelected);
        search.RegisterValueChangedCallback(_ => ApplyFilters());
        SetUpFilter<ItemTag>(root.Q("tagFilter"), value => tagFilter = value);
        SetUpFilter<ItemTier>(root.Q("tierFilter"), value => tierFilter = value);

        var grid = root.Q<ScrollView>("grid");
        VisualElement container = root.Q("cards");
        foreach (ItemDefinition item in ItemCatalog.All)
        {
            var card = new ItemCard(item, Inspect, FocusRelated, () => { });
            card.SetBadge("#" + Number(item));
            UIMotion.ScrollToOnNavigate(grid, card);
            cards.Add(card);
            container.Add(card);
        }
    }

    public void Open()
    {
        // It can also be changed in the settings.
        ShowTextSize();
        // Keeps the item the Shop asked for, even if a filter hides it in the list.
        if (selected == null) Inspect(ItemCatalog.All[0]);
        Refresh();
        FocusSelected();
    }

    /// Picks an item before the screen opens.
    public void Preselect(ItemDefinition item)
    {
        search.value = "";
        Inspect(item);
    }

    public void Refresh()
    {
        int discovered = 0;
        foreach (ItemCard card in cards)
        {
            bool known = PlayerData.IsDiscovered(card.Item);
            if (known) discovered++;
            card.EnableInClassList("card--unknown", !known);
        }
        progress.text = $"{discovered} of {cards.Count} discovered";
        if (selected == null) return;
        inInventory.text = ItemText.Count(selected);
        onBaseplate.text = PlayerData.GetPlacedCount(selected).ToString();
        status.text = PlayerData.IsDiscovered(selected) ? "DISCOVERED" : "NOT BOUGHT YET";
    }

    void StepTextSize(int direction)
    {
        GameSetting setting = GameSettings.IndexTextSize;
        GameSettings.Change(setting, setting.Value + direction);
        ShowTextSize();
    }

    void ShowTextSize()
    {
        if (sizeClass != null) screen.RemoveFromClassList(sizeClass);
        sizeClass = "index-text-" + GameSettings.IndexTextPercent;
        screen.AddToClassList(sizeClass);
        textSize.text = GameSettings.IndexTextPercent + "%";
    }

    static int Number(ItemDefinition item)
    {
        for (int i = 0; i < ItemCatalog.All.Count; i++)
        {
            if (ItemCatalog.All[i] == item) return i + 1;
        }
        return 0;
    }

    bool IsVisible(ItemDefinition item) => ItemText.Finds(search.value, item)
        && (tagFilter == null || item.Tag == tagFilter) && (tierFilter == null || item.Tier == tierFilter);

    void ApplyFilters()
    {
        ItemDefinition first = null;
        foreach (ItemCard card in cards)
        {
            bool visible = IsVisible(card.Item);
            card.EnableInClassList("hidden", !visible);
            if (visible && first == null) first = card.Item;
        }
        empty.EnableInClassList("hidden", first != null);
        // With no matches the last item stays on show.
        if (first != null && (selected == null || !IsVisible(selected))) Inspect(first);
        Refresh();
    }

    void FocusSelected() => cards.Find(c => c.Item == selected)?.Focus();

    void FocusRelated() => stats.Q<Button>(className: "related")?.Focus();

    void Inspect(ItemDefinition item)
    {
        if (item == selected) return;
        selected = item;
        foreach (ItemCard card in cards) card.SetSelected(card.Item == item);

        if (tierClass != null) inspect.RemoveFromClassList(tierClass);
        tierClass = ItemText.TierClass(item.Tier);
        inspect.AddToClassList(tierClass);
        inspect.Q<Label>("inspectTitle").text = $"INSPECT  #{Number(item)}";
        inspect.Q<TierPicture>("inspectIcon").Image = item.Icon;
        inspect.Q<Label>("inspectName").text = item.DisplayName;
        inspect.Q<Label>("inspectTier").text = ItemText.Tier(item.Tier);
        inspect.Q<Label>("inspectTag").text = ItemText.Tag(item.Tag);
        inspect.Q<Label>("inspectSize").text = ItemText.Size(item.Footprint);

        stats.Clear();
        stats.scrollOffset = Vector2.zero;
        AddStatistics(item);
        AddRules(item);
        AddRelated(item);
        Refresh();
    }

    void AddStatistics(ItemDefinition item)
    {
        AddTitle("BASIC STATISTICS");
        VisualElement box = AddBox();
        AddRow(box, "Description", item.Description);

        box = AddBox();
        AddRow(box, "Price", item.SoldInShop ? ItemText.Money(PlayerData.GetPrice(item)) : "Not sold in the shop");
        AddRow(box, "Sells For", ItemText.Money(PlayerData.GetSellPrice(item)));

        box = AddBox();
        AddRow(box, "Conveyor Speed", ItemText.Speed(item));
        foreach ((string label, string value) in ItemText.Stats(item)) AddRow(box, label, value);
        if (item.Tag == ItemTag.Mine) AddRow(box, "Ore Value per Minute", ItemText.Money(item.OreValue * 60 / item.SecondsPerOre));

        box = AddBox();
        inInventory = AddRow(box, "In Your Inventory", "");
        onBaseplate = AddRow(box, "On the Baseplate", "");
    }

    void AddRules(ItemDefinition item)
    {
        if (!item.AlwaysOwned) return;
        AddTitle("SPECIAL TAGS");
        AddRow(AddBox(), "Always Owned", "You always have at least one. Your last one can't be sold.");
    }

    /// The same kind of item first, then others of the same tier.
    void AddRelated(ItemDefinition item)
    {
        List<ItemDefinition> related = ItemCatalog.All
            .Where(i => i != item && (i.Tag == item.Tag || i.Tier == item.Tier))
            .OrderBy(i => i.Tag == item.Tag ? 0 : 1).Take(MaxRelated).ToList();
        if (related.Count == 0) return;
        AddTitle("RELATED ITEMS");
        VisualElement box = AddBox();
        box.AddToClassList("inspect__related");
        foreach (ItemDefinition other in related)
        {
            var button = new Button { name = other.Id };
            button.AddToClassList("related");
            button.AddToClassList(ItemText.TierClass(other.Tier));
            var picture = new TierPicture(false) { Image = other.Icon };
            picture.AddToClassList("related__picture");
            button.Add(picture);
            var label = new Label(other.DisplayName) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("related__name");
            button.Add(label);
            button.clicked += () =>
            {
                Inspect(other);
                // This button is gone now. If a filter hides the item in the list, stay among the related ones.
                if (IsVisible(other)) FocusSelected();
                else FocusRelated();
            };
            UIMotion.ScrollToOnNavigate(stats, button);
            box.Add(button);
        }
    }

    void AddTitle(string text)
    {
        var title = new Label(text);
        title.AddToClassList("inspect__title");
        stats.Add(title);
        var line = new VisualElement();
        line.AddToClassList("inspect__line");
        line.AddToClassList("tier-fill");
        UIMotion.Flow(line);
        stats.Add(line);
    }

    VisualElement AddBox()
    {
        var box = new VisualElement();
        box.AddToClassList("inspect__box");
        stats.Add(box);
        return box;
    }

    static Label AddRow(VisualElement box, string name, string text)
    {
        var row = new VisualElement();
        row.AddToClassList("inspect__row");
        var label = new Label(name);
        label.AddToClassList("inspect__label");
        row.Add(label);
        var value = new Label(text) { name = name };
        value.AddToClassList("inspect__value");
        row.Add(value);
        box.Add(row);
        return value;
    }


    void SetUpFilter<T>(VisualElement root, Action<T?> onChange) where T : struct, Enum
    {
        var values = (T[])Enum.GetValues(typeof(T));
        var label = root.Q<Label>("value");
        int index = -1; // -1 is "All"

        void Step(int direction)
        {
            int choices = values.Length + 1;
            index = (index + 1 + direction + choices) % choices - 1;
            label.text = index < 0 ? "All" : values[index].ToString();
            onChange(index < 0 ? null : values[index]);
            ApplyFilters();
        }

        root.Q<Button>("previous").clicked += () => Step(-1);
        root.Q<Button>("next").clicked += () => Step(1);
        label.text = "All";
    }
}
