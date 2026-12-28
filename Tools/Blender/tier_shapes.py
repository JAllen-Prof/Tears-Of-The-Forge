"""The shapes of the items of tiers 2 to 4, see section 4 of Docs/STYLE_GUIDE.md. Front = -Y.
Belts are 2 cells wide, so every machine is an even number of cells wide: 4 in tier 2, 6 in tier 3 and 10 in tier 4.
A mine's nozzle is 1 m past its front edge. OreOutput on the item asset must match its height."""
import math
from forge_style import block
from shape_parts import (DARK, STEEL, BRASS, STONE, DOWN, wedge, cylinder, ball, shard, gem, both, all_four, walls, hip,
                         belt, side_walls, chevron)

FROST, VERDANT, ARCANE = "M_Glow_Frost", "M_Glow_Verdant", "M_Glow_Arcane"


# ---- Assemblies

def plinth(w, h, glow):
    """Two steps with the tier's glowing seam between them. The deck is at height h."""
    block((w, w, h * .4), (0, 0, h * .2), DARK)
    block((w * .86, w * .86, h * .32), (0, 0, h * .54), STONE)
    block((w * .84, w * .84, h * .1), (0, 0, h * .72), glow)
    block((w * .88, w * .88, h * .24), (0, 0, h * .88), DARK)


def head(y, z, s, glow):
    """The blunt head of a mine with its nozzle, s times as big as the smallest. The glowing opening is at (0, y, z)."""
    block((1.1 * s, 1.1 * s, .34 * s), (0, y, z + .42 * s), DARK)
    block((1.1 * s, .5 * s, .26 * s), (0, y + .3 * s, z + .72 * s), DARK)
    wedge((1.1 * s, .6 * s, .26 * s), (0, y - .25 * s, z + .72 * s), DARK)
    both(block((.12 * s, .75 * s, .2 * s), (.57 * s, y, z + .44 * s), STEEL))
    block((.68 * s, .68 * s, .16 * s), (0, y, z + .2 * s), BRASS)
    block((.48 * s, .48 * s, .14 * s), (0, y, z + .07 * s), glow)


def beam(start, end, width, height, mat, x=0):
    """A straight beam between two (y, z) points, in the middle of the machine or at x."""
    dy, dz = end[0] - start[0], end[1] - start[1]
    return block((width, math.hypot(dy, dz), height), (x, (start[0] + end[0]) / 2, (start[1] + end[1]) / 2), mat,
                 turn=(math.degrees(math.atan2(dz, dy)), 0, 0))


def steps(x, y, count, width=1.4):
    """Stairs at player scale, rising toward the back, on both sides. Keep the top one below the deck."""
    for i in range(count):
        both(block((width, .36, .2 * (i + 1)), (x, y + i * .36, .1 * (i + 1)), STEEL))


def door(x, y, z, glow):
    """A 2 m door with a lamp above it, on both sides. Shows how big the machine is. y is the wall it is in."""
    both(block((1.3, .3, 2.3), (x, y, z + 1.13), STEEL))
    both(block((.9, .3, 2), (x, y - .04, z + .98), DARK))
    both(block((.5, .3, .12), (x, y - .08, z + 2.5), glow))


def pad(w, glow, rim=STONE):
    """A flat furnace pad. Ore slides over it to the middle, so nothing stands there."""
    block((w - .06, w - .06, .15), (0, 0, .075), DARK)
    block((w * .82, w * .82, .05), (0, 0, .165), glow)
    for s in (-1, 1):
        block((w, w * .1, .22), (0, s * w * .45, .11), rim)
        block((w * .1, w * .8, .22), (s * w * .45, 0, .11), rim)
    bars = round(w)
    for i in range(1, bars):
        at = w * .8 * (i / bars - .5)
        block((.1, w * .8, .05), (at, 0, .185), DARK)
        block((w * .8, .1, .05), (0, at, .18), DARK)


def run(length, glow, count):
    """The belt through an upgrader, with arrows."""
    belt(length=length)
    for i in range(count):
        chevron(-length / 2 + (i + .5) * length / count, .8, glow)


def conveyor(glow, arrows):
    belt(1.6)
    side_walls(glow)
    for i in range(arrows):
        chevron(-1 + (2 * i + 1) / arrows, .85 if arrows < 5 else .75, glow)


def ring(count, radius, z, lean, make):
    """Calls make(index, place, turn) for places on a circle. `lean` tips each part outward, in degrees."""
    for i in range(count):
        a = 2 * math.pi * (i + .5) / count
        make(i, (math.cos(a) * radius, math.sin(a) * radius, z), (-math.sin(a) * lean, math.cos(a) * lean, 0))


def icicles(places, y, z, glow, width=.16):
    for x, long in places:
        shard(width, long, (x, y, z), glow, lean=(.02, 0), turn=DOWN)


# ---- Tier 2, Frost: 4 x 4 cells, 3 to 5 m, a clear frame

