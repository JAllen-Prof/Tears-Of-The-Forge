using System.Collections.Generic;
using UnityEngine;

/// The colours that link teleporters: a sender sends to receivers of the same one. Saves keep the position in the
/// list, so add new ones at the end.
public static class Channels
{
    // As bright as the other glow materials, see section 2 of the style guide.
    const float Glow = 2f;

    public static readonly IReadOnlyList<(string name, Color color)> All = new (string, Color)[]
    {
        ("Cyan", new Color32(0x4F, 0xD8, 0xFF, 0xFF)),
        ("Orange", new Color32(0xFF, 0x6A, 0x1F, 0xFF)),
        ("Green", new Color32(0x3D, 0xFF, 0x6E, 0xFF)),
        ("Purple", new Color32(0xB4, 0x4C, 0xFF, 0xFF)),
        ("Yellow", new Color32(0xFF, 0xD2, 0x3F, 0xFF)),
        ("Pink", new Color32(0xFF, 0x5F, 0xB0, 0xFF)),
        ("Blue", new Color32(0x3F, 0x62, 0xFF, 0xFF)),
        ("White", new Color32(0xE8, 0xEA, 0xF2, 0xFF)),
    };

    static readonly Dictionary<int, Material> materials = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => materials.Clear();

    /// The glow material of a channel, shared by all its teleporters. glow is any of the tier glow materials.
    public static Material GetMaterial(int channel, Material glow)
    {
        if (materials.TryGetValue(channel, out Material material) && material != null) return material;
        material = new Material(glow) { name = "Channel " + All[channel].name };
        material.SetColor("_EmissionColor", All[channel].color.linear * Glow);
        materials[channel] = material;
        return material;
    }
}
