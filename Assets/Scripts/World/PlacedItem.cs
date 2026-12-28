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

    // The parts of the model named wall_...: solid sides of a belt. Null when it has none.
    GameObject leftWall;
    GameObject rightWall;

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
            if (!part.name.StartsWith("wall")) continue;
            Vector3 centre = part.transform.TransformPoint(part.sharedMesh.bounds.center);
            if (transform.InverseTransformPoint(centre).x < 0f) leftWall = part.gameObject;
            else rightWall = part.gameObject;
        }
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
    public void PlayDrop(bool withSound = true) => StartCoroutine(Drop(withSound));

    IEnumerator Drop(bool withSound)
    {
        Vector3 rest = transform.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / DropTime)
        {
            transform.position = rest + Vector3.up * (DropHeight * (1f - t * t));
            yield return null;
        }
        transform.position = rest;
        if (withSound) GameAudio.Play(Sound.Place);
    }
}