def glacier_conveyor():
    conveyor(FROST, 3)
    for y, tall in ((-.62, .2), (-.38, .13), (.4, .17), (.6, .1)):
        walls(shard((.15, .2), tall, (.9, y, .51), STEEL, lean=(0, .04)))


def rime_mine():
    """An open steel frame around a cluster of ice."""
    plinth(4, .8, FROST)
    for y in (-.75, 1.35):
        both(block((.3, .3, 2.6), (1.15, y, 2), STEEL, turn=(0, -8, 0)))
    both(block((.14, 2.1, .14), (1.12, .3, 1.7), DARK))
    shard(1.1, 2.5, (0, .4, .76), STONE, even=True)
    both(shard(.55, 1.9, (.45, .15, .76), FROST, lean=(.15, -.1)))
    block((2.4, 2.6, .34), (0, .3, 3.3), DARK)
    hip((2.2, 2.4), (0, .3, 3.47), .3, (.5, .5), DARK)
    block((.9, .9, .2), (0, .3, 3.84), STONE)
    for x, long in ((.95, .5), (.6, .32), (.3, .42)):
        both(shard(.16, long, (x, 1.48, 3.16), FROST, turn=DOWN))
    beam((-.6, 3.3), (-2.9, 2.95), .9, .5, STONE)
    beam((-.85, 1.9), (-2.2, 2.75), .4, .22, STEEL)
    head(-3, 2.1, 1.25, FROST)
    both(shard(.34, .75, (1.3, -1.35, .76), FROST, lean=(.12, -.1)), shard(.44, .5, (.85, -1.38, .76), STONE))


def permafrost_mine():
    """Two banded cooling drums on either side of a heavy tower with a crest of ice."""
    plinth(4, .9, FROST)
    block((1.4, 1.9, 2.6), (0, .5, 2.18), STONE)
    both(cylinder(.6, 2.3, (1.2, .55, 2.03), DARK))
    for z in (1.4, 2.7):
        both(cylinder(.68, .16, (1.2, .55, z), STEEL))
    both(cylinder(.65, .2, (1.2, .55, 2.05), FROST))
    both(cylinder(.42, .3, (1.2, .55, 3.3), DARK))
    block((1.8, 1.7, .4), (0, .32, 3.55), DARK)
    shard(.62, 1.2, (0, .5, 3.72), FROST, even=True)
    both(shard(.42, .85, (.52, .5, 3.72), STONE, lean=(.25, 0)))
    beam((-.2, 3.4), (-3, 3.2), 1.1, .6, DARK)
    beam((-.4, 1.8), (-2.3, 2.95), .44, .26, STEEL)
    head(-3, 2.3, 1.4, FROST)
    block((.8, .1, .9), (0, -.47, 1.6), FROST)
    both(block((.6, .5, .45), (1.15, -1.2, 1.08), STONE, turn=(10, 5, 20)))
    both(shard(.3, .5, (.62, -1.35, .86), STONE, lean=(.1, 0)))


def chill_press():
    """Two frames with a cold slab full of ice teeth hanging between them."""
    run(4, FROST, 3)
    both(block((.96, 3.8, .4), (1.5, 0, .2), DARK))
    for y in (-1.3, 1.3):
        both(block((.5, .6, 2.62), (1.5, y, 1.69), STONE))
        block((3.7, .76, .44), (0, y, 3.2), DARK)
        both(wedge((.5, .3, .5), (1.02, y, 2.75), STEEL, high="+x", down=True))
    both(block((.26, 2, .26), (1.5, 0, 2.6), STEEL))
    block((1.5, 2.2, .26), (0, 0, 3.2), STONE)
    both(cylinder(.1, .9, (.55, 0, 2.7), STEEL, sides=8))
    block((1.9, 1.5, .6), (0, 0, 1.8), DARK)
    hip((1.8, 1.4), (0, 0, 2.1), .25, (.3, .3), DARK)
    block((1.7, 1.3, .1), (0, 0, 1.47), FROST)
    for i, x in enumerate((-.6, -.2, .22, .6)):
        for y in (-.4, .02, .42):
            shard(.3, .22 + .06 * ((i * 2 + round(y * 5)) % 3), (x, y, 1.44), FROST, lean=(.03, .02), turn=DOWN)
    both(block((.66, 1.4, .62), (1.6, 0, .7), DARK))
    both(block((.06, 1.2, .2), (1.94, 0, .72), FROST))


