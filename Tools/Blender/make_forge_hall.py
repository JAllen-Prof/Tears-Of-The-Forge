"""Export the forge of a giant that the game takes place in, to Assets/Art/Models/Hall.
Built from the same sharp-edged parts as the items, only far bigger. North (the hearth) = -Y, which becomes
Unity +Z, and west = +X, which becomes Unity -X.
The middle stays free up to CLEAR: the largest baseplate and its pylons need that much. Heights are from the
buildable surface, and the floor lies at FLOOR.
Fire and molten metal have materials of their own that move by themselves. Parts that machinery moves are separate objects,
which Assets/Scripts/World/ForgeLife.cs finds by name."""
import math
import os
import random
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from forge_style import reset, block, part, join, export, find_flicker, tag_flame
from shape_parts import DARK, STEEL, BRASS, STONE, GLOW, DOWN, cylinder, shard, wedge

MOLTEN, FALL, FLAME, LAMP = "M_Molten", "M_MoltenFall", "M_Flame", "M_Lantern"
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


def channel():
    """Molten metal runs around the hall between iron kerbs, fed by the hearth and by the two falls."""
    at, z = 99, FLOOR
    for s in (-1, 1):
        for r, width in ((at - 2, .7), (at + 1.9, .7)):
            block((2 * at - 4, width, .8), (0, s * r, z - .15), DARK)
            block((width, 2 * at - 4, .8), (s * r, 0, z - .15), DARK)
        block((2 * at - 4, 3.6, .5), (0, s * at, z - .14), MOLTEN)
        block((3.6, 2 * at - 4, .5), (s * at, 0, z - .14), MOLTEN)
        for t in (-1, 1):
            block((7, 7, 1.1), (s * at, t * at, z - .1), DARK)
            block((5.6, 5.6, 1.1), (s * at, t * at, z + .06), STEEL)
        # Bridges on the way from the steps to the walls
        for t in (-24, 24):
            for i in range(4):
                block((1.3, 5.4, .3), (t + (i - 1.5) * 1.5, s * at, z + .33), STEEL)
                block((5.4, 1.3, .3), (s * at, t + (i - 1.5) * 1.5, z + .33), STEEL)
        # From the hearth
        block((2.2, 12, .5), (s * 9, -at - 7.8, z - .16), MOLTEN)
        for t in (-1, 1):
            block((.6, 10.8, .68), (s * 9 + t * 1.35, -at - 7.6, z - .13), DARK)


def fall(side, u, top):
    """Molten metal pours from a stone spout in the wall into a basin, and on into the channel."""
    w = Wall(side)
    w.box((u - 5, u + 5), (0, 5), (top - 4, top + 7), STONE)
    w.box((u - 5.8, u + 5.8), (0, 6), (top + 6, top + 8.4), DARK)
    w.box((u - 5.8, u + 5.8), (0, 6), (top - 5.6, top - 3.2), DARK)
    for t in (-1, 1):
        w.box((u + t * 2.2, u + t * 3.4), (4, 12.4), (top - 2.6, top + 1.6), DARK)
        w.hull([(u + t * a, d, z) for a in (2.4, 3.2) for d, z in ((4, top - 9), (4, top - 2), (11, top - 2))], STEEL)
    w.box((u - 2.6, u + 2.6), (4, 12), (top - 2.4, top - 1), DARK)
    w.box((u - 2.3, u + 2.3), (4.4, 12.1), (top - 1.2, top - .1), MOLTEN)
    w.box((u - 5.5, u + 5.5), (6, 19), (FLOOR - .5, FLOOR + 3), STONE)
    for t in (-1, 1):
        w.box((u + t * 4.4, u + t * 6), (5.4, 19.6), (FLOOR - .5, FLOOR + 4), DARK)
    w.box((u - 6.2, u + 6.2), (5.2, 6.8), (FLOOR - .5, FLOOR + 4.2), DARK)
    for t in (-1, 1):
        w.box((u + t * 1.9, u + t * 6.1), (18.4, 20), (FLOOR - .5, FLOOR + 4.1), DARK)
    w.box((u - 4.6, u + 4.6), (6.6, 18.6), (FLOOR + 2.8, FLOOR + 3.3), MOLTEN)
    w.box((u - 1.95, u + 1.95), (18.3, 20.6), (FLOOR + 2.7, FLOOR + 3.24), MOLTEN)
    w.box((u - 1.7, u + 1.7), (19.4, 34.2), (FLOOR - .4, FLOOR + .16), MOLTEN)
    for t in (-1, 1):
        w.box((u + t * 1.65, u + t * 2.3), (19.9, 33.4), (FLOOR - .5, FLOOR + .28), DARK)


