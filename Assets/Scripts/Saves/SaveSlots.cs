using System;
using System.IO;
using UnityEngine;

/// The save files: up to ten slots, each its own file. PlayerData works on the slot being played.
public static class SaveSlots
{
    public const int Count = 10;
    public const int MaxNameLength = 20;

    // Where the only save was kept before there were slots.
    const string OldSaveKey = "save.player";

    static readonly SaveData[] slots = new SaveData[Count];
    static readonly bool[] damaged = new bool[Count];
    static string folder;

    /// The first empty slot, or -1 when all are used.
    public static int FirstEmpty
    {
        get
        {
            for (int i = 0; i < Count; i++)
            {
                if (IsEmpty(i)) return i;
            }
            return -1;
        }
    }

    /// The slot played last, or -1 if there is none.
    public static int MostRecent
    {
        get
        {
            int recent = -1;
            for (int i = 0; i < Count; i++)
            {
                if (slots[i] != null && (recent < 0 || slots[i].lastPlayed > slots[recent].lastPlayed)) recent = i;
            }
            return recent;
        }
    }

    /// Null when the slot is empty or damaged.
    public static SaveData Get(int slot) => slots[slot];

    /// The file exists but can't be read. It is never overwritten, only deleted if the player asks.
    public static bool IsDamaged(int slot) => damaged[slot];

    public static bool IsEmpty(int slot) => slots[slot] == null && !damaged[slot];

    /// Called by PlayerData at the start. Another folder is only for tests.
    public static void Load(string from = null)
    {
        folder = from ?? Path.Combine(Application.persistentDataPath, "Saves");
        for (int i = 0; i < Count; i++)
        {
            slots[i] = null;
            damaged[i] = false;
            if (!File.Exists(GetPath(i))) continue;
            try
            {
                slots[i] = JsonUtility.FromJson<SaveData>(File.ReadAllText(GetPath(i)));
            }
            catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException)
            {
                Debug.LogError($"Save slot {i + 1} could not be read. {e.Message}");
            }
            damaged[i] = slots[i] == null;
        }
    }

    /// Moves the single save from before there were slots into a slot of its own.
    public static void ImportOldSave()
    {
        string json = PlayerPrefs.GetString(OldSaveKey, "");
        int slot = FirstEmpty;
        if (json == "" || slot < 0) return;
        var data = new SaveData { name = "My First Forge", lastPlayed = DateTime.UtcNow.Ticks };
        try
        {
            JsonUtility.FromJsonOverwrite(json, data);
        }
        catch (ArgumentException e)
        {
            Debug.LogError($"The old save could not be read. {e.Message}");
            return;
        }
        slots[slot] = data;
        if (!Write(slot)) return;
        // Kept under another name as a backup.
        PlayerPrefs.SetString(OldSaveKey + ".imported", json);
        PlayerPrefs.DeleteKey(OldSaveKey);
        PlayerPrefs.Save();
    }

    public static void Create(int slot, string name, Difficulty difficulty)
    {
        if (!IsEmpty(slot)) throw new InvalidOperationException($"Save slot {slot + 1} is in use.");
        slots[slot] = new SaveData { name = CleanName(name, slot), mode = difficulty.Id };
        Write(slot);
    }

    public static void Rename(int slot, string name)
    {
        slots[slot].name = CleanName(name, slot);
        Write(slot);
    }

    /// Starts the slot over. Its name and game mode stay.
    public static SaveData Restart(int slot)
    {
        slots[slot] = new SaveData { name = slots[slot].name, mode = slots[slot].mode };
        return slots[slot];
    }

    public static void Delete(int slot)
    {
        PlayerData.Close(slot);
        File.Delete(GetPath(slot));
        slots[slot] = null;
        damaged[slot] = false;
    }

    /// Returns false if the file could not be written, for example because the disk is full.
    public static bool Write(int slot)
    {
        string path = GetPath(slot);
        string temporary = path + ".tmp";
        try
        {
            Directory.CreateDirectory(folder);
            // Written beside the old file and then swapped, so a crash halfway never ruins a save.
            File.WriteAllText(temporary, JsonUtility.ToJson(slots[slot]));
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Debug.LogError($"Save slot {slot + 1} could not be saved. {e.Message}");
            return false;
        }
    }

    public static string DefaultName(int slot) => $"Forge {slot + 1}";

    static string CleanName(string name, int slot)
    {
        name = (name ?? "").Trim();
        if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength).TrimEnd();
        return name == "" ? DefaultName(slot) : name;
    }

    static string GetPath(int slot) => Path.Combine(folder, $"slot{slot + 1}.json");
}
