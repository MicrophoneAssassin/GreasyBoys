"""Generate placeholder art for the Greasy Boys mod.

Finds cards, powers and relics in GreasyBoysCode/*.cs and writes, for every card that
does not already have art:
  images/card_portraits/big/<card>.png   1000x760
  images/card_portraits/<card>.png        250x190
and for each character (always regenerated):
  images/charui/character_icon_<c>.png, map_marker_<c>.png   128x128
  images/charui/char_select_<c>.png, char_select_<c>_locked.png 132x195
  images/charui/big_energy_<c>.png 74x74, text_energy_<c>.png 24x24 (unless art_source/energy_<c>.png exists)

Strike/Defend cards without a recipe in mspaint_art.py are skipped: they borrow the base game's art.
Real art dropped in with the same file name is never overwritten (pass --force to redo cards).

Usage: python tools/gen_placeholder_art.py [--force]
"""
import hashlib
import json
import math
import re
import os
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageOps

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import mspaint_art  # noqa: E402  card art is drawn in MS Paint style

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "GreasyBoys")
IMG = os.path.join(ROOT, "images")
FONT = "C:/Windows/Fonts/georgiab.ttf"

CHARS = {
    # "face": (x, y, radius) of the head in the combat art, as fractions of width/height/height,
    # used to crop portrait icons once images/characters/<key>.png exists.
    "ricky": {"name": "Ricky", "color": (192, 57, 43), "symbol": "flame", "face": (0.48, 0.13, 0.10)},
    "julian": {"name": "Julian", "color": (212, 160, 23), "symbol": "glass", "face": (0.69, 0.13, 0.09)},
    "bubbles": {"name": "Bubbles", "color": (93, 173, 226), "symbol": "cat", "face": (0.65, 0.14, 0.11)},
    "jroc": {"name": "J-Roc", "color": (142, 68, 173), "symbol": "mic", "face": (0.65, 0.13, 0.11)},
}

SS = 2  # supersampling factor for smooth edges


# ---------------------------------------------------------------- symbols
# Each draws centered at (cx, cy) fitting in radius r.

def sym_wave(d, cx, cy, r, fill, w):
    for row in (-0.45, 0.0, 0.45):
        pts = []
        for i in range(61):
            t = i / 60
            x = cx - r + 2 * r * t
            y = cy + row * r + math.sin(t * math.pi * 3 + row * 2) * r * 0.16
            pts.append((x, y))
        d.line(pts, fill=fill, width=w, joint="curve")


