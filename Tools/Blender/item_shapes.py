"""The shape of every item, shared by its world model and its icon. Front = -Y.
Tier 1 is here, the higher tiers are in tier_shapes.py. Add a function for a new item and list it in ITEMS.
Mines go in MINES too: they must be symmetrical. The parts come from shape_parts.py.
Belts are 2 m wide with their surface at 0.21 m, which Assets/Scripts/World/OreFlow.cs relies on."""
from forge_style import block
from shape_parts import (DARK, STEEL, BRASS, STONE, GLOW, DOWN, wedge, corner, cylinder, shard, both, all_four, hip,
                         belt, side_walls, chevron)
import tier_shapes


def ember_conveyor():
    belt()
    chevron(-.05)


def quick_conveyor():
    belt(1.6)
    side_walls()
    for y in (-.6, 0, .6):
        chevron(y, .85)


def ore_mine():
    """Stepped plinth with a glowing ore seam, a buttressed tower, and a braced arm that carries a blunt head.
    The arm reaches 1 m past the front edge, so the nozzle is over the middle of a belt placed there."""
    # Plinth
    block((2, 2, .2), (0, 0, .1), DARK)
    block((1.7, 1.7, .16), (0, 0, .27), STONE)
    block((1.6, 1.6, .06), (0, 0, .37), GLOW)
    block((1.74, 1.74, .12), (0, 0, .45), DARK)
    # Tower
    block((1, .95, .95), (0, .22, .97), STONE)
    both(wedge((.3, .7, .75), (.64, .22, .88), DARK, high="-x"))
    both(block((.12, .06, .42), (.34, -.27, .84), GLOW))
    # Arm, brace and head
    block((1.04, 1, .4), (0, .2, 1.62), DARK)
    hip((.9, .86), (0, .2, 1.82), .15, (.2, .2), DARK)
    block((.6, 1.6, .36), (0, -.75, 1.66), STONE, turn=(-7, 0, 0))
    block((.34, .95, .16), (0, -.62, 1.26), STEEL, turn=(-42, 0, 0))
    block((.84, .9, .3), (0, -1.93, 1.68), DARK)
    block((.84, .4, .2), (0, -1.68, 1.93), DARK)
    wedge((.84, .5, .2), (0, -2.13, 1.93), DARK)
    both(block((.1, .6, .16), (.44, -1.92, 1.66), STEEL))
    block((.56, .56, .12), (0, -2, 1.5), BRASS)
    block((.4, .4, .1), (0, -2, 1.41), GLOW)
    # Ore on the deck, on both sides of the arm
    both(block((.34, .32, .3), (.58, -.58, .62), STONE, turn=(15, 10, 20)))
    both(shard(.17, .42, (.33, -.62, .48), GLOW, lean=(.05, -.05)))


def small_furnace():
    """A flat glowing pad with a dark rim, a grate and a corner wedge on each corner."""
    block((1.94, 1.94, .15), (0, 0, .075), DARK)
    block((1.64, 1.64, .04), (0, 0, .16), GLOW)
    for s in (-1, 1):
        block((2, .2, .22), (0, s * .9, .11), DARK)
        block((.2, 1.6, .22), (s * .9, 0, .11), DARK)
        block((.09, 1.6, .05), (s * .3, 0, .185), DARK)
        block((1.6, .09, .05), (0, s * .3, .18), DARK)
    all_four(corner((.4, .4, .13), (.78, .78, .285), STEEL))


def spark_arch():
    """A belt between two buttressed pillars, with jagged sparks under the lintel: 4 x 2 cells."""
    belt()
    chevron(-.72, .7)
    both(block((.98, 1.6, .3), (1.5, 0, .15), DARK))
    both(block((.7, 1, 1.26), (1.5, 0, .92), DARK))
    all_four(wedge((.5, .26, .8), (1.5, .62, .69), STONE, high="-y"))
    both(block((.1, .5, 1), (1.14, 0, .85), STEEL))
    both(block((.08, .2, .8), (1.11, 0, .85), GLOW))
    block((3.3, .9, .36), (0, 0, 1.72), DARK)
    both(wedge((1.15, .84, .12), (1.05, 0, 1.95), DARK, high="-x"))
    block((.9, .98, .16), (0, 0, 1.72), BRASS)
    block((1.7, .2, .1), (0, 0, 1.52), GLOW)
    for x, long in ((-.6, .2), (-.15, .3), (.25, .18), (.62, .26)):
        shard(.16, long, (x, 0, 1.48), GLOW, lean=(.05, 0), turn=DOWN)


def ore():
    """A jagged lump of ore, 0.4 m across and centred on its origin. Not an item, so it is not in ITEMS."""
    block((.3, .26, .26), (0, 0, 0), STONE)
    block((.26, .3, .22), (0, 0, 0), STONE, turn=(25, 20, 40))
    block((.36, .1, .1), (0, 0, 0), GLOW, turn=(15, 25, 20))
    block((.1, .36, .1), (0, 0, 0), GLOW, turn=(20, -15, 25))


