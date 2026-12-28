using UnityEngine;

/// A thin outline around grid cells: marks selected items and the placement target.
public class GridFrame
{
    const float Thickness = 0.08f;

    readonly GameObject gameObject;
    readonly MeshRenderer renderer;
    readonly Mesh mesh;
    Vector2Int builtSize;

    public GridFrame(Transform parent)
    {
        gameObject = new GameObject("Grid Frame");
        gameObject.transform.SetParent(parent, false);
        mesh = new Mesh { name = "Grid Frame" };
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        gameObject.SetActive(false);
    }

    public void Show(Vector3 center, Vector2Int size, Material material)
    {
        if (size != builtSize) Build(size);
        gameObject.transform.position = center;
        renderer.sharedMaterial = material;
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        // Already gone when the scene is closing.
        if (gameObject != null) gameObject.SetActive(false);
    }

    public void Destroy()
    {
        if (gameObject != null) Object.Destroy(gameObject);
        Object.Destroy(mesh);
    }

    void Build(Vector2Int size)
    {
        builtSize = size;
        var builder = new ChamferedMeshBuilder(1);
        for (int s = -1; s <= 1; s += 2)
        {
            builder.AddBlock(new Vector3(0f, 0.03f, s * size.y * 0.5f), new Vector3(size.x + Thickness, 0.06f, Thickness), 0);
            builder.AddBlock(new Vector3(s * size.x * 0.5f, 0.03f, 0f), new Vector3(Thickness, 0.06f, size.y - Thickness), 0);
        }
        builder.Apply(mesh);
    }
}
