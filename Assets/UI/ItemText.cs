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
        if (double.IsPositiveInfinity(amount)) return "$∞";
        int suffix = 0;
        while (amount >= 1000 && suffix < Suffixes.Length - 1)
        {
            amount /= 1000;
            suffix++;
        }
        double shown = suffix == 0 ? Math.Floor(amount) : Math.Floor(amount * 100 + 1e-6) / 100;
        return "$" + shown.ToString("0.##", CultureInfo.InvariantCulture) + Suffixes[suffix];
    }

    /// How many the player has in the inventory.
    public static string Count(ItemDefinition item) => PlayerData.IsCreative ? "∞" : PlayerData.GetCount(item).ToString();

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

    /// Multiplier per unit. Big machines get a third decimal, or they would all look the same.
    static string Mpu(ItemDefinition item) =>
        item.Mpu.Value.ToString(item.Mpu < 0.1 ? "0.###" : "0.##", CultureInfo.InvariantCulture);

    /// What a machine does to ore, in numbers: at most three lines. The Shop, Inventory and Index all show these,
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
                yield return item.UpgradeKind switch
                {
                    UpgradeKind.Additive => ("Adds", "+" + Money(item.AddedValue)),
                    UpgradeKind.Stepped => ("Adds", $"+{Money(item.AddedValue)} up to {Money(item.ValueCap)}"),
                    _ => ("Multiplier", "×" + Number(item.ValueMultiplier)),
                };
                if (item.UpgradeKind != UpgradeKind.Stepped) yield return ("Limit -", item.UseLimit.ToString(CultureInfo.InvariantCulture));
                if (item.Mpu != null) yield return ("MPU", Mpu(item));
                break;
            case ItemTag.Conveyor when item.ConveyorKind != ConveyorKind.Plain:
                yield return ("Use", item.ConveyorKind switch
                {
                    ConveyorKind.Reversible => "Swaps direction",
                    ConveyorKind.Sender => "Sends ore by color",
                    ConveyorKind.Receiver => "Gets ore by color",
                    ConveyorKind.CountGate => "Splits by passes",
                    _ => "Splits by value or tag",
                });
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
