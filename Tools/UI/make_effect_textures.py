"""Makes the small textures of the belts, the smoke and the main menu. Run: py Tools/UI/make_effect_textures.py (needs numpy and Pillow)"""
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2] / "Assets"


def save(path, rgba):
    Image.fromarray((np.clip(rgba, 0, 1) * 255).round().astype(np.uint8)).save(ROOT / path)


def belt_tread(n=256):
    """One metre of belt: two treads with dark gaps. The second is slightly darker, so the eye can follow it."""
    v = (np.arange(n) + .5) / n
    gap = np.minimum.reduce([v % .5, .5 - v % .5]) < .022
    edge = (v % .5 > .022) & (v % .5 < .05)
    shade = np.where(v < .5, 1, .86) + .16 * edge
    shade = np.where(gap, .22, shade) / 1.16
    image = np.repeat(shade[::-1, None], 32, 1)
    save("Art/Textures/T_BeltTread.png", np.stack([image] * 3 + [np.ones_like(image)], -1))


def puff(n=128):
    """A flat, eight-sided puff in the style of the models."""
    y, x = (np.mgrid[:n, :n] + .5) / n * 2 - 1
    sides = [x * np.cos(a) + y * np.sin(a) for a in np.arange(8) * np.pi / 4 + .2]
    out = np.max(sides, 0)
    facet = np.argmax(sides, 0)
    light = np.array([.80, .74, .78, .86, .95, 1, .96, .88])[facet]
    light = np.where(out < .45, .92, light)
    alpha = np.clip((.92 - out) / .25, 0, 1)
    save("Art/Textures/T_Puff.png", np.dstack([light, light, light, alpha]))


def menu_shade(w=512):
    """Darkens the left side of the menu, so the text is readable in front of the forge."""
    x = np.linspace(0, 1, w)
    alpha = .82 * np.clip(1 - x, 0, 1) ** 1.6
    row = np.stack([np.full(w, .035), np.full(w, .035), np.full(w, .06), alpha], -1)
    save("UI/MenuShade.png", np.repeat(row[None], 4, 0))


belt_tread()
puff()
menu_shade()
