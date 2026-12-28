using System.Collections.Generic;
using UnityEngine;

/// How the ore of a mine looks. Every ore is the same cube; only its materials and sparks differ.
/// What the item leaves empty is taken from the mine's own model, so its ore always matches it.
public class OreLook
{
    static readonly Dictionary<ItemDefinition, OreLook> looks = new();

    /// The body first, then the studs, like the slots of the ore model.
    public Material[] Materials { get; private set; }
    public Color SparkColor { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => looks.Clear();

    /// plain is used for a mine without a model.
    public static OreLook Of(ItemDefinition mine, Material[] plain)
    {
        if (looks.TryGetValue(mine, out OreLook look)) return look;
        Material body = mine.OreBody != null ? mine.OreBody : FindLargest(mine.Model, false);
        Material studs = mine.OreStuds != null ? mine.OreStuds : FindLargest(mine.Model, true);
        if (body == null) body = plain[0];
        if (studs == null) studs = plain[1];
        Color glow = IsGlow(studs) ? studs.GetColor("_EmissionColor") : Color.white;
        look = new OreLook
        {
            Materials = new[] { body, studs },
            // The spark material makes it brighter again.
            SparkColor = (glow / glow.maxColorComponent).gamma,
        };
        looks.Add(mine, look);
        return look;
    }

    static bool IsGlow(Material material) => material.IsKeywordEnabled("_EMISSION")
        && material.GetColor("_EmissionColor").maxColorComponent > 0.1f;

    /// The glowing or dark material that covers most of a model. Null if it has none.
    static Material FindLargest(GameObject model, bool glowing)
    {
        if (model == null) return null;
        var areas = new Dictionary<Material, float>();
        Material largest = null;
        foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
        {
            Mesh mesh = filter.sharedMesh;
            if (mesh == null || !mesh.isReadable || !filter.TryGetComponent(out MeshRenderer renderer)) continue;
            Material[] materials = renderer.sharedMaterials;
            Vector3[] vertices = mesh.vertices;
            for (int i = 0; i < Mathf.Min(materials.Length, mesh.subMeshCount); i++)
            {
                Material material = materials[i];
                if (material == null || IsGlow(material) != glowing) continue;
                areas.TryGetValue(material, out float area);
                int[] triangles = mesh.GetTriangles(i);
                for (int t = 0; t < triangles.Length; t += 3)
                {
                    Vector3 a = vertices[triangles[t]];
                    area += Vector3.Cross(vertices[triangles[t + 1]] - a, vertices[triangles[t + 2]] - a).magnitude;
                }
                areas[material] = area;
                if (largest == null || area > areas[largest]) largest = material;
            }
        }
        return largest;
    }
}
