"""Compose a 1920x1080 character-select background from a character's source art.

Usage: python tools/make_select_bg.py art_source/tidecaller.webp tidecaller

Writes GreasyBoys/images/charui/select_bg_<key>.png. If you later get a properly painted
1920x1080 background, just save it over that file; nothing else needs to change.
"""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cutout_character import cutout  # noqa: E402

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
W, H = 1920, 1080

# Layout: the game draws the name/description panel on the LEFT and character buttons along the
# bottom, so the figure sits right of center and fades into the backdrop.
FIG_X = 0.68      # figure center, fraction of width
FIG_ALPHA = 0.62  # overall opacity of the figure
FIG_TINT = 0.35   # how much the figure is tinted toward the backdrop color

# Particle color (r, g, b) and direction for the select-screen scene: bubbles rise, embers rise faster.
PARTICLES = {
    "ricky": ((1.0, 0.55, 0.2), 120.0),
    "julian": ((1.0, 0.85, 0.45), 60.0),
    "bubbles": ((0.75, 0.92, 1.0), 50.0),
    "jroc": ((0.85, 0.6, 1.0), 70.0),
}

THEMES = {
    # top color, bottom color, wave line color
    "ricky": ((30, 8, 8), (90, 30, 20), (230, 120, 70)),
    "julian": ((20, 14, 4), (80, 60, 20), (240, 200, 110)),
    "bubbles": ((8, 20, 36), (40, 90, 130), (170, 220, 250)),
    "jroc": ((18, 6, 28), (70, 30, 100), (210, 150, 240)),
}


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3))


def backdrop(key):
    top, bottom, line = THEMES.get(key, ((20, 20, 30), (60, 60, 80), (200, 200, 220)))
    small = Image.new("RGB", (W // 8, H // 8))
    px = small.load()
    for y in range(small.height):
        for x in range(small.width):
            t = y / small.height
            # a soft glow behind where the character stands
            g = max(0.0, 1 - math.hypot(x - small.width * FIG_X, y - small.height * 0.45) / (small.width * 0.45))
            c = lerp(top, bottom, t)
            px[x, y] = lerp(c, line, g * 0.35)
    img = small.resize((W, H), Image.BICUBIC).convert("RGBA")

    # layered painterly wave bands across the lower half
    waves = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(waves)
    for i in range(7):
        base = H * 0.55 + i * 70
        amp, freq, phase = 22 + i * 6, 0.004 + i * 0.0006, i * 1.7
        pts = [(x, base + math.sin(x * freq + phase) * amp) for x in range(-20, W + 40, 20)]
        shade = lerp(bottom, top, i / 9)
        d.polygon(pts + [(W + 40, H + 10), (-20, H + 10)], fill=shade + (150,))
        d.line(pts, fill=line + (70 - i * 6,), width=4)
    img.alpha_composite(waves.filter(ImageFilter.GaussianBlur(3)))
    return img


def main():
    src, key = sys.argv[1], sys.argv[2]
    img = backdrop(key)
    art = cutout(os.path.join(ROOT, src))
    scale = (H * 1.15) / art.height
    art = art.resize((round(art.width * scale), round(art.height * scale)), Image.LANCZOS)

    # fade the figure: tint toward the backdrop, lower opacity, and dissolve toward the bottom
    top, bottom, _ = THEMES.get(key, ((20, 20, 30), (60, 60, 80), (200, 200, 220)))
    tint = Image.new("RGB", art.size, lerp(top, bottom, 0.6))
    rgb = Image.blend(art.convert("RGB"), tint, FIG_TINT)
    alpha = art.split()[3].point(lambda a: int(a * FIG_ALPHA))
    fade = Image.new("L", (1, art.height))
    for yy in range(art.height):
        t = yy / art.height
        fade.putpixel((0, yy), int(255 * (1 - max(0.0, (t - 0.55) / 0.4)) if t > 0.55 else 255))
    fade = fade.resize(art.size)
    alpha = Image.composite(alpha, Image.new("L", art.size, 0), fade)
    figure = rgb.convert("RGBA")
    figure.putalpha(alpha)

    x = int(W * FIG_X - art.width / 2)
    y = int(H * 0.02)
    img.alpha_composite(figure, (x, y))

    # vignette: darker on the left (info panel) and edges, lighter around the figure
    vig = Image.new("L", (W // 8, H // 8))
    vp = vig.load()
    for yy in range(vig.height):
        for xx in range(vig.width):
            dx = (xx / vig.width - FIG_X) * 1.2
            dy = yy / vig.height - 0.45
            v = (math.hypot(dx, dy) - 0.3) * 320
            v += max(0.0, 0.45 - xx / vig.width) * 260  # extra darkness behind the left panel
            vp[xx, yy] = int(min(230, max(0, v)))
    vig = vig.resize((W, H), Image.BICUBIC)
    dark = Image.new("RGBA", (W, H), (0, 0, 0, 255))
    dark.putalpha(vig)
    img.alpha_composite(dark)

    out = os.path.join(ROOT, "GreasyBoys", "images", "charui", f"select_bg_{key}.png")
    img.convert("RGB").save(out)
    print("wrote", out)
    write_scene(key)


def write_scene(key):
    """Writes scenes/char_select_bg_<key>.tres (a scene saved as .tres; the pck packer skips .tscn)."""
    (r, g, b), speed = PARTICLES.get(key, ((1.0, 1.0, 1.0), 60.0))
    scene = f"""[gd_scene load_steps=3 format=3]

[ext_resource type="Texture2D" path="res://GreasyBoys/images/charui/select_bg_{key}.png" id="1_bg"]

[sub_resource type="Gradient" id="Gradient_particles"]
offsets = PackedFloat32Array(0, 0.15, 0.8, 1)
colors = PackedColorArray({r}, {g}, {b}, 0, {r}, {g}, {b}, 0.6, {r}, {g}, {b}, 0.35, {r}, {g}, {b}, 0)

[node name="CharSelectBg" type="Control"]
layout_mode = 3
anchors_preset = 8
anchor_left = 0.5
anchor_top = 0.5
anchor_right = 0.5
anchor_bottom = 0.5
offset_left = -960.0
offset_top = -540.0
offset_right = 960.0
offset_bottom = 540.0
grow_horizontal = 2
grow_vertical = 2
pivot_offset = Vector2(960, 540)
mouse_filter = 2

[node name="Background" type="TextureRect" parent="."]
layout_mode = 1
anchors_preset = 15
anchor_right = 1.0
anchor_bottom = 1.0
grow_horizontal = 2
grow_vertical = 2
mouse_filter = 2
texture = ExtResource("1_bg")
expand_mode = 1
stretch_mode = 6

[node name="Particles" type="CPUParticles2D" parent="."]
position = Vector2(960, 1110)
amount = 45
lifetime = 10.0
preprocess = 10.0
emission_shape = 3
emission_rect_extents = Vector2(960, 20)
direction = Vector2(0, -1)
spread = 12.0
gravity = Vector2(0, -12)
initial_velocity_min = {speed * 0.6}
initial_velocity_max = {speed * 1.2}
scale_amount_min = 2.0
scale_amount_max = 6.0
color_ramp = SubResource("Gradient_particles")
"""
    path = os.path.join(ROOT, "GreasyBoys", "scenes", f"char_select_bg_{key}.tres")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    open(path, "w", encoding="utf-8").write(scene)
    print("wrote", path)


if __name__ == "__main__":
    main()
