using System.Collections.Generic;
using UnityEngine;

/// The placed items that the player picked, one by one or with a box over the baseplate, with an outline around each.
public class ItemSelection
{
    // Lifts the outlines to the surface of the belts, which would hide them.
    static readonly Vector3 Lift = Vector3.up * 0.2f;

    readonly Factory factory;
    readonly Material material;
    readonly GridFrame areaFrame;
    readonly List<GridFrame> frames = new();
    readonly List<PlacedItem> items = new();
    // What was selected before the box, and stays selected.
    readonly List<PlacedItem> kept = new();
    Vector2Int start;
    RectInt area;

    public IReadOnlyList<PlacedItem> Items => items;

    public ItemSelection(Factory factory, Material material)
    {
        this.factory = factory;
        this.material = material;
        areaFrame = new GridFrame(factory.transform);
    }

    /// Starts a box. With `keep`, it adds to what is already selected.
    public void Begin(Vector2Int cell, bool keep = false)
    {
        if (!keep) Clear();
        kept.Clear();
        kept.AddRange(items);
        area = default;
        start = cell;
    }

    /// Selects everything that touches the box between the first cell and this one.
    public void DragTo(Vector2Int cell)
    {
        Vector2Int min = Vector2Int.Min(start, cell);
        var box = new RectInt(min, Vector2Int.Max(start, cell) + Vector2Int.one - min);
        if (box.Equals(area)) return;
        area = box;
        areaFrame.Show(factory.GetPose(area, 0).position, area.size, material);

        items.Clear();
        items.AddRange(kept);
        foreach (PlacedItem placed in factory.Items)
        {
            if (placed.Cells.Overlaps(area) && !kept.Contains(placed)) items.Add(placed);
        }
        ShowFrames();
    }

    public void Set(IReadOnlyList<PlacedItem> selected)
    {
        Clear();
        items.AddRange(selected);
        ShowFrames();
    }

    /// Adds the item, or takes it out when it was selected. Returns whether it is selected now.
    public bool Toggle(PlacedItem placed)
    {
        bool added = !items.Remove(placed);
        if (added) items.Add(placed);
        ShowFrames();
        return added;
    }

    public bool Contains(PlacedItem placed) => items.Contains(placed);

    void ShowFrames()
    {
        while (frames.Count < items.Count) frames.Add(new GridFrame(factory.transform));
        for (int i = 0; i < frames.Count; i++)
        {
            if (i >= items.Count) frames[i].Hide();
            else frames[i].Show(factory.GetPose(items[i].Cells, 0).position + Lift, items[i].Cells.size, material);
        }
    }

    /// The box is only for dragging; the selected items keep their outlines.
    public void HideArea() => areaFrame.Hide();

    public void Clear()
    {
        area = default;
        items.Clear();
        kept.Clear();
        areaFrame.Hide();
        foreach (GridFrame frame in frames) frame.Hide();
    }

    public void Destroy()
    {
        areaFrame.Destroy();
        foreach (GridFrame frame in frames) frame.Destroy();
    }
}
