using System.Collections.Generic;
using UnityEngine;

/// Makes the sheets of light that fall in through the windows. The shader stretches them along the sunlight,
/// so they follow the sun by themselves.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class SunShafts : MonoBehaviour
{
    // The same as HALF, SILL, HEAD and WINDOW in Tools/Blender/make_forge_hall.py.
    const float Wall = 134f, Sill = 29f, Head = 86f, HalfWidth = 10.5f;
    const int Upright = 6, Flat = 5;

    // Where the windows are along each wall: north, east, south and west.
    public static readonly float[][] Windows = { new[] { -80f, 80f }, new[] { -80f, 0f, 80f }, new[] { -80f, 0f, 80f }, new[] { -80f, 0f, 80f } };

    readonly List<Vector3> points = new();
    readonly List<Vector3> normals = new();
    readonly List<Vector2> uvs = new();
    readonly List<int> triangles = new();
    Mesh mesh;

    void Awake()
    {
        for (int side = 0; side < Windows.Length; side++)
        {
            Quaternion turn = Quaternion.Euler(0f, side * 90f, 0f);
            foreach (float u in Windows[side])
            {
                for (int i = 0; i < Upright; i++)
                {
                    float x = u + Mathf.Lerp(-HalfWidth, HalfWidth, (i + 0.5f) / Upright);
                    AddSheet(turn, new Vector3(x, Sill, Wall), new Vector3(x, Head, Wall));
                }
                for (int i = 0; i < Flat; i++)
                {
                    float y = Mathf.Lerp(Sill, Head, (i + 0.5f) / Flat);
                    AddSheet(turn, new Vector3(u - HalfWidth, y, Wall), new Vector3(u + HalfWidth, y, Wall));
                }
            }
        }
        mesh = new Mesh { name = "Sun Shafts" };
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        // The shader moves the corners, so the real size is that of the whole hall.
        mesh.bounds = new Bounds(new Vector3(0f, 60f, 0f), Vector3.one * 300f);
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void OnDestroy() => Destroy(mesh);

    void AddSheet(Quaternion turn, Vector3 from, Vector3 to)
    {
        int first = points.Count;
        for (int i = 0; i < 4; i++)
        {
            points.Add(turn * (i % 2 == 0 ? from : to));
            normals.Add(turn * Vector3.back);
            uvs.Add(new Vector2(i % 2, i / 2));
        }
        triangles.AddRange(new[] { first, first + 1, first + 2, first + 2, first + 1, first + 3 });
    }
}