def sym_coin(d, cx, cy, r, fill, w):
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=fill, width=w)
    ri = r * 0.72
    d.ellipse([cx - ri, cy - ri, cx + ri, cy + ri], outline=fill, width=max(1, w // 2))
    # stylized "D" for Debt
    h = r * 0.42
    d.line([(cx - h * 0.55, cy - h), (cx - h * 0.55, cy + h)], fill=fill, width=w)
    d.arc([cx - h * 1.3, cy - h, cx + h * 0.75, cy + h], -90, 90, fill=fill, width=w)


def sym_gear(d, cx, cy, r, fill, w):
    teeth = 10
    pts = []
    for i in range(teeth * 4):
        a = i / (teeth * 4) * 2 * math.pi
        rr = r if (i % 4) in (1, 2) else r * 0.78
        pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
    d.polygon(pts, outline=fill, width=w)
    ri = r * 0.32
    d.ellipse([cx - ri, cy - ri, cx + ri, cy + ri], outline=fill, width=w)


def sym_puppet(d, cx, cy, r, fill, w):
    # control bar
    d.line([(cx - r, cy - r * 0.7), (cx + r, cy - r * 0.7)], fill=fill, width=w)
    d.line([(cx, cy - r), (cx, cy - r * 0.4)], fill=fill, width=w)
    # strings to dangling knots
    for dx, ln in ((-0.85, 1.25), (0.0, 1.55), (0.85, 1.1)):
        x = cx + dx * r
        d.line([(x, cy - r * 0.7), (x, cy - r * 0.7 + ln * r)], fill=fill, width=max(1, w // 2))
        k = r * 0.09
        y = cy - r * 0.7 + ln * r
        d.ellipse([x - k, y - k, x + k, y + k], fill=fill)


def sym_sword(d, cx, cy, r, fill, w):
    a = math.radians(-45)
    ux, uy = math.cos(a), math.sin(a)          # blade direction
    px, py = -uy, ux                            # perpendicular
    tip = (cx + ux * r, cy + uy * r)
    base = (cx - ux * r * 0.45, cy - uy * r * 0.45)
    bw = r * 0.11
    d.polygon([(base[0] + px * bw, base[1] + py * bw), tip,
               (base[0] - px * bw, base[1] - py * bw)], fill=fill)
    gw = r * 0.32
    d.line([(base[0] + px * gw, base[1] + py * gw), (base[0] - px * gw, base[1] - py * gw)], fill=fill, width=w)
    pommel = (cx - ux * r * 0.85, cy - uy * r * 0.85)
    d.line([base, pommel], fill=fill, width=w)
    k = r * 0.08
    d.ellipse([pommel[0] - k, pommel[1] - k, pommel[0] + k, pommel[1] + k], fill=fill)


def sym_shield(d, cx, cy, r, fill, w):
    top = cy - r * 0.85
    pts = [(cx - r * 0.75, top), (cx + r * 0.75, top), (cx + r * 0.75, cy + r * 0.05),
           (cx, cy + r), (cx - r * 0.75, cy + r * 0.05)]
    d.polygon(pts, fill=fill)
    inner = [(x * 0.62 + cx * 0.38, y * 0.62 + cy * 0.38) for x, y in pts]
    d.polygon(inner, outline=(0, 0, 0, 90), width=max(1, w // 2))


def sym_flame(d, cx, cy, r, fill, w):
    pts = []
    for i in range(41):
        t = i / 40 * 2 * math.pi
        # teardrop with a pointed top
        x = math.sin(t) * r * 0.62 * (1 - 0.35 * math.cos(t))
        y = -math.cos(t) * r * 0.95
        if math.cos(t) > 0.6:
            x *= 0.55
        pts.append((cx + x, cy + y + r * 0.1))
    d.polygon(pts, outline=fill, width=w)
    inner = [(cx + (x - cx) * 0.5, cy + r * 0.35 + (y - cy - r * 0.1) * 0.5) for x, y in pts]
    d.polygon(inner, fill=fill)


def sym_glass(d, cx, cy, r, fill, w):
    top, bot = cy - r * 0.85, cy + r * 0.85
    d.polygon([(cx - r * 0.55, top), (cx + r * 0.55, top), (cx + r * 0.42, bot), (cx - r * 0.42, bot)],
              outline=fill, width=w)
    d.line([(cx - r * 0.5, cy - r * 0.2), (cx + r * 0.5, cy - r * 0.2)], fill=fill, width=max(1, w // 2))
    d.rectangle([cx - r * 0.2, cy + r * 0.05, cx + r * 0.05, cy + r * 0.3], outline=fill, width=max(1, w // 2))
    d.line([(cx + r * 0.25, top - r * 0.35), (cx + r * 0.05, cy + r * 0.2)], fill=fill, width=max(1, w // 2))


def sym_cat(d, cx, cy, r, fill, w):
    d.ellipse([cx - r * 0.8, cy - r * 0.6, cx + r * 0.8, cy + r * 0.8], outline=fill, width=w)
    for s in (-1, 1):
        d.polygon([(cx + s * r * 0.75, cy - r * 0.25), (cx + s * r * 0.8, cy - r * 1.0), (cx + s * r * 0.3, cy - r * 0.58)],
                  fill=fill)
        d.ellipse([cx + s * r * 0.32 - r * 0.1, cy - r * 0.05, cx + s * r * 0.32 + r * 0.1, cy + r * 0.15], fill=fill)
        for k in (-0.08, 0.08):
            d.line([(cx + s * r * 0.25, cy + r * (0.42 + k)), (cx + s * r * 0.95, cy + r * (0.38 + k * 2))],
                   fill=fill, width=max(1, w // 3))
    d.polygon([(cx - r * 0.1, cy + r * 0.28), (cx + r * 0.1, cy + r * 0.28), (cx, cy + r * 0.4)], fill=fill)


def sym_mic(d, cx, cy, r, fill, w):
    d.ellipse([cx - r * 0.35, cy - r * 0.95, cx + r * 0.35, cy - r * 0.25], outline=fill, width=w)
    for k in (-0.15, 0.0, 0.15):
        d.line([(cx - r * 0.3, cy - r * (0.6 + k)), (cx + r * 0.3, cy - r * (0.6 + k))], fill=fill, width=max(1, w // 3))
    d.polygon([(cx - r * 0.2, cy - r * 0.25), (cx + r * 0.2, cy - r * 0.25), (cx + r * 0.12, cy + r * 0.85),
               (cx - r * 0.12, cy + r * 0.85)], fill=fill)
    d.arc([cx - r * 0.6, cy - r * 0.8, cx + r * 0.6, cy + r * 0.05], 10, 170, fill=fill, width=max(1, w // 2))


SYMBOLS = {"flame": sym_flame, "glass": sym_glass, "cat": sym_cat, "mic": sym_mic, "wave": sym_wave, "coin": sym_coin, "gear": sym_gear, "puppet": sym_puppet,
           "sword": sym_sword, "shield": sym_shield}


# ---------------------------------------------------------------- helpers

def shade(c, f):
    return tuple(max(0, min(255, int(v * f))) for v in c)


def gradient_bg(size, color):
    w, h = size
    img = Image.new("RGB", size)
    px = img.load()
    hi, lo = shade(color, 1.15), shade(color, 0.22)
    cx, cy, maxd = w * 0.5, h * 0.42, math.hypot(w, h) * 0.6
    for y in range(h):
        for x in range(w):
            t = min(1.0, math.hypot(x - cx, y - cy) / maxd)
            px[x, y] = tuple(int(hi[i] * (1 - t) + lo[i] * t) for i in range(3))
    return img


def layer(size):
    return Image.new("RGBA", size, (0, 0, 0, 0))


def draw_symbol(size, name, cx, cy, r, fill, w):
    lay = layer((size[0] * SS, size[1] * SS))
    SYMBOLS[name](ImageDraw.Draw(lay), cx * SS, cy * SS, r * SS, fill, int(w * SS))
    return lay.resize(size, Image.LANCZOS)


def with_shadow(base, sym, offset=(0, 6), blur=10):
    alpha = sym.split()[3]
    sh = Image.new("RGBA", sym.size, (0, 0, 0, 0))
    sh.putalpha(alpha.point(lambda a: a * 0.6))
    sh = sh.filter(ImageFilter.GaussianBlur(blur))
    base.alpha_composite(sh, offset)
    base.alpha_composite(sym)


def emblem_for(card_type, char):
    return {"Attack": "sword", "Skill": "shield"}.get(card_type, CHARS[char]["symbol"])


# ---------------------------------------------------------------- generators

def card_art(card_id, char, card_type):
    info = CHARS[char]
    size = (1000, 760)
    h = int(hashlib.md5(card_id.encode()).hexdigest(), 16)
    tint = 0.8 + (h % 40) / 100  # slight brightness variation per card
    img = gradient_bg((250, 190), shade(info["color"], tint)).resize(size, Image.BICUBIC).convert("RGBA")
    # large faint character motif behind, offset per card so cards look distinct
    ox, oy, rr = 380 + (h >> 8) % 240, 300 + (h >> 16) % 160, 260 + (h >> 24) % 160
    img.alpha_composite(draw_symbol(size, info["symbol"], ox, oy, rr, (255, 255, 255, 40), 22))
    # foreground emblem
    emblem = emblem_for(card_type, char)
    fg = draw_symbol(size, emblem, 500, 385, 230, (245, 240, 228, 255), 26)
    with_shadow(img, fg, (0, 10), 14)
    # vignette
    vig = layer(size)
    ImageDraw.Draw(vig).rectangle([0, 0, *size], outline=(0, 0, 0, 120), width=30)
    img.alpha_composite(vig.filter(ImageFilter.GaussianBlur(30)))
    return img.convert("RGB")


def icon(char, size, ring=True, faint=False):
    """faint=True draws the symbol as a dark watermark so a white number on top stays readable
    (card cost orbs)."""
    info = CHARS[char]
    s = size
    lay = layer((s * SS, s * SS))
    d = ImageDraw.Draw(lay)
    m = s * SS * 0.04
    d.ellipse([m, m, s * SS - m, s * SS - m], fill=shade(info["color"], 0.45) + (255,),
              outline=(245, 240, 228, 255) if ring else None, width=int(s * SS * 0.05))
    out = lay.resize((s, s), Image.LANCZOS)
    sym_color = shade(info["color"], 0.28) + (255,) if faint else (245, 240, 228, 255)
    out.alpha_composite(draw_symbol((s, s), info["symbol"], s / 2, s / 2, s * 0.28,
                                    sym_color, max(2, s * 0.045)))
    return out


def char_art(char):
    path = os.path.join(IMG, "characters", char + ".png")
    return Image.open(path).convert("RGBA") if os.path.exists(path) else None


def art_icon(char, art, size, ring=True):
    """Circular portrait cropped around the character's face."""
    info = CHARS[char]
    fx, fy, fr = info.get("face", (0.5, 0.25, 0.18))
    cx, cy, r = fx * art.width, fy * art.height, fr * art.height
    crop = art.crop((int(cx - r), int(cy - r), int(cx + r), int(cy + r))).resize((size, size), Image.LANCZOS)
    base = gradient_bg((size, size), info["color"]).convert("RGBA")
    base.alpha_composite(crop)
    mask = Image.new("L", (size * SS, size * SS), 0)
    m = size * SS * 0.04
    ImageDraw.Draw(mask).ellipse([m, m, size * SS - m, size * SS - m], fill=255)
    mask = mask.resize((size, size), Image.LANCZOS)
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    out.paste(base, (0, 0), mask)
    if ring:
        lay = layer((size * SS, size * SS))
        ImageDraw.Draw(lay).ellipse([m, m, size * SS - m, size * SS - m], outline=(245, 240, 228, 255),
                                    width=int(size * SS * 0.05))
        out.alpha_composite(lay.resize((size, size), Image.LANCZOS))
    return out


def char_select(char):
    art = char_art(char)
    if art is not None:
        return char_select_from_art(char, art)
    return char_select_symbol(char)


def char_select_from_art(char, art):
    info = CHARS[char]
    size = (132, 195)
    img = gradient_bg(size, info["color"]).convert("RGBA")
    scale = 175 / art.height
    a = art.resize((round(art.width * scale), 175), Image.LANCZOS)
    img.alpha_composite(a, ((132 - a.width) // 2, 4))
    shade_lay = layer(size)
    ImageDraw.Draw(shade_lay).rectangle([0, 150, 132, 195], fill=(0, 0, 0, 110))
    img.alpha_composite(shade_lay.filter(ImageFilter.GaussianBlur(6)))
    d = ImageDraw.Draw(img)
    font = ImageFont.truetype(FONT, 15)
    tw = d.textlength(info["name"], font=font)
    d.text(((132 - tw) / 2, 168), info["name"], font=font, fill=(245, 240, 228, 255),
           stroke_width=2, stroke_fill=(0, 0, 0, 220))
    return img.convert("RGB")


def char_select_symbol(char):
    info = CHARS[char]
    size = (132, 195)
    img = gradient_bg(size, info["color"]).convert("RGBA")
    img.alpha_composite(draw_symbol(size, info["symbol"], 66, 82, 44, (245, 240, 228, 255), 5))
    d = ImageDraw.Draw(img)
    font = ImageFont.truetype(FONT, 15)
    tw = d.textlength(info["name"], font=font)
    d.text(((132 - tw) / 2, 158), info["name"], font=font, fill=(245, 240, 228, 255),
           stroke_width=2, stroke_fill=(0, 0, 0, 200))
    return img.convert("RGB")


CODE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "GreasyBoysCode")


def snake(name):
    return re.sub(r"(?<!^)(?=[A-Z])", "_", name).lower()


def scan_code():
    """Find cards, powers and relics in the C# source and which character each belongs to."""
    cards, powers, relics = [], [], []
    for dirpath, _, files in os.walk(CODE):
        for f in files:
            if not f.endswith(".cs"):
                continue
            src = open(os.path.join(dirpath, f), encoding="utf-8").read()
            # any base class named after the character, e.g. `JulianCard(` or `JulianDrinkCard(`
            for name, base, ctype in re.findall(
                    r"public class (\w+)\(\) : (\w+)\(\d+, CardType\.(\w+)", src):
                char = next((ch for ch in CHARS if base.lower().startswith(ch)), None)
                if char:
                    cards.append((snake(name), char, ctype))
            # attack subclasses such as `RickyAttack(1, CardRarity.X, ...)`
            for name, base in re.findall(r"public class (\w+)\(\) : (\w+)Attack\(\d+, CardRarity", src):
                char = base.lower()
                if char in CHARS:
                    cards.append((snake(name), char, "Attack"))
            file_char = next((c for c in CHARS if f.lower().startswith(c)), None)
            if file_char:
                for name in re.findall(r"public sealed class (\w+Power) : GreasyPower", src):
                    powers.append((snake(name), file_char))
                for name in re.findall(r"public sealed class (\w+) : \w+Relic\b", src):
                    relics.append((snake(name), file_char))
            else:  # shared files such as PoolRelics.cs: the base class names the character
                for name, base in re.findall(r"public sealed class (\w+) : (\w+)Relic\b", src):
                    if base.lower() in CHARS:
                        relics.append((snake(name), base.lower()))
    return cards, powers, relics


def main():
    force = "--force" in sys.argv
    big_dir = os.path.join(IMG, "card_portraits", "big")
    small_dir = os.path.join(IMG, "card_portraits")
    cards, powers, relics = scan_code()
    made = 0
    for card, char, ctype in cards:
        if card.startswith(("strike_", "defend_")) and card not in mspaint_art.RECIPES:
            continue  # basics without their own doodle borrow the base game's Strike/Defend art
        big_path = os.path.join(big_dir, card + ".png")
        if os.path.exists(big_path) and not force:
            continue
        big, small = mspaint_art.card_art(card, char, ctype)
        big.save(big_path)
        small.save(os.path.join(small_dir, card + ".png"))
        made += 1

    for name, char in powers:
        if force or not os.path.exists(os.path.join(IMG, "powers", "big", name + ".png")):
            icon(char, 256).save(os.path.join(IMG, "powers", "big", name + ".png"))
            icon(char, 64).save(os.path.join(IMG, "powers", name + ".png"))
            made += 1
    for name, char in relics:
        if force or not os.path.exists(os.path.join(IMG, "relics", "big", name + ".png")):
            icon(char, 256).save(os.path.join(IMG, "relics", "big", name + ".png"))
            icon(char, 94).save(os.path.join(IMG, "relics", name + ".png"))
            # outline: white silhouette of the icon
            sil = icon(char, 94).split()[3]
            out = Image.new("RGBA", (94, 94), (255, 255, 255, 0))
            out.putalpha(sil)
            out.save(os.path.join(IMG, "relics", name + "_outline.png"))
            made += 1

    ui = os.path.join(IMG, "charui")
    for c in CHARS:
        art = char_art(c)
        portrait = art_icon(c, art, 128) if art is not None else icon(c, 128)
        portrait.save(os.path.join(ui, f"character_icon_{c}.png"))
        portrait.save(os.path.join(ui, f"map_marker_{c}.png"))
        sel = char_select(c)
        sel.save(os.path.join(ui, f"char_select_{c}.png"))
        ImageOps.grayscale(sel).point(lambda v: v * 0.5).save(os.path.join(ui, f"char_select_{c}_locked.png"))
        # Real orbs from tools/import_icon.py (art_source/energy_<c>.png) are kept.
        if not os.path.exists(os.path.join(ROOT, "..", "art_source", f"energy_{c}.png")):
            icon(c, 74, faint=True).save(os.path.join(ui, f"big_energy_{c}.png"))
            icon(c, 24, ring=False).save(os.path.join(ui, f"text_energy_{c}.png"))
    print(f"found {len(cards)} cards, {len(powers)} powers, {len(relics)} relics; wrote {made} new images")


if __name__ == "__main__":
    main()
