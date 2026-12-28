"""The player: a small forge automaton. Separate limbs, pivots at joints, front = -Y."""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from forge_style import reset, block, join, export

DARK, STEEL, BRASS, GLOW = "M_DarkPlate", "M_Steel", "M_Brass", "M_Glow_Ember"
reset()

join("Torso", [
    block((.46, .32, .20), (0, 0, .78), DARK, top=(1.05, 1.05)),
    block((.52, .37, .06), (0, 0, .90), BRASS),
    block((.50, .36, .46), (0, 0, 1.15), STEEL, top=(1.3, 1.12)),
    block((.30, .06, .28), (0, -.19, 1.17), DARK),       # furnace door
    block((.18, .05, .14), (0, -.215, 1.17), GLOW),     # furnace mouth
    block((.36, .16, .34), (0, .25, 1.18), DARK),        # boiler pack
    block((.10, .10, .34), (.10, .27, 1.46), DARK),      # chimney
    block((.14, .14, .05), (.10, .27, 1.63), BRASS),
])
join("Head", [
    block((.20, .20, .08), (0, 0, 1.41), DARK),
    block((.36, .34, .32), (0, 0, 1.59), STEEL, top=(.85, .85)),
    block((.30, .05, .09), (0, -.165, 1.58), DARK),
    block((.24, .04, .045), (0, -.18, 1.58), GLOW),      # visor
    block((.07, .34, .07), (0, 0, 1.765), BRASS),        # crest
], origin=(0, 0, 1.40))
for name, s in (("ArmL", 1), ("ArmR", -1)):
    join(name, [
        block((.24, .30, .20), (s * .44, 0, 1.33), DARK, top=(.75, .8)),
        block((.13, .15, .24), (s * .44, 0, 1.12), STEEL),
        block((.20, .22, .26), (s * .44, 0, .89), DARK, top=(.85, .85)),
        block((.17, .19, .13), (s * .44, 0, .71), STEEL),
    ], origin=(s * .44, 0, 1.30))
for name, s in (("LegL", 1), ("LegR", -1)):
    join(name, [
        block((.17, .19, .30), (s * .14, 0, .60), STEEL),
        block((.23, .25, .32), (s * .14, 0, .32), DARK, top=(.82, .82)),
        block((.25, .38, .17), (s * .14, -.05, .085), DARK, top=(.9, .75), shift=(0, .03)),
    ], origin=(s * .14, 0, .74))
export("Player.fbx")
