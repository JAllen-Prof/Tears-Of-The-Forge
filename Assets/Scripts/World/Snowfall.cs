using UnityEngine;
using UnityEngine.Rendering;

/// Makes the snow that falls outside the windows: one mesh with a few flakes behind each of them. The shader moves the
/// flakes, so it costs one draw call and no work per frame. World Effects in the settings turns it off.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Snowfall : MonoBehaviour
{
    // Metres. Behind the outside of the walls, from below the sill.
    const float Near = 143f, Depth = 34f, HalfWidth = 24f, Bottom = 18f;

    static readonly Vector2[] Corners = { new(-0.5f, 0f), new(0f, 0.5f), new(0f, -0.5f), new(0.5f, 0f) };

    [SerializeField, Range(20, 400)] int flakesPerWindow = 170;

    Mesh mesh;

    void Awake()
    {
        int windows = 0;
        foreach (float[] wall in SunShafts.Windows) windows += wall.Length;
        int count = windows * flakesPerWindow;
        var points = new Vector3[count * 4];
        var corners = new Vector2[count * 4];
        var randoms = new Vector3[count * 4];
        var triangles = new int[count * 6];
        var random = new System.Random(5);
        float Next() => (float)random.NextDouble();

        int flake = 0;
        for (int side = 0; side < SunShafts.Windows.Length; side++)
        {
            Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
            foreach (float u in SunShafts.Windows[side])
            {
                for (int i = 0; i < flakesPerWindow; i++, flake++)
                {
                    Vector3 place = turn * new Vector3(u + Mathf.Lerp(-HalfWidth, HalfWidth, Next()), Bottom, Near + Next() * Depth);
                    var seed = new Vector3(Next(), Next(), Next());
                    int first = flake * 4;
                    for (int c = 0; c < 4; c++)
                    {
                        points[first + c] = place;
                        corners[first + c] = Corners[c];
                        randoms[first + c] = seed;
                    }
                    int t = flake * 6;
                    (triangles[t], triangles[t + 1], triangles[t + 2]) = (first, first + 1, first + 2);
                    (triangles[t + 3], triangles[t + 4], triangles[t + 5]) = (first + 2, first + 1, first + 3);
                }
            }
        }
        mesh = new Mesh { name = "Snowfall", indexFormat = points.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(points);
        mesh.SetUVs(0, corners);
        mesh.SetUVs(1, randoms);
        mesh.SetTriangles(triangles, 0);
        // The shader moves the flakes, so the real size is that of the whole hall and what is right outside.
        mesh.bounds = new Bounds(new Vector3(0f, 60f, 0f), Vector3.one * 380f);
        mesh.UploadMeshData(true);
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void OnDestroy() => Destroy(mesh);
}
