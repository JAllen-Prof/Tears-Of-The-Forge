using System.Collections.Generic;
using UnityEngine;

/// The placed items inside a box that the player drags over the baseplate, with an outline around each.
public class ItemSelection
{
    // Lifts the outlines to the surface of the belts, which would hide them.
    static readonly Vector3 Lift = Vector3.up * 0.2f;

    readonly Factory factory;
    readonly Material material;
    readonly GridFrame areaFrame;
    readonly List<GridFrame> frames = new();
    readonly List<PlacedItem> items = new();
    Vector2Int start;
    RectInt area;

    public IReadOnlyList<PlacedItem> Items => items;

    public ItemSelection(Factory factory, Material material)
    {
        this.factory = factory;
        this.material = material;
        areaFrame = new GridFrame(factory.transform);
    }

    public void Begin(Vector2Int cell)
    {
        Clear();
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
        foreach (PlacedItem placed in factory.Items)
        {
            if (placed.Cells.Overlaps(area)) items.Add(placed);
        }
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
        areaFrame.Hide();
        foreach (GridFrame frame in frames) frame.Hide();
    }

    public void Destroy()
    {
        areaFrame.Destroy();
        foreach (GridFrame frame in frames) frame.Destroy();
    }
}