def fall_sheet(side, u, top):
    """The falling metal itself, in short pieces so its shader can make it swell."""
    w = Wall(side)
    end = FLOOR + 3
    out = lambda z: 12 + 2.4 * math.sqrt(max(0, (top - z) / (top - end)))
    zs = [top - .03 - i * (top - .1 - end) / 6 for i in range(7)]
    for i, (a, b) in enumerate(zip(zs, zs[1:])):
        half = 2 - .12 * i
        w.hull([(u + s * half, d + q, z) for s in (-1, 1) for z, d in ((a, out(a)), (b - .2, out(b))) for q in (-.8, .4)], FALL)
    w.box((u - 1.2, u + 1.2), (19.6, 20.9), (FLOOR, FLOOR + 3.1), FALL)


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
    w.box((u - 2, u + 2), (10, 14), (24, 31), LAMP)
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
    w.box((-27, 27), (1, 14), (4, 7), MOLTEN)
    for i in range(26):
        u, d = rng.uniform(-25, 25), rng.uniform(3, 15)
        size = rng.uniform(3, 5.5)
        x, y, z = w.at(u, d, 6 + rng.uniform(0, 1.5))
        block((size, size * .8, size * .7), (x, y, z), DARK, turn=[rng.uniform(-40, 40) for _ in range(3)])
    for i in range(10):
        u = -25.2 + i * 5.6
        w.box((u - .6, u + .6), (17.5, 18.8), (3.5, 13), DARK)
    w.box((-27, 27), (17.2, 19.1), (10.4, 11.8), STEEL)


def flame(width, tall, place, lean):
    """A tongue of fire. It carries its own height, so the shader knows how far to bend it."""
    tag_flame(shard(width, tall, place, FLAME, lean=lean), place[2], tall, rng.random())


def flames():
    """The fire in the hearth: tall tongues at the back, small ones in front. And the fire in the coal heap."""
    w = Wall("N")
    for row, (d, count, low, high) in enumerate(((5, 9, 17, 27), (9, 11, 10, 18), (13, 13, 5, 10))):
        for i in range(count):
            u = (i - (count - 1) / 2) * 48 / count + rng.uniform(-1, 1)
            tall = rng.uniform(low, high) * (1.15 - abs(u) / 38)
            flame(rng.uniform(5, 7.5) - row * .9, tall, w.at(u, d + rng.uniform(-1, 1), 4.8 - .07 * i), (rng.uniform(-2, 2), -1))
    for a, b, tall in ((-9, 6, 10), (3, 11, 8), (10, -2, 9), (-3, -3, 21), (2, 2, 14)):
        flame(5, tall, (COAL[0] + a, COAL[1] + b, FLOOR + 2), (1, .5))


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
    block((5, 15, 3.4), (x, y + 5, f + 26.6), MOLTEN, turn=(0, 0, 12))


def power_hammer(x, y):
    """The frame of the hammer over the anvil: a column at the wall with an arm that holds the ram."""
    f = FLOOR
    block((14, 21, 6), (x + 14, y, f + 2.8), STONE)
    block((9, 12.5, 86), (x + 14.5, y, f + 44), DARK)
    for z in (24, 48):
        block((10, 14, 4), (x + 14.5, y, f + z), STEEL)
    block((30, 12, 12), (x + 3, y, f + 80), DARK)
    block((31, 13, 2.6), (x + 3, y, f + 80), STEEL)
    part([(x + a, y + b, f + z) for b in (-4, 4) for a, z in ((10.4, 50), (10.4, 75), (-6, 75))], STONE)
    for s in (-1, 1):
        block((13, 3, 26), (x, y + s * 6.6, f + 72), DARK)
        block((13.8, 3.6, 3), (x, y + s * 6.6, f + 61), BRASS)
    block((16, 17, 5), (x, y, f + 87.6), STONE)
    # The beam that carries the axles of the gears
    block((3, 34, 4), (x + 18.6, y - 22, f + 65), DARK)


