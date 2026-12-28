using System;
using System.Collections.Generic;

/// The game modes. To make modes differ in something new, add a property here with a default value,
/// set it in the list below, and read it from PlayerData.Difficulty.
public class Difficulty
{
    /// Written into save files, so never change it.
    public string Id { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }

    /// Multiplies what items cost in the shop. Baseplate upgrades are not items and keep their price.
    public double ShopPriceMultiplier { get; private set; } = 1;

    /// Endless money and any number of every item. Nothing is bought, sold or used up.
    public bool IsCreative { get; private set; }

    // PLACEHOLDER multipliers: need balancing.
    public static readonly IReadOnlyList<Difficulty> All = new[]
    {
        new Difficulty { Id = "easy", Name = "Easy", Description = "Normal prices." },
        new Difficulty { Id = "medium", Name = "Medium", Description = "Shop items cost 25% more.", ShopPriceMultiplier = 1.25 },
        new Difficulty { Id = "hard", Name = "Hard", Description = "Shop items cost 50% more.", ShopPriceMultiplier = 1.5 },
        new Difficulty { Id = "creative", Name = "Creative", Description = "Unlimited money and every item.", IsCreative = true },
    };

    public static Difficulty Easy => All[0];

    public static Difficulty Get(string id)
    {
        foreach (Difficulty difficulty in All)
        {
            if (difficulty.Id == id) return difficulty;
        }
        return Easy;
    }

    public double GetPrice(ItemDefinition item) => ShopPriceMultiplier == 1
        ? item.BasePrice
        : RoundPrice(item.BasePrice * ShopPriceMultiplier);

    /// Three digits, such as 63 or 3,130, because that is what fits on a price tag ($3.13K).
    /// Without this the shop would charge slightly more than it shows.
    public static double RoundPrice(double price)
    {
        if (price < 1) return Math.Round(price);
        double step = Math.Max(1, Math.Pow(10, Math.Floor(Math.Log10(price)) - 2));
        return Math.Round(price / step, MidpointRounding.AwayFromZero) * step;
    }
}
