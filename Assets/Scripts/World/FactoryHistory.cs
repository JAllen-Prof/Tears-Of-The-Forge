using System.Collections.Generic;
using UnityEngine;

/// One thing the player did to the factory, which can be undone: how the records looked before and after.
public class FactoryEdit
{
    public struct Step
    {
        /// The one in the save. It stays the same object when its item is taken away and put back.
        public PlacedRecord Record;
        /// Null when it was not on the baseplate.
        public PlacedRecord Before;
        public PlacedRecord After;
    }

    /// For the player, such as "placed Ore Mine".
    public string Label;
    /// Money changed hands instead of the inventory.
    public bool IsSale;
    public readonly List<Step> Steps = new();

    /// Skips records that did not change.
    public void Add(PlacedRecord record, PlacedRecord before, PlacedRecord after)
    {
        if (before != null && after != null && JsonUtility.ToJson(before) == JsonUtility.ToJson(after)) return;
        Steps.Add(new Step { Record = record, Before = before, After = after });
    }
}

/// What can be undone and redone. Only Factory changes it. It is not saved.
public class FactoryHistory
{
    const int MaxEdits = 200;

    readonly List<FactoryEdit> done = new();
    readonly List<FactoryEdit> undone = new();

    public FactoryEdit NextUndo => done.Count > 0 ? done[^1] : null;
    public FactoryEdit NextRedo => undone.Count > 0 ? undone[^1] : null;

    /// Something new happened, so what was undone can't come back.
    public void Add(FactoryEdit edit)
    {
        if (edit.Steps.Count == 0) return;
        undone.Clear();
        done.Add(edit);
        if (done.Count > MaxEdits) done.RemoveAt(0);
    }

    /// The next edit was undone or redone.
    public void Advance(bool redo)
    {
        List<FactoryEdit> from = redo ? undone : done, to = redo ? done : undone;
        to.Add(from[^1]);
        from.RemoveAt(from.Count - 1);
    }

    public void Clear()
    {
        done.Clear();
        undone.Clear();
    }
}