def ram(x, y):
    """Drawn at its lowest place, on the hot metal. ForgeLife lifts it."""
    f = FLOOR + 28.4
    block((9, 9, 44), (x, y, f + 34), STEEL)
    block((14, 15, 11), (x, y, f + 8.5), DARK)
    block((15, 16, 2.6), (x, y, f + 10), STEEL)
    block((10, 11, 3.4), (x, y, f + 1.7), DARK)


def gear(at, radius, teeth, width, along, phase=0):
    """A cogwheel at `at`, on an axle along "x" or "y"."""
    def put(a, r, out, up, wide, mat):
        turn = math.degrees(a)
        c, s = math.cos(a) * r, math.sin(a) * r
        if along == "x":
            block((wide, out, up), (at[0], at[1] + c, at[2] + s), mat, turn=(turn, 0, 0))
        else:
            block((out, wide, up), (at[0] + c, at[1], at[2] + s), mat, turn=(0, -turn, 0))
    flat = (0, 90, 0) if along == "x" else (90, 0, 0)
    cylinder(radius, width, at, DARK, sides=16, turn=flat)
    cylinder(radius * .74, width + .8, at, STONE, sides=16, turn=flat)
    for i in range(3):
        put(math.pi * i / 3 + .2, 0, radius * 1.62, radius * .2, width + 1.6 + .1 * i, STEEL)
    cylinder(radius * .24, width + 2.8, at, BRASS, sides=8, turn=flat)
    for i in range(teeth):
        put(2 * math.pi * (i + phase) / teeth, radius + .5, 3, math.pi * radius / teeth * .86, width - .5 - .07 * (i % 2), DARK)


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
    cylinder(9, 1, (x, y, z - 10.9), MOLTEN, sides=12)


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
            block((7.4, 24 - row, 4.6), (x + (i - (count - 1) / 2) * 8.2, y + rng.uniform(-1, 1), f + 2.2 + row * 4.55), MOLTEN if hot else STEEL,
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


def bellows(x, y):
    """Blows into the hearth from its side. Its folds and lid move."""
    f = FLOOR
    block((30, 20, 3), (x, y, f + 1.4), DARK)
    block((16, 6, 6), (x + 19, y, f + 6), STEEL)
    for s in (-1, 1):
        block((2, 3, 34), (x - 12.5 + 14.5 * (s + 1) * .86, y - 11.4, f + 16), DARK)


def bellows_folds(x, y):
    for i in range(4):
        z = FLOOR + 4.1 + i * 4.4
        block((22 - i, 15 - i * .7, 2.8), (x, y, z), STONE)
        block((27 - i, 19 - i * .7, 1.8), (x, y, z + 2.2), DARK)


def bellows_lid(x, y):
    f = FLOOR
    block((28, 15, 3), (x, y, f + 21.4), STEEL)
    block((5, 5, 6), (x + 4, y, f + 25), BRASS)
    block((2.4, 2.4, 46), (x + 4, y, f + 47), STEEL)
    block((14, 2.2, 2.6), (x + 9, y - 1.2, f + 69), DARK)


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
    w.box((8.7, 9.3), (3, 5.8), (FLOOR + 3.2, FLOOR + 3.6), LAMP)


def trim(side, pipes):
    """Two iron bands around the hall, and steam pipes with brass valves."""
    w = Wall(side)
    reach = HALF - (.1 if side in "NS" else 3.9)
    for low, out in ((16.5, 3.1), (97.3, 3.5)):
        w.box((-reach, reach), (0, out), (low, low + 2.6), DARK)
        for i in range(int(2 * reach // 9)):
            u = -reach + 6 + i * 9
            w.box((u - .7, u + .7), (0, out + .5), (low + .6, low + 2), STEEL)
    for u in pipes:
        x, y, _ = w.at(u, 4.4, 0)
        cylinder(1.5, 107, (x, y, 52), STEEL, sides=8)
        for z in (8, 31, 55, 80):
            cylinder(2.1, 1.8, (x, y, z), DARK, sides=8)
        x, y, _ = w.at(u, 6.6, 0)
        block((1.4, 1.4, 1.4), (x, y, 37), DARK)
        x, y, _ = w.at(u, 7.6, 0)
        cylinder(2, .7, (x, y, 37), BRASS, sides=8, turn=(90, 0, 0) if side in "NS" else (0, 90, 0))
    if pipes:
        a, b, _ = w.at(0, 4.4, 0)
        cylinder(2.3, 2 * reach - 8, (a, b, 105.5), STEEL, sides=8, turn=(0, 90, 0) if side in "NS" else (90, 0, 0))


# ---- Furnishing. It has random numbers of its own, so changing it never moves the rest of the hall.

def inlays():
    """Iron plates where four stones of the floor meet."""
    corners = [s * (9 + 18 * i) for i in range(7) for s in (-1, 1) if i != 5]
    for x in corners:
        for y in corners:
            block((4.2, 4.2, .6), (x, y, FLOOR - .2), DARK, turn=(0, 0, 45))
            block((1.7, 1.7, .6), (x, y, FLOOR - .1), STEEL, turn=(0, 0, 45))


def clamps():
    """Iron cramps that hold some of the giant bricks together."""
    own = random.Random(21)
    for side, windows, door in (("N", (-80, 80), 45), ("S", (-80, 0, 80), 30), ("E", (-80, 0, 80), 0), ("W", (-80, 0, 80), 0)):
        w = Wall(side)
        for row in range(10):
            z = FLOOR + row * COURSE + 4.75
            for i in range(-6, 7):
                u = i * BRICK - .25 + (BRICK / 2 if row % 2 else 0) - HALF % BRICK
                framed = any(abs(u - v) < WINDOW + 7 for v in windows) and SILL - 6 < z < HEAD + 4
                if own.random() > .22 or framed or abs(u) < door or abs(u) > HALF - 9:
                    continue
                w.box((u - 3, u + 3), (.2, 2.8), (z - .7, z + .7), DARK)
                for t in (-1, 1):
                    w.box((u + t * 2.2, u + t * 3.8), (.2, 3.4), (z - 1.3, z + 1.3), STEEL)


def lamp_posts():
    """Lamps for the player's kind beside the bridges, which show how large everything else is."""
    for s in (-1, 1):
        for t in (-24, 24):
            for e in (-1, 1):
                for x, y in ((t + e * 4.1, s * 102.6), (s * 102.6, t + e * 4.1)):
                    if x > 100 and -8 < y < 32:
                        continue  # The anvil stands there.
                    block((.9, .9, .5), (x, y, FLOOR + .2), STONE)
                    block((.26, .26, 3), (x, y, FLOOR + 1.6), DARK)
                    block((.5, .5, .6), (x, y, FLOOR + 3.3), LAMP)
                    block((.8, .8, .22), (x, y, FLOOR + 3.7), DARK)


def workbench():
    """The giant's bench under a window in the south, with tools on it."""
    w, f = Wall("S"), FLOOR
    top = f + 24
    w.box((61, 109), (6, 28), (f + 20, top), DARK)
    w.box((60.3, 109.7), (25.6, 28.7), (f + 20.7, f + 23), STEEL)
    for u in (65, 105):
        for d in (9, 24.4):
            w.box((u - 2.6, u + 2.6), (d - 2.4, d + 2.4), (f - .5, f + 20.5), STONE)
        w.box((u - 2, u + 2), (10, 23), (f + 14, f + 17), DARK)
    w.box((63.4, 106.6), (8, 25.4), (f + 5, f + 7.4), DARK)
    # Below: a crate and bars of iron
    crate(76, 0, 9, f + 7.2, w, 16)
    for i in range(3):
        w.box((86 + i * 4.4, 89.6 + i * 4.4), (9.5, 24 - i), (f + 7, f + 10 + .1 * i), STEEL)
    w.box((88.2, 91.8), (10, 23.4), (f + 9.8, f + 12.7), STEEL)
    # A vise at the edge of the bench
    w.box((66, 73), (21, 27.6), (top - .3, top + 2), DARK)
    for a, b in ((19.4, 22.6), (25, 28.4)):
        w.box((66.6, 72.4), (a, b), (top + 1.6, top + 6), STEEL)
    w.box((68.8, 70.2), (18, 31.6), (top + 2.8, top + 4.2), BRASS)
    # A mallet, chisels in their block, a mug and a lantern
    w.box((78, 90), (19, 20.6), (top + .9, top + 2.5), STONE)
    w.box((87.4, 92), (16, 23.6), (top - .2, top + 4), DARK)
    w.box((78, 90), (8, 12), (top - .2, top + 3), DARK)
    for i, tall in enumerate((8, 10.4, 7, 9)):
        u = 79.6 + i * 2.9
        w.box((u - .6, u + .6), (9.4, 10.6), (top + 2.5, top + tall - 2), STEEL)
        w.box((u - .9, u + .9), (9.1, 10.9), (top + tall - 2.4, top + tall), BRASS if i == 1 else DARK)
    x, y, _ = w.at(97, 14, 0)
    cylinder(2.6, 6, (x, y, top + 2.9), STEEL, sides=8)
    cylinder(2.9, .9, (x, y, top + 4.6), DARK, sides=8)
    w.box((99, 101.2), (13.4, 14.6), (top + 1.4, top + 4), STEEL)
    w.box((102.6, 106.4), (15, 18.8), (top + .6, top + 5), LAMP)
    for z in (top - .2, top + 4.8):
        w.box((102, 107), (14.4, 19.4), (z, z + 1.1), DARK)


def crate(u, turn, size, low, w, d):
    """An iron-bound box, `size` metres wide, with its middle at u and d on a wall."""
    x, y, _ = w.at(u, d, 0)
    middle = low + size / 2
    block((size, size, size), (x, y, middle), DARK, turn=(0, 0, turn))
    for z, more in ((low + size * .12, .5), (low + size * .88, .56)):
        block((size + more, size + more, size * .13), (x, y, z), STEEL, turn=(0, 0, turn))
    block((size + .9, size * .2, size * .56), (x, y, middle), STONE, turn=(0, 0, turn))
    block((size * .2, size + .9, size * .56), (x, y, middle), STONE, turn=(0, 0, turn))


def stores():
    """Crates and kegs under a window in the east."""
    w, f = Wall("E"), FLOOR
    crate(-72, 4, 13, f - .1, w, 13)
    crate(-88, -7, 14.4, f - .15, w, 14)
    crate(-79, 11, 9, f + 14.2, w, 13)
    crate(-76, 24, 6, f - .05, w, 27)
    for u, d, r, tall in ((-101, 11, 5.4, 14), (-99, 23.6, 4.4, 11)):
        x, y, _ = w.at(u, d, 0)
        cylinder(r, tall, (x, y, f + tall / 2 - .1), DARK, sides=10)
        for z in (.18, .8):
            cylinder(r + .5, 1.3, (x, y, f + tall * z), BRASS if r > 5 else STEEL, sides=10)
        cylinder(r * .8, .6, (x, y, f + tall), STONE, sides=10)


def blades():
    """Three finished swords in a rack in the west, against the light of the window."""
    w, f = Wall("W"), FLOOR
    for u in (-95, -67):
        w.box((u - 1.6, u + 1.6), (9, 19), (f - .5, f + 2.4), STONE)
        w.box((u - 1.1, u + 1.1), (12.6, 15.4), (f + 2, f + 30), DARK)
    for z in (8, 26):
        for a, b in ((11.2, 12.8), (15.2, 16.8)):
            w.box((-97, -65), (a, b), (f + z, f + z + 1.8), DARK)
    w.box((-93.6, -68.4), (11, 17), (f - .4, f + 1.6), DARK)
    for u, half, guard in ((-73.5, 2, 33), (-81, 2.7, 37), (-88.5, 2, 32)):
        # Point down. The ridge in the middle makes both halves catch the light differently.
        for s in (-1, 1):
            w.hull([(u, d, z) for d in (13.2, 14.8) for z in (f + 1.4, f + guard)] + [(u + s * half, 14, f + guard), (u + s * half, 14, f + 8)], STEEL)
        w.box((u - half - 2.4, u + half + 2.4), (12.8, 15.2), (f + guard - .4, f + guard + 1.6), BRASS)
        w.box((u - .8, u + .8), (13.2, 14.8), (f + guard + 1, f + guard + 9), DARK)
        w.box((u - 1.4, u + 1.4), (12.7, 15.3), (f + guard + 8.4, f + guard + 10.8), STEEL)


def grindstone():
    """A wheel of stone in an iron frame, in the south."""
    x, y, f = 78, 117, FLOOR
    axle = f + 15
    cylinder(12, 5, (x, y, axle), STONE, sides=16, turn=(90, 0, 0))
    cylinder(5, 5.8, (x, y, axle), DARK, sides=8, turn=(90, 0, 0))
    cylinder(1.4, 15, (x, y, axle), STEEL, sides=8, turn=(90, 0, 0))
    for s in (-1, 1):
        for t in (-1, 1):
            part([(x + t * a, y + s * d, z) for d in (4.4, 6.4) for a, z in ((9, f - .5), (12.4, f - .5), (.2, axle + 2), (-1.6, axle + 2))], DARK)
        block((23, 1.4, 2), (x, y + s * 5.4, f + 4), STEEL)
        block((5, 3, 4.4), (x, y + s * 5.4, axle), BRASS)
    block((17, 8, 4), (x, y, f + 1.7), STONE)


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


CHAINS = ((106, -40, 8), (106, 62, 6), (-106, 40, 9), (60, -120, 7), (-60, 120, 9), (60, 120, 6))
COAL = (118, -117)
ANVIL = (114, 12)
GEAR = (127.4, -13, FLOOR + 65)


def trims():
    trim("N", (-62, 62))
    trim("S", (-54, 54))
    trim("E", (-54, 26, 54))
    trim("W", (-26, 54))


make("ForgeHall.fbx", [
    ("Floor", floor), ("Channel", channel), ("Roof", roof), ("Pillars", pillars), ("Trim", trims),
    ("Wall North", lambda: wall("N", (-80, 80), [(-26, 26, 34)])), ("Wall South", lambda: wall("S", (-80, 0, 80), [(-21, 21, 24)])),
    ("Wall East", lambda: wall("E", (-80, 0, 80))), ("Wall West", lambda: wall("W", (-80, 0, 80))),
    ("Hearth", hearth), ("Gate", gate), ("Anvil", lambda: anvil(*ANVIL)), ("Hammer", lambda: hammer(113, -62)),
    ("Power Hammer", lambda: power_hammer(ANVIL[0], ANVIL[1] + 5)),
    ("Falls", lambda: (fall("N", 52, 34), fall("E", 102, 44))),
    ("Barrel", lambda: barrel(-117, 67)), ("Ingots", lambda: ingots(-114.5, 8)),
    ("Coal", lambda: coal_heap(*COAL)), ("Bellows", lambda: bellows(-66, -115)), ("Tongs", tongs),
    ("Details", lambda: (inlays(), clamps())), ("Lamp Posts", lamp_posts),
    ("Workbench", workbench), ("Stores", stores), ("Blades", blades), ("Grindstone", grindstone),
    # What moves
    ("Flames", flames), ("Fall Sheets", lambda: (fall_sheet("N", 52, 34), fall_sheet("E", 102, 44))),
    ("Ladle", lambda: ladle(-110, -40)), ("Ram", lambda: ram(ANVIL[0], ANVIL[1] + 5)),
    ("Gear A", lambda: gear(GEAR, 13, 16, 4, "x")), ("Gear B", lambda: gear((GEAR[0], GEAR[1] - 17.2, GEAR[2] - 11.4), 6.5, 8, 3.6, "x", .5)),
    ("Gear C", lambda: gear((-48, -129.6, 74), 11, 14, 4, "y")), ("Gear D", lambda: gear((48, -129.6, 74), 11, 14, 4, "y")),
    ("Bellows Folds", lambda: bellows_folds(-66, -115)), ("Bellows Lid", lambda: bellows_lid(-66, -115)),
] + [(f"Chain {i + 1}", lambda x=x, y=y, n=n: chain(x, y, 113, n)) for i, (x, y, n) in enumerate(CHAINS)])
make("ForgeSteps.fbx", [("Steps", steps)])
make("ForgeFooting.fbx", [("Footing", footing)])
