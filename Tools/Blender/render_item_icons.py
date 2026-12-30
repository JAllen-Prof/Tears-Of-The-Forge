"""Render the shop icon for each item to Assets/Art/Icons. Pass another folder after `--`.
Shapes come from item_shapes.py. Any other square picture works as an icon too."""
import os
import sys
import math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
from forge_style import ROOT, PALETTE, reset
import shape_parts
from item_shapes import ITEMS, DARK, STEEL, BRASS

shape_parts.PICTURE = True

METAL = {DARK: .6, STEEL: .5, BRASS: .7}


def shade():
    """Give the shared materials real surfaces, since Unity normally does that."""
    for mat in bpy.data.materials:
        if mat.name not in PALETTE:
            continue
        mat.use_nodes = True
        bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        bsdf.inputs["Base Color"].default_value = mat.diffuse_color
        bsdf.inputs["Metallic"].default_value = METAL.get(mat.name, 0)
        bsdf.inputs["Roughness"].default_value = .5
        if "Glow" in mat.name or "Beam" in mat.name:
            bsdf.inputs["Base Color"].default_value = (0, 0, 0, 1)
            bsdf.inputs["Emission Color"].default_value = mat.diffuse_color
            bsdf.inputs["Emission Strength"].default_value = 1.6
        if "Beam" in mat.name:
            bsdf.inputs["Alpha"].default_value = .4
            mat.surface_render_method = "BLENDED"


def light(rotation, colour, energy):
    data = bpy.data.lights.new("light", "SUN")
    data.color, data.energy = colour, energy
    obj = bpy.data.objects.new("light", data)
    obj.rotation_euler = [math.radians(a) for a in rotation]
    bpy.context.collection.objects.link(obj)


def render(path):
    bpy.context.view_layer.update()
    corners = [o.matrix_world @ Vector(c) for o in bpy.data.objects if o.type == "MESH" for c in o.bound_box]
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    bpy.context.collection.objects.link(cam)
    direction = Vector((.75, -1, .75)).normalized()
    cam.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
    axes = cam.rotation_euler.to_matrix().transposed()
    seen = [axes @ c for c in corners]
    low = [min(p[i] for p in seen) for i in range(3)]
    high = [max(p[i] for p in seen) for i in range(3)]
    centre = Vector([(a + b) / 2 for a, b in zip(low, high)])
    cam.location = axes.transposed() @ centre + direction * 100
    cam.data.clip_end = 300
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = max(high[0] - low[0], high[1] - low[1]) * 1.15

    light((50, 0, 40), (1, .88, .72), 4)
    light((60, 0, -60), (.5, .55, .8), 2)
    scene = bpy.context.scene
    scene.world = bpy.data.worlds.new("world")
    scene.world.use_nodes = True
    background = next(n for n in scene.world.node_tree.nodes if n.type == "BACKGROUND")
    background.inputs[0].default_value = (.32, .4, .6, 1)
    scene.camera = cam
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = 256
    scene.view_settings.view_transform = "Standard"
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


out = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.path.join(ROOT, "Assets", "Art", "Icons")
only = os.environ.get("ONLY", "").split()  # Names of items, to skip the rest.
for build in ITEMS:
    if only and build.__name__ not in only:
        continue
    reset()
    build()
    shade()
    render(os.path.join(out, f"Icon_{build.__name__}.png"))
