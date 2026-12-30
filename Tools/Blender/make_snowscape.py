"""Export the snowy land outside the windows of the hall to Assets/Art/Models/Hall/Snowscape.fbx.
It is one mesh with one material: the colours are in its vertices, so it costs a single draw call.
Everything stays within 375 m of the middle, or the camera (which sees 500 m) would cut it off.
From the baseplate only what is higher than the window sills shows, so the peaks and pines are tall."""
import math
import os
import random
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from forge_style import reset, export

FLOOR, SILL, HEAD, WINDOW, WALL = -1.2, 28.8, 88.8, 12, 135  # As in make_forge_hall.py.
SNOW, SHADE, ROCK, DEEP, PINE, ICE = "EDF3FF", "C3D3F2", "5D5784", "464270", "235F66", "9FDDF5"
rng = random.Random(12)
verts, faces, colors = [], [], []


def face(points, color):
    first = len(verts)
    verts.extend(points)
    faces.append(range(first, first + len(points)))
    shade = rng.uniform(.93, 1.04)
    colors.append([min(1, (int(color[i:i + 2], 16) / 255) ** 2.2 * shade) for i in (0, 2, 4)] + [1])


def cone(x, y, rings, tip, sides, paint, turn=0):
    """rings are (radius, z, jitter) from low to high. paint(band, side) gives a colour, or None for no face."""
    loops = []
    for radius, z, jitter in rings:
        loops.append([(x + math.cos(a) * r, y + math.sin(a) * r, z + rng.uniform(-1, 1) * jitter * .5)
                      for a, r in ((turn + 2 * math.pi * i / sides, radius * (1 + rng.uniform(-1, 1) * jitter / max(radius, 1))) for i in range(sides))])
    for i in range(sides):
        j = (i + 1) % sides
        for band, (low, high) in enumerate(zip(loops, loops[1:])):
            face([low[i], low[j], high[j]], paint(band, i))
            face([low[i], high[j], high[i]], paint(band, i))
        face([loops[-1][i], loops[-1][j], tip], paint(len(loops) - 1, i))


def mountain(angle, distance, height, width):
    x, y = math.cos(angle) * distance, math.sin(angle) * distance
    rocky = [rng.random() < .5 for _ in range(7)]

    def paint(band, side):
        if band == 2:
            return SNOW
        if band == 1:
            return (ROCK if rng.random() < .7 else DEEP) if rocky[side] else SNOW
        return DEEP if rocky[side] and rng.random() < .4 else SHADE

    cone(x, y, [(width, FLOOR - 5, 0), (width * .6, height * .42, width * .1), (width * .27, height * .74, width * .07)],
         (x + rng.uniform(-.06, .06) * width, y + rng.uniform(-.06, .06) * width, height), 7, paint, rng.uniform(0, 6))


def pine(x, y, ground, tall):
    turn = rng.uniform(0, 6)
    for k in range(4):
        low, radius = ground + tall * (.12 + .21 * k), tall * (.2 - .042 * k)
        high = low + tall * (.34 if k < 3 else .25)
        cone(x, y, [(radius, low, 1), (radius * .55, low + (high - low) * .42, .5)], (x, y, high), 6,
             lambda band, side: SNOW if band == 1 or (side + k) % 3 == 0 else PINE, turn + k * .5)


def ground():
    """Low hills from the walls to the foot of the mountains."""
    rings, count = (138, 175, 215, 262, 320, 368), 40
    grid = []
    for k, ring in enumerate(rings):
        row = []
        for a in (2 * math.pi * i / count for i in range(count)):
            # Around the corners of the hall, or the snow would come up through its floor.
            r = max(ring, (WALL + 7 + 9 * k) / max(abs(math.cos(a)), abs(math.sin(a)))) if k < 3 else ring
            row.append((math.cos(a) * r, math.sin(a) * r, FLOOR - 4 + (hill(a, r) if 0 < k < 5 else 0)))
        grid.append(row)
    for low, high in zip(grid, grid[1:]):
        for i in range(count):
            j = (i + 1) % count
            face([low[i], high[i], high[j]], SNOW)
            face([low[i], high[j], low[j]], SHADE if rng.random() < .4 else SNOW)


