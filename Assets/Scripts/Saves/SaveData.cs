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

    // Choices from the menu of a placed item. 0 and empty mean the default, as in saves from before they existed.
    /// Teleporters: which of Channels.All.
    public int channel;
    /// Count gates: push on every Nth pass.
    public int every;
    /// Sorting gates: push ore worth this much or more. Below 0 is off.
    public double minValue;
    /// Sorting gates: also push ore with this tag.
    public string tag = "";
    /// Gates push to the right unless this is set, as seen along the belt.
    public bool pushLeft;

    public int Channel => channel >= 0 && channel < Channels.All.Count ? channel : 0;
    public int Every => every > 0 ? every : 2;
    /// Null when the value doesn't matter.
    public double? MinValue => minValue < 0 ? null : minValue == 0 ? 1000 : minValue;

    public Vector2Int Corner => new(x, z);

    public PlacedRecord Copy() => (PlacedRecord)MemberwiseClone();

    public void CopyFrom(PlacedRecord other) => JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(other), this);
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
    /// What the last infusers gave the player, as multipliers. 0 when there was none.
    public float speedInfusion;
    public float jumpInfusion;
    public List<ItemStack> inventory = new();
    public List<string> discovered = new();
    public List<PlacedRecord> placed = new();
}
