"""The parts that items are built from, like the parts of a Roblox build: blocks, wedges, corner wedges, cylinders,
balls and jagged shards. Every part is convex, with flat faces and sharp edges. Front = -Y.
Sizes are in metres and `turn` is in degrees. Two parts may cut into each other, but must not show a face in the
same plane: offset one by 1 cm or more. make_item_models.py checks that."""
import math
from forge_style import block, part, placed

DARK, STEEL, BRASS, STONE, GLOW = "M_DarkPlate", "M_Steel", "M_Brass", "M_Stone", "M_Glow_Ember"
DOWN = (180, 0, 0)


# ---- Primitives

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


def belt(width=2.0, length=2):
    """A flat belt that fills its cells to the edge, so neighbouring belts join into one surface at 0.21 m.
    The tread gaps are half as wide at the ends, which makes them even across a join."""
    block((2, length, .19), (0, 0, .095), DARK)
    for i in range(length * 2):
        block((width, .46, .02), (0, .25 - length / 2 + i * .5, .2), STEEL)


def side_walls(trim=BRASS):
    """Solid walls that stand on the edges of a belt and run on without a break from belt to belt."""
    walls(block((.2, 2, .33), (.9, 0, .355), DARK), block((.08, 2, .03), (.9, 0, .535), trim))


def chevron(y, size=1.0, glow=GLOW):
    """A flat arrow that points to the front."""
    for s in (-1, 1):
        points = []
        for x in (0, .36):
            middle = y + size * ((x - .175) * .84)
            points += [(s * x * size, middle + t * .098 * size, z) for t in (-1, 1) for z in (.2, .23)]
        part(points, glow)