def cinder_mine():
    """Lower and wider than the Ore Mine: a squat kiln with a barred mouth between two burning chimneys."""
    block((2, 2, .24), (0, 0, .12), DARK)
    block((1.7, 1.7, .06), (0, 0, .27), GLOW)
    block((1.84, 1.84, .14), (0, 0, .37), STONE)
    block((1, 1.1, .84), (0, .2, .84), DARK)
    block((.5, .08, .28), (0, -.35, .74), GLOW)
    both(block((.05, .08, .34), (.1, -.38, .74), DARK))
    # Chimneys with flames
    both(block((.34, .46, 1.36), (.7, .52, 1.1), STONE))
    both(block((.42, .54, .12), (.7, .52, 1.78), STEEL))
    both(shard(.2, .24, (.66, .44, 1.82), GLOW, lean=(.04, 0)), shard(.14, .16, (.76, .62, 1.82), GLOW))
    # Arm and head
    block((.7, 1.9, .32), (0, -.7, 1.42), DARK)
    both(block((.08, 1.3, .12), (.37, -.65, 1.4), STEEL))
    block((.86, .74, .3), (0, -1.95, 1.32), STONE)
    wedge((.86, .74, .2), (0, -1.95, 1.57), STONE)
    block((.52, .52, .1), (0, -2, 1.14), BRASS)
    block((.38, .38, .08), (0, -2, 1.07), GLOW)
    both(block((.28, .26, .24), (.62, -.6, .52), STONE, turn=(10, 15, 25)))
    both(shard(.13, .26, (.4, -.68, .42), GLOW, lean=(.04, -.03)))


def hammer_gate():
    """A belt under a banded steel hammer: 4 x 2 cells."""
    belt()
    chevron(-.72, .7)
    both(block((.98, 1.4, .34), (1.5, 0, .17), DARK))
    both(block((.44, .6, 1.4), (1.42, 0, .99), STONE))
    both(wedge((.32, .5, .9), (1.78, 0, .78), STEEL, high="-x"))
    both(cylinder(.1, .1, (1.42, -.32, 1.4), BRASS, sides=8, turn=(90, 0, 0)))
    block((3.3, .66, .26), (0, 0, 1.8), DARK)
    block((.3, .3, .44), (0, 0, 1.5), STEEL)
    block((1.3, .8, .34), (0, 0, 1.2), DARK)
    both(block((.16, .86, .4), (.42, 0, 1.2), STEEL))
    block((1.1, .6, .06), (0, 0, 1.01), GLOW)


def bellows_gate():
    """Two zigzag bellows that blow on the belt from both sides, under a low bar."""
    belt()
    chevron(-.72, .7)
    both(block((.98, 1.8, .3), (1.5, 0, .15), DARK))
    for s in (-1, 1):
        for i in range(3):
            low = .3 + i * .34
            hip((.84, 1.4), (s * 1.5, 0, low), .17, (.14, .14), STONE, down=True)
            hip((.84, 1.4), (s * 1.5, 0, low + .17), .17, (.14, .14), STONE)
            block((.9, 1.46, .05), (s * 1.5, 0, low + .17), GLOW if i == 1 else DARK)
    both(block((.78, 1.2, .14), (1.5, 0, 1.38), DARK))
    both(block((.24, .4, .2), (1.1, 0, .64), STEEL))
    block((3.1, .3, .18), (0, 0, 1.53), STEEL)
    both(block((.16, .4, .26), (1.5, 0, 1.53), BRASS))


def coil_tunnel():
    """Three square coils in a row around the belt, fed by two canisters."""
    belt()
    chevron(-.8, .6)
    both(block((.98, 1.96, .26), (1.5, 0, .13), DARK))
    for y in (-.64, 0, .64):
        both(block((.4, .4, 1.3), (1.32, y, .9), DARK))
        block((3.08, .44, .3), (0, y, 1.69), DARK)
        both(wedge((.3, .3, .3), (.98, y, 1.4), STEEL, high="+x", down=True))
        block((1.5, .16, .06), (0, y, 1.53), GLOW)
    both(block((.2, 1.8, .16), (1.32, 0, 1.2), STEEL))
    block((.5, 1.8, .12), (0, 0, 1.88), STEEL)
    both(cylinder(.15, .5, (1.74, 0, .5), BRASS))


def brick_furnace():
    """A glowing pad walled in by uneven bricks, with a burning brick chimney on each corner."""
    block((1.92, 1.92, .15), (0, 0, .075), DARK)
    block((1.66, 1.66, .04), (0, 0, .16), GLOW)
    for s in (-1, 1):
        block((.08, 1.6, .05), (s * .28, 0, .18), DARK)
        # The rim is low enough for ore to roll over.
        for i, (tall, out) in enumerate(((.21, 0), (.195, .015), (.21, .01), (.193, 0))):
            at = s * (-.42 + i * .28)
            block((.265, .19, tall), (at, s * (.9 - out), tall / 2), STONE)
            block((.19, .265, tall), (s * (.9 - out), -at, tall / 2), STONE)
    for k in range(4):
        width = .37 if k % 2 else .42
        all_four(block((width, width, .19), (.77, .77, .1 + k * .195), STONE))
    all_four(block((.3, .3, .8), (.77, .77, .41), DARK))
    all_four(block((.44, .44, .1), (.77, .77, .83), DARK))
    all_four(shard(.24, .3, (.75, .75, .86), GLOW, lean=(.04, .02)), shard(.13, .17, (.88, .85, .86), GLOW))


def forge_lamp():
    """A street lamp with a caged light: 1 x 1 cell."""
    block((.8, .8, .16), (0, 0, .08), DARK)
    hip((.44, .44), (0, 0, .16), .2, (.12, .12), STONE)
    block((.13, .13, 1.2), (0, 0, .92), STEEL)
    block((.4, .4, .07), (0, 0, 1.5), BRASS)
    block((.24, .24, .34), (0, 0, 1.7), GLOW)
    all_four(block((.05, .05, .36), (.14, .14, 1.7), DARK))
    hip((.52, .52), (0, 0, 1.86), .16, (.18, .18), DARK)


ITEMS = [ember_conveyor, quick_conveyor, ore_mine, small_furnace, spark_arch,
         cinder_mine, hammer_gate, bellows_gate, coil_tunnel, brick_furnace, forge_lamp] + tier_shapes.ITEMS
MINES = [ore_mine, cinder_mine] + tier_shapes.MINES
