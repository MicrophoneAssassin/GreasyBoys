"""MS Paint-style potion art for the mod's potions.

    python -I tools/make_potions.py

Writes images/potions/<name>.png (256x256) and a white silhouette in images/potions/outline/<name>.png.
Add a (name, shape, liquid color, label color) row to POTIONS for a new potion.
"""
import random
from pathlib import Path

from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parent.parent / "GreasyBoys" / "images" / "potions"
POTIONS = [
    ("rage_juice", "flask", (220, 40, 30), (255, 200, 0)),
    ("pain_pills", "pills", (240, 240, 240), (200, 30, 30)),
    ("rum_and_coke", "cup", (110, 55, 20), (230, 230, 255)),
    ("black_coffee", "cup", (40, 25, 15), (255, 255, 255)),
    ("cat_treats", "pills", (240, 150, 40), (90, 170, 230)),
    ("motor_oil", "can", (60, 60, 60), (240, 200, 0)),
    ("throat_spray", "flask", (150, 70, 190), (255, 255, 255)),
    ("crowd_pleaser", "can", (60, 120, 220), (255, 80, 160)),
]
BLACK = (0, 0, 0, 255)


def wob(pts, r):
    return [(x + r.uniform(-2, 2), y + r.uniform(-2, 2)) for x, y in pts]


def draw(name, shape, liquid, label):
    r = random.Random(name)
    im = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    if shape == "flask":
        d.polygon(wob([(54, 14), (74, 14), (74, 44), (104, 100), (98, 114), (30, 114), (24, 100), (54, 44)], r),
                  fill=(220, 240, 255, 255), outline=BLACK, width=3)
        d.polygon(wob([(40, 74), (88, 74), (102, 100), (96, 110), (32, 110), (26, 100)], r), fill=liquid + (255,))
        d.rectangle([50, 6, 78, 16], fill=(150, 100, 60, 255), outline=BLACK, width=2)
        d.ellipse([52, 84, 76, 100], fill=label + (255,), outline=BLACK, width=2)
    elif shape == "pills":
        d.rectangle([36, 30, 92, 114], fill=liquid + (255,), outline=BLACK, width=3)
        d.rectangle([32, 14, 96, 32], fill=(255, 255, 255, 255), outline=BLACK, width=3)
        d.rectangle([40, 56, 88, 90], fill=label + (255,), outline=BLACK, width=2)
        d.line([(46, 66), (82, 66)], fill=BLACK, width=2); d.line([(46, 78), (74, 78)], fill=BLACK, width=2)
    elif shape == "cup":
        d.polygon(wob([(30, 30), (98, 30), (88, 116), (40, 116)], r), fill=(235, 245, 255, 255), outline=BLACK, width=3)
        d.polygon(wob([(34, 50), (94, 50), (88, 112), (40, 112)], r), fill=liquid + (255,))
        d.rectangle([48, 40, 60, 52], fill=label + (255,), outline=BLACK, width=1)
        d.rectangle([66, 44, 78, 56], fill=label + (255,), outline=BLACK, width=1)
        d.line([(76, 8), (64, 60)], fill=(255, 80, 80, 255), width=4)
    else:  # can
        d.rectangle([34, 22, 94, 116], fill=liquid + (255,), outline=BLACK, width=3)
        d.ellipse([34, 14, 94, 30], fill=(200, 200, 200, 255), outline=BLACK, width=3)
        d.rectangle([34, 54, 94, 84], fill=label + (255,), outline=BLACK, width=2)
        d.polygon([(56, 60), (72, 60), (64, 78)], fill=BLACK)
    big = im.resize((256, 256), Image.NEAREST)
    big.save(OUT / f"{name}.png")
    a = big.split()[3].point(lambda v: 255 if v > 0 else 0)
    sil = Image.new("RGBA", big.size, (255, 255, 255, 0)); sil.putalpha(a)
    white = Image.new("RGBA", big.size, (255, 255, 255, 255)); white.putalpha(a)
    white.save(OUT / "outline" / f"{name}.png")


if __name__ == "__main__":
    for row in POTIONS:
        draw(*row)
    print(f"wrote {len(POTIONS)} potions")
