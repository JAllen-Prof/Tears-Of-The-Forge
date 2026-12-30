using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// The player's money, items, factory and progress. Works on the save slot being played; SaveSlots keeps the files.
public static class PlayerData
{
    // PLACEHOLDER: needs balancing once machines earn money.
    public const double StartingMoney = 1000;

    // PLACEHOLDER: share of the shop price, in the current game mode, paid back when a placed item is sold.
    public const double SellFraction = 0.5;

    // What GetCount returns in Creative. Screens show it as endless, see ItemText.Count.
    const int CreativeCount = 1000000;

    static SaveData data = new();
    static int slot = -1;
    static bool unsaved;
    static float unsavedSeconds;
    static bool isBatching;
    static bool batchChanged;

    // So a crash loses at most this much income and playtime.
    const float AutosaveSeconds = 60f;

    /// Raised after money, items or progress change.
    public static event Action Changed;

    /// Raised when all progress is erased, so the world can be rebuilt.
    public static event Action WasReset;

    public static string SlotName => data.name;
    public static Difficulty Difficulty => Difficulty.Get(data.mode);
    /// Money and items never run out. The save file then keeps only what stands on the baseplate.
    public static bool IsCreative => Difficulty.IsCreative;
    public static double PlaySeconds => data.playSeconds;
    /// Whether this slot was never played. Imported saves have no play time, but do have a factory.
    public static bool IsNewGame => data.playSeconds <= 0 && data.placed.Count == 0;
    /// Infinite in Creative.
    public static double Money => IsCreative ? double.PositiveInfinity : data.money;
    public static int BaseplateLevel => data.baseplateLevel;
    /// Multipliers from infusers. They stay, also when the infuser is gone.
    public static float SpeedFactor => data.speedInfusion > 0f ? data.speedInfusion : 1f;
    public static float JumpFactor => data.jumpInfusion > 0f ? data.jumpInfusion : 1f;
    public static IReadOnlyList<PlacedRecord> Placed => data.placed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Load()
    {
        Changed = null;
        WasReset = null;
        ItemCatalog.Load();
        SaveSlots.Load();
        SaveSlots.ImportOldSave();
        Close(slot);
        // The menu opens the slot the player picks. This is for starting the Forge scene directly in the Editor.
        if (SaveSlots.MostRecent >= 0) Open(SaveSlots.MostRecent);

        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
        Application.quitting -= SaveIfNeeded;
        Application.quitting += SaveIfNeeded;
    }

    /// Makes this the slot being played. Call before loading the Forge scene.
    public static void Open(int newSlot)
    {
        SaveIfNeeded();
        slot = newSlot;
        data = SaveSlots.Get(slot);
        unsaved = GiveMissingEssentials();
    }

    /// Stops using a slot that is about to be deleted.
    public static void Close(int closed)
    {
        if (closed != slot) return;
        slot = -1;
        data = new SaveData();
        unsaved = false;
    }

    /// Call every frame while the game runs. Nothing is added while paused, because deltaTime is 0 then.
    public static void AddPlaytime(float seconds)
    {
        if (seconds <= 0f) return;
        data.playSeconds += seconds;
        unsaved = true;
        unsavedSeconds += seconds;
        if (unsavedSeconds >= AutosaveSeconds) Save();
    }

    public static bool CanAfford(double price) => Money >= price;

    /// Takes the money and returns true, or changes nothing and returns false.
    public static bool TrySpend(double amount)
    {
        if (!TakeMoney(amount)) return false;
        Commit();
        return true;
    }

    /// Hook for machines. Written to disk on the next purchase, autosave, scene change or quit,
    /// so it is safe to call often.
    public static void Earn(double amount)
    {
        if (!(amount > 0) || IsCreative) return;
        data.money += amount;
        unsaved = true;
        Changed?.Invoke();
    }

    /// Buys all of them, or changes nothing and returns false.
    public static bool TryBuy(ItemDefinition item, int amount = 1)
    {
        if (!item.SoldInShop || amount < 1 || !TakeMoney(GetPrice(item) * amount)) return false;
        AddToInventory(item.Id, amount);
        Commit();
        return true;
    }

    /// Pays for the next baseplate level, or changes nothing and returns false.
    public static bool TryBuyBaseplateLevel(int level, double price)
    {
        if (!TakeMoney(price)) return false;
        data.baseplateLevel = level;
        Commit();
        return true;
    }

    /// Changes the player for good. Returns false if that is what they already have.
    public static bool TryInfuse(float speedFactor, float jumpFactor)
    {
        if (Mathf.Approximately(speedFactor, SpeedFactor) && Mathf.Approximately(jumpFactor, JumpFactor)) return false;
        data.speedInfusion = speedFactor;
        data.jumpInfusion = jumpFactor;
        Commit();
        return true;
    }

    /// What the shop charges in the current game mode. Always use this, both to show a price and to charge it.
    public static double GetPrice(ItemDefinition item) => Difficulty.GetPrice(item);

    /// A share of the current mode's price, so every mode pays back the same part of what was spent.
    public static double GetSellPrice(ItemDefinition item) => Difficulty.RoundPrice(GetPrice(item) * SellFraction);

