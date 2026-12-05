"""Write the rest-site and shop character scenes for each character.

    python -I tools/make_rest_shop_scenes.py [key ...]

Each scene shows the character's combat PNG (images/characters/<key>.png). BaseLib converts the
root Node2D into NRestSiteCharacter / NMerchantCharacter when the game instantiates it (see
CustomRestSiteAnimPath / CustomMerchantAnimPath in GreasyCharacterBase). Scenes are saved as .tres
with a [gd_scene] header because the PCK packer skips the whole pack if any .tscn exists.

Tune REST_SCALE / SHOP_SCALE (and the offsets) here, rerun, and rebuild.
"""
import sys
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent / "GreasyBoys"
KEYS = ["ricky", "julian", "bubbles", "jroc"]
REST_SCALE = 0.75   # rest site: art size relative to combat
SHOP_SCALE = 0.75   # shop: art size relative to combat


def rest_scene(key, w, h):
    # ControlRoot is the seat point (the game flips its x scale for seats on the other side of
    # the fire). Visuals sit just above it; Hitbox covers the art; thought bubbles go by the head.
    hw, hh = w * 1.05, h * 1.05
    hx, hy = -hw / 2, -hh * 0.6
    return f"""[gd_scene load_steps=2 format=3]

[ext_resource type="Texture2D" path="res://GreasyBoys/images/characters/{key}.png" id="1_art"]

[node name="RestSite_{key}" type="Node2D"]
scale = Vector2({REST_SCALE}, {REST_SCALE})

[node name="ControlRoot" type="Control" parent="."]
layout_mode = 3
anchors_preset = 0

[node name="Visuals" type="Sprite2D" parent="ControlRoot"]
position = Vector2(0, {-h * 0.1:.1f})
texture = ExtResource("1_art")

[node name="Hitbox" type="Control" parent="ControlRoot"]
unique_name_in_owner = true
layout_mode = 3
anchors_preset = 0
offset_left = {hx:.1f}
offset_top = {hy:.1f}
offset_right = {hx + hw:.1f}
offset_bottom = {hy + hh:.1f}
mouse_filter = 1

[node name="ThoughtBubbleRight" type="Control" parent="ControlRoot"]
unique_name_in_owner = true
layout_mode = 3
anchors_preset = 0
offset_left = {w * 0.3:.1f}
offset_top = {-h * 0.55:.1f}
offset_right = {w * 0.3:.1f}
offset_bottom = {-h * 0.55:.1f}

[node name="ThoughtBubbleLeft" type="Control" parent="ControlRoot"]
unique_name_in_owner = true
layout_mode = 3
anchors_preset = 0
offset_left = {-w * 0.3:.1f}
offset_top = {-h * 0.55:.1f}
offset_right = {-w * 0.3:.1f}
offset_bottom = {-h * 0.55:.1f}
"""


def shop_scene(key, w, h):
    # Origin is the character's feet.
    return f"""[gd_scene load_steps=2 format=3]

[ext_resource type="Texture2D" path="res://GreasyBoys/images/characters/{key}.png" id="1_art"]

[node name="Shop_{key}" type="Node2D"]
scale = Vector2({SHOP_SCALE}, {SHOP_SCALE})

[node name="Visuals" type="Sprite2D" parent="."]
unique_name_in_owner = true
position = Vector2(0, {-h * 0.5:.1f})
texture = ExtResource("1_art")
"""


def main(keys):
    out = ROOT / "scenes"
    for key in keys:
        w, h = Image.open(ROOT / "images" / "characters" / f"{key}.png").size
        (out / f"rest_site_{key}.tres").write_text(rest_scene(key, w, h), encoding="utf-8", newline="\n")
        (out / f"shop_{key}.tres").write_text(shop_scene(key, w, h), encoding="utf-8", newline="\n")
        print(f"wrote rest_site_{key}.tres, shop_{key}.tres ({w}x{h})")


if __name__ == "__main__":
    main(sys.argv[1:] or KEYS)
