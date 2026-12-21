"""Draws the ball icons and scales the approved slingshot pictures to the game's 160 px. Needs Pillow; run by hand,
the results are committed: python3 art/Kada/Integration/ItemIcons/icons.py"""
import math
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
SIZE, FINE = 160, 4


def norm(v):
    n = math.sqrt(sum(c * c for c in v))
    return tuple(c / n for c in v)


def balls(name, base, light, gloss, power, rough):
    n = SIZE * FINE
    img = Image.new("RGBA", (n, n))
    px = img.load()
    key, rim = norm((-.45, .62, .65)), norm((.8, -.15, .35))
    half = norm((key[0], key[1], key[2] + 1))
    # Back to front: two behind, one in front.
    for cx, cy, r in ((.31, .40, .215), (.69, .40, .215), (.5, .655, .235)):
        for y in range(int((cy - r) * n), int((cy + r) * n) + 1):
            for x in range(int((cx - r) * n), int((cx + r) * n) + 1):
                u, v = (x / n - cx) / r, -(y / n - cy) / r
                d = u * u + v * v
                if d > 1:
                    continue
                w = math.sqrt(1 - d)
                diffuse = max(0, u * key[0] + v * key[1] + w * key[2])
                spec = max(0, u * half[0] + v * half[1] + w * half[2]) ** power * gloss
                edge = max(0, u * rim[0] + v * rim[1] + w * rim[2]) ** 6 * .35 * gloss
                horizon = .5 + .5 * math.tanh(7 * (v + .12)) if gloss > .8 else .6   # polished steel mirrors a skyline
                pit = 1 - rough * (.5 + .5 * math.sin(23 * u + 9 * math.sin(17 * v)) * math.cos(19 * v + 7 * u))
                k = (.22 + .78 * diffuse) * (.55 + .45 * horizon) * pit
                px[x, y] = tuple(min(255, int(255 * (b * k + l * (spec + edge)))) for b, l in zip(base, light)) + (255,)
    img.resize((SIZE, SIZE), Image.LANCZOS).save(HERE / f"{name}-160.png", optimize=True)


if __name__ == "__main__":
    balls("hbAmmoIronBall", (.36, .33, .32), (1, .93, .86), .45, 14, .3)
    balls("hbAmmoSteelBall", (.80, .84, .92), (1, 1, 1), 1, 60, 0)
    for tier in ("Hunter", "Tactical"):
        Image.open(HERE.parents[1] / f"Tiers/{tier}/hbKada.png").resize((SIZE, SIZE), Image.LANCZOS).save(HERE / f"hbKada{tier}-160.png", optimize=True)
