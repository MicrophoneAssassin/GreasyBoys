"""Cut a character illustration out of a plain white background and size it for combat.

Usage: python tools/cutout_character.py art_source/tidecaller.webp tidecaller [--height 460] [--monster]

--monster: the art is an enemy; mirror it to face left and write images/monsters/<key>.png.

Writes GreasyBoys/images/characters/<key>.png (transparent, cropped, facing as drawn).
Background removal: flood-fills near-white, low-saturation pixels connected to the image
border, so white details enclosed by outlines (sea foam, highlights) are kept.
"""
import os
import sys
from collections import deque

from PIL import Image, ImageFilter

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")


def is_bg(p):
    r, g, b = p[:3]
    return min(r, g, b) >= 236 and max(r, g, b) - min(r, g, b) <= 14


def cutout(src_path):
    im = Image.open(src_path).convert("RGBA")
    w, h = im.size
    px = im.load()
    bg = bytearray(w * h)
    q = deque()
    for x in range(w):
        q.append((x, 0)); q.append((x, h - 1))
    for y in range(h):
        q.append((0, y)); q.append((w - 1, y))
    while q:
        x, y = q.popleft()
        i = y * w + x
        if bg[i] or not is_bg(px[x, y]):
            continue
        bg[i] = 1
        if x > 0: q.append((x - 1, y))
        if x < w - 1: q.append((x + 1, y))
        if y > 0: q.append((x, y - 1))
        if y < h - 1: q.append((x, y + 1))

    # Second pass: enclosed pockets of pure background white (gaps between staff and cloak,
    # holes in the cloak) that the border flood fill can't reach. Foam is tinted, so a strict
    # whiteness test plus a minimum area keeps it.
    def strict(p):
        r, g, b = p[:3]
        return min(r, g, b) >= 249 and max(r, g, b) - min(r, g, b) <= 6

    seen = bytearray(w * h)
    for sy in range(h):
        for sx in range(w):
            i0 = sy * w + sx
            if bg[i0] or seen[i0] or not strict(px[sx, sy]):
                continue
            region, q2 = [], deque([(sx, sy)])
            seen[i0] = 1
            while q2:
                x, y = q2.popleft()
                region.append(y * w + x)
                for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                    if 0 <= nx < w and 0 <= ny < h:
                        j = ny * w + nx
                        if not seen[j] and not bg[j] and strict(px[nx, ny]):
                            seen[j] = 1
                            q2.append((nx, ny))
            if len(region) >= 120:
                for j in region:
                    bg[j] = 1

    mask = Image.frombytes("L", (w, h), bytes(0 if b else 255 for b in bg))
    # soften the edge by a pixel so it doesn't look jagged in game
    mask = mask.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.8))
    im.putalpha(mask)
    return im.crop(im.getbbox())


def main():
    src, key = sys.argv[1], sys.argv[2]
    height = int(sys.argv[sys.argv.index("--height") + 1]) if "--height" in sys.argv else 460
    art = cutout(os.path.join(ROOT, src))
    scale = height / art.height
    art = art.resize((round(art.width * scale), height), Image.LANCZOS)
    monster = "--monster" in sys.argv
    if monster:
        art = art.transpose(Image.FLIP_LEFT_RIGHT)
    out_dir = os.path.join(ROOT, "GreasyBoys", "images", "monsters" if monster else "characters")
    os.makedirs(out_dir, exist_ok=True)
    out = os.path.join(out_dir, f"{key}.png")
    art.save(out)
    print(f"wrote {out} {art.size}")


if __name__ == "__main__":
    main()
