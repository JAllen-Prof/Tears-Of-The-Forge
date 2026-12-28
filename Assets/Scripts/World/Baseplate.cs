using System;
using UnityEngine;

/// The buildable floor. Rebuilds itself at any size, so upgrades only need to call Upgrade().
/// The walkable surface is at local height 0, and cells are 1 x 1 m.
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider))]
public class Baseplate : MonoBehaviour
{
    // Must match the material order on the MeshRenderer.
    const int Grid = 0, Plate = 1, Stone = 2, Glow = 3;
    public const float RimWidth = 0.8f;

    [Tooltip("Side length in cells (1 cell = 1 m) at each upgrade level. Use even numbers.")]
    [SerializeField] int[] sizes = { 40, 60, 90, 130, 180 };
    [SerializeField, Min(0)] int level;

    Mesh mesh;
    bool needsRebuild;

    public int Level => Mathf.Clamp(level, 0, sizes.Length - 1);
    public int MaxLevel => sizes.Length - 1;
    public int Size => sizes[Level];
    /// The width of the corner pylons, which stand outside the grid.
    public float PylonWidth => 1.2f + Size * 0.015f;
    public bool CanUpgrade => Level < MaxLevel;
    public int NextSize => sizes[Mathf.Min(Level + 1, MaxLevel)];

    /// Raised after the plate changes size, with the new side length.
    public event Action<int> Resized;

    void OnEnable() => Rebuild();

    void OnValidate() => needsRebuild = true;

    void Update()
    {
        if (needsRebuild) Rebuild();
    }

    void OnDestroy()
    {
        if (Application.isPlaying) Destroy(mesh);
        else DestroyImmediate(mesh);
    }

    [ContextMenu("Upgrade Size")]
    public bool Upgrade()
    {
        if (!CanUpgrade) return false;
        SetLevel(Level + 1);
        return true;
    }

    public void SetLevel(int newLevel)
    {
        level = Mathf.Clamp(newLevel, 0, MaxLevel);
        Rebuild();
        Resized?.Invoke(Size);
    }

    void Rebuild()
    {
        needsRebuild = false;
        if (mesh == null) mesh = new Mesh { name = "Baseplate", hideFlags = HideFlags.HideAndDontSave };

        float size = Size;
        float half = size * 0.5f;
        float outer = size + RimWidth * 2f;
        float pylon = PylonWidth;
        float upperStone = size * 0.08f;
        float lowerStone = size * 0.1f;
        var builder = new ChamferedMeshBuilder(4);

        builder.AddBlock(new Vector3(0f, -0.25f, 0f), new Vector3(size, 0.5f, size), Grid);
        builder.AddBlock(new Vector3(0f, -1.2f, 0f), new Vector3(outer, 1.4f, outer), Plate, 0.15f);
        builder.AddBlock(new Vector3(0f, -1.8f - upperStone * 0.5f, 0f),
            new Vector3(size * 0.8f, upperStone, size * 0.8f), Stone, 0.4f, 1.2f);
        builder.AddBlock(new Vector3(0f, -1.8f - upperStone - lowerStone * 0.5f, 0f),
            new Vector3(size * 0.45f, lowerStone, size * 0.45f), Stone, 0.4f, 1.6f);

        for (int s = -1; s <= 1; s += 2)
        {
            float rim = s * (half + RimWidth * 0.5f);
            float strip = s * (half + RimWidth + 0.02f);
            builder.AddBlock(new Vector3(0f, -0.225f, rim), new Vector3(outer, 0.65f, RimWidth), Plate, 0.08f);
            builder.AddBlock(new Vector3(rim, -0.225f, 0f), new Vector3(RimWidth, 0.65f, size), Plate, 0.08f);
            builder.AddBlock(new Vector3(0f, -1.1f, strip), new Vector3(size - 4f, 0.14f, 0.1f), Glow);
            builder.AddBlock(new Vector3(strip, -1.1f, 0f), new Vector3(0.1f, 0.14f, size - 4f), Glow);

            for (int t = -1; t <= 1; t += 2)
            {
                // Pylons sit outside the grid, and grow with the plate.
                float offset = half + pylon * 0.5f;
                var corner = new Vector3(s * offset, pylon * 0.5f - 0.9f, t * offset);
                builder.AddBlock(corner, new Vector3(pylon, pylon, pylon), Plate, 0.12f, 0.75f);
                builder.AddBlock(corner + Vector3.up * (pylon * 0.5f + 0.08f),
                    new Vector3(pylon * 0.4f, 0.3f, pylon * 0.4f), Glow, 0.05f, 0.7f);
            }
        }

        builder.Apply(mesh);
        GetComponent<MeshFilter>().sharedMesh = mesh;
        var box = GetComponent<BoxCollider>();
        box.center = Vector3.down;
        box.size = new Vector3(outer, 2f, outer);
    }
}
