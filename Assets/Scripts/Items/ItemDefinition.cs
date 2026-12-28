using UnityEngine;

/// The five progression tiers. Colours and sizes are in Docs/STYLE_GUIDE.md.
public enum ItemTier
{
    Ember = 1,
    Frost = 2,
    Verdant = 3,
    Arcane = 4,
    Crimson = 5,
}

/// What kind of item this is. Shown as the item's tag.
public enum ItemTag
{
    Conveyor,
    Mine,
    Upgrader,
    Processor,
    Decoration,
}

/// Everything the Inventory, Shop and Index know about one item.
/// To add an item, create one of these in Assets/Resources/Items. No code changes needed.
[CreateAssetMenu(menuName = "Forge/Item", fileName = "NewItem")]
public class ItemDefinition : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("Unique and permanent. Saved games refer to items by this id, so never change it.")]
    [SerializeField] string id;
    [SerializeField] string displayName;
    [SerializeField] ItemTag itemTag;
    [SerializeField] ItemTier tier = ItemTier.Ember;
    [SerializeField, TextArea(2, 5)] string description;
    [SerializeField] Texture2D icon;
    [Tooltip("Shown on the baseplate. Front faces +Z, origin at the centre of the footprint. Leave empty for a plain block.")]
    [SerializeField] GameObject model;

    [Header("Stats")]
    [Tooltip("Ticked while the price, speed, footprint and machine stats are guesses that still need balancing.")]
    [SerializeField] bool placeholderStats = true;
    [Tooltip("Width and depth in 1 x 1 m grid cells.")]
    [SerializeField] Vector2Int footprint = Vector2Int.one;
    [SerializeField] bool hasConveyorSpeed;
    [Tooltip("Metres per second. Ignored unless Has Conveyor Speed is ticked.")]
    [SerializeField, Min(0f)] float conveyorSpeed;

    [Header("Machine")]
    [Tooltip("Mines only: what each ore is worth.")]
    [SerializeField, Min(0f)] double oreValue = 5;
    [Tooltip("Mines only: seconds between ores.")]
    [SerializeField, Min(0.1f)] float secondsPerOre = 2f;
    [Tooltip("Mines only: where ore appears, in metres from the centre of the footprint. Front is +Z.")]
    [SerializeField] Vector3 oreOutput = new(0f, 1.2f, 2f);
    [Tooltip("Upgraders only: multiplies the value of each ore, once per upgrader.")]
    [SerializeField, Min(0f)] double valueMultiplier = 2;
    [Tooltip("Upgraders only: how many of this kind can raise the value of the same ore. Without a limit, a long row of one cheap upgrader would beat the whole shop.")]
    [SerializeField, Min(1)] int useLimit = 1;
    [Tooltip("Processors only: multiplies what an ore is worth when it is sold.")]
    [SerializeField, Min(0f)] double sellMultiplier = 1;

    [Header("Shop")]
    [Tooltip("The player always has at least one: it is given for free if missing, and the last can't be sold. Keep this on for one mine and one processor, or a player can get stuck without income.")]
    [SerializeField] bool alwaysOwned;
    [SerializeField] bool soldInShop = true;
    [Tooltip("The price on Easy. Other game modes multiply it, see Difficulty.")]
    [SerializeField, Min(0f)] double shopPrice;

    public string Id => id;
    public string DisplayName => displayName;
    public ItemTag Tag => itemTag;
    public ItemTier Tier => tier;
    public string Description => description;
    public Texture2D Icon => icon;
    public GameObject Model => model;
    public bool PlaceholderStats => placeholderStats;
    public Vector2Int Footprint => footprint;
    public bool AlwaysOwned => alwaysOwned;
    public bool SoldInShop => soldInShop;
    /// Before the game mode is applied. Use PlayerData.GetPrice for anything the player sees or pays.
    public double BasePrice => shopPrice;

    public double OreValue => oreValue;
    public float SecondsPerOre => secondsPerOre;
    public Vector3 OreOutput => oreOutput;
    public double ValueMultiplier => valueMultiplier;
    public int UseLimit => useLimit;
    public double SellMultiplier => sellMultiplier;

    /// Null when the item does not move ore.
    public float? ConveyorSpeed => hasConveyorSpeed ? conveyorSpeed : null;
}
