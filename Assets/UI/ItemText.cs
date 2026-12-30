using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// Turns item stats, money and playtime into the text shown on every screen.
public static class ItemText
{
    static readonly string[] Suffixes = { "", "K", "M", "B", "T", "Qd", "Qn", "Sx", "Sp", "Oc", "No", "Dc" };

    /// For example $950, $2.5K or $1.25M, or $2.5e3 and $1.25e6 in scientific notation. Rounds down, so it never shows
    /// more than there is.
    public static string Money(double amount)
    {
        if (double.IsPositiveInfinity(amount)) return "$∞";
        if (GameSettings.IsScientific && amount >= 1000) return Scientific(amount);
        int suffix = 0;
        while (amount >= 1000 && suffix < Suffixes.Length - 1)
        {
            amount /= 1000;
            suffix++;
        }
        double shown = suffix == 0 ? Math.Floor(amount) : Math.Floor(amount * 100 + 1e-6) / 100;
        return "$" + shown.ToString("0.##", CultureInfo.InvariantCulture) + Suffixes[suffix];
    }

    static string Scientific(double amount)
    {
        int exponent = (int)Math.Floor(Math.Log10(amount));
        double shown = Math.Floor(amount / Math.Pow(10, exponent) * 100 + 1e-6) / 100;
        // The logarithm can be a hair off at a power of ten.
        if (shown >= 10)
        {
            shown /= 10;
            exponent++;
        }
        return "$" + shown.ToString("0.##", CultureInfo.InvariantCulture) + "e" + exponent.ToString(CultureInfo.InvariantCulture);
    }

    /// Reads money both ways Money writes it, in capitals or not: 950, $2.5K, 1.25qn or 2.5e6. False if it is anything else.
    public static bool TryParseMoney(string text, out double amount)
    {
        amount = 0;
        text = (text ?? "").Replace("$", "").Replace(",", "").Replace(" ", "");
        if (text != "" && char.IsDigit(text[^1])
            && double.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out amount))
        {
            return !double.IsInfinity(amount);
        }
        int letters = 0;
        while (letters < text.Length && !char.IsLetter(text[letters])) letters++;
        string suffix = text.Substring(letters);
        int power = Array.FindIndex(Suffixes, s => s.Equals(suffix, StringComparison.OrdinalIgnoreCase));
        if (power < 0 || !double.TryParse(text.Substring(0, letters), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount)) return false;
        amount *= Math.Pow(1000, power);
        return true;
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
            case ItemTag.Mobility:
                string power = Number(item.MobilityPower);
                yield return item.MobilityKind switch
                {
                    MobilityKind.Spring => ("Throws You", power + " m up"),
                    MobilityKind.Boost => ("Pushes You", power + " m/s"),
                    MobilityKind.Slingshot => ("Throws You", power + " m forward"),
                    MobilityKind.Updraft => ("Lifts You", power + " m up"),
                    MobilityKind.Blink => ("Takes You", "To the next one"),
                    MobilityKind.SpeedInfuser => ("Your Speed", $"×{power}, for good"),
                    MobilityKind.JumpInfuser => ("Your Jump", $"×{power}, for good"),
                    _ => ("Speed and Jump", "Back to normal"),
                };
                break;
        }
    }

    public static string Size(Vector2Int cells) => $"{cells.x} × {cells.y} cells";

    public static string Tier(ItemTier tier) => $"TIER {(int)tier}  {tier.ToString().ToUpperInvariant()}";

    public static string Tag(ItemTag tag) => tag.ToString().ToUpperInvariant();

    /// For search fields. An empty search finds everything.
    public static bool Finds(string search, ItemDefinition item) =>
        string.IsNullOrWhiteSpace(search) || item.DisplayName.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase);

    public static string Category(ItemTag tag) => tag == ItemTag.Mobility ? Tag(tag) : Tag(tag) + "S";

    /// USS class that sets the --tier colour for an element and its children.
    public static string TierClass(ItemTier tier) => "tier-" + tier.ToString().ToLowerInvariant();
}