def hill(angle, radius):
    return max(0, (radius - 140) * .16 + 7 * math.sin(angle * 5 + 1) + 5 * math.sin(angle * 11 + radius * .05))


def place(side, u, d, z):
    r = WALL - d
    return {"N": (u, -r, z), "S": (-u, r, z), "E": (-r, u, z), "W": (r, -u, z)}[side]


def solid(points, sides, color, tip):
    """A ring of points with a tip. Which way the faces look doesn't matter: the shader draws both sides."""
    for i in range(sides):
        face([points[i], points[(i + 1) % sides], tip], color)


def window(side, u):
    # Snow drifts on the sill, highest in the corners.
    for at, wide, high in ((-9.4, 3.4, 5.5), (-5, 3.6, 2.6), (-1, 3.2, 1.8), (3.4, 3.8, 2.4), (8.8, 4, 6.4)):
        base = [place(side, u + at + a * wide, d, SILL + .7) for a, d in ((-1, -3.9), (1, -3.9), (1, 1.2), (-1, 1.2))]
        solid(base, 4, SNOW, place(side, u + at + rng.uniform(-1, 1), -2.3, SILL + .8 + high))
    # Icicles under the pointed top.
    for at in (-9, -7.2, -4.6, -2.6, 2.2, 4.1, 6.6, 9.3):
        top, wide = HEAD - 1 - 15.5 * abs(at) / 12.5, rng.uniform(.4, .7)
        base = [place(side, u + at + a * wide, -3.7 + b * wide, top + 1) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        solid(base, 4, ICE, place(side, u + at, -3.7, top - rng.uniform(3, 9)))


reset()
ground()
# Two ranges: high peaks at the back, and lower ones that show in the gaps between them.
for i in range(18):
    mountain(2 * math.pi * (i + rng.uniform(-.25, .25)) / 18, rng.uniform(300, 318), rng.uniform(150, 236), rng.uniform(50, 57))
for i in range(20):
    mountain(2 * math.pi * (i + .5 + rng.uniform(-.25, .25)) / 20, rng.uniform(255, 275), rng.uniform(78, 126), rng.uniform(36, 46))
for i in range(84):
    angle, r = 2 * math.pi * (i + rng.uniform(-.4, .4)) / 84, rng.uniform(176, 232)
    # The corners of the hall reach further out than its walls.
    if max(abs(math.cos(angle) * r), abs(math.sin(angle) * r)) < WALL + 16:
        r = (WALL + 16) / max(abs(math.cos(angle)), abs(math.sin(angle)))
    pine(math.cos(angle) * r, math.sin(angle) * r, FLOOR - 6 + hill(angle, r), rng.uniform(38, 66))
for side, places in (("N", (-80, 80)), ("S", (-80, 0, 80)), ("E", (-80, 0, 80)), ("W", (-80, 0, 80))):
    for u in places:
        window(side, u)
# Nothing may stand inside the walls, which are 6 m thick on the outside.
inside = [v for v in verts if max(abs(v[0]), abs(v[1])) < WALL - 2 and v[2] > FLOOR - 1]
if inside:
    sys.exit(f"{len(inside)} points of the land are inside the hall, such as {inside[0]}.")
far = max(math.hypot(v[0], v[1]) for v in verts)
if far > 376:
    sys.exit(f"The land reaches {far:.0f} m, but the camera would cut it off beyond 375 m.")
mesh = bpy.data.meshes.new("Snowscape")
mesh.from_pydata(verts, [], faces)
mesh.materials.append(bpy.data.materials.new("M_Snowscape"))
layer = mesh.color_attributes.new("Color", "FLOAT_COLOR", "CORNER")
for poly, color in zip(mesh.polygons, colors):
    for loop in poly.loop_indices:
        layer.data[loop].color = color
bpy.context.collection.objects.link(bpy.data.objects.new("Snowscape", mesh))
print("TRIANGLES", len(faces), "REACH", round(far))
export(os.path.join("Hall", "Snowscape.fbx"))