def icebound_arch():
    """One thick arch overgrown with ice."""
    run(4, FROST, 3)
    both(block((.98, 3.6, .5), (1.5, 0, .25), DARK))
    both(block((.9, 1.8, 2.42), (1.5, 0, 1.69), STONE))
    all_four(wedge((.8, .5, 1.8), (1.5, 1.14, 1.38), STONE, high="-y"))
    both(block((.08, 1.1, 1.8), (1.03, 0, 1.5), FROST))
    both(block((.08, .5, 1.9), (1.95, 0, 1.6), STEEL))
    block((3.8, 1.96, .7), (0, 0, 3.2), DARK)
    block((1.3, 2.06, .24), (0, 0, 3.2), BRASS)
    block((1.8, .4, .12), (0, 0, 2.83), FROST)
    icicles(((-.8, .5), (-.5, .3), (.35, .36), (.72, .55)), -.86, 2.88, FROST)
    icicles(((-.62, .4), (.2, .3), (.78, .46)), .86, 2.88, FROST)
    shard(.75, 1.4, (0, .05, 3.5), FROST, lean=(.1, 0))
    for x, y, w, tall, lean in ((-.7, -.1, .6, .95, -.25), (.75, .1, .55, .8, .3), (-1.3, .15, .5, .6, -.2),
                                (1.35, -.15, .45, .5, .2), (.4, -.5, .4, .55, .05), (-.35, .55, .4, .6, -.1)):
        shard(w, tall, (x, y, 3.5), STONE, lean=(lean, 0))


def frost_rollers():
    """Two spiked rollers over the belt, held between solid blocks."""
    run(4, FROST, 3)
    both(block((.98, 3.9, .5), (1.5, 0, .25), DARK))
    for y in (-1, 1):
        both(block((.76, 1.3, 1.82), (1.52, y, 1.39), STONE))
        cylinder(.58, 2.3, (0, y, 1.6), STEEL, turn=(0, 90, 0))
        cylinder(.63, .3, (0, y, 1.6), FROST, turn=(0, 90, 0))
        both(cylinder(.22, .12, (1.93, y, 1.6), BRASS, sides=8, turn=(0, 90, 0)))
        for i in range(8):
            a = 45 * i + 10
            for x in (-.72, -.4, .4, .72):
                turn = a + (22 if abs(x) < .5 else 0)
                at = math.radians(turn)
                shard(.18, .24, (x, y - math.sin(at) * .54, 1.6 + math.cos(at) * .54), STEEL, turn=(turn, 0, 0))
    both(block((.66, 3.5, .36), (1.5, 0, 2.46), DARK))
    block((3.6, .66, .44), (0, 0, 2.8), DARK)
    both(wedge((.6, .5, .42), (1.4, 0, 3.22), STONE, high="-x"))


def cooling_tunnel():
    """A closed tunnel with a steep roof and a spine of fins."""
    run(4, FROST, 3)
    both(block((.9, 3.9, 1.4), (1.5, 0, .7), DARK))
    both(wedge((.95, 3.7, 1.3), (1.42, 0, 2.05), STONE, high="-x"))
    block((2.2, 3.8, .4), (0, 0, 2.9), DARK)
    for y in (-1.4, -.7, 0, .7, 1.4):
        both(wedge((1, .16, 1.36), (1.48, y, 2.1), STEEL, high="-x"))
        both(wedge((.55, .16, .5), (.275, y, 3.34), STEEL, high="-x"))
    both(block((.06, 3, .16), (1.95, 0, .7), FROST))
    for s in (-1, 1):
        block((1.3, .12, .16), (0, s * 1.9, 2.9), FROST)
        icicles(((-.7, .4), (-.3, .25), (.15, .34), (.62, .46)), s * 1.78, 2.72, FROST)


def quench_basin():
    """A cold pool under an open frame hung with icicles."""
    pad(4, FROST)
    all_four(block((.6, .6, .5), (1.66, 1.66, .26), DARK))
    all_four(block((.3, .3, 2.7), (1.5, 1.5, 1.7), STEEL, turn=(8, -8, 0)))
    all_four(block((.38, .38, .4), (1.3, 1.3, 3.1), DARK))
    for s in (-1, 1):
        block((2.3, .28, .28), (0, s * 1.3, 3.1), DARK)
        block((.28, 2.3, .28), (s * 1.3, 0, 3.1), DARK)
        block((1.6, .08, .12), (0, s * 1.45, 3.1), FROST)
        block((.08, 1.6, .12), (s * 1.45, 0, 3.1), FROST)
        icicles(((-.8, .5), (-.45, .3), (.1, .62), (.5, .36), (.85, .45)), s * 1.3, 2.97, FROST)
    all_four(shard(.3, .5, (1.72, 1.4, .48), STONE, lean=(0, -.1)))


def ice_cluster():
    """Decoration, 2 x 2 cells: jagged ice on broken stone."""
    block((1.7, 1.7, .2), (0, 0, .1), STONE)
    block((1.25, 1.25, .2), (0, 0, .24), STONE, turn=(0, 0, 25))
    shard(.7, 2, (0, .1, .3), FROST, lean=(.08, 0))
    for x, y, w, tall, turn in ((.42, .15, .46, 1.35, (0, 20, 0)), (-.4, .25, .5, 1.5, (-8, -18, 0)),
                                (.2, -.4, .4, 1, (20, 10, 0)), (-.35, -.35, .36, .8, (16, -22, 0)), (.1, .5, .36, .9, (-24, 4, 0))):
        shard(w, tall, (x, y, .25), STEEL, turn=turn)


# ---- Tier 3, Verdant: 6 x 6 cells, 8 to 12 m, layered

