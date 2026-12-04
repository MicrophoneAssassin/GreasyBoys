"""Placeholder combat art for a monster, in the MS Paint card-art style.

Usage: python -I tools/make_monster_placeholder.py cyrus
Writes GreasyBoys/images/monsters/<key>.png (transparent, facing left). Replace it with a cutout
of real art when there is some (tools/cutout_character.py, then copy into images/monsters/).
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
import mspaint_art as m  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
SIZE = (360, 460)


def cyrus(c):
    """Generic scrawny tough guy: dark tank top, jeans, one fist up, facing left."""
    x, s = 180, 5.2
    y = 440
    # legs (jeans)
    c.poly([(x - 34, y - 190), (x - 6, y - 190), (x - 14, y), (x - 44, y)], fill=m.NAVY)
    c.poly([(x + 6, y - 190), (x + 34, y - 190), (x + 44, y), (x + 14, y)], fill=m.NAVY)
    c.blob(x - 36, y - 4, 22, 9, fill=m.BROWN)
    c.blob(x + 30, y - 4, 22, 9, fill=m.BROWN)
    # arms: back arm hanging, front arm raised with a fist (toward the left)
    c.line([(x + 40, y - 330), (x + 62, y - 250), (x + 58, y - 190)], m.PINK, 14)
    c.line([(x - 40, y - 330), (x - 92, y - 300), (x - 118, y - 350)], m.PINK, 14)
    m.fist(c, x - 120, y - 362, 2.0)
    # torso: tank top
    c.poly([(x - 46, y - 345), (x + 46, y - 345), (x + 38, y - 185), (x - 38, y - 185)], fill=(40, 40, 40))
    c.line([(x - 40, y - 186), (x + 40, y - 186)], (120, 90, 30), 6)  # belt
    # head
    c.blob(x, y - 385, 34, 38, fill=m.PINK)
    c.poly([(x - 34, y - 400), (x + 30, y - 412), (x + 26, y - 428), (x - 30, y - 424)], fill=m.BLACK)
    # smug face looking left
    c.line([(x - 24, y - 398), (x - 10, y - 394)], m.BLACK, 3)
    c.line([(x + 2, y - 396), (x + 14, y - 398)], m.BLACK, 3)
    c.blob(x - 17, y - 388, 3, fill=m.BLACK)
    c.blob(x + 6, y - 388, 3, fill=m.BLACK)
    c.line([(x - 22, y - 364), (x - 4, y - 368), (x + 6, y - 362)], m.BLACK, 3)
    c.blob(x - 8, y - 354, 9, 6, fill=m.BLACK, outline=m.BLACK, w=1)  # chin scruff


RECIPES = {"cyrus": cyrus}


def main(key):
    m.W, m.H = SIZE
    c = m.Canvas(seed=key)
    RECIPES[key](c)
    img = c.img.convert("RGBA")
    px = img.load()
    for yy in range(img.height):
        for xx in range(img.width):
            r, g, b, _ = px[xx, yy]
            if r > 245 and g > 245 and b > 245:
                px[xx, yy] = (255, 255, 255, 0)
    out = ROOT / "GreasyBoys" / "images" / "monsters" / f"{key}.png"
    out.parent.mkdir(parents=True, exist_ok=True)
    img.save(out)
    print(f"wrote {out}")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "cyrus")
