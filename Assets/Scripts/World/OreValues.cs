using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

/// The floating text above every ore with what it is worth, in the design of the tier of the mine it came from.
/// All texts are one mesh that is drawn once, because a text object per ore would cost far more. They have no
/// colliders, so they are never in the way of the cursor. Tools/UI/make_tier_textures.py makes the letters.
[RequireComponent(typeof(OreFlow))]
[DefaultExecutionOrder(100)] // After the camera has moved.
public class OreValues : MonoBehaviour
{
    const int MaxTexts = 600;
    const int MaxLetters = 10;

    // Metres. Between the smallest and largest size, a text keeps the same size on the screen. The player's setting multiplies all of it.
    const float MinSize = 0.32f;
    const float MaxSize = 1.1f;
    const float SizePerMetre = 0.05f;
    const float FadeStart = 28f;
    const float FadeEnd = 36f;

    // The text stands in front of the ore and above it as the camera sees it. Half the diagonal of an ore is
    // 0.35 m, so they can't cut into each other from any side.
    const float TowardCamera = 0.36f;
    const float AboveOre = 0.24f;

    // The layout of OreText.png.
    const int Columns = 8;
    const float TextureSize = 512f;
    const float CellWidth = 64f;
    const float CellHeight = 80f;
    const float FillTop = 360f;
    const float FillHeight = 28f;
    const float FillMargin = 5f;

    [SerializeField] Material material;
    [Tooltip("The letters in OreText.png and how wide they are. Made together with the picture.")]
    [SerializeField] TextAsset letters;

    [Serializable]
    class Letters
    {
        public string characters;
        /// Parts of the height of a cell.
        public float[] widths;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Vertex
    {
        public Vector3 Position;
        public Vector4 Uv;
        public float Alpha;
    }

    /// What an ore was worth when its text was made.
    class Text
    {
        public double Value = double.NaN;
        public bool IsScientific;
        public int Count;
        public readonly byte[] Letters = new byte[MaxLetters];
        public float Width;
    }

    readonly Dictionary<Ore, Text> texts = new();
    readonly Vertex[] vertices = new Vertex[MaxTexts * MaxLetters * 4];
    readonly (float distance, Ore ore)[] order = new (float, Ore)[MaxTexts];
    static readonly Comparison<(float distance, Ore ore)> FarthestFirst = (a, b) => b.distance.CompareTo(a.distance);
    static readonly IComparer<(float distance, Ore ore)> Order = Comparer<(float distance, Ore ore)>.Create(FarthestFirst);
    OreFlow flow;
    Camera view;
    Mesh mesh;
    Letters alphabet;

    /// How many are drawn right now.
    public int Shown { get; private set; }

    void Awake()
    {
        flow = GetComponent<OreFlow>();
        alphabet = JsonUtility.FromJson<Letters>(letters.text);
        mesh = new Mesh { name = "Ore Values", bounds = new Bounds(Vector3.zero, Vector3.one * 2000f) };
        mesh.MarkDynamic();
        mesh.SetVertexBufferParams(vertices.Length,
            new VertexAttributeDescriptor(VertexAttribute.Position),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, dimension: 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, dimension: 1));
        var indices = new ushort[vertices.Length / 4 * 6];
        for (int i = 0, v = 0; i < indices.Length; i += 6, v += 4)
        {
            indices[i] = (ushort)v;
            indices[i + 1] = indices[i + 4] = (ushort)(v + 1);
            indices[i + 2] = indices[i + 3] = (ushort)(v + 2);
            indices[i + 5] = (ushort)(v + 3);
        }
        mesh.SetIndexBufferParams(indices.Length, IndexFormat.UInt16);
        mesh.SetIndexBufferData(indices, 0, 0, indices.Length, MeshUpdateFlags.DontRecalculateBounds);
    }

    void OnDestroy() => Destroy(mesh);

