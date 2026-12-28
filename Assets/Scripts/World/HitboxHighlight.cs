using UnityEngine;

/// A see-through box around the space a placed item takes up: its grid cells, as high as its model.
/// Marks the item under the cursor.
public class HitboxHighlight
{
    // Keeps the box clear of the item's own sides and of its neighbours.
    const float Margin = 0.03f;

    readonly GameObject gameObject;
    readonly MeshRenderer renderer;
    readonly Mesh mesh;
    Vector3 builtSize;

    public PlacedItem Item { get; private set; }

    public HitboxHighlight(Transform parent, Material edges, Material sides)
    {
        gameObject = new GameObject("Hitbox Highlight");
        gameObject.transform.SetParent(parent, false);
        mesh = new Mesh { name = "Hitbox Highlight" };
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.sharedMaterials = new[] { edges, sides };
        gameObject.SetActive(false);
    }

    public void Show(PlacedItem item, Factory factory)
    {
        Item = item;
        RectInt cells = item.Cells;
        var size = new Vector3(cells.width, item.Height, cells.height);
        if (size != builtSize) Build(size);
        gameObject.transform.position = factory.GetPose(cells, 0).position;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        Item = null;
        // Already gone when the scene is closing.
        if (gameObject != null) gameObject.SetActive(false);
    }

    public void Destroy()
    {
        if (gameObject != null) Object.Destroy(gameObject);
        Object.Destroy(mesh);
    }

    void Build(Vector3 size)
    {
        builtSize = size;
        // Bigger machines are seen from further away.
        float edge = 0.05f + 0.012f * Mathf.Max(size.x, size.y, size.z);
        Vector3 outer = size + new Vector3(2f, 1f, 2f) * Margin;
        var middle = new Vector3(0f, outer.y * 0.5f, 0f);
        Vector3 reach = (outer - Vector3.one * edge) * 0.5f;
        var builder = new ChamferedMeshBuilder(2);
        for (int s = -1; s <= 1; s += 2)
        {
            for (int t = -1; t <= 1; t += 2)
            {
                builder.AddBlock(middle + new Vector3(0f, s * reach.y, t * reach.z), new Vector3(outer.x, edge, edge), 0);
                builder.AddBlock(middle + new Vector3(s * reach.x, t * reach.y, 0f), new Vector3(edge, edge, outer.z - 2f * edge), 0);
                builder.AddBlock(middle + new Vector3(s * reach.x, 0f, t * reach.z), new Vector3(edge, outer.y - 2f * edge, edge), 0);
            }
        }
        builder.AddBlock(middle, outer - Vector3.one * (edge * 0.5f), 1);
        builder.Apply(mesh);
    }
}
