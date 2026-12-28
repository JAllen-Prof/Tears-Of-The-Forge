using System.Collections.Generic;
using UnityEngine;

/// One ore on its way through the factory. OreFlow moves it and OreValues shows what it is worth.
public class Ore
{
    public Transform Transform;
    public MeshRenderer Renderer;
    /// The mine that dropped it.
    public ItemDefinition Source;
    public OreLook Look;
    public Vector3 Position;
    public Vector3 Velocity;
    public double Value;
    public float Age;
    public Vector3 StuckPosition;
    public float StuckAge;

    /// The machine whose beam or scan line it is in right now. Being in it for longer still counts as one pass.
    public PlacedItem Touching;
    /// The gate that is pushing it to the side.
    public PlacedItem PushedBy;
    public readonly HashSet<PlacedItem> UpgradedBy = new();
    /// How often each count gate has scanned it.
    public readonly Dictionary<PlacedItem, int> Scans = new();
    /// Names such as "Burning", given by items with Ore Tags. Sorting gates can test them.
    public readonly HashSet<string> Tags = new();

    /// Ready to be used again for another ore.
    public void Forget()
    {
        Touching = PushedBy = null;
        Age = StuckAge = 0f;
        UpgradedBy.Clear();
        Scans.Clear();
        Tags.Clear();
    }
}