def verdant_conveyor():
    conveyor(VERDANT, 4)
    walls(block((.21, .5, .42), (.885, 0, .42), STONE), block((.1, .3, .06), (.885, 0, .64), VERDANT))
    for y in (-.6, .6):
        walls(wedge((.14, .3, .13), (.9, y, .57), STEEL, high="+y"))


def tower(layers, y, glow):
    """Stacked blocks with a glowing seam under each, and thorns on their corners.
    Layers are (width, depth, bottom, top)."""
    for i, (w, d, low, high) in enumerate(layers):
        block((w, d, high - low), (0, y, (low + high) / 2), STONE if i % 2 else DARK)
        if i:
            block((w * .94, d * .94, .16), (0, y, low), glow)
        for t in (-1, 1):
            both(shard(.4, .95, (w / 2 - .1, y + t * (d / 2 - .1), high - .5), STEEL, turn=(-t * 24, 24, 0)))


def bloom_mine():
    """A layered, thorny tower that opens at the top into jagged petals."""
    plinth(6, 1.2, VERDANT)
    tower([(3.4, 3.2, 1.18, 3.6), (2.8, 2.6, 3.68, 5.6), (2.2, 2, 5.68, 7.2)], .7, VERDANT)
    both(wedge((.6, 1.8, 2), (1.98, .7, 2.18), STEEL, high="-x"))
    shard(1.2, 2, (0, .7, 7.1), VERDANT, even=True)
    both(shard((.45, 1.5), 2.2, (.7, .7, 7), DARK, turn=(0, 34, 0)))
    for t in (-1, 1):
        shard((1.5, .45), 2.2, (0, .7 + t * .65, 7), DARK, turn=(-t * 34, 0, 0), even=True)
        both(shard((.4, .8), 1.5, (.65, .7 + t * .6, 7), STONE, turn=(-t * 30, 30, 0)))
    beam((-.4, 5), (-3.9, 4.1), 1.5, .9, DARK)
    beam((-.8, 2.6), (-3.1, 3.9), .6, .36, STEEL)
    head(-4, 2.8, 1.8, VERDANT)
    door(1.03, -.9, 1.18, VERDANT)
    steps(2.2, -2.8, 5, 1)
    both(shard(.65, 1.2, (2.1, -1.2, 1.15), STONE, lean=(.2, -.2)), shard(.35, .8, (1.6, -1.9, 1.15), VERDANT, lean=(-.1, 0)))


def rootcore_mine():
    """Great stone roots that claw into the plinth and hold up a glowing core."""
    plinth(6, 1.2, VERDANT)
    cylinder(1, 6, (0, .6, 4.1), STONE)
    for z in (3, 5.6):
        cylinder(1.1, .3, (0, .6, z), VERDANT)
    for x, y, lean in ((1.6, -.5, 24), (1.66, .6, 0), (1.63, 1.7, -24)):
        both(block((.55, .65, 4.6), (x, y, 3), DARK, turn=(-lean, -22, 0)))
        both(shard(.5, 1.1, (2.05, y * 1.05, 2), STEEL, turn=(-lean * .6, 48, 0)))
    block((3.4, 3.4, .8), (0, .6, 7.2), DARK)
    hip((3.2, 3.2), (0, .6, 7.6), .5, (.7, .7), STONE)
    shard(1.5, 2.9, (0, .6, 8), VERDANT, even=True)
    for t in (-1, 1):
        both(shard(.7, 2.5, (1.2, .6 + t * 1.2, 7.5), DARK, lean=(-.35, -t * .3), turn=(-t * 10, 10, 0)))
    both(beam((-.6, 7.2), (-3.9, 4.6), .5, .8, DARK, x=.7))
    beam((-.9, 6.5), (-3.8, 4.3), .8, .4, STEEL)
    block((2.1, 1.2, .8), (0, -3.8, 4.66), STONE)
    head(-4, 3, 1.9, VERDANT)
    steps(2.1, -2.8, 5, 1)


def foundation(depth, height):
    """The two slabs beside the belt of a tier 3 upgrader."""
    both(block((1.96, depth, height), (2, 0, height / 2), DARK))


def resonance_gate():
    """Three horned gates, each higher than the last."""
    run(6, VERDANT, 4)
    foundation(5.8, .5)
    for y, h in ((-2, 4.4), (0, 6.2), (2, 8)):
        both(block((1, 1, h - .8), (2, y, h / 2 + .04), STONE))
        block((5.1, 1.2, .8), (0, y, h), DARK)
        both(wedge((.9, 1, .55), (2.05, y, h + .66), DARK, high="+x"))
        both(wedge((.6, .6, .6), (1.22, y, h - .68), STEEL, high="+x", down=True))
        block((1.7, .4, .14), (0, y, h - .42), VERDANT)
        both(block((.08, .4, h - 2.4), (1.48, y, h / 2 - .1), VERDANT))
        block((.9, 1.3, .3), (0, y, h), BRASS)
    both(block((.36, 4.6, .36), (2.62, 0, 1.5), STEEL))


