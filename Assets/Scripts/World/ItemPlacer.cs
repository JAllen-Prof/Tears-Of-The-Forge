using System.Collections.Generic;
using UnityEngine;

/// Aims what is being placed and snaps it to the grid: one new item, a row of them, or placed items being moved.
public class ItemPlacer
{
    const string NoTarget = "Point at the baseplate";

    /// Where one item would go.
    struct Spot
    {
        public RectInt Cells;
        public int Rotation;
        public string Problem;
    }

    readonly Factory factory;
    readonly Material validMaterial;
    readonly Material invalidMaterial;
    readonly List<PlacementPreview> previews = new();
    readonly List<Spot> spots = new();
    readonly List<PlacedItem> moving = new();
    // The cells and rotation of each moved item inside the group, turned along with it.
    readonly List<(RectInt cells, int rotation)> group = new();
    Vector2Int groupSize;
    int rotation;
    Vector2Int rowStart;
    // 0 is X, 1 is Z and -1 is not decided yet.
    int rowAxis;

    /// The new item being placed, or null while moving.
    public ItemDefinition Item { get; private set; }
    /// The placed items being moved. Empty when placing a new one.
    public IReadOnlyList<PlacedItem> Moving => moving;
    public bool IsActive => Item != null || moving.Count > 0;
    /// True while a row is being dragged out.
    public bool IsRow { get; private set; }
    /// How many items the preview shows, and how many of them fit.
    public int Count => spots.Count;
    public int FitCount { get; private set; }
    /// Why nothing can be placed right now, or null if it can. A row skips the places where an item
    /// doesn't fit; moved items go together or not at all.
    public string Problem { get; private set; }

    public ItemPlacer(Factory factory, Material validMaterial, Material invalidMaterial)
    {
        this.factory = factory;
        this.validMaterial = validMaterial;
        this.invalidMaterial = invalidMaterial;
    }

    public void Begin(ItemDefinition item)
    {
        End();
        Item = item;
        Problem = NoTarget;
    }

    /// Starts with the rotation of an item that was just moved.
    public void Begin(ItemDefinition item, int startRotation)
    {
        Begin(item);
        rotation = startRotation;
    }

    public void BeginMove(IReadOnlyList<PlacedItem> items)
    {
        End();
        moving.AddRange(items);
        Vector2Int min = moving[0].Cells.min, max = moving[0].Cells.max;
        foreach (PlacedItem placed in moving)
        {
            min = Vector2Int.Min(min, placed.Cells.min);
            max = Vector2Int.Max(max, placed.Cells.max);
        }
        groupSize = max - min;
        foreach (PlacedItem placed in moving)
        {
            group.Add((new RectInt(placed.Cells.min - min, placed.Cells.size), placed.Record.rotation));
            // Switched off, it no longer takes up its space.
            placed.gameObject.SetActive(false);
        }
        Problem = NoTarget;
    }

    /// Stops without placing. Items being moved reappear where they were.
    public void End()
    {
        foreach (PlacedItem placed in moving)
        {
            if (placed != null) placed.gameObject.SetActive(true);
        }
        foreach (PlacementPreview preview in previews) preview.Destroy();
        previews.Clear();
        spots.Clear();
        moving.Clear();
        group.Clear();
        Item = null;
        IsRow = false;
        FitCount = 0;
    }

    public void Rotate()
    {
        if (Item != null)
        {
            rotation = (rotation + 1) % 4;
            return;
        }
        // A quarter turn of the whole group: forward becomes right, and right becomes back.
        for (int i = 0; i < group.Count; i++)
        {
            (RectInt cells, int turn) = group[i];
            group[i] = (new RectInt(cells.y, groupSize.x - cells.xMax, cells.height, cells.width), (turn + 1) % 4);
        }
        groupSize = new Vector2Int(groupSize.y, groupSize.x);
    }

    /// From here on, aiming stretches a row from this spot. Returns false without a spot to start from.
    public bool StartRow()
    {
        if (Item == null || spots.Count == 0) return false;
        rowStart = spots[0].Cells.min;
        rowAxis = -1;
        IsRow = true;
        return true;
    }

    /// Back to a single item. Returns false if there was no row.
    public bool CancelRow()
    {
        if (!IsRow) return false;
        IsRow = false;
        return true;
    }

