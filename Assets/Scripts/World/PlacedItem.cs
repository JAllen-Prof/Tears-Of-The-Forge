using System.Collections;
using UnityEngine;

/// One item standing on the baseplate. Created and tracked by Factory.
public class PlacedItem : MonoBehaviour
{
    const float DropHeight = 0.35f;
    const float DropTime = 0.14f;

    public ItemDefinition Item { get; private set; }
    public PlacedRecord Record { get; private set; }
    /// The grid cells it stands on.
    public RectInt Cells => Factory.GetCells(Item, Record.Corner, Record.rotation);

    /// How high the model is.
    public float Height { get; private set; }

    // Used by OreFlow, for mines only.
    public float OreTimer { get; set; }
    public bool HasDroppedOre { get; set; }

    // Used by MachineMotion.
    public MachineMotion.Machine Machine { get; set; }

    // The parts of the model named wall_...: solid sides of a belt. Null when it has none.
    GameObject leftWall;
    GameObject rightWall;
    // The part named lip, at the exit of a belt.
    GameObject lip;
    // The parts named side_...: the lips of a gate, one for each side it can push to.
    GameObject leftLip;
    GameObject rightLip;
    // The part named beam or scan. Its space is in metres from the middle of the item, and ore must touch it.
    Bounds? sensor;

    /// Gates push ore this way.
    public Vector3 PushDirection => Record.pushLeft ? -transform.right : transform.right;
    public bool IsGate => Item.ConveyorKind is ConveyorKind.CountGate or ConveyorKind.SortingGate;

    /// Whether a part of a model is the beam of an upgrader, or the scan line of a gate or sender.
    public static bool IsSensor(string part) => part.StartsWith("beam") || part.StartsWith("scan");

    public static bool IsSideLip(string part) => part.StartsWith("side");

    /// Parts that MachineMotion moves.
    public static bool IsMoving(string part) => part.StartsWith("move_");

    /// Parts that nothing collides with: light, moving parts, and the lips that show which way a belt runs.
    public static bool IsIntangible(string part) => IsSensor(part) || IsSideLip(part) || IsMoving(part) || part.StartsWith("lip");

    public bool HasWalls => leftWall != null || rightWall != null;

    public void Initialize(ItemDefinition item, PlacedRecord record)
    {
        Item = item;
        Record = record;
        foreach (Renderer part in GetComponentsInChildren<Renderer>())
        {
            Height = Mathf.Max(Height, part.bounds.max.y - transform.position.y);
        }
        foreach (MeshFilter part in GetComponentsInChildren<MeshFilter>())
        {
            if (IsSensor(part.name)) sensor = GetBounds(part);
            if (!part.name.StartsWith("wall")) continue;
            Vector3 centre = part.transform.TransformPoint(part.sharedMesh.bounds.center);
            if (transform.InverseTransformPoint(centre).x < 0f) leftWall = part.gameObject;
            else rightWall = part.gameObject;
        }
        // An upgrader without a model still works: as if a beam crossed the middle of its belt.
        if (sensor == null && item.Tag == ItemTag.Upgrader) sensor = new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(2f, 0.6f, 0.05f));
        // One of them starts switched off, see Factory.CreateModel.
        foreach (MeshFilter part in GetComponentsInChildren<MeshFilter>(true))
        {
            if (part.name.StartsWith("lip")) lip = part.gameObject;
            if (!IsSideLip(part.name)) continue;
            if (GetBounds(part).center.x < 0f) leftLip = part.gameObject;
            else rightLip = part.gameObject;
        }
        ApplyChoices();
    }

    /// Shows what the player chose in the menu of this item.
    public void ApplyChoices()
    {
        if (Item.ConveyorKind is not (ConveyorKind.Sender or ConveyorKind.Receiver)) return;
        foreach (Renderer part in GetComponentsInChildren<Renderer>())
        {
            Material[] materials = part.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i].IsKeywordEnabled("_EMISSION")) materials[i] = Channels.GetMaterial(Record.Channel, materials[i]);
            }
            part.sharedMaterials = materials;
        }
    }

    /// Whether something with this radius touches the beam or scan line on its way between two points in the world.
    public bool IsSensed(Vector3 from, Vector3 to, float radius)
    {
        if (sensor is not Bounds space) return false;
        space.Expand(radius * 2f);
        Vector3 start = transform.InverseTransformPoint(from), end = transform.InverseTransformPoint(to);
        if (space.Contains(end)) return true;
        Vector3 way = end - start;
        return way != Vector3.zero && space.IntersectRay(new Ray(start, way), out float distance) && distance <= way.magnitude;
    }

    /// The space a part takes up, in metres from the middle of the item.
    Bounds GetBounds(MeshFilter part)
    {
        Bounds local = part.sharedMesh.bounds;
        var bounds = new Bounds(transform.InverseTransformPoint(part.transform.TransformPoint(local.center)), Vector3.zero);
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 2) * 2 - 1);
            bounds.Encapsulate(transform.InverseTransformPoint(part.transform.TransformPoint(local.center + Vector3.Scale(local.extents, corner))));
        }
        return bounds;
    }

    /// Shows the lips of a belt on the sides that are free. Of its side lips, a gate only has the one it pushes to.
    public void ShowLips(bool front, bool left, bool right)
    {
        if (lip != null) lip.SetActive(front);
        if (leftLip != null) leftLip.SetActive(left && Record.pushLeft);
        if (rightLip != null) rightLip.SetActive(right && !Record.pushLeft);
    }

    /// Takes a wall away where another belt feeds in. Only for items with walls.
    public void OpenWalls(bool left, bool right)
    {
        leftWall.SetActive(!left);
        rightWall.SetActive(!right);
    }

    /// Whether a wall stands between this item and a point beside it.
    public bool IsWalledFrom(Vector3 point)
    {
        if (!HasWalls) return false;
        float side = transform.InverseTransformPoint(point).x;
        if (Mathf.Abs(side) <= Item.Footprint.x * 0.5f) return false;
        return (side < 0f ? leftWall : rightWall).activeSelf;
    }

    /// A short, heavy drop onto the plate. When many land together, only one should make the sound.
    public void PlayDrop(bool withSound = true)
    {
        // An earlier drop would take it back to where it was.
        StopAllCoroutines();
        StartCoroutine(Drop(withSound));
    }

    IEnumerator Drop(bool withSound)
    {
        Vector3 rest = transform.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / DropTime)
        {
            transform.position = rest + Vector3.up * (DropHeight * (1f - t * t));
            yield return null;
        }
        transform.position = rest;
        GetComponentInParent<MachineMotion>().Land(this);
        if (withSound) GameAudio.Play(Sound.Place);
    }
}
