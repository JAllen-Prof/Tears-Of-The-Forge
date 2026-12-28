"""Export the forge of a giant that the game takes place in, to Assets/Art/Models/Hall.
Built from the same sharp-edged parts as the items, only far bigger. North (the hearth) = -Y, which becomes
Unity +Z, and west = +X, which becomes Unity -X.
The middle stays free up to CLEAR: the largest baseplate and its pylons need that much. Heights are from the
buildable surface, and the floor lies at FLOOR."""
import math
import os
import random
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from forge_style import reset, block, part, join, export, find_flicker
from shape_parts import DARK, STEEL, BRASS, STONE, GLOW, DOWN, cylinder, shard, wedge

HALF, FLOOR, ROOF, CLEAR = 135, -1.2, 130, 96
COURSE, BRICK, GAP = 10, 20, .5
SILL, HEAD, WINDOW = FLOOR + 3 * COURSE, FLOOR + 9 * COURSE, 12  # A window's lower and upper edge and half its width.
rng = random.Random(7)


class Wall:
    """Places parts on one wall. u runs along the wall and d is the distance into the hall."""

    def __init__(self, side):
        self.side = side

    def at(self, u, d, z):
        r = HALF - d
        return {"N": (u, -r, z), "S": (-u, r, z), "E": (-r, u, z), "W": (r, -u, z)}[self.side]

    def box(self, u, d, z, mat):
        """u, d and z are (from, to)."""
        return part([self.at(a, b, c) for a in u for b in d for c in z], mat)

    def hull(self, points, mat):
        return part([self.at(*p) for p in points], mat)



# ---- The building

def floor():
    block((2 * HALF, 2 * HALF, 3), (0, 0, FLOOR - 1.9), DARK)
    stones = 15
    size = 2 * HALF / stones
    for i in range(stones):
        for j in range(stones):
            x, y = (i + .5) * size - HALF, (j + .5) * size - HALF
            # The molten channel runs over some of the gaps.
            block((size - .8, size - .8, 1), (x, y, FLOOR - .5), STONE)
    channel = 5.5 * size
    for s in (-1, 1):
        block((2 * channel, 1, .3), (0, s * channel, FLOOR - .1), GLOW)
        block((1, 2 * channel - 1, .3), (s * channel, 0, FLOOR - .1), GLOW)
        block((1, HALF - channel - 20, .3), (s * size / 2, -(HALF - 20 + channel) / 2 - .5, FLOOR - .1), GLOW)


def wall(side, windows, taken=()):
    """Giant bricks in front of a solid wall, with barred windows. `taken` are (from, to, height) places without bricks."""
    w = Wall(side)
    ends = HALF + (6 if side in "NS" else 0)
    edges = [-ends] + [e for u in windows for e in (u - WINDOW, u + WINDOW)] + [ends]
    for a, b in zip(edges[::2], edges[1::2]):
        w.box((a, b), (-6, 0), (FLOOR - 2, ROOF + 3), STONE)
    for u in windows:
        w.box((u - WINDOW, u + WINDOW), (-6, 0), (FLOOR - 2, SILL), STONE)
        w.box((u - WINDOW, u + WINDOW), (-6, 0), (HEAD, ROOF + 3), STONE)
        window(w, u)

    # Bricks of two walls would cut into each other in the corners.
    reach = HALF if side in "NS" else HALF - 2.6
    for row in range(13):
        low = FLOOR + row * COURSE
        high = low + COURSE - GAP
        holes = [(u - WINDOW, u + WINDOW) for u in windows if low < HEAD - 1 and high > SILL + 1]
        holes += [(a, b) for a, b, top in taken if low < top]
        start = -HALF - (BRICK / 2 if row % 2 else 0)
        while start < HALF:
            pieces = [(max(start, -reach), min(start + BRICK - GAP, reach))]
            for a, b in holes:
                pieces = [q for p, r in pieces for q in ((p, min(r, a)), (max(p, b), r)) if q[1] - q[0] > 1.5]
            for a, b in pieces:
                w.box((a, b), (-.5, rng.uniform(.6, 2.2)), (low, high), STONE)
            start += BRICK


