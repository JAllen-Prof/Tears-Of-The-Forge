"""The shape of every item, shared by its world model and its icon. Front = -Y.
Tier 1 is here, the higher tiers are in tier_shapes.py and the mobility items in mobility_shapes.py. Add a function for a new item and list it in ITEMS.
Mines go in MINES too: they must be symmetrical. Upgraders go in UPGRADERS too: they must have an upgrade_beam. The parts come from shape_parts.py.
Belts are 2 m wide with their surface at 0.21 m, which Assets/Scripts/World/OreFlow.cs relies on."""
from forge_style import block
from shape_parts import (DARK, STEEL, BRASS, STONE, GLOW, DOWN, wedge, corner, cylinder, shard, both, all_four, walls, hip, stud_cube, moving,
                         belt, side_walls, upgrade_beam, sell_pad)
import mobility_shapes
import tier_shapes


def ember_conveyor():
    belt()


def quick_conveyor():
    belt(1.6)
    side_walls()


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
    with moving("kick"):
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
    """Only the pad: a glowing bed in a dark tray, with a steel claw on each corner."""
    sell_pad(GLOW)
    all_four(block((.42, .42, .3), (.78, .78, .15), DARK))
    all_four(corner((.36, .36, .26), (.78, .78, .42), STEEL))


def spark_arch():
    """A belt between two buttressed pillars, with jagged sparks under the lintel: 4 x 2 cells."""
    belt()
    upgrade_beam(1)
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
    """The one ore that every mine drops: a solid 0.4 m cube with four flat studs on each side. The game swaps
    the two materials (OreLook.cs). Its origin is .17 above its base, the OreRadius in OreFlow.cs. Not an item."""
    stud_cube(.4, .07, .07, .17, STONE, GLOW)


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
    with moving("kick"):
        block((.86, .74, .3), (0, -1.95, 1.32), STONE)
        wedge((.86, .74, .2), (0, -1.95, 1.57), STONE)
        block((.52, .52, .1), (0, -2, 1.14), BRASS)
        block((.38, .38, .08), (0, -2, 1.07), GLOW)
    both(block((.28, .26, .24), (.62, -.6, .52), STONE, turn=(10, 15, 25)))
    both(shard(.13, .26, (.4, -.68, .42), GLOW, lean=(.04, -.03)))


def hammer_gate():
    """A belt under a banded steel hammer: 4 x 2 cells."""
    belt()
    upgrade_beam(1)
    both(block((.98, 1.4, .34), (1.5, 0, .17), DARK))
    both(block((.44, .6, 1.4), (1.42, 0, .99), STONE))
    both(wedge((.32, .5, .9), (1.78, 0, .78), STEEL, high="-x"))
    both(cylinder(.1, .1, (1.42, -.32, 1.4), BRASS, sides=8, turn=(90, 0, 0)))
    block((3.3, .66, .26), (0, 0, 1.8), DARK)
    with moving("press"):
        block((.3, .3, .44), (0, 0, 1.5), STEEL)
        block((1.3, .8, .34), (0, 0, 1.2), DARK)
        both(block((.16, .86, .4), (.42, 0, 1.2), STEEL))
        block((1.1, .6, .06), (0, 0, 1.01), GLOW)


def bellows_gate():
    """Two zigzag bellows that blow on the belt from both sides, under a low bar."""
    belt()
    upgrade_beam(1)
    both(block((.98, 1.8, .3), (1.5, 0, .15), DARK))
    for s in (-1, 1):
        with moving("pump_" + ("a" if s < 0 else "b")):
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
    upgrade_beam(1, y=-.32)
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
    """The pad between four stacked brick chimneys, joined by low brick arches over the ways in."""
    sell_pad(GLOW, STONE)
    for k in range(5):
        width = .38 if k % 2 else .43
        all_four(block((width, width, .23), (.775, .775, .125 + k * .235), STONE))
    all_four(block((.32, .32, 1.1), (.775, .775, .6), DARK))
    all_four(block((.47, .47, .12), (.76, .76, 1.25), STEEL))
    all_four(shard(.25, .42, (.75, .75, 1.29), GLOW, lean=(.04, .02)), shard(.14, .22, (.87, .86, 1.29), GLOW))
    for s in (-1, 1):
        for k in range(3):
            block((.36, .24, .2), (-.38 + k * .38, s * .78, 1.03 + (.05 if k == 1 else 0)), STONE)
            block((.24, .36, .2), (s * .78, -.38 + k * .38, 1.03 + (.05 if k == 1 else 0)), STONE)


def rivet_gate():
    """Two stubby piston towers that drive glowing rivets down beside the beam."""
    belt()
    upgrade_beam(1)
    both(block((.98, 1.7, .32), (1.5, 0, .16), DARK))
    both(block((.7, .8, 1), (1.52, 0, .8), STONE))
    both(block((.76, .86, .12), (1.52, 0, 1.1), STEEL))
    both(cylinder(.26, .5, (1.52, 0, 1.52), DARK, sides=8))
    both(cylinder(.32, .12, (1.52, 0, 1.8), BRASS, sides=8))
    both(block((.12, .1, .5), (1.52, -.38, .74), GLOW))
    both(wedge((.6, .4, .5), (1.52, .56, .56), DARK, high="-y"))
    block((2.6, .3, .2), (0, 0, 1.4), DARK)
    with moving("press"):
        for x in (-.45, 0, .45):
            block((.2, .36, .26), (x, 0, 1.38), STEEL)
            block((.12, .2, .1), (x, 0, 1.21), GLOW)


def switch_belt():
    """A walled belt with a lever box on each side: it can run both ways."""
    belt(1.6)
    side_walls()
    walls(block((.21, .5, .3), (.885, 0, .43), STEEL), block((.1, .14, .22), (.885, 0, .66), BRASS, turn=(24, 0, 0)))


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
         cinder_mine, hammer_gate, bellows_gate, coil_tunnel, brick_furnace, forge_lamp,
         rivet_gate, switch_belt] + tier_shapes.ITEMS + mobility_shapes.ITEMS
MINES = [ore_mine, cinder_mine] + tier_shapes.MINES
UPGRADERS = [spark_arch, hammer_gate, bellows_gate, coil_tunnel, rivet_gate] + tier_shapes.UPGRADERS
