using System;
using System.Collections.Generic;
using UnityEngine;

/// One item standing on the baseplate, as it is saved.
[Serializable]
public class PlacedRecord
{
    public string id;
    public int x;
    public int z;
    /// Quarter turns clockwise, 0 to 3.
    public int rotation;

    public Vector2Int Corner => new(x, z);
}

[Serializable]
public class ItemStack
{
    public string id;
    public int count;
}

/// Everything in one save slot. The field names are the file format, so don't rename them.
[Serializable]
public class SaveData
{
    public string name = "";
    /// A Difficulty id. Set when the slot is created and never changed.
    public string mode = Difficulty.Easy.Id;
    public double playSeconds;
    /// UTC, in DateTime ticks. 0 when it was never played.
    public long lastPlayed;

    public double money = PlayerData.StartingMoney;
    public int baseplateLevel;
    public List<ItemStack> inventory = new();
    public List<string> discovered = new();
    public List<PlacedRecord> placed = new();
}
