using System.Collections.Generic;
using UnityEngine;

/// Everything standing on the baseplate, and which grid cells it covers.
/// Cells are 1 x 1 m. Cell (0, 0) has its lower corner at the centre of the plate.
public class Factory : MonoBehaviour
{
    const float PlayerRadius = 0.4f;

    [SerializeField] Baseplate baseplate;
    [SerializeField] Transform player;
    [Tooltip("Used for a plain block when an item has no model yet.")]
    [SerializeField] Material fallbackMaterial;
    [Tooltip("The bands of light that run along a belt while it is being placed.")]
    [SerializeField] Material beltFlowMaterial;

    readonly Dictionary<Vector2Int, PlacedItem> occupied = new();
    readonly List<PlacedItem> items = new();
    readonly FactoryHistory history = new();
    MachineMotion motion;

    public Material BeltFlowMaterial => beltFlowMaterial;
    public Baseplate Baseplate => baseplate;
    public IReadOnlyList<PlacedItem> Items => items;
    public FactoryHistory History => history;

    /// How many saved items had no room and went back to the inventory, for example after
    /// an update made an item bigger.
    public int ReturnedOnLoad { get; private set; }

    void Awake()
    {
        motion = GetComponent<MachineMotion>();
        LoadAll();
    }

    void OnEnable() => PlayerData.WasReset += LoadAll;

    void OnDisable() => PlayerData.WasReset -= LoadAll;

    /// The cells an item covers. Odd quarter turns swap its width and depth.
    public static RectInt GetCells(ItemDefinition item, Vector2Int corner, int rotation)
    {
        Vector2Int size = item.Footprint;
        return new RectInt(corner, rotation % 2 == 0 ? size : new Vector2Int(size.y, size.x));
    }

    /// The item under a point in the world, or null. An item that is being moved doesn't count.
    public PlacedItem GetItemAt(Vector3 position)
    {
        return occupied.TryGetValue(GetCell(position), out PlacedItem placed) && placed.gameObject.activeSelf ? placed : null;
    }

