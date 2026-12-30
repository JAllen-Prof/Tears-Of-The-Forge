"""The parts that items are built from, like the parts of a Roblox build: blocks, wedges, corner wedges, cylinders,
balls and jagged shards. Every part is convex, with flat faces and sharp edges. Front = -Y.
Sizes are in metres and `turn` is in degrees. Two parts may cut into each other, but must not show a face in the
same plane: offset one by 1 cm or more. make_item_models.py checks that."""
import math
from contextlib import contextmanager
import bpy
from mathutils import Matrix
from forge_style import block, material, part, placed

DARK, STEEL, BRASS, STONE, GLOW = "M_DarkPlate", "M_Steel", "M_Brass", "M_Stone", "M_Glow_Ember"
TREAD = "M_BeltTread"  # Its texture has the gaps between the treads, and Unity runs it along the belt.
PICTURE = False  # Set by render_item_icons.py: Blender has no texture, so icons get real gaps.
DOWN = (180, 0, 0)


# ---- Primitives

def stud_cube(size, stud, gap, below, mat, stud_mat):
    """A solid cube with four square studs of another material on every side. The studs are part of the side
    itself, not blocks on top, so the shape is a plain cube. `below` is how far it reaches under its origin."""
    half = size / 2
    lines = [-half, -gap / 2 - stud, -gap / 2, gap / 2, gap / 2 + stud, half]
    verts, faces, slots, known = [], [], [], {}

    def vert(p):
        key = tuple(round(c, 5) for c in p)
        if key not in known:
            known[key] = len(verts)
            verts.append((p[0], p[1], p[2] + half - below))
        return known[key]

    for axis in range(3):
        for side in (-1, 1):
            for i in range(5):
                for j in range(5):
                    corners = [(lines[i + a], lines[j + b]) for a, b in ((0, 0), (1, 0), (1, 1), (0, 1))][::side]
                    face = []
                    for u, v in corners:
                        p = [0, 0, 0]
                        p[axis], p[(axis + 1) % 3], p[(axis + 2) % 3] = side * half, u, v
                        face.append(vert(p))
                    faces.append(face)
                    slots.append(1 if i in (1, 3) and j in (1, 3) else 0)
    mesh = bpy.data.meshes.new("part")
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(material(mat))
    mesh.materials.append(material(stud_mat))
    for poly, slot in zip(mesh.polygons, slots):
        poly.material_index = slot
    obj = bpy.data.objects.new("part", mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def wedge(size, loc, mat, high="+y", down=False, turn=(0, 0, 0)):
    """A ramp centred on loc. `high` is the side with the upright face; `down` hangs it upside down."""
    x, y, z = (s / 2 for s in size)
    side, axis = (1 if high[0] == "+" else -1), high[1]
    points = [(sx * x, sy * y, -z) for sx in (-1, 1) for sy in (-1, 1)]
    points += [(side * x, s * y, z) if axis == "x" else (s * x, side * y, z) for s in (-1, 1)]
    if down:
        points = [(px, py, -pz) for px, py, pz in points]
    return part(placed(points, loc, turn), mat)


def corner(size, loc, mat, peak=(1, 1), down=False):
    """A corner wedge: it rises to a single point above one corner."""
    x, y, z = (s / 2 for s in size)
    points = [(sx * x, sy * y, -z) for sx in (-1, 1) for sy in (-1, 1)] + [(peak[0] * x, peak[1] * y, z)]
    if down:
        points = [(px, py, -pz) for px, py, pz in points]
    return part(placed(points, loc), mat)


def cylinder(radius, height, loc, mat, sides=12, turn=(0, 0, 0)):
    """Stands upright. turn=(0, 90, 0) lays it across the belt, and (90, 0, 0) along it."""
    angles = [2 * math.pi * (i + .5) / sides for i in range(sides)]
    points = [(math.cos(a) * radius, math.sin(a) * radius, z) for a in angles for z in (-height / 2, height / 2)]
    return part(placed(points, loc, turn), mat)


def ball(radius, loc, mat, sides=10):
    points = [(0, 0, -radius), (0, 0, radius)]
    for ring in range(1, 6):
        up = math.pi * ring / 6
        points += [(math.sin(up) * math.cos(a) * radius, math.sin(up) * math.sin(a) * radius, math.cos(up) * radius)
                   for a in (2 * math.pi * (i + .5) / sides for i in range(sides))]
    return part(placed(points, loc), mat)


def shard(width, height, loc, mat, lean=(0, 0), turn=(0, 0, 0), even=False):
    """A jagged spike that stands on loc and turns around it. `width` can be (x, y). `lean` moves the tip.
    `even` makes its left and right the same, for a shard in the middle of a mine."""
    x, y = (w / 2 for w in (width if isinstance(width, tuple) else (width, width)))
    shoulders = (.36, .36, .55, .55) if even else (.36, .5, .42, .6)
    sides = ((-1, -1), (1, -1), (1, 1), (-1, 1))
    points = [(sx * x * .7, sy * y * .7, 0) for sx, sy in sides]
    points += [(sx * x, sy * y, height * up) for (sx, sy), up in zip(sides, shoulders)]
    points.append((lean[0], lean[1], height))
    return part(placed(points, loc, turn), mat)


def gem(width, height, loc, mat, turn=(0, 0, 0)):
    """A crystal with a point at both ends, centred on loc. For parts that float."""
    w = width / 2
    points = [(-w, 0, .06 * height), (w, 0, .06 * height), (0, -w, -.08 * height), (0, w, .14 * height),
              (0, 0, height / 2), (0, 0, -height / 2)]
    return part(placed(points, loc, turn), mat)


# ---- Moving parts

@contextmanager
def moving(name, split=False):
    """Everything made inside this block becomes an object of its own that the game moves. The first word of the name says how,
    see MachineMotion.cs: "roll", "spin" or "float" all the time, and "press", "kick", "pump" or "launch" when the machine works.
    `split` makes one object of the parts on the left and one of those on the right.
    Nothing collides with moving parts, so leave the parts that carry the machine out."""
    before = set(bpy.data.objects)
    yield
    for o in set(bpy.data.objects) - before:
        side = ""
        if split:
            side = "_a" if sum(v.co.x for v in o.data.vertices) < 0 else "_b"
        o["object"] = f"move_{name}{side}"


# ---- Copies

def _mirror(obj, x, y):
    points = [(v.co.x * x, v.co.y * y, v.co.z) for v in obj.data.vertices]
    return part(points, obj.data.materials[0].name)


def both(*parts):
    """Adds the mirror image of parts on the right to the left."""
    for p in parts:
        _mirror(p, -1, 1)


def all_four(*parts):
    """Copies parts from the back right corner to the other three."""
    for p in parts:
        for x, y in ((-1, 1), (1, -1), (-1, -1)):
            _mirror(p, x, y)


def walls(*parts):
    """Makes parts on the right a wall of the belt, and mirrors them to the left. Each wall is an object of its
    own: Unity opens the one where another belt feeds in from the side."""
    for p in parts:
        p["object"] = "wall_b"
        _mirror(p, -1, 1)["object"] = "wall_a"


# ---- Assemblies

def hip(size, base, height, inset, mat, down=False):
    """A block with sloping sides, made of a block, wedges and corner wedges. `size` is the wide end and `base` the
    middle of its underside. `inset` is how far the sides lean in. `down` puts the wide end on top."""
    (w, d), (ix, iy), (x, y, z) = size, inset, (base[0], base[1], base[2] + height / 2)
    block((w - 2 * ix, d - 2 * iy, height), (x, y, z), mat)
    for s in (-1, 1):
        wedge((ix, d - 2 * iy, height), (x + s * (w - ix) / 2, y, z), mat, high="-x" if s > 0 else "+x", down=down)
        wedge((w - 2 * ix, iy, height), (x, y + s * (d - iy) / 2, z), mat, high="-y" if s > 0 else "+y", down=down)
        for t in (-1, 1):
            corner((ix, iy, height), (x + s * (w - ix) / 2, y + t * (d - iy) / 2, z), mat, peak=(-s, -t), down=down)


def belt(width=2.0, length=2, glow=GLOW):
    """A flat belt that fills its cells to the edge, so neighbouring belts join into one surface at 0.21 m.
    The tread gaps are half as wide at the ends, which makes them even across a join. A lip marks its exit."""
    block((2, length, .19), (0, 0, .095), DARK)
    if PICTURE:
        for i in range(length * 2):
            block((width, .46, .02), (0, .25 - length / 2 + i * .5, .2), STEEL)
    else:
        block((width, length, .02), (0, 0, .2), TREAD)
    lip(min(width - .04, 1.72), -length / 2, glow)


def lip(width, edge, glow, side=0):
    """Shows which way a belt runs: a low ramp with a glowing edge at its exit, and a tongue that hangs over the end and
    slopes down to the floor. Inside the next belt the tongue is out of sight. It is an object of its own without a
    collider. `edge` is how far the end is from the middle. `side` makes one for a side: 1 is right and -1 is left."""
    parts = [wedge((width - .02, .3, .048), (0, edge + .25, .221), DARK, high="-y"),
             block((width, .1, .06), (0, edge + .06, .232), glow),
             wedge((width - .04, .26, .15), (0, edge - .12, .085), DARK, high="+y"),
             block((width - .06, .06, .05), (0, edge - .23, .037), glow)]
    for p in parts:
        if side:
            # A quarter turn, so the front becomes that side.
            p.data.transform(Matrix.Rotation(math.radians(90 * side), 4, "Z"))
        p["object"] = {0: "lip", 1: "side_a", -1: "side_b"}[side]


def side_walls(trim=BRASS):
    """Solid walls that stand on the edges of a belt and run on without a break from belt to belt."""
    walls(block((.2, 2, .33), (.9, 0, .355), DARK), block((.08, 2, .03), (.9, 0, .535), trim))


def upgrade_beam(tier, glow=GLOW, y=0.0):
    """The beam that upgrades ore: a see-through sheet across the whole belt between two emitters, with a glowing
    bar on top. Every upgrader needs exactly one. The sheet is an object of its own, because the game measures it to
    see whether ore touches it (PlacedItem.cs). `y` is where it stands along the belt."""
    top, bar = {1: (.8, .06), 2: (1.15, .1), 3: (1.9, .14), 4: (3.1, .2)}[tier]
    sheet = block((1.88, .05, top - .25), (0, y, .25 + (top - .25) / 2), glow.replace("Glow", "Beam"))
    sheet["object"] = "beam"
    block((1.9, bar, bar), (0, y, top + bar / 2 - .01), glow)
    both(block((.17, bar * 2 + .18, top + bar * 1.5 - .12), (1.02, y, (top + bar * 1.5 + .12) / 2), STEEL),
         block((.23, bar * 2 + .26, bar * 2 + .05), (1.03, y, top + bar * 1.5), DARK))


def scan_line(glow, y=0.0):
    """What a gate or teleporter uses to notice ore: a line on the belt. Unlike an upgrade beam it is flat."""
    line = block((1.7, .14, .045), (0, y, .2275), glow)
    line["object"] = "scan"


def side_lips(glow):
    """A lip on each side of the belt. The game shows only the one on the side a gate pushes to."""
    for side in (1, -1):
        lip(.9, -1, glow, side)


def sell_pad(glow, rim=DARK):
    """The part of every furnace that sells ore: a glowing bed of exactly 2 x 2 cells in the middle, under a square
    grate. Ore slides over it, so nothing may stand on it. The rest of a bigger furnace never sells."""
    block((1.94, 1.94, .15), (0, 0, .075), DARK)
    block((1.62, 1.62, .04), (0, 0, .16), glow)
    for s in (-1, 1):
        block((2, .2, .22), (0, s * .9, .11), rim)
        block((.2, 1.6, .22), (s * .9, 0, .11), rim)
        block((1.02, .09, .05), (0, s * .465, .185), DARK)
        block((.09, .84, .05), (s * .465, 0, .18), DARK)
        block((.09, .42, .05), (0, s * .67, .175), DARK)
        block((.42, .09, .05), (s * .67, 0, .175), DARK)


def deck(cells):
    """The floor of a furnace bigger than its sell_pad. A slatted chute runs to the pad from every side. All of it is
    level with a belt, so ore that arrives anywhere slides on to the pad."""
    long = cells / 2 - 1
    middle = 1 + long / 2
    all_four(block((long, long, .2), (middle, middle, .1), DARK))
    count = round(long * 2)
    for s in (-1, 1):
        block((2, long, .16), (0, s * middle, .08), DARK)
        block((long, 2, .16), (s * middle, 0, .08), DARK)
        for i in range(count):
            at = 1 + (i + .5) * long / count
            block((1.9, .4, .05), (0, s * at, .185), STEEL)
            block((.4, 1.9, .05), (s * at, 0, .185), STEEL)
