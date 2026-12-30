using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// Sells items and baseplate upgrades.
public class ShopScreen
{
    const int MaxAmount = 99;

    readonly List<ItemCard> cards = new();
    readonly ItemDetails details;
    readonly BaseplateUpgrades baseplate;
    readonly VisualElement container;
    readonly Label noMatch;
    readonly TextField search;
    readonly IntegerField amountField;
    readonly Label price;
    readonly Label upgradeInfo;
    readonly Button upgradeButton;
    ItemDefinition selected;
    int amount = 1;

    public ItemFilters Filters { get; }

    public ShopScreen(VisualElement root, ScrollView popout, BaseplateUpgrades baseplate, Action<ItemDefinition> onShowInIndex)
    {
        this.baseplate = baseplate;
        details = new ItemDetails(root);
        details.ReturnOn(NavigationMoveEvent.Direction.Right, () => cards.Find(c => c.Item == selected));
        details.Action.clicked += BuySelected;
        price = root.Q<Label>("price");
        root.Q<Button>("showInIndex").clicked += () => onShowInIndex(selected);
        root.Q<Button>("less").clicked += () => SetAmount(amount - 1);
        root.Q<Button>("more").clicked += () => SetAmount(amount + 1);
        amountField = root.Q<IntegerField>("amount");
        amountField.maxLength = 2;
        UIMotion.PrepareTyping(amountField, details.Action.Focus);
        amountField.RegisterValueChangedCallback(evt =>
        {
            amount = Mathf.Clamp(evt.newValue, 1, MaxAmount);
            Refresh();
        });
        // Only when done, so the field can be empty for a moment while typing.
        amountField.RegisterCallback<FocusOutEvent>(_ => SetAmount(amount));
        search = root.Q<TextField>("search");
        UIMotion.PrepareTyping(search, FocusSelected);
        search.RegisterValueChangedCallback(_ => ApplyFilters());
        upgradeInfo = root.Q<Label>("upgradeInfo");
        upgradeButton = root.Q<Button>("upgradeButton");
        upgradeButton.clicked += BuyUpgrade;

        var grid = root.Q<ScrollView>("grid");
        noMatch = root.Q<Label>("noMatch");
        container = root.Q("cards");
        foreach (ItemDefinition item in ItemCatalog.All)
        {
            if (!item.SoldInShop) continue;
            var card = new ItemCard(item, Select, details.Action.Focus, BuySelected);
            UIMotion.ScrollToOnNavigate(grid, card);
            cards.Add(card);
            container.Add(card);
        }
        Filters = new ItemFilters(popout, root.Q<Button>("filters"), cards.Select(c => c.Item).ToList(),
            new[] { ItemSort.Tier, ItemSort.Name, ItemSort.Price, ItemSort.Mpu }, ApplyFilters, root.Q("tabs"));
        ShowPrices();
    }

    /// Call again when the settings write numbers in another way.
    public void ShowPrices()
    {
        foreach (ItemCard card in cards) card.SetBadge(ItemText.Money(PlayerData.GetPrice(card.Item)));
    }

    public void Open()
    {
        ApplyFilters();
        FocusSelected();
    }

    void FocusSelected() => cards.Find(c => c.Item == selected)?.Focus();

    bool IsVisible(ItemDefinition item) => Filters.Matches(item) && ItemText.Finds(search.value, item);

    void ApplyFilters()
    {
        Filters.Arrange(cards, container);
        ItemDefinition first = null;
        foreach (ItemCard card in container.Children().Cast<ItemCard>())
        {
            bool visible = IsVisible(card.Item);
            card.EnableInClassList("hidden", !visible);
            if (visible && first == null) first = card.Item;
        }
        noMatch.EnableInClassList("hidden", first != null);
        details.SetMessage("");
        if (selected == null || !IsVisible(selected)) Select(first);
        Refresh();
    }

    public void Refresh()
    {
        foreach (ItemCard card in cards)
        {
            card.SetSelected(card.Item == selected);
            card.SetAffordable(PlayerData.CanAfford(PlayerData.GetPrice(card.Item)));
        }

        details.Show(selected);
        if (selected != null)
        {
            double each = PlayerData.GetPrice(selected);
            bool affordable = PlayerData.CanAfford(each * amount);
            price.text = ItemText.Money(each);
            price.EnableInClassList("shop__price--unaffordable", !PlayerData.CanAfford(each));
            details.Action.text = affordable ? $"BUY  {ItemText.Money(each * amount)}" : "CAN'T AFFORD";
            details.Action.EnableInClassList("button--unavailable", !affordable);
            // Nothing to buy when there is no end to what the player has.
            details.Action.SetEnabled(!PlayerData.IsCreative);
            if (PlayerData.IsCreative) details.Action.text = "UNLIMITED";
        }

        bool available = baseplate.IsAvailable;
        upgradeInfo.text = available
            ? $"{baseplate.CurrentSize} × {baseplate.CurrentSize} m  to  {baseplate.NextSize} × {baseplate.NextSize} m"
            : $"{baseplate.CurrentSize} × {baseplate.CurrentSize} m, the largest size";
        upgradeButton.SetEnabled(available);
        upgradeButton.text = available ? $"UPGRADE  {ItemText.Money(baseplate.Price)}" : "MAX SIZE";
        upgradeButton.EnableInClassList("button--unavailable", available && !PlayerData.CanAfford(baseplate.Price));
    }

    void Select(ItemDefinition item)
    {
        if (item == selected) return;
        selected = item;
        details.SetMessage("");
        SetAmount(1);
    }

    void SetAmount(int value)
    {
        amount = Mathf.Clamp(value, 1, MaxAmount);
        amountField.SetValueWithoutNotify(amount);
        Refresh();
    }

    void BuySelected()
    {
        if (selected == null || PlayerData.IsCreative) return;
        if (PlayerData.TryBuy(selected, amount))
        {
            GameAudio.Play(Sound.Buy);
            details.SetMessage($"Bought {amount}. You own {PlayerData.GetCount(selected)}.");
        }
        else
        {
            ShowShortfall(PlayerData.GetPrice(selected) * amount);
        }
    }

    void BuyUpgrade()
    {
        double price = baseplate.Price;
        if (baseplate.TryBuy())
        {
            GameAudio.Play(Sound.PlateUpgrade);
            details.SetMessage($"Baseplate upgraded to {baseplate.CurrentSize} × {baseplate.CurrentSize} m.");
            // The price text was updated before the plate grew.
            Refresh();
        }
        else
        {
            ShowShortfall(price);
        }
    }

    void ShowShortfall(double price)
    {
        GameAudio.Play(Sound.Error);
        details.SetMessage(ItemText.Shortfall(price), true);
    }
}
