using UnityEngine;

/// Sells baseplate sizes and restores the bought size when the scene starts.
/// Runs first, because Factory needs the right size when it loads.
[DefaultExecutionOrder(-10)]
[RequireComponent(typeof(Baseplate))]
public class BaseplateUpgrades : MonoBehaviour
{
    [Tooltip("PLACEHOLDER prices. The first entry is the upgrade from level 0 to level 1.")]
    [SerializeField] double[] prices = { 100000, 90000000, 2200000000000, 35000000000000000 };

    Baseplate baseplate;

    public bool IsAvailable => baseplate.CanUpgrade && baseplate.Level < prices.Length;
    public double Price => prices[baseplate.Level];
    public int CurrentSize => baseplate.Size;
    public int NextSize => baseplate.NextSize;

    void Awake()
    {
        baseplate = GetComponent<Baseplate>();
        if (PlayerData.BaseplateLevel > baseplate.Level) baseplate.SetLevel(PlayerData.BaseplateLevel);
    }

    void OnEnable() => PlayerData.WasReset += ApplySavedLevel;

    void OnDisable() => PlayerData.WasReset -= ApplySavedLevel;

    void ApplySavedLevel() => baseplate.SetLevel(PlayerData.BaseplateLevel);

    /// Pays for the next size and grows the plate, or changes nothing and returns false.
    public bool TryBuy()
    {
        if (!IsAvailable || !PlayerData.TryBuyBaseplateLevel(baseplate.Level + 1, Price)) return false;
        return baseplate.Upgrade();
    }
}