    public void Aim(Ray ray)
    {
        var plate = new Plane(Vector3.up, factory.Baseplate.transform.position);
        bool onPlate = plate.Raycast(ray, out float distance);
        // A row keeps its length while the cursor is above the horizon.
        if (!onPlate && !IsRow)
        {
            spots.Clear();
            foreach (PlacementPreview preview in previews) preview.Hide();
            FitCount = 0;
            Problem = NoTarget;
            return;
        }

        if (onPlate)
        {
            Vector3 point = ray.GetPoint(distance) - factory.Baseplate.transform.position;
            spots.Clear();
            if (Item == null) AddGroup(point);
            else if (IsRow) AddRow(point);
            else AddSpot(new RectInt(CornerAt(point, ItemSize), ItemSize), rotation);
        }
        Check();
        Show();
    }

    /// Places or moves what fits and returns how many items that were. Moving also ends the placement.
    public int Confirm()
    {
        IsRow = false;
        if (Problem != null || spots.Count == 0) return 0;
        if (Item != null)
        {
            var corners = new List<Vector2Int>();
            foreach (Spot spot in spots)
            {
                if (spot.Problem == null) corners.Add(spot.Cells.min);
            }
            return factory.PlaceAll(Item, corners, rotation);
        }

        var moves = new List<(PlacedItem, Vector2Int, int)>();
        for (int i = 0; i < moving.Count; i++) moves.Add((moving[i], spots[i].Cells.min, spots[i].Rotation));
        if (!factory.TryMoveAll(moves)) return 0;
        End();
        for (int i = 0; i < moves.Count; i++) moves[i].Item1.PlayDrop(i == 0);
        return moves.Count;
    }

    Vector2Int ItemSize => Factory.GetCells(Item, default, rotation).size;

    /// Centres something on the cursor, then snaps its corner to a cell.
    static Vector2Int CornerAt(Vector3 point, Vector2Int size) =>
        new(Mathf.RoundToInt(point.x - size.x * 0.5f), Mathf.RoundToInt(point.z - size.y * 0.5f));

    void AddSpot(RectInt cells, int turn) => spots.Add(new Spot { Cells = cells, Rotation = turn });

    void AddGroup(Vector3 point)
    {
        Vector2Int corner = CornerAt(point, groupSize);
        foreach ((RectInt cells, int turn) in group) AddSpot(new RectInt(corner + cells.min, cells.size), turn);
    }

    void AddRow(Vector3 point)
    {
        // Without this, a cursor near the horizon would ask for a row of kilometres.
        float half = factory.Baseplate.Size * 0.5f;
        point.x = Mathf.Clamp(point.x, -half, half);
        point.z = Mathf.Clamp(point.z, -half, half);
        Vector2Int size = ItemSize;
        Vector2Int drag = CornerAt(point, size) - rowStart;

        // The first direction that gets a second item decides, until the cursor is back at the start.
        if (rowAxis >= 0 && Steps(drag[rowAxis], size[rowAxis]) == 0) rowAxis = -1;
        if (rowAxis < 0)
        {
            int longest = Mathf.Abs(drag.x) >= Mathf.Abs(drag.y) ? 0 : 1;
            if (Steps(drag[longest], size[longest]) > 0) rowAxis = longest;
        }

        int count = rowAxis < 0 ? 1 : Steps(drag[rowAxis], size[rowAxis]) + 1;
        count = Mathf.Clamp(count, 1, Mathf.Max(1, PlayerData.GetCount(Item)));
        Vector2Int step = default;
        if (rowAxis >= 0) step[rowAxis] = size[rowAxis] * (drag[rowAxis] < 0 ? -1 : 1);
        for (int i = 0; i < count; i++) AddSpot(new RectInt(rowStart + step * i, size), rotation);
    }

    /// How many items further the cursor is. The next one counts as soon as the cursor enters it.
    static int Steps(int cells, int size) => (Mathf.Abs(cells) * 2 + size) / (size * 2);

    void Check()
    {
        FitCount = 0;
        string first = null;
        for (int i = 0; i < spots.Count; i++)
        {
            Spot spot = spots[i];
            spot.Problem = factory.GetProblem(spot.Cells);
            spots[i] = spot;
            if (spot.Problem == null) FitCount++;
            else first ??= spot.Problem;
        }
        bool canPlace = Item != null ? FitCount > 0 : FitCount == spots.Count;
        Problem = canPlace ? null : first;
    }

    void Show()
    {
        while (previews.Count < spots.Count)
        {
            previews.Add(new PlacementPreview(factory, Item != null ? Item : moving[previews.Count].Item, validMaterial));
        }
        for (int i = 0; i < previews.Count; i++)
        {
            if (i >= spots.Count) previews[i].Hide();
            else previews[i].Show(spots[i].Cells, spots[i].Rotation, spots[i].Problem == null ? validMaterial : invalidMaterial);
        }
    }
}