def window(w, u):
    """A pointed window with an iron frame and bars, open to the sky."""
    for s in (-1, 1):
        w.box((u + s * (WINDOW - 1.6), u + s * (WINDOW + 1)), (-3.2, 3), (SILL - .4, HEAD + .4), DARK)
        # The two halves of the pointed top.
        w.hull([(u + s * a, d, z) for d in (-5, 2.6) for a, z in ((WINDOW + .5, HEAD - 17), (WINDOW + .5, HEAD + 1.2), (0, HEAD + 1.2), (0, HEAD - 1.5))], STONE)
    w.box((u - WINDOW - 3.2, u + WINDOW + 3.2), (-4, 5), (SILL - 3, SILL + .8), STONE)
    w.box((u - .8, u + .8), (-3, -1.4), (SILL, HEAD), DARK)
    for i in (1, 2, 3):
        z = SILL + i * (HEAD - SILL) / 4
        w.box((u - WINDOW, u + WINDOW), (-2.7, -1.7), (z - .55, z + .55), DARK)


def pillar(w, u):
    """A stepped buttress that carries a roof beam, with a lantern as big as a house."""
    w.box((u - 8, u + 8), (0, 11), (FLOOR - 1, 9), STONE)
    w.box((u - 6.5, u + 6.5), (0, 9), (8, 14), DARK)
    w.box((u - 5.2, u + 5.2), (0, 7), (13, 113), STONE)
    for z in (46, 78):
        w.box((u - 5.6, u + 5.6), (0, 7.7), (z, z + 4), DARK)
    w.hull([(u + a, d, z) for a in (-4, 4) for d, z in ((6, 88), (6, 112.6), (26, 112.6), (26, 109))], DARK)
    # Lantern
    w.box((u - .9, u + .9), (6, 14), (33, 35), DARK)
    w.box((u - 2, u + 2), (10, 14), (24, 31), GLOW)
    w.box((u - 2.7, u + 2.7), (9.3, 14.7), (30.5, 33.4), DARK)
    w.box((u - 2.7, u + 2.7), (9.3, 14.7), (22, 24.4), DARK)
    for a in (-2.1, 2.1):
        for d in (9.9, 14.1):
            w.box((u + a - .4, u + a + .4), (d - .4, d + .4), (24, 31), DARK)


def roof():
    block((2 * HALF + 14, 2 * HALF + 14, 6), (0, 0, ROOF + 3), DARK)
    for y in (-120, -40, 40, 120):
        block((2 * HALF, 7, 10), (0, y, 117), DARK)
        for x in range(-100, 101, 40):
            block((3, 7.8, 10.8), (x + 20, y, 117), STEEL)
    for x in (-120, -80, -40, 0, 40, 80, 120):
        block((5, 2 * HALF, 7), (x, 0, 125), STONE)
    for y in range(-125, 126, 10):
        block((2 * HALF, 4.5, 2.4), (0, y, 129), STONE)


# ---- The hearth and the tools