def overgrowth_press():
    """A thorny tower the size of a house on four legs, with a glowing press underneath."""
    run(6, VERDANT, 4)
    foundation(5.8, .6)
    all_four(block((1.2, 1.2, 3.3), (2, 1.9, 2.2), STONE))
    tower([(5.4, 5.2, 3.7, 6), (4.4, 4.2, 6.08, 8), (3.2, 3, 8.08, 9.4)], 0, VERDANT)
    block((2.4, 2.4, 1.2), (0, 0, 3.2), DARK)
    block((1.9, 2.2, .16), (0, 0, 2.55), VERDANT)
    for x in (-.8, 0, .8):
        for y in (-.85, 0, .85):
            shard(.5, .28 + .08 * ((x > 0) + (y > 0)), (x, y, 2.62), STONE, lean=(.05, .04), turn=DOWN)
    both(block((.2, 3, 1.2), (2.72, 0, 4.7), STEEL))
    shard(1.4, 1.8, (0, 0, 9.3), VERDANT, lean=(.1, .1))
    for x, y, tall in ((1.05, 1, 1.3), (-1.1, .9, 1), (1, -1, .9), (-1, -1.05, 1.4)):
        shard(.7, tall, (x, y, 9.3), STONE, lean=(x * .25, y * .25))
    door(2, -2.5, .58, VERDANT)


def pulse_coil():
    """Two tall stacks of round discs with the belt between them."""
    run(6, VERDANT, 4)
    foundation(5.8, .6)
    both(cylinder(.45, 7.3, (2, 0, 4.1), STEEL))
    for i in range(5):
        both(cylinder(.94 - i * .06, .62, (2, 0, 1.5 + i * 1.3), STONE if i % 2 else DARK))
        both(cylinder(.6, .24, (2, 0, 2.1 + i * 1.3), VERDANT))
    all_four(wedge((1.2, 1, 2.4), (2.1, 2, 1.78), STONE, high="-y"))
    block((5.4, 1.2, .7), (0, 0, 8), DARK)
    block((1.8, .5, .14), (0, 0, 7.63), VERDANT)
    both(shard(.8, 1.3, (2, 0, 8.3), STONE, lean=(.2, 0)), shard(.5, .8, (1.4, .1, 8.3), STONE, lean=(-.1, 0)))


def sap_condenser():
    """A great round tank on four legs, dripping light onto the belt."""
    run(6, VERDANT, 4)
    foundation(5.8, .5)
    all_four(block((.8, .8, 4.3), (2.2, 1.9, 2.55), DARK, turn=(0, -6, 0)))
    both(cylinder(.2, 4.6, (2.72, 0, 2.7), STEEL, sides=8))
    cylinder(2.6, 2.6, (0, 0, 5.8), STONE, sides=16)
    for z in (5, 6.6):
        cylinder(2.7, .24, (0, 0, z), VERDANT, sides=16)
    cylinder(2.4, .4, (0, 0, 7.28), DARK, sides=16)
    cylinder(1.7, .4, (0, 0, 7.66), DARK, sides=16)
    cylinder(.9, .9, (0, 0, 8.2), STEEL)
    ring(8, 2.2, 7.1, 26, lambda i, at, turn: shard(.5, 1.2 if i % 2 else .8, at, DARK, turn=turn))
    cylinder(1.3, .4, (0, 0, 4.35), DARK)
    cylinder(.8, .4, (0, 0, 4), DARK)
    shard(.8, 1.3, (0, 0, 3.86), VERDANT, lean=(.05, 0), turn=DOWN)


def verdant_reactor():
    """Four leaning legs that hold a glowing ball in a crown of thorns, high above the pad."""
    pad(6, VERDANT)
    all_four(block((.96, .96, .8), (2.45, 2.45, .41), DARK))
    all_four(block((.6, .6, 5.8), (1.7, 1.7, 3.3), STONE, turn=(15, -15, 0)))
    all_four(shard(.32, .7, (2.72, 2.72, .78), VERDANT, lean=(.04, .04)))
    cylinder(2.1, .8, (0, 0, 6.2), DARK)
    cylinder(2.17, .16, (0, 0, 6.2), VERDANT)
    cylinder(1.5, .6, (0, 0, 6.85), STONE)
    cylinder(1.1, .6, (0, 0, 7.4), STONE)
    ball(.85, (0, 0, 8.2), VERDANT)
    ring(6, 1.05, 7.05, 14, lambda i, at, turn: shard(.55, 2.4 if i % 2 else 1.8, at, DARK, turn=turn))
    shard(1.5, 1.9, (0, 0, 5.85), VERDANT, lean=(.05, 0), turn=DOWN)


