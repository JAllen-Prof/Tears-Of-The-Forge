using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// Turns item stats, money and playtime into the text shown on every screen.
public static class ItemText
{
    static readonly string[] Suffixes = { "", "K", "M", "B", "T", "Qd", "Qn", "Sx", "Sp", "Oc", "No", "Dc" };

    /// For example $950, $2.5K or $1.25M. Rounds down, so it never shows more than there is.
    public static string Money(double amount)
    {
        int suffix = 0;
        while (amount >= 1000 && suffix < Suffixes.Length - 1)
        {
            amount /= 1000;
            suffix++;
        }
        double shown = suffix == 0 ? Math.Floor(amount) : Math.Floor(amount * 100 + 1e-6) / 100;
        return "$" + shown.ToString("0.##", CultureInfo.InvariantCulture) + Suffixes[suffix];
    }

    /// For example 12m or 3h 12m.
    public static string Playtime(double seconds)
    {
        long minutes = (long)(seconds / 60);
        return minutes < 60 ? $"{minutes}m" : $"{minutes / 60}h {minutes % 60}m";
    }

    public static string Shortfall(double price) =>
        $"Not enough money. You need {Money(price - PlayerData.Money)} more.";

    public static string Speed(ItemDefinition item) => item.ConveyorSpeed is float speed
        ? speed.ToString("0.##", CultureInfo.InvariantCulture) + " m/s"
        : "—";

    public static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    /// What a machine does to ore, in numbers: at most two lines. The Shop, Inventory and Index all show these,
    /// so descriptions don't need to.
    public static IEnumerable<(string label, string value)> Stats(ItemDefinition item)
    {
        switch (item.Tag)
        {
            case ItemTag.Mine:
                yield return ("Ore Value", Money(item.OreValue));
                yield return ("Time per Ore", Number(item.SecondsPerOre) + " s");
                break;
            case ItemTag.Upgrader:
                yield return ("Ore Value Multiplier", "×" + Number(item.ValueMultiplier));
                yield return ("Limit per Ore", $"{item.UseLimit} of this kind");
                break;
            case ItemTag.Processor:
                yield return ("Pays", item.SellMultiplier == 1 ? "The ore's full value" : $"×{Number(item.SellMultiplier)} the ore's value");
                break;
        }
    }

    public static string Size(Vector2Int cells) => $"{cells.x} × {cells.y} cells";

    public static string Tier(ItemTier tier) => $"TIER {(int)tier}  {tier.ToString().ToUpperInvariant()}";

    public static string Tag(ItemTag tag) => tag.ToString().ToUpperInvariant();

    /// For search fields. An empty search finds everything.
    public static bool Finds(string search, ItemDefinition item) =>
        string.IsNullOrWhiteSpace(search) || item.DisplayName.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase);

    public static string Category(ItemTag tag) => Tag(tag) + "S";

    /// USS class that sets the --tier colour for an element and its children.
    public static string TierClass(ItemTier tier) => "tier-" + tier.ToString().ToLowerInvariant();
}
