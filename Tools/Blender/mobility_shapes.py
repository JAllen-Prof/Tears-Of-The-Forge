"""The shapes of the mobility items: gadgets that throw the player around, and infusers. Front = -Y.
They are made for the player's feet, so they stay small in every tier. Each step up is at most 0.2 m, and the player
stands on the parts that don't move. See Assets/Scripts/Player/PlayerMovement.cs for what they do."""
from forge_style import block
from shape_parts import DARK, STEEL, BRASS, STONE, GLOW, wedge, corner, cylinder, shard, gem, both, all_four, lip, moving

FROST, VERDANT, ARCANE = "M_Glow_Frost", "M_Glow_Verdant", "M_Glow_Arcane"


def launch_plate(glow):
    """A plate on a solid core, which jumps up when it throws the player."""
    block((1.04, 1.04, .2), (0, 0, .24), DARK)
    with moving("launch"):
        block((1.24, 1.24, .1), (0, 0, .31), STEEL)
        block((.84, .84, .05), (0, 0, .345), glow)
        block((.5, .5, .05), (0, 0, .36), DARK)


def spring_pad():
    block((2, 2, .14), (0, 0, .07), DARK)
    block((1.6, 1.6, .1), (0, 0, .16), STONE)
    launch_plate(GLOW)
    all_four(corner((.44, .44, .4), (.76, .76, .32), STEEL))
    for s in (-1, 1):
        block((.7, .12, .1), (0, s * .9, .17), BRASS)


def boost_strip():
    """A flat slab with ratchet teeth that rise toward the front, between two glowing rails."""
    block((2, 2, .16), (0, 0, .08), DARK)
    for i in range(4):
        wedge((1.3, .42, .07), (0, .72 - i * .46, .19), STEEL, high="-y")
    both(block((.12, 1.9, .1), (.76, 0, .18), GLOW))
    both(block((.16, 1.96, .16), (.91, 0, .16), DARK))
    lip(1.3, -1, GLOW)


def slingshot():
    """A launch plate between two long horns that lean the way it throws."""
    block((2, 2, .14), (0, 0, .07), DARK)
    block((1.5, 1.7, .1), (0, 0, .16), STONE)
    launch_plate(FROST)
    both(block((.34, 1.1, .5), (.8, .2, .33), DARK))
    both(shard((.26, .4), 1.9, (.8, .3, .5), STEEL, lean=(0, -1.1)))
    both(shard((.22, .3), .9, (.8, -.3, .3), FROST, lean=(0, -.5)))
    lip(1.3, -1, FROST)


def updraft_vent():
    """4 x 4 cells: a wide grate over a turning fan, between four thorns."""
    block((4, 4, .1), (0, 0, .05), DARK)
    block((3, 3, .04), (0, 0, .11), VERDANT)
    for s in (-1, 1):
        block((3.96, .5, .2), (0, s * 1.72, .12), STONE)
        block((.5, 2.96, .2), (s * 1.72, 0, .125), STONE)
    for i in range(7):
        block((3.02, .1, .1), (0, -1.2 + i * .4, .25), DARK)
    both(block((.12, 3.02, .1), (.7, 0, .235), STEEL))
    cylinder(.4, .24, (0, 0, .2), STEEL, sides=8)
    with moving("spin"):
        for turn in (0, 60, 120):
            block((2.7, .3, .04), (0, 0, .165 + turn / 6000), STEEL, turn=(0, 0, turn))
    all_four(block((.74, .74, .5), (1.62, 1.62, .3), DARK))
    all_four(shard(.46, 2.3, (1.62, 1.62, .5), STONE, lean=(.2, .2)))
    all_four(shard(.2, .9, (1.3, 1.62, .4), VERDANT, lean=(-.08, .05)))


def blink_stone():
    """A round stone between four horns, with crystals that circle around it."""
    block((2, 2, .12), (0, 0, .06), DARK)
    cylinder(.94, .16, (0, 0, .17), STONE, sides=8)
    cylinder(.74, .05, (0, 0, .255), ARCANE, sides=8)
    cylinder(.6, .08, (0, 0, .26), DARK, sides=8)
    cylinder(.26, .05, (0, 0, .295), ARCANE, sides=8)
    all_four(shard((.24, .24), 1.2, (.84, .84, .1), STEEL, lean=(-.12, -.12)))
    with moving("spin"):
        for x, y, z in ((.72, .2, 2.5), (-.6, .5, 2.7), (-.2, -.74, 2.6)):
            gem(.22, .5, (x, y, z), ARCANE)
    with moving("float"):
        gem(.46, .95, (0, 0, 3.1), ARCANE)


# ---- Infusers

def pedestal(glow):
    """Two broad steps and a glowing top to stand on."""
    block((2, 2, .16), (0, 0, .08), DARK)
    block((1.6, 1.6, .06), (0, 0, .18), glow)
    block((1.66, 1.66, .12), (0, 0, .26), STONE)
    block((1.2, 1.2, .16), (0, 0, .39), DARK)
    block((.86, .86, .05), (0, 0, .47), glow)
    block((.5, .5, .05), (0, 0, .485), STEEL)


def stride(glow, tier):
    """Speed: swept fins on both sides, one more pair with every tier."""
    pedestal(glow)
    for i in range(tier):
        both(shard((.14, .44), .85 + .3 * i, (.72 + .1 * i, .1 + .3 * i, .28 - .05 * i), STEEL if i % 2 == 0 else DARK, lean=(.06, .75 + .1 * i)))
    if tier > 1:
        both(shard((.1, .22), .5, (.74, -.42, .28), glow, lean=(.03, .4)))
    if tier > 2:
        with moving("float"):
            both(gem(.2, .55, (.8, .1, 1.9), glow, turn=(60, 0, 0)))


def leap(glow, tier):
    """Jump: tall straight spires on the corners, higher with every tier."""
    pedestal(glow)
    all_four(block((.3, .3, .3), (.8, .8, .28), DARK))
    all_four(shard(.24, .8 + .45 * tier, (.8, .8, .4), STEEL))
    if tier > 1:
        both(shard(.17, .6, (.78, 0, .28), glow))
    if tier > 2:
        with moving("float"):
            gem(.36, .9, (0, 0, 3.2), glow)


def stride_ember():
    stride(GLOW, 1)


def stride_frost():
    stride(FROST, 2)


def stride_verdant():
    stride(VERDANT, 3)


def leap_ember():
    leap(GLOW, 1)


def leap_frost():
    leap(FROST, 2)


def leap_verdant():
    leap(VERDANT, 3)


def still_infuser():
    """Back to normal: the plain pedestal with a low rail around it."""
    pedestal(GLOW)
    all_four(block((.2, .2, .5), (.86, .86, .4), STEEL))
    both(block((.08, 1.5, .08), (.86, 0, .56), BRASS))
    block((1.5, .08, .08), (0, .86, .56), BRASS)


ITEMS = [spring_pad, boost_strip, slingshot, updraft_vent, blink_stone, still_infuser,
         stride_ember, stride_frost, stride_verdant, leap_ember, leap_frost, leap_verdant]
