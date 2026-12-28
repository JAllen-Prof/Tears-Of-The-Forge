"""Makes the tier designs for the item UI. Every tier has one colour and one layer of detail more than the last.
Run: py Tools/UI/make_tier_textures.py

Fill_<Tier>.png: banners, tags and picture frames. Arcane and Crimson repeat sideways without a seam, because they flow.
Back_<Tier>.png: the dark backdrop behind an item's picture.
Ember is a flat colour, so it has no textures. The colours are listed in Docs/STYLE_GUIDE.md.
"""
from pathlib import Path

import numpy as np
from PIL import Image

OUT = Path(__file__).resolve().parents[2] / "Assets/UI/Tiers"
W, H = 512, 128
BACK = 256

FILL = {
    "Frost": ["#4FD8FF", "#4F9CFF"],
    "Verdant": ["#3DFF6E", "#C2FF4A", "#2EE6B0"],
    "Arcane": ["#B44CFF", "#FF6AD5", "#8A84FF", "#5CC8FF"],
    "Crimson": ["#FF2A3C", "#FF7A1F", "#FFD04A", "#FF6A5A", "#FF3D8B"],
}
BACKDROP = {  # From the centre outwards.
    "Frost": ["#24566E", "#101C2A"],
    "Verdant": ["#2A8052", "#17444A", "#0E1A20"],
    "Arcane": ["#7A3CB8", "#4A2A86", "#26245A", "#120F26"],
    "Crimson": ["#C2452A", "#8E2030", "#561838", "#2C1026", "#160A14"],
}


def rgb(code):
    return np.array([int(code[i:i + 2], 16) for i in (1, 3, 5)], float) / 255


def gradient(codes, t, loop=False):
    stops = np.array([rgb(c) for c in codes + codes[:1] * loop])
    t = (t % 1 if loop else np.clip(t, 0, 1)) * (len(stops) - 1)
    i = np.minimum(t.astype(int), len(stops) - 2)
    f = (t - i)[..., None]
    f = f * f * (3 - 2 * f)
    return stops[i] * (1 - f) + stops[i + 1] * f


def cells(width, height, count, seed):
    """Distance to the two nearest of some random points, and which is nearest. Repeats sideways."""
    rng = np.random.default_rng(seed)
    points = rng.random((count, 2)) * [width, height]
    y, x = np.mgrid[:height, :width]
    dx = np.abs(x[..., None] - points[:, 0])
    distance = np.hypot(np.minimum(dx, width - dx), y[..., None] - points[:, 1])
    order = np.sort(distance, axis=-1)
    return order[..., 0], order[..., 1], np.argmin(distance, axis=-1), rng.random(count)


def facets(image, count, strength, seed):
    _, _, nearest, shade = cells(image.shape[1], image.shape[0], count, seed)
    return image * (1 + strength * (shade[nearest] * 2 - 1))[..., None]


def veins(image, count, width, color, strength, seed):
    first, second, _, _ = cells(image.shape[1], image.shape[0], count, seed)
    glow = np.exp(-(second - first) / width)[..., None] * strength
    return image * (1 - glow) + rgb(color) * glow


def sparks(image, count, size, color, seed):
    first, _, nearest, shade = cells(image.shape[1], image.shape[0], count, seed)
    glow = (np.exp(-(first / (size * (0.5 + shade[nearest]))) ** 2))[..., None]
    return image * (1 - glow) + rgb(color) * glow


def save(name, image):
    # A little noise hides the steps in dark gradients.
    noise = np.random.default_rng(1).random(image.shape[:2] + (1,)) - 0.5
    Image.fromarray(np.clip(image * 255 + noise, 0, 255).round().astype(np.uint8)).save(OUT / f"{name}.png")


def make_fills():
    y, x = np.mgrid[:H, :W] / np.array([H, W]).reshape(2, 1, 1)
    sheen = 0.22 * np.clip(1 - y / 0.5, 0, 1)[..., None]
    save("Fill_Frost", gradient(FILL["Frost"], x))

    image = gradient(FILL["Verdant"], x)
    save("Fill_Verdant", image + (1 - image) * sheen)

    image = facets(gradient(FILL["Arcane"], x, loop=True), 46, 0.13, 4)
    save("Fill_Arcane", image + (1 - image) * sheen)

    image = facets(gradient(FILL["Crimson"], x, loop=True), 40, 0.10, 7)
    image = veins(image, 40, 2.2, "#FFF0B0", 0.75, 7)
    save("Fill_Crimson", image + (1 - image) * sheen)


def make_backs():
    y, x = (np.mgrid[:BACK, :BACK] + 0.5) / BACK * 2 - 1
    away = np.hypot(x, y + 0.1) / 1.35
    angle = np.arctan2(y + 0.1, x)
    save("Back_Frost", gradient(BACKDROP["Frost"], (y + 1) / 2))
    save("Back_Verdant", gradient(BACKDROP["Verdant"], away))

    rays = 1 + 0.16 * np.cos(angle * 12)[..., None] * np.clip(away * 2, 0, 1)[..., None]
    image = gradient(BACKDROP["Arcane"], away) * rays
    save("Back_Arcane", facets(image, 60, 0.16, 3))

    rays = 1 + 0.2 * np.cos(angle * 16)[..., None] * np.clip(away * 2, 0, 1)[..., None]
    image = facets(gradient(BACKDROP["Crimson"], away) * rays, 34, 0.12, 9)
    image = veins(image, 34, 2.0, "#FF8A2A", 0.55, 9)
    save("Back_Crimson", sparks(image, 26, 2.4, "#FFE08A", 12))


OUT.mkdir(parents=True, exist_ok=True)
make_fills()
make_backs()
