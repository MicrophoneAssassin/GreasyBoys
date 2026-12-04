"""Build a README contact sheet of one character's card art.

Usage: python tools/make_card_sheet.py ricky

Writes docs/cards_<key>.png: every card in that character's pool (found in the C# source, same
scan as gen_placeholder_art.py) with its in-game title underneath, in a grid. Strike/Defend are
included once they have their own art (otherwise they borrow base-game art that isn't in this repo). Re-run whenever a character's
cards or card art change, and keep the README pointing at the file.
"""
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen_placeholder_art import scan_code  # noqa: E402

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
ASSETS = os.path.join(ROOT, "GreasyBoys")
COLS = 4
TILE_W, TILE_H = 250, 190
LABEL_H = 26
GAP = 8
FONT = "C:/Windows/Fonts/georgiab.ttf"


def main():
    key = sys.argv[1]
    cards, _, _ = scan_code()
    titles = json.load(open(os.path.join(ASSETS, "localization", "eng", "cards.json"), encoding="utf-8-sig"))
    has_art = lambda c: os.path.exists(os.path.join(ASSETS, "images", "card_portraits", c + ".png"))
    ids = [c for c, char, _ in cards if char == key and (not c.startswith(("strike_", "defend_")) or has_art(c))]
    if not ids:
        sys.exit(f"no cards found for {key}")

    # order cards as they appear in the source (Basic, Common, Uncommon, Rare), like the README
    code_dir = os.path.join(ROOT, "GreasyBoysCode")
    src = ""
    for dirpath, _, files in os.walk(code_dir):
        for f in sorted(files):
            if f.endswith(".cs"):
                src += open(os.path.join(dirpath, f), encoding="utf-8").read()

    def position(cid):
        camel = "".join(part.capitalize() for part in cid.split("_"))
        i = src.find(f"class {camel}(")
        return i if i >= 0 else len(src)

    ids.sort(key=position)

    rows = (len(ids) + COLS - 1) // COLS
    sheet = Image.new("RGB", (COLS * (TILE_W + GAP) + GAP, rows * (TILE_H + LABEL_H + GAP) + GAP), (24, 24, 30))
    d = ImageDraw.Draw(sheet)
    font = ImageFont.truetype(FONT, 15)
    for i, cid in enumerate(ids):
        x = GAP + (i % COLS) * (TILE_W + GAP)
        y = GAP + (i // COLS) * (TILE_H + LABEL_H + GAP)
        path = os.path.join(ASSETS, "images", "card_portraits", cid + ".png")
        if os.path.exists(path):
            sheet.paste(Image.open(path).convert("RGB").resize((TILE_W, TILE_H)), (x, y))
        title = titles.get(f"GREASYBOYS-{cid.upper()}.title", cid)
        tw = d.textlength(title, font=font)
        d.text((x + (TILE_W - tw) / 2, y + TILE_H + 4), title, font=font, fill=(235, 230, 215))

    out_dir = os.path.join(ROOT, "docs")
    os.makedirs(out_dir, exist_ok=True)
    out = os.path.join(out_dir, f"cards_{key}.png")
    sheet.save(out)
    print(f"wrote {out} ({len(ids)} cards)")


if __name__ == "__main__":
    main()