    /// Moves one item from the inventory to the baseplate. Returns null if none are owned.
    /// Factory checks that the space is free before calling this.
    public static PlacedRecord TryPlace(ItemDefinition item, Vector2Int corner, int rotation)
    {
        if (!TakeFromInventory(item)) return null;
        var record = new PlacedRecord { id = item.Id, x = corner.x, z = corner.y, rotation = rotation };
        data.placed.Add(record);
        Commit();
        return record;
    }

    /// For undo: puts back a record that was taken away, from the inventory or by paying back what its sale earned.
    /// Returns false and changes nothing if that is not possible.
    public static bool TryRestorePlaced(PlacedRecord record, ItemDefinition item, bool wasSold)
    {
        if (wasSold)
        {
            if (!TakeMoney(GetSellPrice(item))) return false;
        }
        else if (!TakeFromInventory(item)) return false;
        data.placed.Add(record);
        Commit();
        return true;
    }

    public static void MovePlaced(PlacedRecord record, Vector2Int corner, int rotation)
    {
        record.x = corner.x;
        record.z = corner.y;
        record.rotation = rotation;
        Commit();
    }

    /// For choices such as the colour of a teleporter. Factory.Change also updates the world.
    public static void ChangePlaced(PlacedRecord record, Action<PlacedRecord> change)
    {
        change(record);
        Commit();
    }

    public static void ReturnPlaced(PlacedRecord record)
    {
        if (!data.placed.Remove(record)) return;
        AddToInventory(record.id);
        Commit();
    }

    /// False for the player's last one of an item they must always have.
    public static bool CanSell(ItemDefinition item) => !item.AlwaysOwned || CountOwned(item) > 1;

    /// Returns false and changes nothing if it can't be sold.
    public static bool TrySellPlaced(PlacedRecord record, ItemDefinition item)
    {
        if (!CanSell(item) || !data.placed.Remove(record)) return false;
        if (!IsCreative) data.money += GetSellPrice(item);
        Commit();
        return true;
    }

    public static int GetCount(ItemDefinition item) => IsCreative ? CreativeCount : FindStack(item.Id)?.count ?? 0;

    public static int GetPlacedCount(ItemDefinition item)
    {
        int count = 0;
        foreach (PlacedRecord record in data.placed)
        {
            if (record.id == item.Id) count++;
        }
        return count;
    }

    public static bool IsDiscovered(ItemDefinition item) => IsCreative || data.discovered.Contains(item.Id);

    /// Starts the slot being played over. Its name and game mode stay; other slots are not touched.
    public static void ResetSave()
    {
        data = slot < 0 ? new SaveData() : SaveSlots.Restart(slot);
        GiveMissingEssentials();
        Commit();
        WasReset?.Invoke();
    }

    /// Without a mine and a processor there is no income, so a player who also ran out of money would be stuck.
    static bool GiveMissingEssentials()
    {
        bool gave = false;
        foreach (ItemDefinition item in ItemCatalog.All)
        {
            if (!item.AlwaysOwned || CountOwned(item) > 0) continue;
            AddToInventory(item.Id);
            gave = true;
        }
        return gave;
    }

    /// In the inventory and on the baseplate together.
    static int CountOwned(ItemDefinition item) => GetCount(item) + GetPlacedCount(item);

    static bool TakeMoney(double amount)
    {
        if (!(amount >= 0) || !CanAfford(amount)) return false;
        if (!IsCreative) data.money -= amount;
        return true;
    }

    static bool TakeFromInventory(ItemDefinition item)
    {
        if (IsCreative) return true;
        ItemStack stack = FindStack(item.Id);
        if (stack == null) return false;
        if (--stack.count <= 0) data.inventory.Remove(stack);
        return true;
    }

    static void AddToInventory(string id, int amount = 1)
    {
        if (IsCreative) return;
        ItemStack stack = FindStack(id);
        if (stack == null)
        {
            stack = new ItemStack { id = id };
            data.inventory.Add(stack);
        }
        stack.count += amount;
        if (!data.discovered.Contains(id)) data.discovered.Add(id);
    }

    static ItemStack FindStack(string id) => data.inventory.Find(s => s.id == id);

    /// Runs many changes as one, so the file is written and the screens are redrawn only once.
    public static void Batch(Action changes)
    {
        isBatching = true;
        batchChanged = false;
        try
        {
            changes();
        }
        finally
        {
            isBatching = false;
            if (batchChanged) Commit();
        }
    }

    static void Commit()
    {
        if (isBatching)
        {
            batchChanged = true;
            return;
        }
        Save();
        Changed?.Invoke();
    }

    static void Save()
    {
        if (slot < 0)
        {
            // Only when the Forge scene was started directly and there are no saves yet.
            slot = SaveSlots.FirstEmpty;
            if (slot < 0) return;
            SaveSlots.Create(slot, "", Difficulty.Easy);
            SaveData created = SaveSlots.Get(slot);
            data.name = created.name;
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(data), created);
            data = created;
        }
        data.lastPlayed = DateTime.UtcNow.Ticks;
        unsavedSeconds = 0f;
        // Stays marked as unsaved after a failure, so it is tried again.
        unsaved = !SaveSlots.Write(slot);
    }

    static void SaveIfNeeded()
    {
        if (unsaved) Save();
    }

    static void OnSceneUnloaded(Scene scene) => SaveIfNeeded();
}
