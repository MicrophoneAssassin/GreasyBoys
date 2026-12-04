"""Turn Gemini icons on a white background into relic and energy orb images.

Usage: python -I tools/import_icon.py [name ...]

Reads art_source/relic_<relic>.png and art_source/energy_<character>.png (all of them, or just
the names given, e.g. relic_boombox energy_ricky) and writes:
  relic_<relic>      -> images/relics/big/<relic>.png 256x256, images/relics/<relic>.png 94x94,
                        images/relics/<relic>_outline.png 94x94 (white silhouette for the hover glow)
  energy_<character> -> images/charui/big_energy_<character>.png 74x74,
                        images/charui/text_energy_<character>.png 24x24
gen_placeholder_art.py leaves these alone once they exist.
"""
import glob
import os
import sys

from PIL import Image, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cutout_character import cutout  # noqa: E402  flood-fills the white background away

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
SRC = os.path.join(ROOT, "art_source")
IMG = os.path.join(ROOT, "GreasyBoys", "images")


def fit(art, size, fill):
    """Scale art to take up `fill` of a size x size transparent square, centered."""
    inner = round(size * fill)
    scale = inner / max(art.size)
    small = art.resize((max(1, round(art.width * scale)), max(1, round(art.height * scale))), Image.LANCZOS)
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    out.alpha_composite(small, ((size - small.width) // 2, (size - small.height) // 2))
    return out


def relic(name, art):
    fit(art, 256, 0.86).save(os.path.join(IMG, "relics", "big", f"{name}.png"))
    small = fit(art, 94, 0.82)
    small.save(os.path.join(IMG, "relics", f"{name}.png"))
    alpha = small.split()[3].filter(ImageFilter.MaxFilter(3))
    outline = Image.new("RGBA", small.size, (255, 255, 255, 0))
    outline.putalpha(alpha)
    outline.save(os.path.join(IMG, "relics", f"{name}_outline.png"))


def energy(char, art):
    ui = os.path.join(IMG, "charui")
    fit(art, 74, 0.94).save(os.path.join(ui, f"big_energy_{char}.png"))
    fit(art, 24, 1.0).save(os.path.join(ui, f"text_energy_{char}.png"))


def main(names):
    files = [os.path.join(SRC, f"{n}.png") for n in names] if names else (
        sorted(glob.glob(os.path.join(SRC, "relic_*.png")) + glob.glob(os.path.join(SRC, "energy_*.png"))))
    for path in files:
        base = os.path.splitext(os.path.basename(path))[0]
        kind, _, name = base.partition("_")
        art = cutout(path)
        if kind == "relic":
            relic(name, art)
        elif kind == "energy":
            energy(name, art)
        else:
            print(f"skipped {base}: name must start with relic_ or energy_")
            continue
        print(f"imported {base}")


if __name__ == "__main__":
    main(sys.argv[1:])