    public Vector2Int GetCell(Vector3 position)
    {
        Vector3 p = position - baseplate.transform.position;
        return new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z));
    }

    public bool IsOverPlate(Vector3 position)
    {
        Vector3 p = position - baseplate.transform.position;
        float half = baseplate.Size * 0.5f;
        return Mathf.Abs(p.x) <= half && Mathf.Abs(p.z) <= half;
    }

    public Pose GetPose(RectInt cells, int rotation) => new(
        baseplate.transform.position + new Vector3(cells.center.x, 0f, cells.center.y),
        Quaternion.Euler(0f, rotation * 90f, 0f));

    /// Why an item can't go here, or null if it can. Items being moved are switched off and don't take up space.
    public string GetProblem(RectInt cells)
    {
        string problem = GetSpaceProblem(cells);
        if (problem != null) return problem;

        Vector3 p = player.position - baseplate.transform.position;
        bool onPlayer = p.x > cells.xMin - PlayerRadius && p.x < cells.xMax + PlayerRadius
            && p.z > cells.yMin - PlayerRadius && p.z < cells.yMax + PlayerRadius;
        return onPlayer ? "You are standing here" : null;
    }

    string GetSpaceProblem(RectInt cells)
    {
        int half = baseplate.Size / 2;
        if (cells.xMin < -half || cells.yMin < -half || cells.xMax > half || cells.yMax > half)
        {
            return "Outside the baseplate";
        }
        foreach (Vector2Int cell in cells.allPositionsWithin)
        {
            if (occupied.TryGetValue(cell, out PlacedItem other) && other.gameObject.activeSelf) return "This space is taken";
        }
        return null;
    }

    /// Takes items from the inventory and puts them on the plate, one per corner. Skips a corner where the
    /// item doesn't fit and stops when none are left. Returns how many were placed.
    public int PlaceAll(ItemDefinition item, IReadOnlyList<Vector2Int> corners, int rotation)
    {
        int count = 0;
        var edit = new FactoryEdit();
        PlayerData.Batch(() =>
        {
            foreach (Vector2Int corner in corners)
            {
                if (GetProblem(GetCells(item, corner, rotation)) != null) continue;
                PlacedRecord record = PlayerData.TryPlace(item, corner, rotation);
                if (record == null) break;
                Spawn(item, record).PlayDrop(count == 0);
                edit.Add(record, null, record.Copy());
                count++;
            }
        });
        edit.Label = count == 1 ? $"placed {item.DisplayName}" : $"placed {count} × {item.DisplayName}";
        history.Add(edit);
        UpdateNeighbours();
        return count;
    }

    /// Moves all of the items, or changes nothing and returns false. They must be switched off,
    /// so they don't block each other.
    public bool TryMoveAll(IReadOnlyList<(PlacedItem placed, Vector2Int corner, int rotation)> moves)
    {
        foreach (var (placed, corner, rotation) in moves)
        {
            if (GetProblem(GetCells(placed.Item, corner, rotation)) != null) return false;
        }
        // All leave before the first arrives, because one may land where another stood.
        foreach (var (placed, _, _) in moves) SetOccupied(placed, false);
        var edit = new FactoryEdit { Label = $"moved {Describe(moves[0].placed, moves.Count)}" };
        PlayerData.Batch(() =>
        {
            foreach (var (placed, corner, rotation) in moves)
            {
                PlacedRecord before = placed.Record.Copy();
                PlayerData.MovePlaced(placed.Record, corner, rotation);
                edit.Add(placed.Record, before, placed.Record.Copy());
                SetOccupied(placed, true);
                Pose pose = GetPose(placed.Cells, rotation);
                placed.transform.SetPositionAndRotation(pose.position, pose.rotation);
            }
        });
        history.Add(edit);
        UpdateNeighbours();
        return true;
    }

    /// Turns belts around, with everything that lies on them.
    public void Reverse(IReadOnlyList<PlacedItem> belts)
    {
        var edit = new FactoryEdit { Label = $"turned {Describe(belts[0], belts.Count)}" };
        PlayerData.Batch(() =>
        {
            foreach (PlacedItem belt in belts)
            {
                PlacedRecord before = belt.Record.Copy();
                PlayerData.MovePlaced(belt.Record, belt.Record.Corner, (belt.Record.rotation + 2) % 4);
                edit.Add(belt.Record, before, belt.Record.Copy());
                belt.transform.rotation = GetPose(belt.Cells, belt.Record.rotation).rotation;
            }
        });
        history.Add(edit);
        UpdateNeighbours();
    }

    /// Changes a choice of a placed item, such as its colour, and saves it.
    public void Change(PlacedItem placed, System.Action<PlacedRecord> change)
    {
        PlacedRecord before = placed.Record.Copy();
        PlayerData.ChangePlaced(placed.Record, change);
        var edit = new FactoryEdit { Label = $"changed {placed.Item.DisplayName}" };
        edit.Add(placed.Record, before, placed.Record.Copy());
        history.Add(edit);
        placed.ApplyChoices();
        UpdateNeighbours();
    }

    public void ReturnToInventory(IReadOnlyList<PlacedItem> returned)
    {
        var edit = new FactoryEdit { Label = $"picked up {Describe(returned[0], returned.Count)}" };
        PlayerData.Batch(() =>
        {
            foreach (PlacedItem placed in returned)
            {
                PlayerData.ReturnPlaced(placed.Record);
                edit.Add(placed.Record, placed.Record.Copy(), null);
                Remove(placed);
            }
        });
        history.Add(edit);
        UpdateNeighbours();
    }

    /// Returns false and changes nothing if it is the last one of an item the player must keep.
    public bool TrySell(PlacedItem placed)
    {
        if (!PlayerData.TrySellPlaced(placed.Record, placed.Item)) return false;
        var edit = new FactoryEdit { Label = $"sold {placed.Item.DisplayName}", IsSale = true };
        edit.Add(placed.Record, placed.Record.Copy(), null);
        history.Add(edit);
        Remove(placed);
        UpdateNeighbours();
        return true;
    }

    /// Takes back the last change, or does it again. Returns false and changes nothing if that is not possible.
    /// The message tells the player what happened, or why it didn't.
    public bool TryUndo(bool redo, out string message)
    {
        FactoryEdit edit = redo ? history.NextRedo : history.NextUndo;
        string word = redo ? "redo" : "undo";
        if (edit == null)
        {
            message = $"Nothing to {word}.";
            return false;
        }
        string problem = TryApply(edit, redo);
        message = problem != null ? $"Can't {word} \"{edit.Label}\". {problem}." : $"{(redo ? "Redid" : "Undid")}: {edit.Label}.";
        if (problem != null) return false;
        history.Advance(redo);
        return true;
    }

    /// Brings every record of the edit to how it was after it, or before it. Returns why that is not possible, or null.
    string TryApply(FactoryEdit edit, bool toAfter)
    {
        var changes = new List<(PlacedRecord record, PlacedRecord to, ItemDefinition item, PlacedItem placed, bool isPlacing)>();
        foreach (FactoryEdit.Step step in edit.Steps)
        {
            PlacedRecord from = toAfter ? step.Before : step.After, to = toAfter ? step.After : step.Before;
            PlacedItem placed = from == null ? null : items.Find(i => i.Record == step.Record);
            if (!ItemCatalog.TryGet(step.Record.id, out ItemDefinition item) || (from != null && placed == null)) return "The item is gone";
            bool isPlacing = to != null && (from == null || !GetCells(item, from.Corner, from.rotation).Equals(GetCells(item, to.Corner, to.rotation)));
            changes.Add((step.Record, to, item, placed, isPlacing));
        }

        // All leave before the first arrives, as in TryMoveAll.
        foreach (var change in changes)
        {
            if (change.placed != null) SetOccupied(change.placed, false);
        }
        string problem = FindProblem(edit, changes);
        if (problem != null)
        {
            foreach (var change in changes)
            {
                if (change.placed != null) SetOccupied(change.placed, true);
            }
            return problem;
        }

        bool isFirst = true;
        PlayerData.Batch(() =>
        {
            foreach (var (record, to, item, placed, isPlacing) in changes)
            {
                if (to == null)
                {
                    if (edit.IsSale) PlayerData.TrySellPlaced(record, item);
                    else PlayerData.ReturnPlaced(record);
                    Remove(placed);
                    if (isFirst) GameAudio.Play(edit.IsSale ? Sound.Sell : Sound.PickUp);
                }
                else if (placed == null)
                {
                    record.CopyFrom(to);
                    PlayerData.TryRestorePlaced(record, item, edit.IsSale);
                    Spawn(item, record).PlayDrop(isFirst);
                }
                else
                {
                    PlayerData.ChangePlaced(record, r => r.CopyFrom(to));
                    SetOccupied(placed, true);
                    Pose pose = GetPose(placed.Cells, record.rotation);
                    placed.transform.SetPositionAndRotation(pose.position, pose.rotation);
                    placed.ApplyChoices();
                    if (isPlacing) placed.PlayDrop(isFirst);
                    else if (isFirst) GameAudio.Play(Sound.Rotate);
                }
                isFirst = false;
            }
        });
        UpdateNeighbours();
        return null;
    }

    string FindProblem(FactoryEdit edit,
        List<(PlacedRecord record, PlacedRecord to, ItemDefinition item, PlacedItem placed, bool isPlacing)> changes)
    {
        var needed = new Dictionary<ItemDefinition, int>();
        foreach (var (_, to, item, placed, isPlacing) in changes)
        {
            if (to == null && edit.IsSale && !PlayerData.CanSell(item)) return $"This is your last {item.DisplayName}";
            string problem = isPlacing ? GetProblem(GetCells(item, to.Corner, to.rotation)) : null;
            if (problem != null) return problem;
            if (placed != null) continue;
            if (edit.IsSale)
            {
                double price = PlayerData.GetSellPrice(item);
                if (!PlayerData.CanAfford(price)) return $"You need {ItemText.Money(price)} to buy it back";
                continue;
            }
            needed.TryGetValue(item, out int count);
            needed[item] = ++count;
            if (PlayerData.GetCount(item) < count) return $"You don't have enough of {item.DisplayName}";
        }
        return null;
    }

    static string Describe(PlacedItem first, int count) => count == 1 ? first.Item.DisplayName : $"{count} items";

    /// The item's model on its own, also used for the placement preview.
    public GameObject CreateModel(ItemDefinition item, Transform parent)
    {
        if (item.Model != null)
        {
            GameObject model = Instantiate(item.Model, parent, false);
            if (item.ConveyorSpeed is float speed) BeltSurface.Apply(model, speed);
            foreach (MeshRenderer part in model.GetComponentsInChildren<MeshRenderer>())
            {
                if (PlacedItem.IsSensor(part.name)) part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // Gates push to the right until the player chooses the left.
                if (PlacedItem.IsSideLip(part.name) && parent.InverseTransformPoint(part.bounds.center).x < 0f) part.gameObject.SetActive(false);
            }
            return model;
        }

        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(block.GetComponent<Collider>());
        block.GetComponent<Renderer>().sharedMaterial = fallbackMaterial;
        block.transform.SetParent(parent, false);
        block.transform.localScale = new Vector3(item.Footprint.x * 0.95f, 1f, item.Footprint.y * 0.95f);
        block.transform.localPosition = Vector3.up * 0.5f;
        return block;
    }

    void LoadAll()
    {
        foreach (PlacedItem placed in GetComponentsInChildren<PlacedItem>(true)) Destroy(placed.gameObject);
        occupied.Clear();
        items.Clear();
        history.Clear();
        motion.Clear();
        ReturnedOnLoad = 0;
        // A copy, because returning an item changes the saved list.
        foreach (PlacedRecord record in new List<PlacedRecord>(PlayerData.Placed))
        {
            if (!ItemCatalog.TryGet(record.id, out ItemDefinition item))
            {
                Debug.LogWarning($"A placed item has the unknown id '{record.id}'. It stays in the save but is not shown.");
            }
            else if (GetSpaceProblem(GetCells(item, record.Corner, record.rotation)) != null)
            {
                PlayerData.ReturnPlaced(record);
                ReturnedOnLoad++;
            }
            else
            {
                Spawn(item, record);
            }
        }
        UpdateNeighbours();
    }

    /// Walls stand along every belt that has them, except where another belt feeds in from that side.
    /// A lip shows only where nothing stands next to it.
    void UpdateNeighbours()
    {
        foreach (PlacedItem placed in items)
        {
            if (placed.HasWalls) placed.OpenWalls(IsFedFrom(placed, -1), IsFedFrom(placed, 1));
            if (placed.Item.ConveyorSpeed == null) continue;
            Transform t = placed.transform;
            Vector2Int size = placed.Item.Footprint;
            placed.ShowLips(IsFree(t, t.forward, size.y), IsFree(t, -t.right, size.x), IsFree(t, t.right, size.x));
        }
    }

    /// Whether nothing stands where a belt would lead: the two cells beyond the edge on that side. `size` is how
    /// long the item is in that direction.
    bool IsFree(Transform belt, Vector3 direction, int size)
    {
        Vector3 beyond = belt.position + direction * (size + 1) * 0.5f;
        Vector3 across = Vector3.Cross(Vector3.up, direction) * 0.5f;
        return !occupied.ContainsKey(GetCell(beyond + across)) && !occupied.ContainsKey(GetCell(beyond - across));
    }

    /// side is -1 for left and 1 for right.
    bool IsFedFrom(PlacedItem belt, int side)
    {
        Vector2Int size = belt.Item.Footprint;
        for (int i = 0; i < size.y; i++)
        {
            Vector3 beside = belt.transform.TransformPoint(side * (size.x + 1) * 0.5f, 0f, i + 0.5f - size.y * 0.5f);
            if (!occupied.TryGetValue(GetCell(beside), out PlacedItem other) || other.Item.ConveyorSpeed == null) continue;
            Transform t = other.transform;
            Vector3 toBelt = belt.transform.right * -side;
            bool facesBelt = Vector3.Dot(t.forward, toBelt) > 0.9f || (other.IsGate && Vector3.Dot(other.PushDirection, toBelt) > 0.9f);
            // The pillars beside an upgrader's belt feed nothing.
            if (facesBelt && Mathf.Abs(Vector3.Dot(beside - t.position, t.right)) <= OreFlow.BeltHalfWidth) return true;
        }
        return false;
    }

    PlacedItem Spawn(ItemDefinition item, PlacedRecord record)
    {
        Pose pose = GetPose(GetCells(item, record.Corner, record.rotation), record.rotation);
        var root = new GameObject(item.DisplayName);
        root.transform.SetParent(transform, false);
        root.transform.SetPositionAndRotation(pose.position, pose.rotation);
        CreateModel(item, root.transform);
        ItemColliders.Add(root.transform, item.Footprint);

        var placed = root.AddComponent<PlacedItem>();
        placed.Initialize(item, record);
        motion.Add(placed);
        items.Add(placed);
        SetOccupied(placed, true);
        return placed;
    }

    void Remove(PlacedItem placed)
    {
        SetOccupied(placed, false);
        items.Remove(placed);
        motion.Remove(placed);
        Destroy(placed.gameObject);
    }

    void SetOccupied(PlacedItem placed, bool isOccupied)
    {
        foreach (Vector2Int cell in placed.Cells.allPositionsWithin)
        {
            if (isOccupied) occupied[cell] = placed;
            else occupied.Remove(cell);
        }
    }
}