def hearth():
    w = Wall("N")
    w.box((-42, 42), (0, 25), (FLOOR - 1, 3), STONE)
    w.box((-38, 38), (0, 22), (2, 4.2), DARK)
    for s in (-1, 1):
        for i in range(4):
            out = .5 * (i % 2)
            w.box((s * (27.5 + out), s * (39 - out)), (0, 17 - out), (4 + i * 8 - .2, 11.6 + i * 8), STONE)
        w.box((s * 28.7, s * 37.6), (0, 16), (3, 36), DARK)
    # Lintel, with a keystone
    w.box((-43, 43), (0, 19), (35.6, 46), STONE)
    w.box((-44, 44), (0, 20), (39, 42), DARK)
    w.hull([(a, d, z) for d in (0, 21.5) for a, z in ((-4, 34), (4, 34), (7, 48), (-7, 48))], BRASS)
    # Hood and chimney
    w.hull([(s * a, d, z) for s in (-1, 1) for a, d, z in ((38, 0, 45), (38, 17, 45), (15, 0, 96), (15, 10, 96))], DARK)
    w.box((-16.5, 16.5), (0, 11.5), (94, 99), STEEL)
    w.box((-14, 14), (0, 9), (98, ROOF + 1), STONE)
    # Coals, flames and the grate
    w.box((-27, 27), (1, 14), (4, 7), GLOW)
    for i in range(26):
        u, d = rng.uniform(-25, 25), rng.uniform(3, 15)
        size = rng.uniform(3, 5.5)
        x, y, z = w.at(u, d, 6 + rng.uniform(0, 1.5))
        block((size, size * .8, size * .7), (x, y, z), DARK, turn=[rng.uniform(-40, 40) for _ in range(3)])
    for i in range(11):
        u = -23 + i * 4.6
        x, y, z = w.at(u, rng.uniform(5, 10), 5)
        shard(rng.uniform(5, 8), rng.uniform(9, 24) * (1.1 - abs(u) / 40), (x, y, z), GLOW, lean=(rng.uniform(-2, 2), -1))
    for i in range(10):
        u = -25.2 + i * 5.6
        w.box((u - .6, u + .6), (17.5, 18.8), (3.5, 13), DARK)
    w.box((-27, 27), (17.2, 19.1), (10.4, 11.8), STEEL)


def anvil(x, y):
    f = FLOOR
    block((26, 38, 4), (x, y, f + 1.9), STONE)
    block((20, 30, 5), (x, y, f + 6), DARK)
    block((11, 17, 9), (x, y, f + 12), DARK)
    for s in (-1, 1):
        wedge((11.4, 6, 6), (x, y + s * 11, f + 11.2), DARK, high="-y" if s > 0 else "+y")
        wedge((11.8, 6.5, 5), (x, y + s * 11.4, f + 14.2), DARK, high="-y" if s > 0 else "+y", down=True)
    block((15, 32, 8), (x, y + 2, f + 20), DARK)
    block((15.6, 24, 1.6), (x, y + 5, f + 24.4), STEEL)
    part([(x + a * 6.6, y - 13.5, f + z) for a in (-1, 1) for z in (17, 23.6)] + [(x, y - 32, f + 23)], STEEL)
    block((5, 15, 3.4), (x, y + 5, f + 26.6), GLOW, turn=(0, 0, 12))


def hammer(x, y):
    """Stands on its head and leans against the west wall."""
    f = FLOOR
    block((15, 25, 13), (x, y, f + 6.4), DARK)
    for s in (-1, 1):
        block((16.2, 4, 14.2), (x, y + s * 9.5, f + 6.9), STEEL)
    block((4, 4, 76), (x + 5, y, f + 44), STONE, turn=(0, 10, 0))
    for z, out in ((24, 1.6), (62, 8.2), (72, 10)):
        block((5, 5, 3), (x + out, y, f + z), BRASS, turn=(0, 10, 0))


def chain(x, y, top, links, hook=True):
    """Links as big as a door, from a roof beam down. Returns the height of the lower end."""
    z = top
    for i in range(links):
        across = i % 2 == 0
        for s in (-1, 1):
            block((1.1, 1.1, 8.4) if across else (1.2, 1.2, 8.4), (x + s * 1.9 if across else x, y if across else y + s * 1.9, z - 4.2), STEEL)
            block((4.7, .9, 1) if across else (.8, 4.8, 1), (x, y, z - (.7 if s > 0 else 7.7)), STEEL)
        z -= 6.4
    if hook:
        block((2, 2, 5), (x, y, z - 1), DARK)
        block((2.2, 7, 2.2), (x, y + 2.4, z - 4), DARK)
        block((1.9, 1.9, 5), (x, y + 5, z - 2), DARK)
    return z


