using System.Collections.Generic;
using UnityEngine;

/// Gives a placed item the shape of its model to collide with. Parts that reach past its grid cells, such as the arm
/// of a mine, go on the Overhang layer: the cursor still finds them, but the player and camera pass through.
public static class ItemColliders
{
    const float Tolerance = 0.01f;

    /// The two halves of a model that was cut along the edge of its cells, by model and size.
    static readonly Dictionary<(Mesh, Vector2Int), (Mesh inside, Mesh outside)> cuts = new();

    public static int OverhangLayer => LayerMask.NameToLayer("Overhang");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => cuts.Clear();

    /// root must be the item itself, with its middle on the middle of its cells.
    public static void Add(Transform root, Vector2Int footprint)
    {
        foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
        {
            if (PlacedItem.IsIntangible(filter.name)) continue;
            Mesh mesh = filter.sharedMesh;
            Matrix4x4 toItem = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            if (Fits(mesh.bounds, toItem, footprint))
            {
                filter.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
                continue;
            }
            if (!cuts.TryGetValue((mesh, footprint), out var cut))
            {
                cut = Cut(mesh, toItem, footprint);
                cuts.Add((mesh, footprint), cut);
            }
            if (cut.inside != null) filter.gameObject.AddComponent<MeshCollider>().sharedMesh = cut.inside;
            var overhang = new GameObject("Overhang") { layer = OverhangLayer };
            overhang.transform.SetParent(filter.transform, false);
            overhang.AddComponent<MeshCollider>().sharedMesh = cut.outside;
        }
    }

    static bool Fits(Bounds bounds, Matrix4x4 toItem, Vector2Int footprint)
    {
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 2) * 2 - 1);
            Vector3 p = toItem.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, corner));
            if (Mathf.Abs(p.x) > footprint.x * 0.5f + Tolerance || Mathf.Abs(p.z) > footprint.y * 0.5f + Tolerance) return false;
        }
        return true;
    }

    /// Models are built from closed, convex parts. Each part is cut on its own, so every piece can be closed again.
    static (Mesh, Mesh) Cut(Mesh mesh, Matrix4x4 toItem, Vector2Int footprint)
    {
        Matrix4x4 toMesh = toItem.inverse;
        var inside = new List<Vector3>();
        var outside = new List<Vector3>();
        foreach (List<Vector3[]> part in FindParts(mesh, toItem))
        {
            List<Vector3[]> rest = part;
            for (int side = 0; side < 4 && rest.Count > 0; side++)
            {
                Vector3 normal = side switch { 0 => Vector3.right, 1 => Vector3.left, 2 => Vector3.forward, _ => Vector3.back };
                float edge = (side < 2 ? footprint.x : footprint.y) * 0.5f + Tolerance;
                var kept = new List<Vector3[]>();
                var cutOff = new List<Vector3[]>();
                Split(rest, new Plane(-normal, edge), kept, cutOff);
                AddTriangles(outside, cutOff, toMesh);
                rest = kept;
            }
            AddTriangles(inside, rest, toMesh);
        }
        return (ToMesh(inside, mesh.name + " inside"), ToMesh(outside, mesh.name + " outside"));
    }

    /// Groups the triangles that share corners. Points are relative to the item.
    static IEnumerable<List<Vector3[]>> FindParts(Mesh mesh, Matrix4x4 toItem)
    {
        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;
        // Every corner of a sharp edge has several vertices in the same place.
        var places = new Dictionary<Vector3Int, int>();
        var parents = new List<int>();
        var ids = new int[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            vertices[i] = toItem.MultiplyPoint3x4(vertices[i]);
            Vector3Int key = Vector3Int.RoundToInt(vertices[i] * 5000f);
            if (!places.TryGetValue(key, out ids[i]))
            {
                ids[i] = parents.Count;
                places.Add(key, ids[i]);
                parents.Add(ids[i]);
            }
        }

        int Find(int id)
        {
            while (parents[id] != id) id = parents[id] = parents[parents[id]];
            return id;
        }

        for (int i = 0; i < triangles.Length; i += 3)
        {
            parents[Find(ids[triangles[i]])] = Find(ids[triangles[i + 1]]);
            parents[Find(ids[triangles[i + 1]])] = Find(ids[triangles[i + 2]]);
        }
        var parts = new Dictionary<int, List<Vector3[]>>();
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int id = Find(ids[triangles[i]]);
            if (!parts.TryGetValue(id, out List<Vector3[]> part)) parts.Add(id, part = new List<Vector3[]>());
            part.Add(new[] { vertices[triangles[i]], vertices[triangles[i + 1]], vertices[triangles[i + 2]] });
        }
        return parts.Values;
    }

    /// Cuts the faces of one convex part along a plane and closes both pieces.
    static void Split(List<Vector3[]> faces, Plane plane, List<Vector3[]> front, List<Vector3[]> back)
    {
        var rim = new List<Vector3>();
        foreach (Vector3[] face in faces)
        {
            var before = new List<Vector3>();
            var behind = new List<Vector3>();
            for (int i = 0; i < face.Length; i++)
            {
                Vector3 a = face[i], b = face[(i + 1) % face.Length];
                float da = plane.GetDistanceToPoint(a), db = plane.GetDistanceToPoint(b);
                if (da >= 0f) before.Add(a);
                else behind.Add(a);
                if (da >= 0f == db >= 0f) continue;
                Vector3 crossing = Vector3.Lerp(a, b, da / (da - db));
                before.Add(crossing);
                behind.Add(crossing);
                rim.Add(crossing);
            }
            if (before.Count > 2) front.Add(before.ToArray());
            if (behind.Count > 2) back.Add(behind.ToArray());
        }
        if (rim.Count < 3) return;

        // The cut through a convex part is convex, so sorting its corners around the middle gives its outline.
        Vector3 centre = default;
        foreach (Vector3 p in rim) centre += p / rim.Count;
        Vector3 along = Vector3.Cross(plane.normal, Vector3.up);
        rim.Sort((p, q) => Angle(p).CompareTo(Angle(q)));
        float Angle(Vector3 p) => Mathf.Atan2(p.y - centre.y, Vector3.Dot(p - centre, along));

        Vector3[] cap = rim.ToArray();
        var reversed = (Vector3[])cap.Clone();
        System.Array.Reverse(reversed);
        bool facesFront = Vector3.Dot(Normal(cap), plane.normal) > 0f;
        // Each piece is closed by a face that looks away from it.
        front.Add(facesFront ? reversed : cap);
        back.Add(facesFront ? cap : reversed);
    }

    static Vector3 Normal(Vector3[] face)
    {
        Vector3 normal = default;
        for (int i = 2; i < face.Length; i++) normal += Vector3.Cross(face[i - 1] - face[0], face[i] - face[0]);
        return normal;
    }

    static void AddTriangles(List<Vector3> points, List<Vector3[]> faces, Matrix4x4 toMesh)
    {
        foreach (Vector3[] face in faces)
        {
            for (int i = 2; i < face.Length; i++)
            {
                points.Add(toMesh.MultiplyPoint3x4(face[0]));
                points.Add(toMesh.MultiplyPoint3x4(face[i - 1]));
                points.Add(toMesh.MultiplyPoint3x4(face[i]));
            }
        }
    }

    static Mesh ToMesh(List<Vector3> points, string name)
    {
        if (points.Count == 0) return null;
        var indices = new int[points.Count];
        for (int i = 0; i < indices.Length; i++) indices[i] = i;
        var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(points);
        mesh.SetTriangles(indices, 0);
        return mesh;
    }
}
