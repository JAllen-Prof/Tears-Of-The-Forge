using System.Collections.Generic;
using UnityEngine;

/// Builds flat-shaded chamfered blocks in code, for the baseplate and the frames on it. Item models have sharp edges.
public class ChamferedMeshBuilder
{
    readonly List<Vector3> vertices = new();
    readonly List<Vector3> normals = new();
    readonly List<Vector2> uvs = new();
    readonly List<int>[] triangles;

    public ChamferedMeshBuilder(int materialCount)
    {
        triangles = new List<int>[materialCount];
        for (int i = 0; i < materialCount; i++) triangles[i] = new List<int>();
    }

    /// taper scales the top face; values above 1 make the block wider at the top.
    public void AddBlock(Vector3 center, Vector3 size, int material, float bevel = 0f, float taper = 1f)
    {
        Vector3 half = size * 0.5f;

        // The point on face `axis` nearest the corner given by `sign`, inset by the bevel.
        Vector3 Corner(Vector3 sign, int axis)
        {
            Vector3 p = Vector3.Scale(sign, half);
            for (int i = 0; i < 3; i++)
            {
                if (i != axis) p[i] -= sign[i] * bevel;
            }
            float scale = Mathf.Lerp(1f, taper, p.y / size.y + 0.5f);
            return center + new Vector3(p.x * scale, p.y, p.z * scale);
        }

        for (int axis = 0; axis < 3; axis++)
        {
            int u = (axis + 1) % 3;
            int v = (axis + 2) % 3;
            for (int s = -1; s <= 1; s += 2)
            {
                AddFace(center, material,
                    Corner(Sign(axis, s, u, -1, v, -1), axis), Corner(Sign(axis, s, u, 1, v, -1), axis),
                    Corner(Sign(axis, s, u, 1, v, 1), axis), Corner(Sign(axis, s, u, -1, v, 1), axis));
                if (bevel <= 0f) continue;

                // The chamfer strip along the edge where faces u and v meet.
                for (int t = -1; t <= 1; t += 2)
                {
                    Vector3 a = Sign(axis, -1, u, s, v, t);
                    Vector3 b = Sign(axis, 1, u, s, v, t);
                    AddFace(center, material, Corner(a, u), Corner(b, u), Corner(b, v), Corner(a, v));
                }
            }
        }

        if (bevel <= 0f) return;
        for (int i = 0; i < 8; i++)
        {
            var sign = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 2) * 2 - 1);
            AddFace(center, material, Corner(sign, 0), Corner(sign, 1), Corner(sign, 2));
        }
    }

    public void Apply(Mesh mesh)
    {
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = triangles.Length;
        for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
        mesh.RecalculateTangents();
    }

    static Vector3 Sign(int a, float av, int b, float bv, int c, float cv)
    {
        Vector3 sign = default;
        sign[a] = av;
        sign[b] = bv;
        sign[c] = cv;
        return sign;
    }

    void AddFace(Vector3 blockCenter, int material, params Vector3[] points)
    {
        Vector3 normal = Vector3.Cross(points[1] - points[0], points[2] - points[0]).normalized;
        if (Vector3.Dot(normal, points[0] - blockCenter) < 0f)
        {
            System.Array.Reverse(points);
            normal = -normal;
        }

        int first = vertices.Count;
        var weight = new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));
        foreach (Vector3 p in points)
        {
            vertices.Add(p);
            normals.Add(normal);
            // Box mapping at one UV unit per metre, so textures never stretch.
            uvs.Add(weight.y >= weight.x && weight.y >= weight.z ? new Vector2(p.x, p.z)
                : weight.x >= weight.z ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y));
        }
        for (int i = 2; i < points.Length; i++)
        {
            triangles[material].Add(first);
            triangles[material].Add(first + i - 1);
            triangles[material].Add(first + i);
        }
    }
}
