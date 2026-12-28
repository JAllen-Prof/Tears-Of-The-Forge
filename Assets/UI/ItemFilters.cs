using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

public enum ItemSort
{
    Tier,
    Name,
    Price,
    Amount,
    Mpu,
}

/// The tab that pops out beside the Inventory or Shop: sort order, category and tier.
public class ItemFilters
{
    readonly ScrollView popout;
    readonly Button toggle;
    readonly Action onChange;
    readonly bool categoriesShown;
    readonly List<(Button button, ItemSort sort)> sortButtons = new();
    readonly List<(Button button, ItemTag? tag)> tagButtons = new();
    readonly List<(Button button, ItemTier tier)> tierButtons = new();
    ItemSort sort = ItemSort.Tier;
    bool reversed;
    ItemTag? tagFilter;
    ItemTier? tierFilter;
    VisualElement group;

    public bool IsOpen { get; private set; }

    /// Raised when the tab pops out. There is room for only one at a time.
    public event Action Opened;

    /// toggle opens and closes the popout. items are all the items the screen could ever show;
    /// choices without any are greyed out. The categories go into tabs instead of the popout, if given.
    public ItemFilters(ScrollView popout, Button toggle, IReadOnlyCollection<ItemDefinition> items, ItemSort[] sorts, Action onChange, VisualElement tabs = null)
    {
        this.popout = popout;
        this.toggle = toggle;
        toggle.clicked += () => SetOpen(!IsOpen);
        this.onChange = onChange;

        AddGroup("SORT BY");
        foreach (ItemSort choice in sorts)
        {
            Button button = AddButton("sort" + choice, "", () =>
            {
                // Choosing the same order again turns it around.
                reversed = sort == choice && !reversed;
                sort = choice;
            });
            sortButtons.Add((button, choice));
        }

        categoriesShown = tabs != null;
        if (categoriesShown) group = tabs;
        else AddGroup("CATEGORY");
        Button all = AddButton("categoryAll", "ALL", () => tagFilter = null);
        all.AddToClassList("side-button--plain");
        tagButtons.Add((all, null));
        foreach (ItemTag tag in Enum.GetValues(typeof(ItemTag)))
        {
            Button button = AddButton("category" + tag, ItemText.Category(tag), () => tagFilter = tagFilter == tag ? null : tag);
            button.AddToClassList("category-" + tag.ToString().ToLowerInvariant());
            ItemDefinition example = items.FirstOrDefault(i => i.Tag == tag);
            var icon = new Image { image = example != null ? example.Icon : null, pickingMode = PickingMode.Ignore };
            icon.AddToClassList("side-button__icon");
            button.Add(icon);
            button.EnableInClassList("side-button--plain", example == null);
            button.SetEnabled(example != null);
            tagButtons.Add((button, tag));
        }

        AddGroup("TIERS");
        foreach (ItemTier tier in Enum.GetValues(typeof(ItemTier)))
        {
            Button button = AddButton("tier" + tier, tier.ToString().ToUpperInvariant(), () => tierFilter = tierFilter == tier ? null : tier);
            button.AddToClassList("side-button--tier");
            button.AddToClassList("tier-fill");
            button.AddToClassList(ItemText.TierClass(tier));
            button.SetEnabled(items.Any(i => i.Tier == tier));
            tierButtons.Add((button, tier));
        }
        ShowState();
    }

    public void SetOpen(bool open)
    {
        if (IsOpen == open) return;
        IsOpen = open;
        UIMotion.SetShown(popout, open);
        ShowState();
        if (!open) return;
        Opened?.Invoke();
        popout.scrollOffset = UnityEngine.Vector2.zero;
        sortButtons.Find(b => b.sort == sort).button.Focus();
    }

    /// Closes the popout and gives the focus back to its button. Returns false if it was closed.
    public bool Close()
    {
        if (!IsOpen) return false;
        SetOpen(false);
        toggle.Focus();
        return true;
    }

    public bool Matches(ItemDefinition item) =>
        (tagFilter == null || item.Tag == tagFilter) && (tierFilter == null || item.Tier == tierFilter);

    /// Puts the cards in the chosen order. Equal ones keep the catalogue's order: tier, then price.
    public void Arrange(List<ItemCard> cards, VisualElement container)
    {
        var order = new Dictionary<VisualElement, int>();
        for (int i = 0; i < cards.Count; i++) order[cards[i]] = i;
        container.Sort((a, b) =>
        {
            ItemDefinition first = ((ItemCard)a).Item, second = ((ItemCard)b).Item;
            // Items without a multiplier come last in both directions.
            if (sort == ItemSort.Mpu && first.Mpu.HasValue != second.Mpu.HasValue) return first.Mpu.HasValue ? -1 : 1;
            int result = Compare(first, second);
            if (reversed) result = -result;
            return result != 0 ? result : order[a].CompareTo(order[b]);
        });
    }

    int Compare(ItemDefinition a, ItemDefinition b) => sort switch
    {
        ItemSort.Name => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase),
        ItemSort.Price => a.BasePrice.CompareTo(b.BasePrice),
        // Most first.
        ItemSort.Amount => PlayerData.GetCount(b).CompareTo(PlayerData.GetCount(a)),
        ItemSort.Mpu => Nullable.Compare(b.Mpu, a.Mpu),
        _ => a.Tier.CompareTo(b.Tier),
    };

    void AddGroup(string text)
    {
        var box = new VisualElement();
        box.AddToClassList("panel");
        box.AddToClassList("popout__group");
        var title = new Label(text);
        title.AddToClassList("popout__title");
        box.Add(title);
        group = new VisualElement();
        group.AddToClassList("popout__buttons");
        box.Add(group);
        popout.Add(box);
    }

    Button AddButton(string name, string text, Action onClick)
    {
        var button = new Button { name = name, text = text };
        button.AddToClassList("side-button");
        button.clicked += () =>
        {
            onClick();
            ShowState();
            onChange();
        };
        group.Add(button);
        if (popout.Contains(button)) UIMotion.ScrollToOnNavigate(popout, button);
        return button;
    }

    void ShowState()
    {
        // The count shows that something is hidden, also while the popout is closed.
        int active = (tagFilter != null && !categoriesShown ? 1 : 0) + (tierFilter != null ? 1 : 0);
        toggle.text = active == 0 ? "FILTERS" : $"FILTERS  {active}";
        toggle.EnableInClassList("filter-toggle--on", IsOpen || active > 0);
        foreach (var (button, choice) in sortButtons)
        {
            string arrow = choice != sort ? "" : reversed ? "↑  " : "↓  ";
            button.text = arrow + choice.ToString().ToUpperInvariant();
            button.EnableInClassList("side-button--on", choice == sort);
        }
        foreach (var (button, tag) in tagButtons) button.EnableInClassList("side-button--on", tag == tagFilter);
        foreach (var (button, tier) in tierButtons) button.EnableInClassList("side-button--on", tier == tierFilter);
    }
}