def glowwood():
    """Decoration, 4 x 4 cells: a blocky stone tree with glowing fruit."""
    cylinder(1.7, .24, (0, 0, .12), STONE, sides=8)
    cylinder(1.3, .24, (0, 0, .34), STONE, sides=8)
    block((.7, .7, 3.6), (0, 0, 2.1), DARK, turn=(0, 0, 20))
    for i in range(4):
        a = math.radians(20 + 90 * i)
        x, y = math.cos(a), math.sin(a)
        shard((.5, .4), 1.3, (x * .75, y * .75, .4), DARK, lean=(-x * .3, -y * .3))
        block((.26, .26, 1.6), (x * .7, y * .7, 3.2), DARK, turn=(-y * 48, x * 48, 0))
        block((1.1, 1.1, .9), (x * 1.15, y * 1.15, 4.1 + .3 * (i % 2)), STEEL, turn=(8, 5, 35 * i))
        ball(.2, (x * 1.2, y * 1.2, 3.42 + .3 * (i % 2)), VERDANT, sides=8)
    block((2, 2, 1), (0, 0, 4.9), STEEL, turn=(0, 0, 10))
    block((1.4, 1.4, .8), (0, 0, 5.6), STEEL, turn=(6, 4, 40))
    block((.8, .8, .6), (.1, 0, 6.1), STEEL, turn=(0, 8, 70))
    ball(.2, (.75, -.8, 5.5), VERDANT, sides=8)


# ---- Tier 4, Arcane: 10 x 10 cells, 20 to 30 m, walk-under arches and floating parts

def arcane_conveyor():
    conveyor(ARCANE, 5)
    for y in (-.7, .7):
        walls(block((.16, .16, .3), (.9, y, .66), STEEL))
    walls(block((.12, 2, .08), (.9, 0, .84), DARK))


def shards(z, spread, size):
    """Loose crystals that float around a machine, the same on both sides."""
    both(gem(size * 2, size * 5.2, (spread, .6, z), ARCANE, turn=(0, 12, 0)))
    both(gem(size * 1.4, size * 4, (spread * .62, -spread * .6, z + size * 3), STONE, turn=(0, -14, 0)))
    both(gem(size * 1.4, size * 4, (spread * .62, spread * .8, z + size * 2), STONE, turn=(10, -14, 0)))


def base():
    """The two slabs beside the belt of a tier 4 upgrader, with player-sized steps at both ends."""
    both(block((3.96, 8.6, .8), (3, 0, .4), DARK))
    all_four(block((3.4, .32, .54), (3, 4.44, .27), STEEL), block((3.3, .32, .27), (3, 4.74, .135), STEEL))


def rune_mine():
    """A keep on four legs you can walk under, with a broken crown around a floating crystal."""
    plinth(10, 1.4, ARCANE)
    for y in (-2, 3.2):
        both(block((1.9, 1.9, 6.2), (3, y, 4.4), STONE))
        both(block((.14, .7, 3.6), (2.03, y, 4), ARCANE))
        both(wedge((.9, 1.3, 1.1), (1.62, y, 6.8), STEEL, high="+x", down=True))
    block((8.2, 7.6, 2.4), (0, .6, 8.5), DARK)
    hip((8, 7.4), (0, .6, 9.7), .6, (.7, .7), DARK)
    both(block((.2, 1.1, 1.6), (4.1, .6, 8.5), ARCANE))
    block((6.3, 5.7, .24), (0, .6, 10.38), ARCANE)
    block((6.1, 5.5, 1.4), (0, .6, 11.15), STONE)
    hip((5.9, 5.3), (0, .6, 11.85), .9, (.8, .6), STONE)
    block((4.1, 3.9, 2.4), (0, .6, 13.9), DARK)
    for t in (-1, 1):
        both(shard(1.6, 2.6 if t > 0 else 1.9, (1.35, .6 + t * 1.25, 15), DARK, lean=(.4, t * .4)))
        both(shard((1, 1.2), 1.7, (2.6, .6 + t * 2.2, 11.8), STONE, lean=(.3, t * .3)))
    gem(2.6, 6, (0, .6, 18.6), ARCANE)
    shards(16.4, 3.6, .6)
    beam((-2.6, 9), (-6, 6.6), 2.4, 1.6, DARK)
    beam((-2.4, 7.4), (-5.6, 5.8), 1, .6, STEEL)
    head(-6, 4.2, 2.7, ARCANE)
    door(3, -2.95, 1.38, ARCANE)
    steps(3, -4.8, 6, 1.6)


def torn(width, height, z, y, glow, mat=DARK):
    """A rock torn in two, with light in the gap."""
    shard(width, height, (0, y, z + width * .22), mat, even=True)
    shard(width, height, (0, y, z - width * .22), mat, turn=DOWN, even=True)
    block((width * .62, width * .62, width * .62), (0, y, z), glow, turn=(0, 0, 45))


