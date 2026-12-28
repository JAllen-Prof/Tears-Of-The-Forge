using System.Collections.Generic;
using UnityEngine;

/// Finds every ItemDefinition in Assets/Resources/Items.
public static class ItemCatalog
{
    static List<ItemDefinition> all;
    static Dictionary<string, ItemDefinition> byId;

    /// Sorted by tier, then price.
    public static IReadOnlyList<ItemDefinition> All => all;

    /// Every tag that some item can give to ore, in alphabetical order.
    public static IReadOnlyList<string> OreTags { get; private set; }

    public static bool TryGet(string id, out ItemDefinition item) => byId.TryGetValue(id, out item);

    /// Called by PlayerData, which needs the items when it loads the save.
    public static void Load()
    {
        all = new List<ItemDefinition>();
        byId = new Dictionary<string, ItemDefinition>();
        foreach (ItemDefinition item in Resources.LoadAll<ItemDefinition>("Items"))
        {
            if (string.IsNullOrEmpty(item.Id) || !byId.TryAdd(item.Id, item))
            {
                Debug.LogError($"Item '{item.name}' has an empty or duplicate id and was skipped.", item);
                continue;
            }
            all.Add(item);
        }
        all.Sort((a, b) => a.Tier != b.Tier ? a.Tier.CompareTo(b.Tier) : a.BasePrice.CompareTo(b.BasePrice));
        var tags = new SortedSet<string>();
        foreach (ItemDefinition item in all) tags.UnionWith(item.OreTags);
        OreTags = new List<string>(tags);
    }
}
