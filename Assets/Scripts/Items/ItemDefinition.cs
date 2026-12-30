using System.Collections.Generic;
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
    /// Moves the player, or changes how fast they are and how high they jump.
    Mobility,
}

/// How an upgrader changes the value of ore that touches its beam.
public enum UpgradeKind
{
    /// Multiplies it.
    Multiplier,
    /// Adds a fixed amount.
    Additive,
    /// Adds a little on every pass, until the ore is worth the cap.
    Stepped,
}

/// What a conveyor does besides carrying ore.
public enum ConveyorKind
{
    Plain,
    /// The player can swap its direction in the menu of the placed item.
    Reversible,
    /// Teleporters: ore that enters a sender comes out of a receiver of the same colour.
    Sender,
    Receiver,
    /// Pushes ore to the side on every Nth pass.
    CountGate,
    /// Pushes ore to the side by its value or its tag.
    SortingGate,
}

/// What a mobility item does with the player who steps on it. PlayerMovement does the work.
public enum MobilityKind
{
    /// Throws the player straight up.
    Spring,
    /// Makes the player shoot forward over the floor.
    Boost,
    /// Throws the player forward in a high arc.
    Slingshot,
    /// Lifts the player as long as they are above it.
    Updraft,
    /// Takes the player to the next item of this kind.
    Blink,
    /// Infusers change the player for good. A later one of the same kind replaces it.
    SpeedInfuser,
    JumpInfuser,
    /// Takes both changes away.
    StillInfuser,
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
    [Tooltip("Conveyors only: what it does besides carrying ore.")]
    [SerializeField] ConveyorKind conveyorKind;

    [Header("Machine")]
    [Tooltip("Mines only: what each ore is worth.")]
    [SerializeField, Min(0f)] double oreValue = 5;
    [Tooltip("Mines only: seconds between ores.")]
    [SerializeField, Min(0.1f)] float secondsPerOre = 2f;
    [Tooltip("Mines only: where ore appears, in metres from the centre of the footprint. Front is +Z.")]
    [SerializeField] Vector3 oreOutput = new(0f, 1.2f, 2f);
    [Tooltip("Mines only: the material of the ore's body. Leave empty to use the main material of the model.")]
    [SerializeField] Material oreBody;
    [Tooltip("Mines only: the material of the studs on the ore, which also colours its sparks. Leave empty to use the glow of the model.")]
    [SerializeField] Material oreStuds;
    [Tooltip("Mines only: how many sparks each ore gives off per second. 0 for none.")]
    [SerializeField, Range(0f, 3f)] float oreSparks = 0.6f;
    [Tooltip("Tags for ore, such as Burning. A mine gives them to all its ore, an upgrader to ore that touches its beam. Sorting gates list every tag that an item uses.")]
    [SerializeField] string[] oreTags = System.Array.Empty<string>();
    [Tooltip("Upgraders only: Multiplier uses Value Multiplier, Additive uses Added Value, Stepped uses Added Value and Value Cap.")]
    [SerializeField] UpgradeKind upgradeKind;
    [Tooltip("Additive and Stepped upgraders only: how much value ore gains, per pass for Stepped.")]
    [SerializeField, Min(0f)] double addedValue;
    [Tooltip("Stepped upgraders only: ore that is worth this much or more gains nothing.")]
    [SerializeField, Min(0f)] double valueCap;
    [Tooltip("Multiplier upgraders only: multiplies the value of each ore, once per upgrader.")]
    [SerializeField, Min(0f)] double valueMultiplier = 2;
    [Tooltip("Upgraders only, but not Stepped ones, which have the cap instead: how many of this kind can raise the value of the same ore. Without a limit, a long row of one cheap upgrader would beat the whole shop.")]
    [SerializeField, Min(1)] int useLimit = 1;
    [Tooltip("Processors only: multiplies what an ore is worth when it is sold.")]
    [SerializeField, Min(0f)] double sellMultiplier = 1;

    [Tooltip("Mobility items only: what it does with the player.")]
    [SerializeField] MobilityKind mobilityKind;
    [Tooltip("Mobility items only: metres up for Spring and Updraft, metres forward for Slingshot, metres per second for Boost, and a multiplier for infusers.")]
    [SerializeField, Min(0f)] float mobilityPower = 1f;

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
    public Material OreBody => oreBody;
    public Material OreStuds => oreStuds;
    public float OreSparks => oreSparks;
    public IReadOnlyList<string> OreTags => oreTags;
    public UpgradeKind UpgradeKind => upgradeKind;
    public double AddedValue => addedValue;
    public double ValueCap => valueCap;
    public double ValueMultiplier => valueMultiplier;
    public int UseLimit => useLimit;
    public double SellMultiplier => sellMultiplier;
    /// Null for items that don't move the player.
    public MobilityKind? MobilityKind => itemTag == ItemTag.Mobility ? mobilityKind : null;
    public float MobilityPower => mobilityPower;

    /// Multiplier per unit: the ore value multiplier for each grid cell the item covers.
    /// Null for items that don't multiply the value of ore.
    public double? Mpu => itemTag == ItemTag.Upgrader && upgradeKind == UpgradeKind.Multiplier
        ? valueMultiplier / (footprint.x * footprint.y) : null;

    /// Null when the item does not move ore.
    public float? ConveyorSpeed => hasConveyorSpeed ? conveyorSpeed : null;
    public ConveyorKind ConveyorKind => itemTag == ItemTag.Conveyor ? conveyorKind : ConveyorKind.Plain;
}
