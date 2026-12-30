using System.Collections.Generic;
using UnityEngine;

/// Runs the treads of all belts. Belts of the same speed share one material, whose texture moves along the belt.
public static class BeltSurface
{
    const string TreadMaterial = "M_BeltTread";
    // Treads repeat every half metre. Moving further than a quarter in one frame, they would seem to run backwards.
    const float MaxMove = 0.2f;
    static readonly int Texture = Shader.PropertyToID("_BaseMap");
    static readonly Dictionary<float, Material> surfaces = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => surfaces.Clear();

    /// Gives the treads of a model the speed of its belt.
    public static void Apply(GameObject model, float speed)
    {
        foreach (MeshRenderer part in model.GetComponentsInChildren<MeshRenderer>(true))
        {
            Material[] materials = part.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null || materials[i].name != TreadMaterial) continue;
                if (!surfaces.TryGetValue(speed, out Material surface) || surface == null)
                {
                    surface = new Material(materials[i]) { name = $"{TreadMaterial} {speed} m/s" };
                    surfaces[speed] = surface;
                }
                materials[i] = surface;
                changed = true;
            }
            if (changed) part.sharedMaterials = materials;
        }
    }

    /// Call once per frame. The texture is one metre long.
    public static void Run(float deltaTime)
    {
        foreach (var (speed, surface) in surfaces)
        {
            if (surface == null) continue;
            float offset = Mathf.Repeat(surface.GetTextureOffset(Texture).y + Mathf.Min(speed * deltaTime, MaxMove), 1f);
            surface.SetTextureOffset(Texture, new Vector2(0f, offset));
        }
    }
}
