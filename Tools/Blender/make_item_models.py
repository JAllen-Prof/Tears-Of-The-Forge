"""Export the ore and the world model of every item in item_shapes.py to Assets/Art/Models."""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils.kdtree import KDTree
from forge_style import reset, join, export, find_flicker
from item_shapes import ITEMS, MINES, UPGRADERS, ore


def check_symmetry(obj):
    """Stops the export if the left half is not the mirror image of the right half."""
    points = [obj.matrix_world @ v.co for v in obj.data.vertices]
    tree = KDTree(len(points))
    for i, p in enumerate(points):
        tree.insert(p, i)
    tree.balance()
    for p in points:
        if tree.find((-p.x, p.y, p.z))[2] > .002:
            sys.exit(f"{obj.name} is not symmetrical at {tuple(round(c, 2) for c in p)}. All mines must be.")


def check_flicker(name):
    """Stops the export if two parts show a face in the same plane."""
    bpy.context.view_layer.update()
    found = find_flicker([o for o in bpy.data.objects if o.type == "MESH"])
    if found:
        sys.exit("\n".join([f"{name} would flicker. Move one of the parts by 1 cm or more:"] + found))


def make(build, path):
    reset()
    build()
    check_flicker(build.__name__)
    beams = sum(o.get("object") == "beam" for o in bpy.data.objects)
    if beams != (build in UPGRADERS):
        sys.exit(f"{build.__name__} has {beams} upgrade beams. Upgraders need exactly one, other items none.")
    if any(o.get("object") == "beam" for o in bpy.data.objects) and not any(o.get("object") == "lip" for o in bpy.data.objects):
        sys.exit(f"{build.__name__} has no lip, so its direction can't be seen. Make its belt with belt().")
    # Parts can ask to stay a separate object, like the walls of a belt.
    groups = {}
    for part in [o for o in bpy.data.objects if o.type == "MESH"]:
        groups.setdefault(part.get("object", build.__name__), []).append(part)
    objects = [join(name, parts) for name, parts in groups.items()]
    if build in MINES:
        for obj in objects:
            check_symmetry(obj)
    export(path)


only = os.environ.get("ONLY", "").split()  # Names of items, or ore, to skip the rest.
for item in ITEMS:
    if only and item.__name__ not in only:
        continue
    make(item, os.path.join("Items", item.__name__ + ".fbx"))
if not only or "ore" in only:
    make(ore, "Ore.fbx")
