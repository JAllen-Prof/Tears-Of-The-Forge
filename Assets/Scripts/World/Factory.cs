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

    public Material BeltFlowMaterial => beltFlowMaterial;
    public Baseplate Baseplate => baseplate;
    public IReadOnlyList<PlacedItem> Items => items;

    /// How many saved items had no room and went back to the inventory, for example after
    /// an update made an item bigger.
    public int ReturnedOnLoad { get; private set; }

    void Awake() => LoadAll();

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
        PlayerData.Batch(() =>
        {
            foreach (Vector2Int corner in corners)
            {
                if (GetProblem(GetCells(item, corner, rotation)) != null) continue;
                PlacedRecord record = PlayerData.TryPlace(item, corner, rotation);
                if (record == null) break;
                Spawn(item, record).PlayDrop(count == 0);
                count++;
            }
        });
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
        PlayerData.Batch(() =>
        {
            foreach (var (placed, corner, rotation) in moves)
            {
                PlayerData.MovePlaced(placed.Record, corner, rotation);
                SetOccupied(placed, true);
                Pose pose = GetPose(placed.Cells, rotation);
                placed.transform.SetPositionAndRotation(pose.position, pose.rotation);
            }
        });
        UpdateNeighbours();
        return true;
    }

    /// Turns belts around, with everything that lies on them.
    public void Reverse(IReadOnlyList<PlacedItem> belts)
    {
        PlayerData.Batch(() =>
        {
            foreach (PlacedItem belt in belts)
            {
                PlayerData.MovePlaced(belt.Record, belt.Record.Corner, (belt.Record.rotation + 2) % 4);
                belt.transform.rotation = GetPose(belt.Cells, belt.Record.rotation).rotation;
            }
        });
        UpdateNeighbours();
    }

    /// Changes a choice of a placed item, such as its colour, and saves it.
    public void Change(PlacedItem placed, System.Action<PlacedRecord> change)
    {
        PlayerData.ChangePlaced(placed.Record, change);
        placed.ApplyChoices();
        UpdateNeighbours();
    }

    public void ReturnToInventory(IReadOnlyList<PlacedItem> returned)
    {
        PlayerData.Batch(() =>
        {
            foreach (PlacedItem placed in returned)
            {
                PlayerData.ReturnPlaced(placed.Record);
                Remove(placed);
            }
        });
        UpdateNeighbours();
    }

    /// Returns false and changes nothing if it is the last one of an item the player must keep.
    public bool TrySell(PlacedItem placed)
    {
        if (!PlayerData.TrySellPlaced(placed.Record, placed.Item)) return false;
        Remove(placed);
        UpdateNeighbours();
        return true;
    }

    /// The item's model on its own, also used for the placement preview.
    public GameObject CreateModel(ItemDefinition item, Transform parent)
    {
        if (item.Model != null)
        {
            GameObject model = Instantiate(item.Model, parent, false);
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
        items.Add(placed);
        SetOccupied(placed, true);
        return placed;
    }

    void Remove(PlacedItem placed)
    {
        SetOccupied(placed, false);
        items.Remove(placed);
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