    void LateUpdate()
    {
        Shown = 0;
        if (GameSettings.OreValueText.Value == 0) return;
        if (view == null) view = Camera.main;
        if (view == null) return;

        Transform eye = view.transform;
        Vector3 origin = eye.position, forward = eye.forward;
        foreach (Ore ore in flow.Ores)
        {
            Vector3 toOre = ore.Position - origin;
            if (Vector3.Dot(toOre, forward) <= 0f || toOre.sqrMagnitude > FadeEnd * FadeEnd) continue;
            order[Shown++] = (toOre.magnitude, ore);
            if (Shown == MaxTexts) break;
        }
        if (Shown == 0) return;
        // Near texts cover far ones. A fixed order also keeps them from flickering.
        Array.Sort(order, 0, Shown, Order);

        int count = 0;
        for (int i = 0; i < Shown; i++) count = Add(order[i].ore, order[i].distance, eye.right, eye.up, forward, count);
        mesh.SetVertexBufferData(vertices, 0, 0, count, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
        mesh.SetSubMesh(0, new SubMeshDescriptor(0, count / 4 * 6) { vertexCount = count },
            MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
        var look = new RenderParams(material) { worldBounds = mesh.bounds, camera = view };
        Graphics.RenderMesh(look, mesh, 0, Matrix4x4.identity);
    }

    int Add(Ore ore, float distance, Vector3 right, Vector3 up, Vector3 forward, int count)
    {
        // Ores are used again, so this stays as small as the most ore there ever was.
        if (!texts.TryGetValue(ore, out Text text)) texts.Add(ore, text = new Text());
        if (text.Value != ore.Value || text.IsScientific != GameSettings.IsScientific) Write(text, ore.Value);

        float size = Mathf.Clamp(distance * SizePerMetre, MinSize, MaxSize) * GameSettings.OreTextScale;
        float alpha = Mathf.InverseLerp(FadeEnd, FadeStart, distance);
        Vector3 pen = ore.Position - forward * TowardCamera + up * (AboveOre + size * 0.5f) - right * (text.Width * size * 0.5f);
        float cell = size * CellWidth / CellHeight;
        float fillRow = FillTop + ((int)ore.Source.Tier - 1) * FillHeight;
        float fillBottom = 1f - (fillRow + FillHeight - FillMargin) / TextureSize;
        float fillUp = 1f - (fillRow + FillMargin) / TextureSize;
        float along = 0f;
        for (int i = 0; i < text.Count; i++)
        {
            int letter = text.Letters[i];
            float width = alphabet.widths[letter];
            // Letters stand in the middle of their cells, and neighbouring cells overlap.
            Vector3 left = pen + right * ((along + width * 0.5f) * size - cell * 0.5f);
            float fromLeft = Mathf.Clamp01(along / text.Width), toRight = Mathf.Clamp01((along + width) / text.Width);
            float u = letter % Columns * CellWidth / TextureSize, v = 1f - letter / Columns * CellHeight / TextureSize;
            for (int corner = 0; corner < 4; corner++)
            {
                bool isRight = (corner & 1) == 1, isTop = corner >= 2;
                vertices[count++] = new Vertex
                {
                    Position = left + right * (isRight ? cell : 0f) + up * (isTop ? size * 0.5f : -size * 0.5f),
                    Uv = new Vector4(u + (isRight ? CellWidth / TextureSize : 0f), v - (isTop ? 0f : CellHeight / TextureSize),
                        isRight ? toRight : fromLeft, isTop ? fillUp : fillBottom),
                    Alpha = alpha,
                };
            }
            along += width;
        }
        return count;
    }

    void Write(Text text, double value)
    {
        text.Value = value;
        text.IsScientific = GameSettings.IsScientific;
        text.Count = 0;
        text.Width = 0f;
        foreach (char character in ItemText.Money(value))
        {
            int letter = alphabet.characters.IndexOf(character);
            if (letter < 0 || text.Count == MaxLetters) continue;
            text.Letters[text.Count++] = (byte)letter;
            text.Width += alphabet.widths[letter];
        }
    }
}