def ladle(x, y):
    """A cauldron of molten metal on a chain."""
    z = chain(x, y, 113, 9, hook=False) - 1
    block((25, 2.4, 2.4), (x, y, z + .5), DARK)
    for s in (-1, 1):
        block((2, 3, 20), (x + s * 11.6, y, z - 8.5), DARK)
    cylinder(10, 14, (x, y, z - 18), DARK, sides=12)
    cylinder(8, 3, (x, y, z - 26), DARK, sides=12)
    for h in (-13, -21):
        cylinder(10.7, 1.6, (x, y, z + h), STEEL, sides=12)
    cylinder(9, 1, (x, y, z - 10.9), GLOW, sides=12)


def barrel(x, y):
    """For quenching: iron staves around still water."""
    f = FLOOR
    cylinder(11.5, 20, (x, y, f + 9.8), STEEL, sides=12)
    for i in range(12):
        a = math.radians(30 * i + 7)
        block((2, 6.5, 25 + 1.4 * (i % 3)), (x + math.cos(a) * 12.4, y + math.sin(a) * 12.4, f + 12), DARK, turn=(0, 0, 30 * i + 7))
    for z in (5, 17):
        for i in range(12):
            a = math.radians(30 * i + 7)
            block((.9, 7.4, 2), (x + math.cos(a) * 13.7, y + math.sin(a) * 13.7, f + z + .05 * (i % 2)), BRASS, turn=(0, 0, 30 * i + 7))


def ingots(x, y):
    f = FLOOR
    for row, count in enumerate((3, 2, 1)):
        for i in range(count):
            hot = row == 2
            block((7.4, 24 - row, 4.6), (x + (i - (count - 1) / 2) * 8.2, y + rng.uniform(-1, 1), f + 2.2 + row * 4.55), GLOW if hot else STEEL,
                  turn=(0, 0, rng.uniform(-3, 3)))


def coal_heap(x, y):
    f = FLOOR
    for i in range(34):
        a, b = rng.gauss(0, 7), rng.gauss(0, 7)
        far = max(abs(a), abs(b))
        if far > 17:
            continue
        size = rng.uniform(5, 9)
        block((size, size * .9, size * .8), (x + a, y + b, f + max(1, 11 - far)), DARK if i % 3 else STONE, turn=[rng.uniform(-45, 45) for _ in range(3)])
    for a, b, tall in ((-9, 6, 9), (3, 11, 7), (10, -2, 8), (-3, -3, 19)):
        shard(5, tall, (x + a, y + b, f), GLOW, lean=(1, .5))


def bellows(x, y):
    """Blows into the hearth from its side."""
    f = FLOOR
    block((30, 20, 3), (x, y, f + 1.4), DARK)
    for i in range(4):
        block((24 - i, 17 - i * .7, 2.6), (x, y, f + 4.6 + i * 4.4), STONE)
        block((27 - i, 19 - i * .7, 1.8), (x, y, f + 6.8 + i * 4.4), DARK)
    block((29, 15, 3), (x, y, f + 23), STEEL)
    block((5, 5, 12), (x - 6, y, f + 29), BRASS)
    block((16, 6, 6), (x + 19, y, f + 10), STEEL)


def tongs():
    """Hang on the west wall, between two windows."""
    w = Wall("W")
    for s in (-1, 1):
        w.hull([(-40 + s * a, d, z) for d in ((8.2, 10) if s > 0 else (10.4, 12.2)) for a, z in ((-5, 40), (-2.4, 40), (3.4, 92), (6, 92))], STEEL)
        w.hull([(-40 + s * a, d, z) for d in ((8.4, 11.6) if s > 0 else (9, 12.4)) for a, z in ((2.6, 91), (7, 91), (.6, 104), (3, 104))], DARK)
    w.box((-42, -38), (6, 13.4), (72, 76), BRASS)