def rift_mine():
    """Two broken monoliths with a torn rock hanging between them."""
    plinth(10, 1.6, ARCANE)
    both(block((2.8, 5, 9), (3.1, 1, 6), DARK))
    both(block((2.4, 4.2, 8.1), (2.92, 1, 14.4), DARK))
    both(block((2, 3.4, 5.5), (2.95, 1, 21.1), DARK))
    both(block((2.1, 3.5, .3), (2.95, 1, 23.85), ARCANE))
    both(wedge((2, 3.4, 1.05), (2.95, 1, 24.48), STONE, high="+x"))
    both(shard((1.2, 1.6), 3, (4.05, -.6, 10.3), STONE, lean=(.1, -.3)), shard((1, 1.4), 2.2, (4, 2.9, 10.3), STONE, lean=(.1, .3)))
    both(block((.2, .9, 14.3), (1.68, 1, 11.05), ARCANE))
    both(block((.3, 2.4, 6), (4.53, 1, 6.5), STEEL))
    torn(2.6, 4.6, 15.2, 1, ARCANE, mat=STONE)
    block((4.6, 3.4, 1.8), (0, .6, 7.6), STONE)
    block((3.2, .2, .5), (0, -1.12, 7.9), ARCANE)
    block((1.5, 2.4, 5.3), (0, .8, 4.2), DARK)
    beam((-.8, 7.8), (-6, 7), 2.2, 1.7, DARK)
    beam((-1.4, 4), (-5, 6.2), .9, .6, STEEL)
    head(-6, 4.6, 2.9, ARCANE)
    door(3.1, -1.5, 1.58, ARCANE)
    steps(3.1, -4.8, 7, 1.8)


def astral_arch():
    """A gate for giants: two stepped towers with horns, and a torn keystone floating between them."""
    run(10, ARCANE, 6)
    base()
    both(block((3.4, 6.2, 1.6), (3, 0, 1.55), STONE))
    both(block((2.8, 5, 8), (3, 0, 6.3), DARK))
    both(block((2.4, 4, 6.6), (2.92, 0, 13.5), DARK))
    all_four(shard((1.2, .9), 2.4, (3.4, 2.2, 10.2), STONE, lean=(.2, .3)))
    both(block((.22, 1, 12.6), (1.63, 0, 9), ARCANE))
    both(block((.3, 2.2, 6), (4.43, 0, 6.3), STEEL))
    both(wedge((3.4, 4.6, 2), (2.75, 0, 17.75), STONE, high="+x"))
    torn(2.8, 2.7, 19.1, 0, ARCANE)
    shards(20, 3.4, .5)
    door(3.2, -3.1, .78, ARCANE)


def glyph_gate():
    """One colossal broken slab with a doorway for the belt and glyphs cut into it."""
    run(10, ARCANE, 6)
    base()
    both(block((3.3, 4.2, 5.6), (3, 0, 3.5), STONE))
    block((8.8, 3.4, 7), (0, 0, 9.65), DARK)
    block((8, 2.8, 6), (0, 0, 16.1), DARK)
    wedge((3.4, 2.7, 1.9), (-2.2, 0, 20.04), STONE, high="-x")
    wedge((2.6, 2.6, 1.1), (.7, 0, 19.64), STONE, high="+x")
    wedge((1.7, 2.7, 1.5), (3, 0, 19.84), STONE, high="-x")
    block((2.4, 3.6, .3), (0, 0, 6.1), ARCANE)
    for t in (-1, 1):
        for z, w in ((8.2, 3.4), (10, 2.2), (11.8, 3)):
            block((w, .2, .4), (0, t * 1.7, z), ARCANE)
        both(block((.4, .2, 4.8), (2.5, t * 1.7, 10), ARCANE))
        block((1.7, .2, 1.7), (0, t * 1.4, 16), ARCANE, turn=(0, 45, 0))
        block((.9, .3, .9), (0, t * 1.4, 16), DARK, turn=(0, 45, 0))
    both(shard(1.7, 3.2, (3.9, -3.2, .7), STONE, lean=(.2, -.2)), shard(1.2, 2.2, (4.2, 3, .7), STONE, lean=(0, .3)))
    door(2.6, -2.1, .78, ARCANE)


def starfall_spire():
    """Two leaning monoliths that meet above a captured star."""
    run(10, ARCANE, 6)
    base()
    both(block((1.6, 5, 19), (2.4, 0, 10.2), DARK, turn=(0, -9, 0)))
    both(block((.2, 1, 11), (1.92, 0, 8), ARCANE, turn=(0, -9, 0)))
    both(block((.4, 2.4, 8), (3.7, 0, 7.2), STEEL, turn=(0, -9, 0)))
    all_four(wedge((1.8, 1.8, 5), (3.6, 3.3, 3.25), STONE, high="-y"))
    block((3.2, 3.6, 1.3), (0, 0, 19.5), STONE)
    shard(2.4, 4, (0, 0, 20.1), STONE, lean=(.2, 0))
    for x, y, tall in ((1.1, .8, 2.4), (-1.1, -.7, 2.8), (-1, 1, 1.7), (1.1, -1, 1.9)):
        shard(1, tall, (x, y, 20), DARK, lean=(x * .4, y * .4))
    gem(1.7, 5.4, (0, 0, 9), ARCANE)
    gem(1.3, 3.2, (0, 0, 9.2), ARCANE, turn=(0, 90, 0))
    gem(1.3, 4.4, (0, 0, 9.2), ARCANE, turn=(90, 0, 0))
    door(3.65, -2.5, .78, ARCANE)


