"""Shared modelling helpers that keep models on-style. See Docs/STYLE_GUIDE.md."""
import math
import os
import bpy
import bmesh
from mathutils import Euler, Vector

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
MODELS = os.path.join(ROOT, "Assets", "Art", "Models")

# Preview colours only: Unity remaps each slot to the shared material of the same name.
PALETTE = {
    "M_DarkPlate": "30333D", "M_Steel": "7C8494", "M_Brass": "B07A3C",
    "M_Stone": "4A4C5C", "M_BuildGrid": "3B4252", "M_Glow_Ember": "FF6A1F",
    "M_Glow_Frost": "4FD8FF", "M_Glow_Verdant": "3DFF6E",
    "M_Glow_Arcane": "B44CFF", "M_Glow_Crimson": "FF2A3C",
    "M_Molten": "FF6A1F", "M_MoltenFall": "FF6A1F", "M_Flame": "FF6A1F", "M_Lantern": "FF6A1F", "M_BeltTread": "7C8494",
    "M_Beam_Ember": "FF6A1F", "M_Beam_Frost": "4FD8FF", "M_Beam_Verdant": "3DFF6E", "M_Beam_Arcane": "B44CFF",
}


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def material(name):
    mat = bpy.data.materials.get(name)
    if mat is None:
        mat = bpy.data.materials.new(name)
        rgb = [int(PALETTE[name][i:i + 2], 16) / 255 for i in (0, 2, 4)]
        mat.diffuse_color = (*[c ** 2.2 for c in rgb], 1)
    return mat


def part(points, mat):
    """One solid part with flat faces and sharp edges: the smallest convex shape around the points."""
    mesh = bpy.data.meshes.new("part")
    bm = bmesh.new()
    for p in points:
        bm.verts.new(p)
    bmesh.ops.convex_hull(bm, input=bm.verts)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    # The hull is made of triangles. This turns every flat side back into one face.
    bmesh.ops.dissolve_limit(bm, angle_limit=.002, verts=bm.verts, edges=bm.edges)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    mesh.materials.append(material(mat))
    obj = bpy.data.objects.new("part", mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def tag_flame(obj, base, tall, seed):
    """Stores in the vertex colours how far up a flame each corner is, a random number, and how tall the flame is
    (1 = 40 m). The flame shader bends it with that."""
    colors = obj.data.color_attributes.new("Flame", "FLOAT_COLOR", "CORNER")
    for loop, color in zip(obj.data.loops, colors.data):
        up = (obj.data.vertices[loop.vertex_index].co.z - base) / tall
        color.color = (max(0, min(1, up)), seed, tall / 40, 1)
    return obj


def placed(points, loc, turn=(0, 0, 0)):
    """Turns points around the origin, in degrees, and then moves them."""
    turned = Euler([math.radians(d) for d in turn]).to_matrix()
    return [turned @ Vector(p) + Vector(loc) for p in points]


def block(size, loc, mat, turn=(0, 0, 0), top=(1, 1), shift=(0, 0)):
    """A box centred on loc. `top` narrows its upper side and `shift` slides it; items don't use those two."""
    x, y, z = (s / 2 for s in size)
    points = [(sx * x * (top[0] if sz > 0 else 1) + (shift[0] if sz > 0 else 0),
               sy * y * (top[1] if sz > 0 else 1) + (shift[1] if sz > 0 else 0), sz * z)
              for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    return part(placed(points, loc, turn), mat)


# ---- Flicker check

SAME_PLANE = .003  # Metres. Faces closer together than this can flicker.


def _sides(obj):
    """The planes around a convex part, as (normal, distance), with the corners of each face."""
    out = []
    for poly in obj.data.polygons:
        n = (obj.matrix_world.to_3x3() @ poly.normal).normalized()
        corners = [obj.matrix_world @ obj.data.vertices[i].co for i in poly.vertices]
        out.append((n, n.dot(corners[0]), corners))
    return out


def _overlap(a, b, n):
    """Cuts face a down to the area it shares with face b. Both are convex."""
    centre = sum(b, Vector()) / len(b)
    for i in range(len(b)):
        edge = b[(i + 1) % len(b)] - b[i]
        inward = n.cross(edge).normalized()
        if inward.dot(centre - b[i]) < 0:
            inward = -inward
        kept = []
        for j in range(len(a)):
            p, q = a[j], a[(j + 1) % len(a)]
            dp, dq = inward.dot(p - b[i]), inward.dot(q - b[i])
            if dp >= 0:
                kept.append(p)
            if (dp > 0) != (dq > 0) and abs(dp - dq) > 1e-9:
                kept.append(p.lerp(q, dp / (dp - dq)))
        a = kept
        if len(a) < 3:
            return []
    return a


def find_flicker(objects, gap=SAME_PLANE):
    """Places where two parts have a visible face in the same plane, which makes them flicker (z-fighting).
    Use a wider gap for scenery that is seen from far away.
    Undersides are skipped: they stand on the baseplate."""
    parts = [(o, _sides(o)) for o in objects]
    planes = {}
    for index, (_, sides) in enumerate(parts):
        for n, d, corners in sides:
            if n.z < -.99 and max(c.z for c in corners) < .01:
                continue
            planes.setdefault(tuple(round(c, 1) for c in n), []).append((index, n, d, corners))
    found = []
    for faces in planes.values():
        for i, (first, n, d, a) in enumerate(faces):
            for second, m, e, b in faces[i + 1:]:
                if first == second or n.dot(m) < .99995 or abs(d - e) > gap:
                    continue
                shared = _overlap(a, b, n)
                if not shared:
                    continue
                area = sum(((shared[k] - shared[0]).cross(shared[k + 1] - shared[0])).length / 2
                           for k in range(1, len(shared) - 1))
                if area < 1e-4:
                    continue
                # Looked at from just outside: covered by another part means nobody can see it.
                middle = sum(shared, Vector()) / len(shared)
                spots = [middle] + [middle.lerp(c, t) for c in shared for t in (.5, .9)]
                for spot in spots:
                    spot = spot + n * (gap * 2)
                    if not any(all(k.dot(spot) < f for k, f, _ in sides) for _, sides in parts):
                        names = [parts[k][0].data.materials[0].name for k in (first, second)]
                        found.append(f"{names[0]} and {names[1]} at {tuple(round(c, 2) for c in spot)}, facing {tuple(round(c, 1) for c in n)}")
                        break
    return found


def join(name, parts, origin=(0, 0, 0)):
    """Join parts into one object, box-map UVs at 1 unit per metre, set its pivot."""
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = obj.data.name = name
    uv = obj.data.uv_layers.active or obj.data.uv_layers.new(name="UVMap")
    for poly in obj.data.polygons:
        axis = max(range(3), key=lambda i: abs(poly.normal[i]))
        a, b = [(1, 2), (0, 2), (0, 1)][axis]
        for li in poly.loop_indices:
            co = obj.data.vertices[obj.data.loops[li].vertex_index].co
            uv.data[li].uv = (co[a], co[b])
    bpy.context.scene.cursor.location = origin
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    return obj


def export(filename):
    path = os.path.join(MODELS, filename)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=path, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
        bake_space_transform=True, apply_scale_options="FBX_SCALE_ALL",
        mesh_smooth_type="FACE", use_tspace=True, bake_anim=False, colors_type="LINEAR")
    print("EXPORTED", path)