def gate():
    """The giant's own door, with a small one for the player's kind."""
    w = Wall("S")
    for s in (-1, 1):
        w.box((s * .3, s * 21), (0, 4), (FLOOR - 1, 24.5), DARK)
        w.box((s * 20.5, s * 27), (0, 8), (FLOOR - 1, 25), STONE)
        for z in (3, 11, 19):
            w.box((s * 1.2, s * 20.4), (3, 5), (z, z + 2.2), STEEL)
            for u in (4, 10.5, 17):
                w.box((s * (u - .8), s * (u + .8)), (4, 5.8), (z + .3, z + 1.9), BRASS)
        w.box((s * 2, s * 3.6), (3.6, 7), (6, 9.6), BRASS)
    w.box((-29, 29), (0, 9), (24, 28), STONE)
    w.box((8, 10), (3, 5.4), (FLOOR - .5, FLOOR + 2.9), STEEL)
    w.box((8.3, 9.7), (3, 5.6), (FLOOR - .5, FLOOR + 2.5), DARK)
    w.box((8.7, 9.3), (3, 5.8), (FLOOR + 3.2, FLOOR + 3.6), GLOW)


# ---- Small parts that move with the edge of the baseplate

def steps():
    """From the floor of the hall up to the baseplate. The origin is on the floor, at the edge of the plate."""
    for i in range(4):
        depth = .5 * (4 - i)
        # The backs end at different depths inside the plate.
        inside = .1 + .05 * i
        block((4 - .02 * i, depth + inside, .24 * (i + 1)), (0, (inside - depth) / 2, .12 * (i + 1)), STEEL if i % 2 else STONE)


def footing():
    """Stands under a pylon. Scaled to its size."""
    block((1, 1, 1), (0, 0, .5), STONE)


def make(filename, builders):
    reset()
    objects = []
    for name, build in builders:
        before = [o for o in bpy.data.objects]
        build()
        objects.append((name, before))
    bpy.context.view_layer.update()
    found = find_flicker([o for o in bpy.data.objects if o.type == "MESH"], .03 if len(builders) > 1 else .003)
    if found:
        sys.exit("\n".join([f"{filename} would flicker. Move one of the parts:"] + found[:40]))
    made = {name: [o for o in bpy.data.objects if o not in before] for name, before in objects}
    # Each group also holds the later ones; the last takes its parts first.
    taken = set()
    for name, _ in reversed(objects):
        parts = [o for o in made[name] if o not in taken]
        taken.update(parts)
        made[name] = parts
    for name, parts in made.items():
        join(name, parts)
    export(os.path.join("Hall", filename))


def pillars():
    for u in (-120, -40, 40, 120):
        pillar(Wall("E"), u)
        pillar(Wall("W"), u)
    for u in (-40, 40):
        pillar(Wall("S"), u)


def chains():
    chain(106, -40, 113, 8)
    chain(106, 40, 113, 6)
    chain(-106, 40, 113, 9)
    chain(60, -120, 113, 7)
    chain(-60, 120, 113, 9)
    chain(60, 120, 113, 6)


make("ForgeHall.fbx", [
    ("Floor", floor), ("Roof", roof), ("Pillars", pillars),
    ("Wall North", lambda: wall("N", (-80, 80), [(-26, 26, 34)])), ("Wall South", lambda: wall("S", (-80, 0, 80), [(-21, 21, 24)])),
    ("Wall East", lambda: wall("E", (-80, 0, 80))), ("Wall West", lambda: wall("W", (-80, 0, 80))),
    ("Hearth", hearth), ("Gate", gate), ("Anvil", lambda: anvil(114, 12)), ("Hammer", lambda: hammer(113, -62)),
    ("Ladle", lambda: ladle(-110, -40)), ("Barrel", lambda: barrel(-113, 98)), ("Ingots", lambda: ingots(-113, 8)),
    ("Coal", lambda: coal_heap(113, -112)), ("Bellows", lambda: bellows(-66, -115)), ("Tongs", tongs), ("Chains", chains),
])
make("ForgeSteps.fbx", [("Steps", steps)])
make("ForgeFooting.fbx", [("Footing", footing)])