def runic_crown():
    """Four pylons that hold a frame, with a jagged crown floating above it."""
    run(10, ARCANE, 6)
    base()
    all_four(block((2.2, 2.2, 11), (3.4, 3.1, 6.2), STONE))
    all_four(block((.2, .7, 7), (2.28, 3.1, 5.6), ARCANE))
    all_four(wedge((1, 1.4, 1.2), (1.82, 3.1, 11.12), STEEL, high="+x", down=True))
    for y in (-3.1, 3.1):
        block((9.2, 2.4, 1.5), (0, y, 12.4), DARK)
        block((2.4, .3, .3), (0, y, 11.62), ARCANE)
    both(block((2.3, 3.9, 1.3), (3.4, 0, 12.4), DARK))
    all_four(shard(1.4, 2.4, (3.8, 3.4, 13.1), STONE, lean=(.3, .3)))
    cylinder(3.3, .34, (0, 0, 16.8), DARK, sides=8)
    cylinder(3.1, .5, (0, 0, 17.2), ARCANE, sides=8)
    ring(8, 3.1, 16.9, 12, lambda i, at, turn: shard(1.5, 5 if i % 2 else 3.4, at, DARK if i % 2 else STONE, turn=turn))
    gem(1.9, 5.2, (0, 0, 20.6), ARCANE)
    both(block((1.6, 2.8, 2), (3.4, 0, 1.75), STONE))
    door(3.4, -4.1, .78, ARCANE)


def arcane_crucible():
    """A lake of light between four burning obelisks, under a hanging crystal."""
    pad(10, ARCANE)
    all_four(block((1.7, 1.7, 1.2), (4.1, 4.1, .62), STONE))
    all_four(block((1.3, 1.3, 8), (4.1, 4.1, 5.1), DARK))
    all_four(block((1, 1, 6.5), (4.1, 4.1, 12.3), DARK))
    all_four(block((.12, .5, 7), (3.44, 4.1, 5), ARCANE))
    all_four(shard(.6, 1.6, (4.55, 4.55, 9), STONE))
    all_four(shard(1.1, 3.2, (4.1, 4.1, 15.5), ARCANE, lean=(-.2, -.2)))
    for s in (-1, 1):
        block((7.6, .7, .9), (0, s * 4.1, 13.4), STONE)
        block((.7, 7.6, .9), (s * 4.1, 0, 13.4), STONE)
        beam((s * 3.8, 13.2), (s * 1.2, 11.6), .4, .4, STEEL)
    both(block((3.05, .4, .4), (2.5, 0, 12.4), STEEL, turn=(0, -31.6, 0)))
    cylinder(1.7, 1, (0, 0, 11.4), DARK)
    ring(6, .9, 11.8, 16, lambda i, at, turn: shard(.8, 1.8 if i % 2 else 1.3, at, STONE, turn=turn))
    shard(2.6, 5, (0, 0, 11), ARCANE, lean=(.1, .1), turn=DOWN)
    ring(4, 1.3, 11, 150, lambda i, at, turn: shard(.7, 1.9, at, STONE, turn=turn))


def floating_obelisk():
    """Decoration, 4 x 4 cells: a broken obelisk that hovers over its base."""
    block((3.8, 3.8, .4), (0, 0, .2), DARK)
    block((3, 3, .42), (0, 0, .59), STONE)
    block((2, 2, .1), (0, 0, .84), ARCANE)
    block((1.3, 1.3, 5.5), (0, 0, 5.2), DARK, turn=(0, 0, 45))
    shard(1.7, 1.9, (0, 0, 7.9), DARK, lean=(.3, 0), turn=(0, 0, 45))
    shard(1.7, 1.2, (0, 0, 2.5), DARK, lean=(.1, 0), turn=(180, 0, 45))
    for z in (4, 6.6):
        block((1.42, 1.42, .24), (0, 0, z), ARCANE, turn=(0, 0, 45))
    for x, y, z in ((1.25, 1.2, 2.9), (-1.3, 1.1, 2.3), (1.2, -1.3, 2.2), (-1.2, -1.2, 3.1)):
        gem(.5, 1.3, (x, y, z), STONE, turn=(10 * x, 8 * y, 0))


ITEMS = [glacier_conveyor, rime_mine, permafrost_mine, chill_press, frost_rollers, cooling_tunnel, icebound_arch, quench_basin, ice_cluster,
         verdant_conveyor, bloom_mine, rootcore_mine, pulse_coil, resonance_gate, sap_condenser, overgrowth_press, verdant_reactor, glowwood,
         arcane_conveyor, rune_mine, rift_mine, glyph_gate, astral_arch, starfall_spire, runic_crown, arcane_crucible, floating_obelisk]
MINES = [rime_mine, permafrost_mine, bloom_mine, rootcore_mine, rune_mine, rift_mine]
