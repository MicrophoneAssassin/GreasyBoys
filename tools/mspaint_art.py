"""MS Paint-style placeholder card art (think early-beta doodles).

Each card is drawn on a tiny 250x190 canvas with no anti-aliasing, wobbly hand-drawn lines,
paint-bucket fills, spray-can dots and Comic Sans, then scaled up 4x with nearest-neighbor so
the pixels stay chunky.

Add a recipe to RECIPES (keyed by the card's snake_case id) to give a card its own doodle;
cards without a recipe get a generic doodle based on character and card type.
"""
import hashlib
import math
import random

from PIL import Image, ImageDraw, ImageFont

W, H = 250, 190
FONT = "C:/Windows/Fonts/comicbd.ttf"

# Classic MS Paint palette
BLACK = (0, 0, 0)
WHITE = (255, 255, 255)
GRAY = (128, 128, 128)
SILVER = (192, 192, 192)
RED = (237, 28, 36)
MAROON = (136, 0, 21)
ORANGE = (255, 127, 39)
YELLOW = (255, 242, 0)
LIME = (34, 177, 76)
GREEN = (0, 128, 0)
TEAL = (0, 128, 128)
AQUA = (0, 162, 232)
SKY = (153, 217, 234)
NAVY = (0, 0, 128)
BLUE = (63, 72, 204)
PURPLE = (163, 73, 164)
PINK = (255, 174, 201)
BROWN = (185, 122, 87)
TAN = (239, 228, 176)
SEAWEED = (34, 120, 90)
DEEP = (10, 30, 80)


class Canvas:
    def __init__(self, seed, bg=WHITE):
        self.img = Image.new("RGB", (W, H), bg)
        self.d = ImageDraw.Draw(self.img)
        self.r = random.Random(seed)

    # ---------------------------------------------------------------- primitives

    def j(self, amt=1.5):
        return self.r.uniform(-amt, amt)

    def line(self, pts, color=BLACK, w=2, wobble=1.4):
        """Hand-drawn polyline: each segment is split and nudged a little."""
        out = []
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            n = max(2, int(math.hypot(x1 - x0, y1 - y0) / 8))
            for i in range(n):
                t = i / n
                out.append((x0 + (x1 - x0) * t + self.j(wobble), y0 + (y1 - y0) * t + self.j(wobble)))
        out.append(pts[-1])
        self.d.line(out, fill=color, width=w)

    def blob(self, cx, cy, rx, ry=None, fill=None, outline=BLACK, w=2, lumpy=0.12, n=22):
        ry = ry or rx
        pts = []
        for i in range(n):
            a = i / n * 2 * math.pi
            k = 1 + self.r.uniform(-lumpy, lumpy)
            pts.append((cx + math.cos(a) * rx * k, cy + math.sin(a) * ry * k))
        if fill:
            self.d.polygon(pts, fill=fill)
        self.d.line(pts + [pts[0]], fill=outline, width=w)

    def poly(self, pts, fill=None, outline=BLACK, w=2):
        pts = [(x + self.j(1.2), y + self.j(1.2)) for x, y in pts]
        if fill:
            self.d.polygon(pts, fill=fill)
        self.d.line(pts + [pts[0]], fill=outline, width=w)

    def bucket(self, x, y, color):
        try:
            ImageDraw.floodfill(self.img, (int(x), int(y)), color, thresh=40)
        except Exception:
            pass

    def spray(self, cx, cy, r, color, n=60):
        for _ in range(n):
            a, d = self.r.uniform(0, 2 * math.pi), r * math.sqrt(self.r.random())
            x, y = int(cx + math.cos(a) * d), int(cy + math.sin(a) * d)
            self.d.point((x, y), fill=color)

    def text(self, x, y, s, color=BLACK, size=18, outline=None):
        f = ImageFont.truetype(FONT, size)
        if outline:
            self.d.text((x, y), s, font=f, fill=color, stroke_width=1, stroke_fill=outline)
        else:
            self.d.text((x, y), s, font=f, fill=color)

    # ---------------------------------------------------------------- doodle kit

    def ground_sea(self, level=150, color=AQUA):
        pts = [(x, level + math.sin(x / 14) * 4) for x in range(-5, W + 10, 10)]
        self.line(pts, BLUE, 2)
        self.d.polygon(pts + [(W + 10, H + 5), (-5, H + 5)], fill=color)
        self.line(pts, BLUE, 2)

    def wave(self, x, y, w, h, fill=AQUA, foam=WHITE):
        """A big curling wave whose crest is at (x+w*0.7, y)."""
        base = y + h
        pts = [(x, base), (x + w * 0.15, base - h * 0.35), (x + w * 0.4, y + h * 0.1),
               (x + w * 0.7, y), (x + w * 0.92, y + h * 0.12), (x + w * 0.95, y + h * 0.32),
               (x + w * 0.82, y + h * 0.3), (x + w * 0.78, y + h * 0.45), (x + w, base)]
        self.poly(pts, fill=fill, outline=NAVY)
        for i in range(5):
            self.blob(x + w * (0.55 + i * 0.08), y + h * 0.06 + self.j(3), 5, fill=foam, outline=NAVY, w=1)

    def hero(self, x, y, s=1.0, face_right=True):
        """The Tidecaller as a doodle: teal triangle cloak, hood, glowing eyes, conch staff."""
        d = 1 if face_right else -1
        self.poly([(x, y - 46 * s), (x - 20 * s, y), (x + 20 * s, y)], fill=TEAL)
        self.blob(x, y - 48 * s, 11 * s, fill=TEAL, outline=BLACK)
        self.blob(x + 2 * d * s, y - 46 * s, 6 * s, fill=NAVY, outline=NAVY, w=1)
        self.d.point([(x + (0 + 4 * d) * s, y - 47 * s), (x + (4 + 4 * d) * s, y - 47 * s)], fill=AQUA)
        sx = x + 24 * d * s
        self.line([(sx, y + 2), (sx + 4 * d * s, y - 64 * s)], BROWN, 3)
        self.blob(sx + 5 * d * s, y - 68 * s, 7 * s, 6 * s, fill=PINK)
        self.line([(sx - 6 * d * s, y - 20 * s), (sx, y - 22 * s)], BLACK, 2)  # arm

    def enemy(self, x, y, s=1.0, color=PURPLE, scared=False):
        self.blob(x, y, 18 * s, 15 * s, fill=color, lumpy=0.2)
        ey = y - 4 * s
        if scared:
            self.blob(x - 6 * s, ey, 4 * s, fill=WHITE, w=1)
            self.blob(x + 6 * s, ey, 4 * s, fill=WHITE, w=1)
            self.blob(x, y + 7 * s, 3 * s, fill=BLACK, w=1)
        else:
            self.line([(x - 10 * s, ey - 5 * s), (x - 3 * s, ey - 1 * s)], BLACK, 2)
            self.line([(x + 10 * s, ey - 5 * s), (x + 3 * s, ey - 1 * s)], BLACK, 2)
            self.d.point([(x - 6 * s, ey + 2 * s), (x + 6 * s, ey + 2 * s)], fill=BLACK)
            self.line([(x - 6 * s, y + 7 * s), (x + 6 * s, y + 6 * s)], BLACK, 2)

    def shield(self, x, y, s=1.0, color=SILVER):
        self.poly([(x - 18 * s, y - 20 * s), (x + 18 * s, y - 20 * s), (x + 16 * s, y + 4 * s), (x, y + 22 * s),
                   (x - 16 * s, y + 4 * s)], fill=color)
        self.line([(x, y - 16 * s), (x, y + 16 * s)], GRAY, 2)

    def slash(self, x, y, s=1.0, color=RED):
        for k in (-6, 0, 6):
            self.line([(x - 20 * s + k, y + 18 * s), (x + 20 * s + k, y - 18 * s)], color, 3)

    def arrow(self, x0, y0, x1, y1, color=RED, w=3):
        self.line([(x0, y0), (x1, y1)], color, w)
        a = math.atan2(y1 - y0, x1 - x0)
        for da in (2.6, -2.6):
            self.line([(x1, y1), (x1 + math.cos(a + da) * 10, y1 + math.sin(a + da) * 10)], color, w)

    def bolt(self, x, y, s=1.0):
        self.blob(x, y, 13 * s, fill=YELLOW, outline=ORANGE)
        self.poly([(x + 2 * s, y - 9 * s), (x - 5 * s, y + 1 * s), (x, y + 1 * s), (x - 3 * s, y + 9 * s),
                   (x + 5 * s, y - 2 * s), (x, y - 2 * s)], fill=ORANGE, outline=ORANGE, w=1)

    def card(self, x, y, s=1.0, color=TAN):
        self.poly([(x - 9 * s, y - 13 * s), (x + 9 * s, y - 13 * s), (x + 9 * s, y + 13 * s), (x - 9 * s, y + 13 * s)],
                  fill=color)
        self.line([(x - 5 * s, y - 6 * s), (x + 5 * s, y - 6 * s)], GRAY, 1)

    def spiral(self, cx, cy, r, color=NAVY, turns=3.0, w=2):
        pts = []
        for i in range(int(turns * 30)):
            t = i / 30
            a = t * 2 * math.pi
            rr = r * (1 - t / turns)
            pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
        self.line(pts, color, w, wobble=0.8)

    def drops(self, x, y, n=6, spread=30, color=AQUA):
        for _ in range(n):
            dx, dy = self.r.uniform(-spread, spread), self.r.uniform(-spread / 2, spread / 2)
            self.blob(x + dx, y + dy, 3, 4, fill=color, outline=BLUE, w=1)

    def moon(self, x, y, r=18):
        self.blob(x, y, r, fill=YELLOW, outline=ORANGE)
        self.blob(x + r * 0.45, y - r * 0.2, r * 0.8, fill=self.img.getpixel((5, 5)), outline=self.img.getpixel((5, 5)),
                  w=1, lumpy=0.02)

    def star(self, x, y, r=7, color=YELLOW):
        pts = []
        for i in range(10):
            a = -math.pi / 2 + i * math.pi / 5
            rr = r if i % 2 == 0 else r * 0.45
            pts.append((x + math.cos(a) * rr, y + math.sin(a) * rr))
        self.poly(pts, fill=color, outline=ORANGE, w=1)

    def cloud(self, x, y, s=1.0, color=SILVER):
        for dx, dy, r in ((-18, 0, 14), (0, -8, 17), (18, 0, 14), (0, 6, 14)):
            self.blob(x + dx * s, y + dy * s, r * s, fill=color, outline=GRAY)


# -------------------------------------------------------------------- recipes
# Add a function per card (named after its snake_case id) and list it in RECIPES.

CHAR_COLORS = {"ricky": RED, "julian": YELLOW, "bubbles": SKY, "jroc": PURPLE}


def guy(c, x, y, color, s=1.0):
    """Generic stick-figure doodle in the character's color."""
    c.blob(x, y - 52 * s, 10 * s, fill=PINK)
    c.poly([(x - 14 * s, y - 40 * s), (x + 14 * s, y - 40 * s), (x + 11 * s, y - 12 * s), (x - 11 * s, y - 12 * s)],
           fill=color)
    c.line([(x - 6 * s, y - 12 * s), (x - 10 * s, y)], BLACK, 3)
    c.line([(x + 6 * s, y - 12 * s), (x + 10 * s, y)], BLACK, 3)
    c.line([(x + 14 * s, y - 36 * s), (x + 28 * s, y - 28 * s)], BLACK, 3)


def ricky(c, x, y, s=1.0, angry=True):
    """Ricky doodle: red shirt, slicked black hair, goatee."""
    guy(c, x, y, RED, s)
    c.poly([(x - 11 * s, y - 56 * s), (x + 11 * s, y - 58 * s), (x + 9 * s, y - 64 * s), (x - 9 * s, y - 63 * s)],
           fill=BLACK)
    c.blob(x, y - 44 * s, 4 * s, 3 * s, fill=BLACK, outline=BLACK, w=1)
    if angry:
        c.line([(x - 7 * s, y - 56 * s), (x - 2 * s, y - 53 * s)], BLACK, 2)
        c.line([(x + 7 * s, y - 56 * s), (x + 2 * s, y - 53 * s)], BLACK, 2)


def fist(c, x, y, s=1.0):
    c.blob(x, y, 10 * s, 8 * s, fill=PINK)
    for k in (-4, 0, 4):
        c.line([(x + k * s, y - 6 * s), (x + k * s, y - 1 * s)], BLACK, 1)


def money_bag(c, x, y, s=1.0):
    c.blob(x, y, 16 * s, 14 * s, fill=TAN)
    c.poly([(x - 6 * s, y - 13 * s), (x + 6 * s, y - 13 * s), (x + 3 * s, y - 20 * s), (x - 3 * s, y - 20 * s)], fill=TAN)
    c.text(x - 6 * s, y - 10 * s, "$", GREEN, int(18 * s))


def flame(c, x, y, s=1.0):
    c.poly([(x, y - 30 * s), (x + 12 * s, y - 8 * s), (x + 8 * s, y + 4 * s), (x - 8 * s, y + 4 * s), (x - 12 * s, y - 8 * s)],
           fill=ORANGE, outline=RED)
    c.poly([(x, y - 14 * s), (x + 5 * s, y - 2 * s), (x, y + 3 * s), (x - 5 * s, y - 2 * s)], fill=YELLOW, outline=YELLOW, w=1)


def haymaker(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    ricky(c, 70, 165)
    fist(c, 140, 100, 1.4)
    c.enemy(185, 110, 1.1, scared=True)
    c.star(160, 80, 12)
    c.text(150, 20, "POW!", RED, 28, outline=BLACK)


def big_plan(c):
    c.poly([(110, 25), (235, 25), (235, 120), (110, 120)], fill=GREEN, outline=BROWN, w=4)
    c.text(120, 32, "PLAN:", WHITE, 16)
    c.text(120, 55, "1. ???", WHITE, 14)
    c.text(120, 75, "2. $$$", YELLOW, 14)
    c.arrow(200, 70, 220, 105, WHITE, 2)
    c.line([(0, 168), (250, 166)], GREEN, 3)
    ricky(c, 60, 165, angry=False)
    c.shield(170, 150, 0.8)


def shove(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    ricky(c, 70, 165)
    fist(c, 115, 125)
    fist(c, 118, 140)
    c.enemy(175, 135, 1.0, scared=True)
    c.arrow(195, 100, 235, 100, RED)
    c.text(10, 15, "get outta here", BLACK, 14)


def flip_out(c):
    c.line([(0, 175), (250, 173)], GREEN, 3)
    ricky(c, 110, 140)
    for _ in range(14):
        x, y = c.r.uniform(40, 200), c.r.uniform(30, 120)
        c.line([(x, y), (x + c.r.uniform(-15, 15), y + c.r.uniform(-15, 15))], RED, 2)
    c.text(10, 10, "x2", RED, 30, outline=BLACK)


def cool_down(c):
    c.bucket(5, 5, SKY)
    c.line([(0, 168), (250, 166)], GREEN, 3)
    ricky(c, 70, 165, angry=False)
    c.poly([(140, 70), (190, 60), (205, 110), (155, 120)], fill=WHITE, outline=BLUE)
    c.poly([(150, 75), (170, 72), (175, 90), (155, 93)], fill=SKY, outline=SKY, w=1)
    c.shield(200, 140, 0.8)
    c.text(10, 15, "chill...", BLUE, 20)


def fistfight(c):
    c.cloud(125, 95, 1.9, TAN)
    for x, y in ((80, 60), (170, 70), (110, 130), (160, 125)):
        fist(c, x, y, 1.1)
    for x, y in ((60, 110), (195, 105), (130, 50)):
        c.star(x, y, 9)
    c.text(10, 160, "WHAP WHAP", RED, 16, outline=BLACK)


def worked_up(c):
    c.bucket(5, 5, PINK)
    c.line([(0, 168), (250, 166)], GREEN, 3)
    ricky(c, 125, 165)
    for k in (-1, 0, 1):
        c.line([(125 + k * 14, 85), (125 + k * 18, 55), (125 + k * 12, 35)], GRAY, 3)
    c.text(170, 120, "-3 HP", RED, 18, outline=BLACK)
    c.text(15, 20, "GRRRR", RED, 22, outline=BLACK)


def trash_talk(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    ricky(c, 55, 165)
    c.blob(150, 55, 75, 35, fill=WHITE)
    c.poly([(95, 80), (80, 105), (110, 82)], fill=WHITE, outline=BLACK)
    c.text(102, 38, "#@%!&", RED, 26, outline=BLACK)
    c.enemy(195, 145, 0.9, scared=True)
    c.drops(195, 130, 4, 8, SKY)


def blow_up(c):
    for r, col in ((80, ORANGE), (55, YELLOW), (30, WHITE)):
        c.blob(125, 95, r, r * 0.75, fill=col, outline=RED, lumpy=0.35, n=28)
    for x in (55, 125, 195):
        c.enemy(x, 165, 0.6, scared=True)
    c.text(70, 80, "KABLAM", RED, 22, outline=BLACK)


def bad_idea(c):
    c.blob(120, 75, 35, 40, fill=YELLOW, outline=BLACK)
    c.poly([(105, 112), (135, 112), (132, 130), (108, 130)], fill=GRAY)
    c.line([(95, 50), (145, 100)], RED, 5)
    c.line([(145, 50), (95, 100)], RED, 5)
    c.bolt(195, 140, 1.3)
    c.text(15, 150, "uh oh", BLACK, 20)


def about_to_snap(c):
    c.poly([(110, 20), (140, 20), (140, 150), (110, 150)], fill=WHITE)
    c.blob(125, 160, 20, fill=RED)
    c.poly([(116, 32), (134, 32), (134, 150), (116, 150)], fill=RED, outline=RED, w=1)
    for i in range(10):
        c.line([(140, 30 + i * 12), (150, 30 + i * 12)], BLACK, 1)
    c.text(160, 20, "9/10", RED, 24, outline=BLACK)
    c.text(10, 60, "dont.", BLACK, 18)


def seeing_red(c):
    c.bucket(5, 5, RED)
    c.line([(0, 168), (250, 166)], MAROON, 3)
    ricky(c, 90, 165)
    c.line([(104, 129), (130, 105), (122, 88)], BLACK, 6)
    c.blob(122, 85, 9, fill=PINK)
    c.text(150, 40, "+STR", YELLOW, 28, outline=BLACK)


def grudge(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    ricky(c, 60, 165)
    c.enemy(185, 120, 1.2)
    c.arrow(165, 95, 85, 95, PURPLE)
    c.arrow(85, 130, 165, 130, RED)
    c.text(95, 30, "oh yeah?", RED, 20, outline=BLACK)


def total_meltdown(c):
    c.bucket(5, 5, ORANGE)
    c.poly([(40, 180), (100, 70), (150, 70), (210, 180)], fill=BROWN)
    c.blob(125, 60, 40, 25, fill=RED, lumpy=0.4)
    for k in range(5):
        c.line([(105 + k * 10, 75), (95 + k * 14, 140 + c.r.uniform(0, 30))], RED, 4)
    c.spray(125, 30, 30, GRAY, 120)
    c.text(10, 10, "MELTDOWN", RED, 22, outline=BLACK)


def hot_streak(c):
    c.line([(0, 170), (250, 168)], GREEN, 3)
    for x in range(25, 250, 45):
        flame(c, x, 160, 1.2)
    ricky(c, 125, 120, angry=False)
    c.text(10, 10, "on fire", ORANGE, 22, outline=BLACK)


def the_big_score(c):
    for x, y in ((60, 150), (100, 160), (150, 155), (195, 150), (125, 130)):
        money_bag(c, x, y, 1.1)
    fist(c, 125, 60, 2.2)
    c.text(10, 10, "BIG SCORE", GREEN, 24, outline=BLACK)


# ---- Julian ----

def julian(c, x, y, s=1.0, cup=True):
    """Julian doodle: black t-shirt, gold chain, slicked black hair, goatee, rum & coke in hand."""
    guy(c, x, y, BLACK, s)
    c.poly([(x - 11 * s, y - 56 * s), (x + 11 * s, y - 58 * s), (x + 10 * s, y - 66 * s), (x - 9 * s, y - 64 * s)],
           fill=BLACK)
    c.blob(x + 1 * s, y - 44 * s, 5 * s, 4 * s, fill=BLACK, outline=BLACK, w=1)
    c.line([(x - 8 * s, y - 39 * s), (x, y - 30 * s), (x + 8 * s, y - 39 * s)], YELLOW, 2)
    if cup:
        drink(c, x + 31 * s, y - 34 * s, 0.7 * s)


def drink(c, x, y, s=1.0, spilled=False):
    """A clear plastic cup of rum & coke with ice."""
    if spilled:
        c.poly([(x - 12 * s, y + 6 * s), (x + 12 * s, y - 2 * s), (x + 14 * s, y + 6 * s), (x - 10 * s, y + 14 * s)],
               fill=WHITE)
        c.blob(x + 28 * s, y + 14 * s, 22 * s, 5 * s, fill=BROWN, outline=MAROON, lumpy=0.3)
        return
    c.poly([(x - 11 * s, y - 14 * s), (x + 11 * s, y - 14 * s), (x + 8 * s, y + 14 * s), (x - 8 * s, y + 14 * s)],
           fill=WHITE)
    c.poly([(x - 9 * s, y - 6 * s), (x + 9 * s, y - 6 * s), (x + 7 * s, y + 12 * s), (x - 7 * s, y + 12 * s)],
           fill=BROWN, outline=MAROON, w=1)
    for dx, dy in ((-4, -3), (3, 1)):
        c.poly([(x + (dx - 3) * s, y + (dy - 3) * s), (x + (dx + 3) * s, y + (dy - 3) * s),
                (x + (dx + 3) * s, y + (dy + 3) * s), (x + (dx - 3) * s, y + (dy + 3) * s)], fill=SKY, outline=WHITE, w=1)


def chain(c, x0, y0, x1, y1, links=7):
    for i in range(links):
        t = i / max(1, links - 1)
        cx, cy = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t + math.sin(t * math.pi) * 10
        if i % 2:
            c.blob(cx, cy, 6, 4, fill=None, outline=GRAY, w=2)
        else:
            c.blob(cx, cy, 4, 6, fill=None, outline=SILVER, w=2)


def chain_whip(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    julian(c, 60, 165)
    chain(c, 75, 128, 175, 95, 9)
    c.enemy(195, 115, 1.1, scared=True)
    c.text(140, 20, "SNAP", GRAY, 28, outline=BLACK)


def pour_one(c):
    c.bucket(5, 5, TAN)
    c.poly([(100, 25), (130, 25), (128, 60), (102, 60)], fill=BROWN, outline=BLACK)
    c.poly([(108, 10), (122, 10), (122, 25), (108, 25)], fill=BROWN, outline=BLACK)
    c.line([(125, 62), (128, 105)], MAROON, 4)
    drink(c, 128, 130, 1.8)
    c.text(10, 150, "pour one", MAROON, 22, outline=BLACK)


def steady_hand(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    julian(c, 70, 165, cup=False)
    drink(c, 120, 100, 1.4)
    c.shield(190, 120, 1.0)
    c.text(10, 15, "not a drop", BLACK, 18)


def cool_customer(c):
    c.bucket(5, 5, SKY)
    c.line([(0, 168), (250, 166)], BLUE, 3)
    julian(c, 90, 165)
    c.poly([(78, 107), (102, 107), (102, 113), (78, 113)], fill=BLACK)
    c.shield(185, 120, 1.1, SILVER)
    c.text(10, 10, "cool.", BLUE, 26, outline=BLACK)


def top_up(c):
    drink(c, 125, 110, 2.6)
    c.arrow(60, 40, 105, 70, ORANGE)
    c.text(150, 20, "+1", ORANGE, 30, outline=BLACK)
    c.text(10, 150, "top up", BLACK, 20)


def chain_sweep(c):
    c.line([(0, 170), (250, 168)], GREEN, 3)
    julian(c, 125, 165)
    for a in range(0, 360, 30):
        r = 70
        x, y = 125 + math.cos(math.radians(a)) * r, 100 + math.sin(math.radians(a)) * r * 0.45
        c.blob(x, y, 5, 4, fill=None, outline=GRAY, w=2)
    for x in (30, 220):
        c.enemy(x, 120, 0.7, scared=True)
    c.text(10, 10, "WHOOSH", GRAY, 22, outline=BLACK)


def body_check(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    julian(c, 100, 165)
    c.enemy(170, 115, 1.0, scared=True)
    c.star(140, 95, 12)
    c.text(10, 15, "OOF", RED, 28, outline=BLACK)


def got_your_back(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    guy(c, 170, 165, RED)
    julian(c, 70, 165)
    c.shield(170, 70, 0.9)
    c.shield(70, 70, 0.9)
    c.text(10, 10, "I got you", BLACK, 20)


def mean_drunk(c):
    c.bucket(5, 5, MAROON)
    c.line([(0, 168), (250, 166)], BLACK, 3)
    julian(c, 80, 165, cup=False)
    drink(c, 120, 158, 1.0, spilled=True)
    c.line([(73, 112), (78, 109)], RED, 2)
    c.text(140, 30, "+STR", YELLOW, 28, outline=BLACK)


def down_it(c):
    c.bucket(5, 5, YELLOW)
    c.blob(110, 90, 28, fill=PINK)
    c.poly([(84, 70), (136, 68), (134, 58), (86, 60)], fill=BLACK)
    c.poly([(125, 85), (165, 55), (175, 70), (135, 100)], fill=WHITE)
    c.poly([(130, 88), (160, 66), (166, 74), (136, 96)], fill=BROWN, outline=MAROON, w=1)
    c.bolt(190, 140, 1.3)
    c.text(10, 145, "glug glug", MAROON, 20)


def chain_lash(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    julian(c, 55, 165)
    chain(c, 70, 128, 160, 70, 8)
    c.enemy(190, 120, 1.1, scared=True)
    c.drops(190, 100, 4, 10, SKY)
    c.text(150, 20, "weak", PURPLE, 20, outline=BLACK)


def planned_it_out(c):
    c.poly([(30, 20), (220, 20), (220, 140), (30, 140)], fill=WHITE, outline=BLUE, w=3)
    for y in range(40, 140, 16):
        c.line([(35, y), (215, y)], SKY, 1)
    c.text(45, 25, "THE PLAN", NAVY, 18)
    c.text(45, 55, "1. block", BLACK, 14)
    c.text(45, 75, "2. block again", BLACK, 14)
    c.text(45, 95, "3. drink", MAROON, 14)
    drink(c, 200, 160, 1.0)


def cheers(c):
    c.bucket(5, 5, TAN)
    drink(c, 100, 90, 2.0)
    drink(c, 150, 90, 2.0)
    for x, y in ((125, 45), (110, 35), (140, 35)):
        c.star(x, y, 7)
    c.text(65, 145, "CHEERS", ORANGE, 26, outline=BLACK)


def steady_pour(c):
    c.bucket(5, 5, TAN)
    for i, x in enumerate((50, 100, 150, 200)):
        drink(c, x, 120, 1.3)
    c.arrow(30, 60, 220, 60, MAROON)
    c.text(10, 10, "never empty", MAROON, 20, outline=BLACK)


def last_call(c):
    c.bucket(5, 5, NAVY)
    c.moon(200, 35)
    c.poly([(30, 120), (220, 120), (220, 135), (30, 135)], fill=BROWN)
    drink(c, 90, 100, 1.4)
    fist(c, 160, 90, 1.8)
    c.text(10, 145, "LAST CALL", YELLOW, 26, outline=BLACK)


def cool_head(c):
    c.bucket(5, 5, SKY)
    c.shield(85, 95, 1.6)
    c.shield(165, 95, 1.6)
    c.text(112, 75, "x2", NAVY, 30, outline=WHITE)
    c.text(10, 155, "stick to the plan", BLACK, 16)


# ---- Bubbles ----

def bubbles(c, x, y, s=1.0):
    """Bubbles doodle: plaid blue shirt, blond hair, huge round glasses."""
    guy(c, x, y, TEAL, s)
    for k in (-8, 0, 8):
        c.line([(x + k * s, y - 40 * s), (x + k * s, y - 12 * s)], NAVY, 1)
    c.line([(x - 13 * s, y - 28 * s), (x + 12 * s, y - 28 * s)], NAVY, 1)
    c.poly([(x - 11 * s, y - 57 * s), (x + 11 * s, y - 58 * s), (x + 10 * s, y - 64 * s), (x - 10 * s, y - 64 * s)],
           fill=YELLOW, outline=ORANGE, w=1)
    for dx in (-5, 5):
        c.blob(x + dx * s, y - 52 * s, 5 * s, fill=WHITE, outline=BLACK, w=2, lumpy=0.05)
        c.d.point((x + dx * s, y - 52 * s), fill=BLACK)


def kitty(c, x, y, s=1.0, color=SILVER, mad=False):
    c.blob(x, y, 11 * s, 8 * s, fill=color, outline=BLACK, w=1)
    c.blob(x + 9 * s, y - 8 * s, 6 * s, fill=color, outline=BLACK, w=1)
    c.poly([(x + 5 * s, y - 12 * s), (x + 6 * s, y - 18 * s), (x + 9 * s, y - 13 * s)], fill=color, outline=BLACK, w=1)
    c.poly([(x + 10 * s, y - 13 * s), (x + 13 * s, y - 18 * s), (x + 14 * s, y - 11 * s)], fill=color, outline=BLACK, w=1)
    c.line([(x - 11 * s, y - 2 * s), (x - 18 * s, y - 10 * s)], BLACK, 2)
    c.d.point([(x + 7 * s, y - 9 * s), (x + 11 * s, y - 9 * s)], fill=RED if mad else BLACK)


def wrench(c, x0, y0, x1, y1):
    c.line([(x0, y0), (x1, y1)], GRAY, 5)
    c.blob(x1, y1, 7, fill=GRAY, outline=BLACK, w=1)
    c.blob(x1 + 3, y1 - 3, 3, fill=WHITE, outline=WHITE, w=1)


def wrench_whack(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    bubbles(c, 70, 165)
    wrench(c, 95, 130, 140, 90)
    c.enemy(180, 115, 1.1, scared=True)
    kitty(c, 40, 160, 0.9)
    c.text(150, 20, "CLONK", GRAY, 26, outline=BLACK)


def here_kitty(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    bubbles(c, 70, 165)
    c.shield(70, 60, 0.7)
    kitty(c, 170, 155, 1.2, ORANGE)
    c.text(120, 20, "psss psss", NAVY, 20)


def rescue_mission(c):
    c.bucket(5, 5, SKY)
    c.poly([(60, 60), (190, 60), (190, 150), (60, 150)], fill=BROWN)
    c.line([(60, 60), (125, 25), (190, 60)], BLACK, 3)
    kitty(c, 100, 140, 1.0, ORANGE)
    kitty(c, 150, 140, 1.0, SILVER)
    c.text(10, 160, "they're safe now", NAVY, 16)


def cat_nap(c):
    c.bucket(5, 5, NAVY)
    c.moon(210, 35)
    for i, x in enumerate((50, 95, 140, 185)):
        kitty(c, x, 140, 1.0, (ORANGE, SILVER, BROWN, WHITE)[i])
    c.shield(125, 80, 1.1)
    c.text(10, 10, "zzz", WHITE, 26)


def cart_crash(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    c.poly([(40, 100), (130, 100), (120, 140), (50, 140)], fill=SILVER, outline=GRAY)
    for k in range(5):
        c.line([(55 + k * 16, 102), (55 + k * 14, 138)], GRAY, 1)
    c.blob(60, 152, 7, fill=BLACK)
    c.blob(115, 152, 7, fill=BLACK)
    kitty(c, 90, 95, 0.8, ORANGE)
    c.enemy(185, 120, 1.1, scared=True)
    c.star(150, 100, 12)
    c.text(10, 15, "CRASH", RED, 28, outline=BLACK)


def patch_job(c):
    c.bucket(5, 5, TAN)
    c.shield(125, 95, 2.0)
    c.poly([(105, 70), (150, 75), (145, 95), (100, 90)], fill=WHITE, outline=GRAY)
    c.line([(100, 80), (150, 85)], GRAY, 1)
    wrench(c, 170, 160, 210, 120)
    c.text(10, 10, "good as new", BLACK, 18)


def spanner_tap(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    wrench(c, 60, 150, 140, 90)
    c.enemy(180, 110, 1.0)
    c.text(150, 30, "tink", GRAY, 20, outline=BLACK)


def kitty_treats(c):
    c.bucket(5, 5, PINK)
    c.poly([(70, 40), (150, 40), (155, 120), (65, 120)], fill=YELLOW, outline=ORANGE)
    c.text(78, 60, "TREATS", RED, 18)
    for x, y in ((170, 120), (185, 130), (160, 140)):
        c.blob(x, y, 4, fill=BROWN, outline=MAROON, w=1)
    kitty(c, 200, 160, 1.0, ORANGE)


def sharp_claws(c):
    c.bucket(5, 5, MAROON)
    for k in range(4):
        c.line([(60 + k * 30, 30), (90 + k * 30, 160)], WHITE, 4)
    kitty(c, 200, 150, 1.4, SILVER, mad=True)
    c.text(10, 160, "+DMG", YELLOW, 22, outline=BLACK)


def overprotective(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    guy(c, 60, 165, RED)
    bubbles(c, 120, 165)
    kitty(c, 170, 155, 1.0, ORANGE, mad=True)
    kitty(c, 210, 155, 1.0, SILVER, mad=True)
    c.text(10, 10, "back off!", RED, 22, outline=BLACK)


def catfight(c):
    c.cloud(125, 95, 2.0, SILVER)
    for x, y in ((80, 70), (170, 75), (110, 120), (160, 125)):
        kitty(c, x, y, 0.9, ORANGE, mad=True)
    c.text(10, 160, "REOWWR", RED, 20, outline=BLACK)


def hiss(c):
    c.bucket(5, 5, YELLOW)
    kitty(c, 80, 120, 2.2, SILVER, mad=True)
    c.text(140, 40, "HSSSS", PURPLE, 28, outline=BLACK)
    c.enemy(200, 140, 0.8, scared=True)


def sic_em(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    bubbles(c, 50, 165)
    for k, x in enumerate((110, 140, 170)):
        kitty(c, x, 150 - k * 15, 0.8, ORANGE, mad=True)
        c.arrow(x + 10, 140 - k * 15, x + 40, 110 - k * 15, RED, 2)
    c.enemy(215, 80, 0.9, scared=True)
    c.text(10, 10, "get 'em!", RED, 22, outline=BLACK)


def crazy_cat_man(c):
    c.line([(0, 170), (250, 168)], GREEN, 3)
    bubbles(c, 125, 150)
    for i, (x, y) in enumerate(((40, 165), (75, 160), (175, 160), (210, 165), (60, 60), (195, 60), (125, 40))):
        kitty(c, x, y, 0.8, (ORANGE, SILVER, BROWN, WHITE)[i % 4])


def full_house(c):
    c.bucket(5, 5, TAN)
    for i in range(7):
        x, y = 35 + (i % 4) * 60, 80 + (i // 4) * 60
        kitty(c, x, y, 0.9, (ORANGE, SILVER, BROWN, WHITE)[i % 4])
    c.text(10, 10, "7/7", NAVY, 26, outline=WHITE)


def stampede(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    for i in range(9):
        kitty(c, 30 + i * 22, 150 - (i % 3) * 18, 0.8, (ORANGE, SILVER, BROWN)[i % 3], mad=True)
    c.spray(125, 150, 60, BROWN, 120)
    c.text(10, 10, "STAMPEDE", RED, 26, outline=BLACK)


# ---- J-Roc ----

def jroc(c, x, y, s=1.0, mic=True):
    """J-Roc doodle: blue basketball jersey with a 30, camo cap on backwards, chain."""
    guy(c, x, y, BLUE, s)
    c.text(x - 8 * s, y - 37 * s, "30", WHITE, int(11 * s))
    c.poly([(x - 11 * s, y - 58 * s), (x + 11 * s, y - 58 * s), (x + 9 * s, y - 66 * s), (x - 9 * s, y - 66 * s)],
           fill=GREEN, outline=BLACK, w=1)
    c.poly([(x - 11 * s, y - 59 * s), (x - 20 * s, y - 58 * s), (x - 18 * s, y - 62 * s), (x - 10 * s, y - 63 * s)],
           fill=GREEN, outline=BLACK, w=1)
    c.d.point([(x - 3 * s, y - 62 * s), (x + 4 * s, y - 64 * s)], fill=BROWN)
    c.line([(x - 6 * s, y - 40 * s), (x, y - 32 * s), (x + 6 * s, y - 40 * s)], SILVER, 1)
    if mic:
        micro(c, x + 30 * s, y - 32 * s, 0.8 * s)


def micro(c, x, y, s=1.0):
    c.line([(x, y), (x + 8 * s, y - 12 * s)], BLACK, max(2, int(4 * s)))
    c.blob(x + 10 * s, y - 16 * s, 6 * s, fill=SILVER, outline=BLACK, w=1)


def boombox(c, x, y, s=1.0):
    c.poly([(x - 30 * s, y - 16 * s), (x + 30 * s, y - 16 * s), (x + 30 * s, y + 16 * s), (x - 30 * s, y + 16 * s)],
           fill=GRAY)
    c.line([(x - 18 * s, y - 16 * s), (x - 14 * s, y - 26 * s), (x + 14 * s, y - 26 * s), (x + 18 * s, y - 16 * s)],
           BLACK, 2)
    for dx in (-17, 17):
        c.blob(x + dx * s, y + 2 * s, 10 * s, fill=BLACK, outline=SILVER, w=2)
    c.poly([(x - 6 * s, y - 8 * s), (x + 6 * s, y - 8 * s), (x + 6 * s, y + 4 * s), (x - 6 * s, y + 4 * s)], fill=SILVER)


def notes(c, x, y, n=4, color=PURPLE):
    for i in range(n):
        nx, ny = x + i * 22 + c.j(4), y + (i % 2) * 12 + c.j(4)
        c.blob(nx, ny, 5, 4, fill=color, outline=BLACK, w=1)
        c.line([(nx + 4, ny), (nx + 4, ny - 16)], BLACK, 2)
        c.line([(nx + 4, ny - 16), (nx + 11, ny - 12)], BLACK, 2)


def mic_drop(c):
    c.bucket(5, 5, PURPLE)
    c.line([(0, 168), (250, 166)], BLACK, 3)
    micro(c, 125, 140, 2.0)
    for k in (-1, 1):
        c.line([(125 + k * 20, 160), (125 + k * 40, 150)], YELLOW, 2)
    c.text(10, 10, "MIC DROP", YELLOW, 28, outline=BLACK)


def hype_up(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    jroc(c, 80, 165)
    c.shield(170, 120, 1.0)
    notes(c, 120, 50, 4)
    c.text(10, 10, "yo yo", PURPLE, 22, outline=BLACK)


def ad_lib(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    jroc(c, 70, 165)
    c.blob(160, 60, 55, 25, fill=WHITE)
    c.text(120, 48, "uh, yeah", PURPLE, 18)
    c.enemy(195, 140, 0.8, scared=True)


def backup_dancer(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    for x in (60, 125, 190):
        guy(c, x, 165, PINK)
        c.line([(x - 14, 130), (x - 26, 112)], BLACK, 3)
    c.text(10, 10, "and a 5 6 7 8", BLACK, 16)


def double_time(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    jroc(c, 60, 165, mic=False)
    fist(c, 120, 100)
    fist(c, 140, 125)
    c.enemy(195, 115, 1.0, scared=True)
    c.text(150, 20, "x2", RED, 30, outline=BLACK)


def diss_track(c):
    c.bucket(5, 5, BLACK)
    boombox(c, 70, 120, 1.3)
    c.text(120, 30, "#@%!", RED, 28, outline=WHITE)
    c.enemy(195, 130, 1.0, scared=True)
    c.drops(195, 112, 4, 8, SKY)


def keep_it_moving(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    jroc(c, 90, 165)
    c.arrow(30, 140, 60, 140, PURPLE)
    c.arrow(130, 140, 220, 140, PURPLE)
    c.shield(190, 90, 0.9)


def pump_it_up(c):
    c.bucket(5, 5, PURPLE)
    boombox(c, 125, 120, 2.0)
    for k in (-1, 1):
        for r in (55, 70):
            c.line([(125 + k * r, 90), (125 + k * (r + 8), 120), (125 + k * r, 150)], YELLOW, 2)
    c.text(10, 10, "LOUDER", YELLOW, 26, outline=BLACK)


def on_beat(c):
    c.bucket(5, 5, SKY)
    notes(c, 40, 70, 5, NAVY)
    c.shield(190, 130, 1.0)
    c.text(10, 150, "on beat", NAVY, 22)


def hype_man(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    jroc(c, 60, 165)
    guy(c, 125, 165, ORANGE)
    c.line([(139, 129), (150, 110)], BLACK, 3)
    c.enemy(205, 125, 0.9, scared=True)
    c.text(100, 20, "YEAH!!", ORANGE, 26, outline=BLACK)


def drop_the_beat(c):
    c.bucket(5, 5, NAVY)
    boombox(c, 125, 70, 1.6)
    for r in (40, 65, 90):
        c.blob(125, 70, r * 1.4, r * 0.7, fill=None, outline=PURPLE, w=2, lumpy=0.05)
    for x in (45, 125, 205):
        c.enemy(x, 160, 0.6, scared=True)


def fade_out(c):
    c.bucket(5, 5, PURPLE)
    for i, col in enumerate((BLACK, GRAY, SILVER)):
        guy(c, 60 + i * 55, 165, col)
    c.shield(200, 80, 1.0)
    c.text(10, 10, "peace out", WHITE, 22)


def the_hook(c):
    c.bucket(5, 5, TAN)
    c.line([(125, 0), (125, 100)], GRAY, 3)
    c.line([(125, 100), (125, 125), (105, 125), (102, 110)], GRAY, 4)
    notes(c, 30, 140, 4, PURPLE)
    c.card(200, 70, 1.6)
    c.card(215, 85, 1.6)


def platinum_record(c):
    c.bucket(5, 5, MAROON)
    c.blob(125, 95, 65, fill=SILVER, outline=BLACK, w=3, lumpy=0.03)
    for r in (50, 35):
        c.blob(125, 95, r, fill=None, outline=GRAY, w=1, lumpy=0.03)
    c.blob(125, 95, 15, fill=PURPLE, outline=BLACK, w=2, lumpy=0.03)
    c.text(10, 10, "PLATINUM", WHITE, 22, outline=BLACK)


def grand_finale(c):
    c.bucket(5, 5, BLACK)
    jroc(c, 125, 165)
    for x in (30, 70, 180, 220):
        c.line([(x, 0), (125 + (x - 125) * 0.3, 165)], YELLOW, 2)
    c.spray(125, 50, 60, YELLOW, 120)
    c.text(10, 10, "ENCORE", YELLOW, 26, outline=RED)


def in_the_zone(c):
    c.bucket(5, 5, PURPLE)
    jroc(c, 125, 150, mic=False)
    c.poly([(105, 103), (145, 103), (145, 109), (105, 109)], fill=BLACK)
    c.spiral(125, 95, 80, PINK, 2.5)
    c.text(10, 160, "in the zone", WHITE, 20)


# ---------------------------------------------------------------- Strike / Defend
# Plain colored stick figures (guy) with each character's props, not the character doodles.

def _ground(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)


def strike_ricky(c):
    _ground(c)
    guy(c, 70, 165, RED)
    c.line([(84, 129), (128, 108)], BLACK, 3)
    fist(c, 136, 104, 1.3)
    flame(c, 120, 96, 0.6)
    c.enemy(190, 112, 1.1, scared=True)
    c.slash(190, 108)
    c.star(162, 84, 10)


def defend_ricky(c):
    _ground(c)
    guy(c, 80, 165, RED)
    c.shield(130, 112, 1.5)
    flame(c, 130, 116, 0.55)
    c.enemy(205, 120, 0.9)
    c.line([(186, 118), (160, 114)], BLACK, 2)


def hothead_strike(c):
    _ground(c)
    guy(c, 70, 165, RED)
    flame(c, 62, 99, 0.6)
    flame(c, 79, 97, 0.5)
    c.line([(84, 129), (128, 108)], BLACK, 3)
    fist(c, 138, 104, 1.5)
    flame(c, 138, 92, 0.5)
    c.enemy(195, 114, 1.1, scared=True)
    c.slash(195, 110)
    c.text(20, 18, "GRR!", RED, 26, outline=BLACK)


def square_up(c):
    _ground(c)
    guy(c, 85, 165, RED)
    c.line([(99, 129), (120, 120)], BLACK, 3)
    fist(c, 124, 120, 0.9)
    fist(c, 116, 106, 0.9)
    c.shield(160, 112, 1.3)
    flame(c, 85, 99, 0.45)
    c.enemy(210, 124, 0.8)
    c.text(26, 20, "C'MON!", RED, 22, outline=BLACK)


def strike_julian(c):
    _ground(c)
    guy(c, 70, 165, YELLOW)
    drink(c, 46, 126, 0.8)
    c.line([(84, 129), (128, 108)], BLACK, 3)
    fist(c, 136, 104, 1.3)
    c.enemy(190, 112, 1.1, scared=True)
    c.slash(190, 108)


def steady_strike(c):
    _ground(c)
    guy(c, 70, 165, YELLOW)
    drink(c, 44, 124, 0.8)
    c.line([(84, 129), (128, 108)], BLACK, 3)
    fist(c, 136, 104, 1.3)
    c.shield(70, 72, 0.6)
    c.enemy(192, 112, 1.1, scared=True)
    c.slash(192, 108)
    c.text(150, 18, "easy.", BLACK, 20)


def keep_it_level(c):
    _ground(c)
    guy(c, 80, 165, YELLOW)
    drink(c, 108, 128, 0.8)
    # a carpenter's level, bubble dead centre
    c.poly([(130, 60), (232, 60), (232, 78), (130, 78)], fill=YELLOW, outline=BLACK)
    c.poly([(170, 63), (192, 63), (192, 75), (170, 75)], fill=GREEN, outline=BLACK, w=1)
    c.blob(181, 69, 4, 3, fill=WHITE, outline=WHITE, w=1)
    c.shield(150, 118, 1.1)
    c.text(20, 18, "chill.", BLACK, 22)


def defend_julian(c):
    _ground(c)
    guy(c, 80, 165, YELLOW)
    drink(c, 108, 128, 0.8)
    c.shield(140, 104, 1.3)
    for k in range(3):
        c.star(176 + k * 14, 70 + k * 12, 6)
    c.enemy(210, 120, 0.9, scared=True)


def strike_bubbles(c):
    _ground(c)
    guy(c, 60, 165, SKY)
    kitty(c, 120, 150, 1.4, ORANGE, mad=True)
    c.enemy(190, 112, 1.1, scared=True)
    c.slash(184, 110, color=MAROON)
    c.slash(196, 116, color=MAROON)


def wake_the_kitties(c):
    _ground(c)
    guy(c, 60, 165, SKY)
    c.line([(74, 129), (118, 106)], BLACK, 3)
    fist(c, 124, 104, 1.2)
    c.enemy(192, 112, 1.1, scared=True)
    c.slash(192, 108)
    kitty(c, 30, 158, 0.9, ORANGE)
    c.text(14, 104, "!", RED, 24)
    c.text(110, 16, "meow?", BLACK, 20)


def litter_shield(c):
    _ground(c)
    guy(c, 70, 165, SKY)
    c.shield(140, 108, 1.4, color=TAN)
    kitty(c, 140, 76, 0.8, BLACK)
    kitty(c, 186, 156, 0.9, ORANGE)
    kitty(c, 214, 158, 0.8, SILVER)
    kitty(c, 30, 158, 0.8, WHITE)


def defend_bubbles(c):
    _ground(c)
    guy(c, 90, 165, SKY)
    c.shield(140, 110, 1.4, color=TAN)
    kitty(c, 62, 156, 1.0, ORANGE)
    kitty(c, 40, 158, 0.9, SILVER)
    kitty(c, 116, 158, 0.9, BLACK)


def strike_j_roc(c):
    _ground(c)
    guy(c, 70, 165, PURPLE)
    micro(c, 96, 128, 1.2)
    notes(c, 120, 70)
    c.line([(84, 129), (128, 108)], BLACK, 3)
    fist(c, 136, 104, 1.3)
    c.enemy(195, 112, 1.1, color=GREEN, scared=True)
    c.slash(195, 108)


def freestyle(c):
    _ground(c)
    guy(c, 70, 165, PURPLE)
    micro(c, 96, 128, 1.2)
    c.text(14, 16, "yo yo yo", PURPLE, 20)
    c.line([(84, 129), (128, 108)], BLACK, 3)
    fist(c, 136, 104, 1.3)
    c.card(150, 60, 1.0)
    c.arrow(150, 76, 110, 96, PURPLE, 2)
    c.enemy(198, 114, 1.1, color=GREEN, scared=True)
    c.slash(198, 110)


def rest_beat(c):
    _ground(c)
    guy(c, 70, 165, PURPLE)
    c.shield(130, 118, 1.2)
    boombox(c, 196, 140, 1.0)
    c.text(176, 92, "z z", GRAY, 22)
    c.text(14, 16, "...pause.", PURPLE, 20)


def defend_j_roc(c):
    _ground(c)
    guy(c, 70, 165, PURPLE)
    boombox(c, 140, 130, 1.3)
    notes(c, 166, 60, n=3)
    for r in (12, 22, 32):
        c.line([(176 + r, 112), (182 + r, 130), (176 + r, 148)], PURPLE, 2)


# ---------------------------------------------------------------- extra commons (2 per character)

def kick_the_door_in(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    c.poly([(150, 50), (190, 40), (195, 160), (155, 165)], fill=BROWN, outline=MAROON)
    c.blob(185, 105, 3, fill=YELLOW)
    ricky(c, 80, 165)
    c.line([(95, 140), (148, 120)], BLACK, 4)
    c.enemy(225, 140, 0.8, scared=True)
    c.enemy(210, 80, 0.7, scared=True)
    c.star(150, 115, 12)
    c.text(10, 15, "BOOM", RED, 28, outline=BLACK)


def smoke_break(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    ricky(c, 110, 165, angry=False)
    c.line([(128, 112), (146, 108)], WHITE, 4)
    c.blob(147, 108, 2, fill=ORANGE, outline=RED, w=1)
    for k in range(4):
        c.cloud(155 + k * 14, 95 - k * 18, 0.35 + k * 0.1, SILVER)
    c.shield(45, 110, 0.9)
    c.text(10, 15, "5 minutes", BLACK, 16)


def backhand(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    julian(c, 90, 165)
    c.arrow(105, 115, 160, 105, RED)
    c.enemy(185, 120, 1.0, scared=True)
    c.star(165, 100, 10)
    c.card(30, 30, 0.6)
    c.text(10, 10, "+1", BLACK, 16)


def business_plan(c):
    c.bucket(5, 5, TAN)
    c.poly([(40, 30), (170, 30), (170, 140), (40, 140)], fill=WHITE, outline=BLACK)
    c.line([(55, 120), (85, 95), (110, 105), (155, 50)], LIME, 3)
    c.arrow(140, 60, 158, 45, LIME)
    for y in (45, 60):
        c.line([(55, y), (110, y)], GRAY, 2)
    c.text(55, 145, "THE PLAN", NAVY, 18)
    c.card(190, 60, 0.6)
    c.card(205, 80, 0.6)


def hubcap_toss(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    bubbles(c, 60, 165)
    c.blob(140, 80, 18, fill=SILVER, outline=GRAY)
    c.blob(140, 80, 7, fill=GRAY, outline=BLACK, w=1)
    c.line([(95, 105), (120, 90)], GRAY, 2)
    c.enemy(185, 140, 0.7, scared=True)
    c.enemy(225, 125, 0.7, scared=True)
    c.text(10, 15, "FRISBEE", BLUE, 22, outline=BLACK)


def feeding_time(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    bubbles(c, 60, 165)
    c.blob(140, 158, 22, 7, fill=RED, outline=MAROON)
    for x in (130, 140, 150):
        c.blob(x, 154, 3, fill=BROWN, outline=MAROON, w=1)
    kitty(c, 115, 150, 0.7, ORANGE)
    kitty(c, 175, 150, 0.7, SILVER)
    kitty(c, 205, 150, 0.7, BLACK)
    c.text(10, 15, "din din", BLACK, 18)


def on_the_one(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    jroc(c, 80, 165)
    c.slash(170, 100, 1.0)
    c.enemy(190, 125, 1.0, scared=True)
    notes(c, 30, 40, 3)
    c.text(120, 15, "ONE!", RED, 26, outline=BLACK)


def sound_check(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    micro(c, 70, 90, 1.2)
    c.line([(70, 72), (70, 165)], BLACK, 3)
    boombox(c, 160, 140, 0.9)
    c.shield(200, 70, 0.8)
    c.text(10, 15, "check 1 2", BLACK, 18)


# ---------------------------------------------------------------- batch 1: 0-cost cards

def bottle_smash(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    ricky(c, 80, 165)
    c.poly([(120, 95), (132, 95), (134, 125), (118, 125)], fill=LIME, outline=GREEN)
    for x, y in ((150, 80), (165, 95), (145, 105), (170, 70)):
        c.poly([(x, y), (x + 8, y + 3), (x + 2, y + 9)], fill=SKY, outline=GREEN, w=1)
    c.enemy(195, 125, 0.9, scared=True)
    c.drops(70, 95, 4, 12, RED)
    c.text(10, 15, "SMASH", RED, 26, outline=BLACK)


def rough_night(c):
    c.bucket(5, 5, NAVY)
    c.moon(200, 35)
    c.star(40, 30, 5)
    c.star(120, 20, 4)
    c.line([(0, 168), (250, 166)], GREEN, 3)
    ricky(c, 110, 165)
    c.drops(100, 100, 5, 15, RED)
    flame(c, 160, 150, 0.7)
    c.text(10, 60, "ugh", WHITE, 20)


def heads_up(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    julian(c, 70, 165)
    guy(c, 170, 165, BLUE)
    c.shield(120, 70, 0.7)
    c.shield(200, 70, 0.7)
    c.text(10, 15, "HEADS UP", RED, 22, outline=BLACK)


def quick_sip(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    julian(c, 100, 165)
    c.bolt(170, 60, 1.0)
    c.text(10, 15, "just a sip", BLACK, 16)


def nuts_and_bolts(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    bubbles(c, 50, 165)
    for x, y in ((110, 70), (135, 95), (160, 60), (150, 120), (185, 85)):
        c.blob(x, y, 5, fill=SILVER, outline=GRAY, w=1)
    c.enemy(205, 140, 0.7, scared=True)
    c.enemy(225, 95, 0.6, scared=True)
    c.text(10, 15, "nuts & bolts", BLACK, 16)


def look_out_boys(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    bubbles(c, 70, 165)
    guy(c, 170, 165, RED)
    kitty(c, 120, 160, 0.6, ORANGE)
    c.shield(175, 60, 0.8)
    c.shield(70, 50, 0.8)
    c.text(10, 10, "LOOK OUT", RED, 20, outline=BLACK)


def beatbox(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    jroc(c, 80, 165, mic=False)
    notes(c, 120, 60, 3)
    c.enemy(195, 125, 0.9, scared=True)
    c.star(170, 110, 9)
    c.star(180, 135, 9)
    c.text(10, 15, "boots n cats", BLACK, 16)


def shout_out(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    jroc(c, 70, 165)
    for k in range(3):
        c.line([(110, 95 - k * 12), (150 + k * 20, 80 - k * 25)], PURPLE, 2)
    c.card(185, 110, 0.6)
    c.text(10, 15, "SHOUT OUT", PURPLE, 22, outline=BLACK)


# ---------------------------------------------------------------- batch 2: path 2 cores

def _g(c):
    c.line([(0, 168), (250, 166)], GREEN, 3)


def reckless_swing(c):
    _g(c); ricky(c, 70, 165)
    c.slash(160, 100, 1.3)
    c.enemy(195, 125, 1.0, scared=True)
    c.drops(60, 95, 4, 12, RED)
    c.text(10, 15, "WHATEVER", RED, 22, outline=BLACK)


def walk_it_off(c):
    _g(c); ricky(c, 90, 165, angry=False)
    c.shield(170, 100, 1.0)
    c.arrow(40, 150, 70, 150, BLACK)
    c.text(10, 15, "I'm fine", BLACK, 18)


def bar_brawl(c):
    _g(c)
    c.poly([(0, 120), (250, 120), (250, 130), (0, 130)], fill=BROWN, outline=MAROON)
    ricky(c, 60, 165)
    c.enemy(150, 140, 0.7, scared=True); c.enemy(200, 145, 0.7, scared=True); c.enemy(225, 95, 0.6, scared=True)
    c.star(120, 110, 10); c.star(180, 100, 10)
    c.text(10, 15, "BRAWL", RED, 26, outline=BLACK)


def thick_skull(c):
    c.bucket(5, 5, TAN)
    c.blob(125, 95, 55, 50, fill=PINK, outline=BLACK, w=3)
    c.line([(90, 85), (110, 85)], BLACK, 3); c.line([(140, 85), (160, 85)], BLACK, 3)
    c.line([(105, 125), (145, 125)], BLACK, 3)
    for x in (60, 190):
        c.star(x, 60, 10)
    c.text(10, 160, "THICK", MAROON, 22, outline=BLACK)


def last_legs(c):
    _g(c); ricky(c, 110, 165, angry=False)
    c.shield(60, 90, 1.1); c.shield(170, 90, 1.1)
    c.drops(110, 100, 4, 15, RED)
    c.text(10, 15, "not yet", BLACK, 18)


def nothing_to_lose(c):
    c.bucket(5, 5, MAROON)
    _g(c); ricky(c, 70, 165)
    flame(c, 40, 160, 0.8); flame(c, 110, 160, 0.8)
    c.slash(175, 95, 1.6, YELLOW)
    c.enemy(200, 125, 1.0, scared=True)
    c.text(10, 15, "NOTHING", YELLOW, 24, outline=BLACK)


def cover_fire(c):
    _g(c); julian(c, 60, 165)
    guy(c, 120, 165, BLUE)
    c.shield(120, 60, 0.7)
    c.arrow(80, 115, 175, 105, RED)
    c.enemy(205, 120, 0.9, scared=True)


def smooth_talk(c):
    _g(c); julian(c, 70, 165)
    c.cloud(140, 70, 0.8, WHITE)
    c.text(118, 62, "relax", NAVY, 16)
    c.enemy(200, 135, 0.8)
    c.drops(200, 100, 4, 15, SKY)


def team_meeting(c):
    c.bucket(5, 5, TAN)
    c.poly([(40, 110), (210, 110), (200, 135), (50, 135)], fill=BROWN, outline=MAROON)
    for x, col in ((60, BLACK), (110, RED), (160, TEAL), (200, BLUE)):
        guy(c, x, 108, col, 0.7)
    c.text(10, 15, "MEETING", NAVY, 24)


def lookout_duty(c):
    _g(c)
    c.poly([(150, 60), (200, 60), (200, 165), (150, 165)], fill=BROWN, outline=MAROON)
    julian(c, 175, 60, 0.7)
    guy(c, 60, 165, RED, 0.8)
    c.shield(60, 80, 0.6)
    c.text(10, 15, "on watch", BLACK, 18)


def designated_driver(c):
    _g(c)
    c.poly([(40, 120), (200, 120), (210, 150), (30, 150)], fill=RED, outline=MAROON)
    c.poly([(70, 95), (170, 95), (190, 120), (55, 120)], fill=SKY, outline=MAROON)
    c.blob(70, 155, 10, fill=BLACK); c.blob(170, 155, 10, fill=BLACK)
    c.shield(215, 70, 0.6)
    c.text(10, 15, "I'll drive", BLACK, 18)


def run_the_park(c):
    c.bucket(5, 5, SKY)
    _g(c)
    for x in (40, 200):
        c.poly([(x - 25, 165), (x + 25, 165), (x + 25, 120), (x - 25, 120)], fill=SILVER, outline=GRAY)
    julian(c, 120, 165)
    c.star(120, 40, 14)
    c.text(10, 10, "MY PARK", NAVY, 20)


def shed_walls(c):
    _g(c)
    c.poly([(50, 165), (200, 165), (200, 90), (50, 90)], fill=BROWN, outline=MAROON)
    c.poly([(40, 90), (125, 40), (210, 90)], fill=MAROON, outline=BLACK)
    c.poly([(105, 165), (145, 165), (145, 115), (105, 115)], fill=TAN, outline=MAROON)
    kitty(c, 75, 160, 0.5, ORANGE)


def guard_cat(c):
    _g(c); kitty(c, 120, 155, 1.6, ORANGE, mad=True)
    c.shield(60, 80, 0.8); c.shield(190, 80, 0.8)
    c.text(10, 15, "on guard", BLACK, 18)


def duct_tape(c):
    c.bucket(5, 5, TAN)
    c.blob(125, 95, 45, fill=SILVER, outline=GRAY, w=3)
    c.blob(125, 95, 22, fill=TAN, outline=GRAY, w=2)
    c.poly([(150, 120), (230, 150), (225, 165), (145, 135)], fill=SILVER, outline=GRAY)
    c.text(10, 160, "fixes all", BLACK, 16)


def neighborhood_watch(c):
    c.bucket(5, 5, NAVY)
    c.moon(210, 30)
    _g(c)
    bubbles(c, 70, 165)
    for x in (130, 160, 190):
        kitty(c, x, 160, 0.6, SILVER)
    c.line([(85, 115), (240, 70)], YELLOW, 4)
    c.text(10, 15, "watching", WHITE, 18)


def protective_instincts(c):
    _g(c); bubbles(c, 60, 165)
    c.shield(60, 70, 0.7)
    kitty(c, 140, 155, 0.8, ORANGE, mad=True)
    c.slash(185, 110, 0.9)
    c.enemy(210, 125, 0.8, scared=True)


def hunker_down(c):
    _g(c)
    c.poly([(20, 165), (230, 165), (230, 70), (20, 70)], fill=SILVER, outline=GRAY)
    for x in (55, 125, 195):
        guy(c, x, 160, [TEAL, RED, BLACK][(x // 70) % 3], 0.6)
    kitty(c, 90, 160, 0.5, ORANGE); kitty(c, 160, 160, 0.5, BLACK)
    c.text(10, 15, "HUNKER DOWN", NAVY, 20)


def rapid_fire(c):
    _g(c); jroc(c, 60, 165)
    for k in range(3):
        c.arrow(100, 90 + k * 15, 175, 85 + k * 20, RED)
    c.enemy(205, 120, 0.9, scared=True)
    c.text(10, 15, "rat-a-tat", BLACK, 18)


def warm_up(c):
    _g(c); jroc(c, 80, 165, mic=False)
    for k in range(3):
        c.card(150 + k * 25, 60 + k * 10, 0.6)
    c.text(10, 15, "mi mi mi", BLACK, 18)


def speed_rap(c):
    _g(c); jroc(c, 70, 165)
    for k in range(5):
        c.line([(20, 60 + k * 15), (50, 60 + k * 15)], PURPLE, 2)
    notes(c, 110, 50, 5)
    c.enemy(205, 125, 0.9, scared=True)


def no_pause(c):
    c.bucket(5, 5, PURPLE)
    boombox(c, 125, 120, 1.3)
    notes(c, 40, 40, 4, YELLOW)
    c.text(10, 160, "NO PAUSE", YELLOW, 22, outline=BLACK)


def double_up(c):
    _g(c); jroc(c, 70, 165); jroc(c, 160, 165)
    c.card(115, 40, 0.6); c.card(205, 40, 0.6)
    c.text(10, 15, "x2", RED, 28, outline=BLACK)


def mixtape(c):
    c.bucket(5, 5, TAN)
    c.poly([(50, 50), (200, 50), (200, 140), (50, 140)], fill=BLACK, outline=GRAY)
    c.poly([(65, 60), (185, 60), (185, 85), (65, 85)], fill=WHITE, outline=GRAY)
    c.text(75, 63, "J-ROC MIX", PURPLE, 14)
    c.blob(95, 112, 15, fill=SILVER, outline=GRAY); c.blob(155, 112, 15, fill=SILVER, outline=GRAY)


# ---------------------------------------------------------------- batch 3: path 3 cores

def come_at_me(c):
    _g(c); ricky(c, 110, 165)
    c.line([(95, 125), (70, 105)], BLACK, 3); c.line([(125, 125), (150, 105)], BLACK, 3)
    c.shield(200, 90, 0.8)
    c.text(10, 15, "COME ON", RED, 24, outline=BLACK)


def shoulder_charge(c):
    _g(c); c.shield(70, 110, 1.2)
    ricky(c, 100, 165)
    for y in (100, 120, 140):
        c.line([(20, y), (50, y)], GRAY, 2)
    c.enemy(195, 125, 1.0, scared=True); c.star(160, 110, 12)


def payback(c):
    _g(c); ricky(c, 70, 165)
    c.arrow(200, 70, 110, 90, PURPLE); c.arrow(100, 120, 185, 125, RED)
    c.enemy(205, 130, 0.9, scared=True)
    c.text(10, 15, "PAYBACK", RED, 24, outline=BLACK)


def bring_it_on(c):
    _g(c); c.shield(120, 100, 1.8)
    ricky(c, 120, 165)
    c.text(10, 15, "BRING IT", RED, 24, outline=BLACK)


def revenge_plot(c):
    c.bucket(5, 5, TAN)
    c.poly([(30, 40), (220, 40), (220, 150), (30, 150)], fill=WHITE, outline=BLACK)
    c.text(40, 50, "REVENGE", RED, 20)
    for k in range(3):
        c.text(40, 80 + k * 20, f"{k + 1}. get him", BLACK, 14)
    c.blob(180, 115, 18, fill=RED, outline=MAROON)


def never_back_down(c):
    c.bucket(5, 5, MAROON)
    _g(c); ricky(c, 125, 165)
    flame(c, 60, 160, 1.0); flame(c, 190, 160, 1.0)
    c.text(10, 15, "NEVER", YELLOW, 26, outline=BLACK)


def notes_for_later(c):
    c.bucket(5, 5, TAN)
    for k, col in enumerate((YELLOW, PINK, SKY)):
        x = 30 + k * 65
        c.poly([(x, 40 + k * 10), (x + 60, 40 + k * 10), (x + 60, 100 + k * 10), (x, 100 + k * 10)], fill=col, outline=GRAY)
        c.line([(x + 8, 60 + k * 10), (x + 50, 60 + k * 10)], GRAY, 2)
    c.text(10, 155, "for later", NAVY, 18)


def wait_for_it(c):
    _g(c); julian(c, 80, 165)
    c.enemy(190, 125, 1.0)
    c.text(10, 15, "wait for it...", BLACK, 18)


def the_long_game(c):
    c.bucket(5, 5, SKY)
    _g(c); julian(c, 60, 165)
    c.line([(100, 80), (230, 80)], BLACK, 2)
    for k in range(5):
        c.blob(110 + k * 28, 80, 5, fill=NAVY if k < 2 else WHITE, outline=NAVY, w=1)
    c.text(110, 95, "step by step", NAVY, 14)


def contingency_plan(c):
    c.bucket(5, 5, TAN)
    c.poly([(40, 30), (170, 30), (170, 140), (40, 140)], fill=WHITE, outline=BLACK)
    c.text(55, 40, "PLAN B", RED, 20)
    c.line([(55, 80), (150, 80)], GRAY, 2); c.line([(55, 100), (130, 100)], GRAY, 2)
    c.shield(200, 90, 0.9)


def cash_in(c):
    _g(c); julian(c, 70, 165)
    money_bag(c, 180, 130, 1.2)
    c.arrow(90, 110, 150, 110, LIME)
    c.text(10, 15, "PAYDAY", GREEN, 24, outline=BLACK)


def ten_steps_ahead(c):
    c.bucket(5, 5, NAVY)
    for k in range(10):
        c.poly([(20 + k * 22, 160 - k * 12), (40 + k * 22, 160 - k * 12), (40 + k * 22, 165 - k * 12), (20 + k * 22, 165 - k * 12)], fill=SILVER, outline=GRAY)
    julian(c, 220, 50, 0.5)
    c.bolt(60, 50, 0.9)


def scrap_metal(c):
    c.bucket(5, 5, TAN)
    for x, y in ((60, 80), (110, 60), (160, 90), (90, 120), (140, 130)):
        c.poly([(x, y), (x + 30, y - 10), (x + 25, y + 15)], fill=SILVER, outline=GRAY)
    c.text(10, 160, "scrap", BLACK, 18)


def junk_toss(c):
    _g(c); bubbles(c, 60, 165)
    c.poly([(130, 70), (160, 60), (155, 85)], fill=SILVER, outline=GRAY)
    c.line([(90, 110), (125, 80)], GRAY, 2)
    c.enemy(200, 125, 0.9, scared=True)


def spare_parts(c):
    _g(c); bubbles(c, 70, 165)
    c.shield(150, 90, 0.9)
    c.poly([(190, 140), (215, 130), (210, 155)], fill=SILVER, outline=GRAY)
    c.text(10, 15, "spare parts", BLACK, 18)


def tinker(c):
    _g(c); bubbles(c, 80, 165)
    wrench(c, 110, 120, 160, 90)
    c.poly([(170, 140), (230, 140), (230, 165), (170, 165)], fill=BROWN, outline=MAROON)
    c.text(10, 15, "tinker", BLACK, 18)


def workshop(c):
    c.bucket(5, 5, TAN)
    c.poly([(20, 100), (230, 100), (230, 115), (20, 115)], fill=BROWN, outline=MAROON)
    for k in range(4):
        wrench(c, 30 + k * 50, 40, 50 + k * 50, 85)
    bubbles(c, 125, 165, 0.6)


def junkyard_king(c):
    c.bucket(5, 5, SKY)
    c.poly([(20, 165), (230, 165), (180, 90), (70, 90)], fill=GRAY, outline=BLACK)
    bubbles(c, 125, 100, 0.7)
    c.poly([(105, 25), (115, 10), (125, 25), (135, 10), (145, 25), (145, 35), (105, 35)], fill=YELLOW, outline=ORANGE)
    kitty(c, 60, 160, 0.6, ORANGE); kitty(c, 190, 160, 0.6, BLACK)


def crowd_work(c):
    _g(c); jroc(c, 60, 165)
    for x in (130, 165, 200):
        guy(c, x, 165, PINK, 0.6)
    c.shield(165, 60, 0.6)
    c.text(10, 15, "make some noise", BLACK, 16)


def turn_it_up(c):
    c.bucket(5, 5, PURPLE)
    boombox(c, 80, 120, 1.0)
    for k in range(4):
        c.line([(150 + k * 18, 140), (150 + k * 18, 140 - (k + 1) * 20)], YELLOW, 8)
    c.text(10, 15, "LOUDER", YELLOW, 24, outline=BLACK)


def bring_the_crowd(c):
    _g(c)
    for k in range(6):
        guy(c, 25 + k * 40, 165, [PINK, BLUE, RED, TEAL, ORANGE, LIME][k], 0.6)
    c.shield(125, 50, 0.8)
    notes(c, 30, 30, 3)


def stage_presence(c):
    c.bucket(5, 5, NAVY)
    c.poly([(0, 140), (250, 140), (250, 170), (0, 170)], fill=BROWN, outline=MAROON)
    jroc(c, 125, 140)
    c.poly([(125, 0), (80, 140), (170, 140)], fill=None, outline=YELLOW)


def pass_the_mic(c):
    _g(c); jroc(c, 70, 165)
    guy(c, 180, 165, RED)
    micro(c, 125, 100, 1.0)
    c.arrow(95, 115, 160, 115, PURPLE)
    c.bolt(200, 50, 0.7)


def headliner(c):
    c.bucket(5, 5, NAVY)
    for x in (40, 125, 210):
        c.star(x, 30, 10)
    c.text(40, 50, "TONIGHT: J-ROC", YELLOW, 18, outline=BLACK)
    jroc(c, 125, 165)


# ---------------------------------------------------------------- batch 4: remaining Commons

def _hit(c, who, label, color=RED, enemy=True):
    _g(c); who(c, 70, 165)
    if enemy:
        c.enemy(195, 125, 0.9, scared=True); c.star(160, 105, 11)
    c.text(10, 15, label, color, 22, outline=BLACK)


def sucker_punch(c):
    _hit(c, ricky, "SUCKER"); fist(c, 120, 115)


def headbutt(c):
    _hit(c, ricky, "BONK"); c.drops(70, 95, 4, 12, RED)


def wild_swings(c):
    _g(c); ricky(c, 60, 165)
    for k in range(3):
        c.slash(130 + k * 35, 90 + (k % 2) * 25, 0.8)
    c.enemy(215, 140, 0.6, scared=True); c.enemy(190, 80, 0.6, scared=True)


def blow_off_steam(c):
    _g(c); ricky(c, 110, 165, angry=False)
    for k in range(4):
        c.cloud(90 + k * 15, 80 - k * 15, 0.4 + k * 0.1, WHITE)
    c.card(200, 70, 0.6)
    c.text(10, 15, "deep breath", BLACK, 16)


def chip_on_shoulder(c):
    _g(c); ricky(c, 110, 165)
    c.poly([(125, 112), (140, 108), (138, 118)], fill=BROWN, outline=MAROON)
    c.card(200, 70, 0.6)
    c.text(10, 15, "I remember", BLACK, 16)


def punch_the_wall(c):
    _g(c)
    c.poly([(150, 40), (240, 40), (240, 166), (150, 166)], fill=TAN, outline=GRAY)
    c.line([(150, 100), (175, 90), (165, 115)], BLACK, 2)
    ricky(c, 90, 165); fist(c, 140, 105)
    c.text(10, 15, "OW", RED, 26, outline=BLACK)


def hold_a_grudge(c):
    _g(c); ricky(c, 90, 165)
    c.shield(170, 100, 1.1)
    c.cloud(60, 50, 0.7, WHITE); c.text(40, 43, "grr", RED, 16)


def double_wrap(c):
    _g(c); julian(c, 60, 165)
    chain(c, 85, 110, 170, 100, 6); chain(c, 85, 120, 170, 125, 6)
    c.enemy(200, 120, 0.9, scared=True)


def fresh_pour(c):
    c.bucket(5, 5, TAN)
    drink(c, 125, 110, 1.6)
    c.drops(125, 40, 5, 15, MAROON)
    c.text(10, 160, "fresh one", BLACK, 18)


def crowbar(c):
    _hit(c, julian, "CROWBAR")
    c.line([(90, 120), (150, 70)], GRAY, 6)


def bide_time(c):
    _g(c); julian(c, 110, 165)
    c.shield(180, 90, 0.7)
    c.text(10, 15, "patience", BLACK, 18)


def stare_down(c):
    _g(c); julian(c, 70, 165)
    c.line([(90, 102), (180, 105)], RED, 1); c.line([(90, 104), (180, 115)], RED, 1)
    c.enemy(195, 125, 0.9, scared=True)
    c.text(10, 15, "...", BLACK, 26)


def quick_jab(c):
    _hit(c, julian, "jab", BLACK); fist(c, 115, 115)


def calculated(c):
    _g(c); julian(c, 70, 165)
    c.slash(165, 95, 0.8); c.slash(180, 120, 0.8)
    c.enemy(205, 125, 0.8, scared=True)
    c.text(10, 15, "as planned", NAVY, 18)


def psst_psst(c):
    _g(c); bubbles(c, 70, 165)
    kitty(c, 170, 155, 0.9, ORANGE)
    c.text(100, 70, "psst psst", BLACK, 18)


def wrench_throw(c):
    _g(c); bubbles(c, 60, 165)
    wrench(c, 120, 100, 160, 80)
    c.enemy(200, 125, 0.9, scared=True)


def fix_the_fence(c):
    _g(c)
    for x in range(20, 240, 25):
        c.poly([(x, 165), (x + 12, 165), (x + 12, 90), (x + 6, 80), (x, 90)], fill=TAN, outline=BROWN)
    bubbles(c, 125, 165, 0.8)


def pounce(c):
    _g(c); kitty(c, 100, 110, 1.3, ORANGE, mad=True)
    c.arrow(60, 150, 95, 120, BLACK)
    c.enemy(190, 130, 0.9, scared=True)
    c.text(10, 15, "POUNCE", ORANGE, 24, outline=BLACK)


def cardboard_box(c):
    _g(c)
    c.poly([(70, 165), (180, 165), (180, 110), (70, 110)], fill=BROWN, outline=MAROON)
    c.poly([(70, 110), (55, 90), (115, 90), (125, 110)], fill=TAN, outline=MAROON)
    kitty(c, 150, 108, 0.7, SILVER)


def pocket_junk(c):
    c.bucket(5, 5, TAN)
    c.poly([(60, 60), (190, 60), (180, 150), (70, 150)], fill=TEAL, outline=BLACK)
    c.poly([(110, 40), (140, 30), (135, 60)], fill=SILVER, outline=GRAY)
    c.text(10, 160, "pocket junk", BLACK, 16)


def rusty_nail(c):
    _g(c); bubbles(c, 60, 165)
    c.line([(120, 100), (170, 100)], BROWN, 4); c.line([(120, 95), (120, 105)], BROWN, 6)
    c.enemy(200, 125, 0.9, scared=True)


def bass_drop(c):
    c.bucket(5, 5, PURPLE)
    boombox(c, 125, 60, 1.1)
    c.arrow(125, 85, 125, 135, YELLOW)
    c.enemy(125, 150, 0.8, scared=True)
    c.text(10, 160, "DROP", YELLOW, 22, outline=BLACK)


def interlude(c):
    _g(c); jroc(c, 90, 165, mic=False)
    c.shield(170, 100, 1.0)
    c.text(10, 15, "brb", BLACK, 20)


def cypher(c):
    _g(c); jroc(c, 125, 165)
    for x in (40, 210):
        c.enemy(x, 130, 0.7, scared=True)
    notes(c, 60, 50, 4)


def drop_it(c):
    _g(c); jroc(c, 80, 165, mic=False)
    micro(c, 150, 140, 1.0)
    c.arrow(150, 90, 150, 125, BLACK)
    c.text(10, 15, "drop it", PURPLE, 20)


def chorus(c):
    _g(c); jroc(c, 60, 165)
    guy(c, 130, 165, PINK); guy(c, 195, 165, BLUE)
    notes(c, 100, 40, 5)


def name_drop(c):
    _g(c); jroc(c, 70, 165)
    c.text(110, 60, "you know who", PURPLE, 16)
    c.enemy(200, 130, 0.8, scared=True)


def hard_bars(c):
    _g(c); jroc(c, 70, 165)
    for k in range(3):
        c.poly([(130, 60 + k * 25), (230, 60 + k * 25), (230, 72 + k * 25), (130, 72 + k * 25)], fill=GRAY, outline=BLACK)
    c.text(10, 15, "BARS", RED, 26, outline=BLACK)


# ---------------------------------------------------------------- batch 5: Uncommons (1 of 3)

def losing_it(c):
    c.bucket(5, 5, MAROON); _g(c); ricky(c, 70, 165)
    for k in range(3):
        c.slash(150 + k * 20, 80 + k * 20, 0.7, YELLOW)
    c.enemy(215, 130, 0.7, scared=True)
    c.text(10, 15, "LOSING IT", YELLOW, 22, outline=BLACK)


def tantrum(c):
    _g(c); ricky(c, 125, 165)
    for x, y in ((40, 70), (200, 60), (60, 120), (210, 120)):
        c.star(x, y, 10)
    c.text(10, 15, "WAAAH", RED, 26, outline=BLACK)


def scar_tissue(c):
    c.bucket(5, 5, PINK)
    c.blob(125, 95, 60, 40, fill=PINK, outline=MAROON, w=3)
    for k in range(4):
        c.line([(95 + k * 18, 80), (100 + k * 18, 110)], MAROON, 2)
    c.line([(85, 95), (170, 95)], MAROON, 3)
    c.shield(205, 45, 0.6)


def bleeding_knuckles(c):
    _g(c); ricky(c, 70, 165); fist(c, 115, 115)
    c.drops(115, 120, 4, 12, RED)
    c.enemy(195, 125, 0.9, scared=True); c.star(160, 100, 10); c.star(170, 130, 10)


def second_wind(c):
    _g(c); ricky(c, 110, 165, angry=False)
    for k in range(3):
        c.line([(30, 70 + k * 20), (80, 60 + k * 20)], SKY, 3)
    c.shield(180, 90, 1.0)
    c.text(10, 15, "still here", BLACK, 18)


def fuming(c):
    c.bucket(5, 5, ORANGE)
    c.blob(125, 100, 45, fill=RED, outline=MAROON, w=3)
    c.line([(100, 90), (115, 95)], BLACK, 3); c.line([(150, 90), (135, 95)], BLACK, 3)
    for x in (85, 165):
        c.cloud(x, 45, 0.6, WHITE)


def lash_out(c):
    _g(c); ricky(c, 125, 165)
    c.slash(50, 110, 1.0); c.slash(200, 110, 1.0)
    c.enemy(30, 140, 0.6, scared=True); c.enemy(220, 140, 0.6, scared=True)


def on_the_rocks(c):
    c.bucket(5, 5, SKY)
    drink(c, 125, 110, 1.6)
    for x, y in ((110, 85), (135, 90), (122, 105)):
        c.poly([(x, y), (x + 12, y), (x + 12, y + 12), (x, y + 12)], fill=WHITE, outline=SKY)


def nightcap(c):
    c.bucket(5, 5, NAVY); c.moon(200, 35)
    _g(c); julian(c, 110, 165)
    c.card(40, 60, 0.6); c.card(60, 75, 0.6)


def training_day(c):
    _g(c)
    for x, col in ((50, BLACK), (125, RED), (200, TEAL)):
        guy(c, x, 165, col, 0.8)
        c.line([(x - 20, 110), (x + 20, 110)], GRAY, 4)
    c.text(10, 15, "TRAINING", NAVY, 22)


def chain_spin(c):
    _g(c); julian(c, 125, 165)
    c.spiral(125, 105, 60, GRAY, 2.0, 3)
    c.enemy(30, 140, 0.6, scared=True); c.enemy(220, 140, 0.6, scared=True)


def ace_in_the_hole(c):
    c.bucket(5, 5, GREEN)
    c.poly([(80, 40), (170, 40), (170, 150), (80, 150)], fill=WHITE, outline=BLACK)
    c.text(95, 50, "A", RED, 28)
    c.blob(117, 95, 12, fill=BLACK); c.blob(133, 95, 12, fill=BLACK)
    c.poly([(105, 92), (145, 92), (125, 65)], fill=BLACK, outline=BLACK)
    c.poly([(120, 100), (130, 100), (135, 125), (115, 125)], fill=BLACK, outline=BLACK)


def measured_response(c):
    _g(c); julian(c, 70, 165)
    c.shield(70, 60, 0.6)
    c.arrow(95, 115, 170, 115, RED)
    c.enemy(200, 125, 0.9, scared=True)


def round_on_me(c):
    _g(c); julian(c, 60, 165)
    for x in (130, 175, 220):
        drink(c, x, 100, 0.8)
    c.text(10, 15, "on me", BLACK, 18)


def hairball(c):
    _g(c); kitty(c, 70, 155, 1.0, ORANGE)
    c.blob(150, 100, 14, fill=BROWN, outline=MAROON)
    c.enemy(205, 125, 0.9, scared=True)
    c.text(10, 15, "HACK", BROWN, 24, outline=BLACK)


def catnip(c):
    c.bucket(5, 5, LIME)
    for x, col in ((60, ORANGE), (125, SILVER), (190, BLACK)):
        kitty(c, x, 150, 0.9, col, mad=True)
    c.text(10, 15, "catnip!", GREEN, 22, outline=BLACK)


def hard_hat(c):
    c.bucket(5, 5, TAN)
    c.blob(125, 110, 70, 45, fill=YELLOW, outline=ORANGE, w=3)
    c.poly([(45, 120), (205, 120), (205, 135), (45, 135)], fill=YELLOW, outline=ORANGE)


def scrap_storm(c):
    _g(c); bubbles(c, 50, 165)
    for x, y in ((100, 60), (140, 90), (180, 50), (120, 120), (200, 110)):
        c.poly([(x, y), (x + 20, y - 8), (x + 15, y + 12)], fill=SILVER, outline=GRAY)
    c.enemy(225, 145, 0.6, scared=True)


def foster_home(c):
    _g(c)
    c.poly([(60, 165), (190, 165), (190, 90), (60, 90)], fill=PINK, outline=MAROON)
    c.poly([(50, 90), (125, 40), (200, 90)], fill=RED, outline=MAROON)
    for x, col in ((90, ORANGE), (125, SILVER), (160, BLACK)):
        kitty(c, x, 160, 0.5, col)


def cat_pile(c):
    _g(c)
    for k, col in enumerate((ORANGE, SILVER, BLACK, ORANGE, SILVER)):
        kitty(c, 70 + (k % 3) * 50, 160 - (k // 3) * 30, 0.8, col)
    c.shield(200, 60, 0.7)


def recycling(c):
    c.bucket(5, 5, LIME)
    for k in range(3):
        c.arrow(125 + 50 * [1, -1, 0][k], 100 + 40 * [0, 0, -1][k], 125 + 50 * [-1, 0, 1][k], 100 + 40 * [0, -1, 0][k], GREEN)
    c.poly([(110, 120), (140, 110), (135, 135)], fill=SILVER, outline=GRAY)


def groove(c):
    _g(c); jroc(c, 125, 165)
    notes(c, 40, 50, 5)
    c.card(200, 70, 0.6)


def triplet(c):
    _g(c); jroc(c, 60, 165)
    for k in range(3):
        c.slash(150 + k * 18, 90 + k * 15, 0.7)
    c.enemy(215, 130, 0.7, scared=True)
    c.text(10, 15, "1 2 3", PURPLE, 22)


def b_side(c):
    c.bucket(5, 5, TAN)
    c.blob(125, 95, 60, fill=BLACK, outline=GRAY)
    c.blob(125, 95, 18, fill=YELLOW, outline=ORANGE)
    c.text(115, 85, "B", BLACK, 20)
    c.shield(215, 45, 0.6)


def echo(c):
    c.bucket(5, 5, NAVY)
    micro(c, 60, 100, 1.2)
    for r in (30, 50, 70):
        c.spiral(60, 100, r, SKY, 0.4, 2)
    c.card(190, 80, 0.7)


def last_verse(c):
    _g(c); jroc(c, 80, 165)
    for k in range(3):
        c.card(150 + k * 25, 50 + k * 15, 0.6)
    c.text(10, 15, "last verse", PURPLE, 18)


def encore(c):
    c.bucket(5, 5, NAVY)
    c.poly([(0, 140), (250, 140), (250, 170), (0, 170)], fill=BROWN, outline=MAROON)
    jroc(c, 125, 140)
    c.text(40, 20, "ONE MORE!", YELLOW, 24, outline=BLACK)


def record_scratch(c):
    _g(c)
    c.blob(90, 110, 45, fill=BLACK, outline=GRAY)
    c.blob(90, 110, 10, fill=RED, outline=MAROON)
    c.line([(140, 60), (95, 105)], SILVER, 4)
    c.enemy(185, 140, 0.6, scared=True); c.enemy(220, 110, 0.6, scared=True)


# ---------------------------------------------------------------- batch 6: Uncommons (2 of 3)

def rampage(c):
    c.bucket(5, 5, MAROON); _g(c); ricky(c, 125, 165)
    for x, y in ((40, 60), (210, 60), (50, 130), (200, 130)):
        c.slash(x, y, 0.8, YELLOW)
    c.text(10, 15, "X", YELLOW, 30, outline=BLACK)


def boiling_point(c):
    c.bucket(5, 5, TAN)
    c.poly([(70, 80), (180, 80), (170, 150), (80, 150)], fill=SILVER, outline=GRAY)
    for x in (95, 125, 155):
        c.blob(x, 75, 10, fill=WHITE, outline=SKY)
    flame(c, 100, 165, 0.7); flame(c, 150, 165, 0.7)
    c.text(10, 15, "x2", RED, 28, outline=BLACK)


def all_in(c):
    _g(c); ricky(c, 70, 165)
    c.slash(165, 100, 1.8)
    c.drops(70, 95, 6, 15, RED)
    c.enemy(205, 125, 1.0, scared=True)
    c.text(10, 15, "ALL IN", RED, 26, outline=BLACK)


def hard_living(c):
    c.bucket(5, 5, GRAY)
    c.poly([(40, 100), (210, 100), (210, 160), (40, 160)], fill=SILVER, outline=BLACK)
    c.poly([(60, 115), (100, 115), (100, 140), (60, 140)], fill=SKY, outline=BLACK)
    flame(c, 170, 100, 0.6)
    c.text(10, 15, "hard living", WHITE, 18)


def squared_off(c):
    _g(c); ricky(c, 70, 165); c.enemy(185, 125, 1.0)
    c.line([(100, 110), (160, 110)], RED, 1)
    c.shield(125, 50, 0.6)


def grudge_match(c):
    _g(c)
    c.poly([(10, 60), (240, 60), (240, 166), (10, 166)], fill=None, outline=RED)
    ricky(c, 70, 165); c.enemy(185, 125, 1.0, scared=True); c.star(130, 110, 12)
    c.text(20, 20, "REMATCH", RED, 22, outline=BLACK)


def hot_hands(c):
    c.bucket(5, 5, TAN)
    fist(c, 90, 110, 2.0); fist(c, 160, 110, 2.0)
    flame(c, 90, 85, 0.7); flame(c, 160, 85, 0.7)


def tough_guy_act(c):
    _g(c); ricky(c, 110, 165)
    c.line([(95, 125), (125, 125)], BLACK, 4)
    c.enemy(30, 140, 0.6); c.enemy(210, 140, 0.6)
    c.drops(30, 105, 3, 10, SKY); c.drops(210, 105, 3, 10, SKY)


def open_bar(c):
    c.bucket(5, 5, BROWN)
    c.poly([(0, 120), (250, 120), (250, 135), (0, 135)], fill=MAROON, outline=BLACK)
    for x in (40, 90, 140, 190):
        drink(c, x, 100, 0.8)
    c.text(10, 15, "OPEN BAR", YELLOW, 22, outline=BLACK)


def disarm(c):
    _g(c); julian(c, 60, 165)
    chain(c, 85, 110, 160, 90, 5)
    c.line([(170, 80), (210, 50)], GRAY, 5)
    c.enemy(195, 125, 0.9, scared=True)


def steady_aim(c):
    _g(c); julian(c, 60, 165)
    c.blob(190, 110, 25, fill=WHITE, outline=RED, w=3); c.blob(190, 110, 12, fill=WHITE, outline=RED, w=3)
    c.line([(85, 110), (175, 110)], RED, 1)


def back_me_up(c):
    _g(c); julian(c, 100, 165); guy(c, 170, 165, RED)
    c.shield(100, 60, 0.6)
    c.arrow(115, 120, 150, 120, ORANGE)


def organized(c):
    c.bucket(5, 5, TAN)
    for k, col in enumerate((RED, YELLOW, LIME, SKY)):
        c.poly([(40 + k * 45, 50), (75 + k * 45, 50), (75 + k * 45, 150), (40 + k * 45, 150)], fill=col, outline=GRAY)
    c.text(10, 15, "organized", NAVY, 18)


def hold_the_line(c):
    _g(c)
    c.line([(0, 140), (250, 140)], YELLOW, 4)
    julian(c, 125, 135)
    c.shield(60, 80, 0.9); c.shield(190, 80, 0.9)


def big_payoff(c):
    _g(c); julian(c, 60, 165)
    money_bag(c, 150, 120, 1.0); money_bag(c, 200, 125, 1.0)
    c.text(10, 15, "PAYOFF", GREEN, 24, outline=BLACK)


def composure(c):
    c.bucket(5, 5, SKY)
    _g(c); julian(c, 125, 165)
    c.text(20, 20, "calm", NAVY, 24)


def new_litter(c):
    c.bucket(5, 5, PINK)
    c.blob(125, 130, 60, 25, fill=TAN, outline=BROWN)
    for x, col in ((85, ORANGE), (110, SILVER), (135, BLACK), (160, ORANGE)):
        kitty(c, x, 130, 0.5, col)
    c.text(10, 15, "X kittens", MAROON, 20)


def toolbox(c):
    c.bucket(5, 5, TAN)
    c.poly([(50, 90), (200, 90), (200, 150), (50, 150)], fill=RED, outline=MAROON)
    c.poly([(100, 70), (150, 70), (150, 90), (100, 90)], fill=None, outline=GRAY)
    for x in (70, 120, 170):
        c.poly([(x, 85), (x + 20, 75), (x + 15, 95)], fill=SILVER, outline=GRAY)


def group_patch(c):
    _g(c)
    for x, col in ((50, TEAL), (125, RED), (200, BLACK)):
        guy(c, x, 165, col, 0.8)
        c.poly([(x - 8, 120), (x + 8, 120), (x + 8, 128), (x - 8, 128)], fill=TAN, outline=BROWN)
    kitty(c, 90, 160, 0.5, ORANGE)


def snatch(c):
    _g(c); bubbles(c, 60, 165)
    c.arrow(90, 110, 150, 110, RED)
    c.card(175, 70, 0.6)
    c.enemy(205, 130, 0.8, scared=True)


def blowtorch(c):
    _g(c); bubbles(c, 50, 165)
    c.line([(80, 115), (110, 110)], GRAY, 5)
    flame(c, 150, 120, 1.2)
    c.enemy(200, 140, 0.6, scared=True); c.enemy(225, 100, 0.6, scared=True)


def cat_door(c):
    _g(c)
    c.poly([(60, 166), (190, 166), (190, 40), (60, 40)], fill=BROWN, outline=MAROON)
    c.poly([(105, 166), (145, 166), (145, 130), (105, 130)], fill=TAN, outline=MAROON)
    kitty(c, 125, 162, 0.5, ORANGE)
    c.card(210, 70, 0.5)


def screwdriver(c):
    _g(c); bubbles(c, 60, 165)
    c.line([(110, 110), (160, 95)], YELLOW, 6); c.line([(160, 95), (185, 88)], GRAY, 3)
    c.enemy(205, 120, 0.8, scared=True)


def supply_run(c):
    _g(c)
    c.poly([(80, 110), (180, 110), (170, 145), (90, 145)], fill=SILVER, outline=GRAY)
    c.blob(95, 155, 7, fill=BLACK); c.blob(165, 155, 7, fill=BLACK)
    bubbles(c, 50, 165, 0.8)
    kitty(c, 110, 105, 0.5, ORANGE)
    c.poly([(140, 100), (160, 92), (155, 110)], fill=SILVER, outline=GRAY)
    c.shield(210, 70, 0.6)


def battle_rap(c):
    _g(c); jroc(c, 60, 165); guy(c, 190, 165, GRAY)
    for k in range(3):
        c.arrow(90, 95 + k * 12, 165, 95 + k * 12, PURPLE)
    c.text(10, 15, "BATTLE", PURPLE, 24, outline=BLACK)


def sample(c):
    c.bucket(5, 5, TAN)
    c.blob(80, 100, 45, fill=BLACK, outline=GRAY); c.blob(80, 100, 10, fill=PURPLE)
    c.card(170, 70, 0.7); c.card(195, 90, 0.7)


def roast(c):
    _g(c); jroc(c, 60, 165)
    flame(c, 185, 140, 1.0)
    c.enemy(185, 110, 0.7, scared=True)
    c.text(10, 15, "OOOH", RED, 24, outline=BLACK)


def outro(c):
    c.bucket(5, 5, NAVY)
    _g(c); jroc(c, 80, 165)
    c.shield(80, 50, 0.6)
    c.text(120, 30, "peace out", YELLOW, 18)
    c.enemy(200, 130, 0.8, scared=True)


def rhythm_section(c):
    c.bucket(5, 5, PURPLE)
    c.blob(80, 120, 35, 20, fill=RED, outline=MAROON)
    c.blob(170, 115, 25, 15, fill=SILVER, outline=GRAY)
    c.line([(60, 70), (90, 100)], TAN, 4); c.line([(100, 70), (80, 100)], TAN, 4)
    c.shield(210, 50, 0.6)


def off_beat(c):
    _g(c); jroc(c, 70, 165)
    notes(c, 120, 60, 3, GRAY)
    c.enemy(200, 125, 0.8, scared=True)
    c.text(10, 15, "off beat", GRAY, 18)


def feature_verse(c):
    _g(c); jroc(c, 60, 165); guy(c, 130, 165, BLUE)
    c.shield(130, 60, 0.6)
    c.enemy(205, 125, 0.8, scared=True); c.star(175, 105, 10)
    c.text(10, 15, "feat.", PURPLE, 22)


def spit_bars(c):
    _g(c); jroc(c, 60, 165)
    for k in range(6):
        c.line([(100 + k * 12, 80 + k * 8), (130 + k * 12, 80 + k * 8)], GRAY, 4)
    c.enemy(210, 125, 0.8, scared=True)


# ---------------------------------------------------------------- Batch 7
def knuckle_sandwich(c):
    _g(c); ricky(c, 70, 165)
    c.blob(160, 95, 30, 14, fill=TAN, outline=BROWN); c.line([(132, 95), (188, 95)], LIME, 3)
    fist(c, 125, 100, 0.8); flame(c, 40, 60, 0.6)
    c.enemy(215, 130, 0.7, scared=True)


def heated_argument(c):
    c.bucket(5, 5, ORANGE)
    _g(c); ricky(c, 70, 165)
    c.text(105, 30, "#@%!", RED, 22)
    flame(c, 60, 60, 0.7)
    c.enemy(200, 130, 0.8, scared=True)


def bloody_nose(c):
    _g(c); ricky(c, 90, 165)
    c.drops(95, 110, 5, 10, RED)
    fist(c, 160, 90, 0.9)
    c.enemy(215, 130, 0.7)


def bad_blood(c):
    c.bucket(5, 5, MAROON)
    _g(c); ricky(c, 80, 165)
    c.shield(160, 90, 0.9)
    c.drops(170, 40, 6, 25, RED)


def slow_burn(c):
    c.bucket(5, 5, NAVY)
    c.line([(60, 120), (190, 110)], WHITE, 6); c.blob(195, 110, 6, fill=ORANGE, outline=RED)
    c.cloud(170, 70, 0.6)
    flame(c, 120, 60, 0.6)


def mad_dash(c):
    _g(c); ricky(c, 60, 165)
    for y in (100, 120, 140): c.line([(10, y), (40, y)], GRAY, 2)
    c.enemy(160, 130, 0.6, scared=True); c.enemy(215, 135, 0.6, scared=True)


def pain_train(c):
    c.bucket(5, 5, SKY)
    _g(c)
    c.poly([(40, 90), (170, 90), (170, 150), (40, 150)], fill=RED, outline=BLACK)
    c.blob(70, 155, 10, fill=BLACK); c.blob(140, 155, 10, fill=BLACK)
    c.cloud(60, 50, 0.6); ricky(c, 110, 150, 0.6)
    c.enemy(215, 130, 0.7, scared=True)


def even_keel(c):
    c.bucket(5, 5, TEAL)
    _g(c); julian(c, 90, 165)
    c.line([(150, 70), (220, 70)], BLACK, 3); c.blob(185, 66, 5, fill=LIME)
    c.shield(190, 120, 0.6)


def clean_up(c):
    _g(c); julian(c, 70, 165)
    chain(c, 90, 110, 230, 120)
    c.enemy(170, 140, 0.5, scared=True); c.enemy(215, 140, 0.5, scared=True)


def pocket_money(c):
    c.bucket(5, 5, GREEN)
    money_bag(c, 125, 100, 1.2)
    c.card(60, 60, 0.6); c.card(190, 60, 0.6)


def firm_hand(c):
    _g(c); julian(c, 70, 165)
    c.line([(110, 105), (165, 105)], TAN, 6)
    c.enemy(200, 130, 0.8, scared=True)
    c.arrow(225, 60, 225, 95, RED)


def last_round(c):
    c.bucket(5, 5, PURPLE)
    drink(c, 125, 110, 1.2)
    c.shield(70, 60, 0.6); c.moon(200, 45)


def shot_glass(c):
    _g(c); julian(c, 60, 165)
    for x in (130, 160, 190):
        c.poly([(x, 60), (x + 18, 60), (x + 15, 90), (x + 3, 90)], fill=AQUA, outline=BLACK)
    c.enemy(215, 140, 0.6)


def watch_your_back(c):
    _g(c); julian(c, 60, 165); guy(c, 180, 165, BLUE)
    c.shield(60, 50, 0.5); c.shield(180, 50, 0.5)


def junk_wall(c):
    _g(c); bubbles(c, 70, 165)
    for i, col in enumerate((SILVER, BROWN, GRAY, RED)):
        c.poly([(140, 150 - i * 25), (215, 150 - i * 25), (210, 125 - i * 25), (145, 125 - i * 25)], fill=col, outline=BLACK)


def tool_belt(c):
    c.bucket(5, 5, BROWN)
    c.line([(30, 110), (220, 110)], TAN, 14)
    for x in (70, 120, 170): c.line([(x, 80), (x, 130)], SILVER, 5)
    c.blob(125, 110, 10, fill=YELLOW)


def kitty_frenzy(c):
    _g(c)
    for x, col in ((60, ORANGE), (110, SILVER), (160, BLACK)): kitty(c, x, 145, 0.6, col, mad=True)
    c.slash(200, 90, 1.0)
    c.enemy(215, 130, 0.6, scared=True)


def alley_cat(c):
    c.bucket(5, 5, NAVY)
    _g(c); c.moon(200, 40)
    kitty(c, 90, 140, 0.9, GRAY, mad=True)
    c.slash(170, 100, 0.9); c.enemy(210, 135, 0.6, scared=True)


def taped_glasses(c):
    c.blob(85, 100, 35, fill=WHITE, outline=BLACK, w=6); c.blob(165, 100, 35, fill=WHITE, outline=BLACK, w=6)
    c.poly([(115, 92), (135, 92), (135, 108), (115, 108)], fill=WHITE, outline=GRAY)
    c.card(215, 150, 0.5)


def cart_rodeo(c):
    _g(c)
    c.poly([(60, 100), (170, 100), (160, 140), (70, 140)], fill=SILVER, outline=GRAY)
    c.blob(80, 152, 8, fill=BLACK); c.blob(150, 152, 8, fill=BLACK)
    bubbles(c, 110, 105, 0.6); kitty(c, 150, 95, 0.4, ORANGE)
    c.enemy(215, 135, 0.6, scared=True)


def spare_room(c):
    c.bucket(5, 5, TAN)
    c.poly([(40, 150), (40, 80), (110, 40), (180, 80), (180, 150)], fill=SILVER, outline=BLACK)
    kitty(c, 110, 135, 0.5, ORANGE)
    guy(c, 215, 165, BLUE, 0.8); c.shield(215, 60, 0.5)


def punchline(c):
    _g(c); jroc(c, 70, 165)
    c.text(110, 30, "OHHH!", YELLOW, 22)
    c.enemy(205, 130, 0.8, scared=True)


def hold_the_note(c):
    c.bucket(5, 5, PURPLE)
    _g(c); jroc(c, 80, 165)
    notes(c, 130, 60, 5, YELLOW)
    c.shield(200, 110, 0.6)


def crowd_surf(c):
    c.bucket(5, 5, NAVY)
    for x in (40, 80, 120, 160, 200): guy(c, x, 185, PINK, 0.6)
    jroc(c, 120, 110, 0.6)
    c.star(40, 40); c.star(210, 40)


def curtain_call(c):
    c.bucket(5, 5, MAROON)
    c.poly([(5, 5), (60, 5), (40, 185), (5, 185)], fill=RED, outline=MAROON)
    c.poly([(245, 5), (190, 5), (210, 185), (245, 185)], fill=RED, outline=MAROON)
    jroc(c, 125, 165, 0.8)
    c.card(125, 50, 0.5)


def hot_take(c):
    _g(c); jroc(c, 70, 165)
    flame(c, 150, 70, 0.8)
    c.enemy(210, 135, 0.7, scared=True)


def hype_train(c):
    c.bucket(5, 5, SKY)
    _g(c)
    c.poly([(30, 100), (200, 100), (200, 150), (30, 150)], fill=PURPLE, outline=BLACK)
    for x in (60, 110, 160): c.blob(x, 155, 9, fill=BLACK)
    jroc(c, 80, 105, 0.5); guy(c, 150, 105, BLUE, 0.5)
    notes(c, 200, 50, 3, YELLOW)


def ghostwriter(c):
    c.bucket(5, 5, GRAY)
    c.blob(100, 90, 40, 55, fill=WHITE, outline=SILVER)
    c.blob(88, 80, 5, fill=BLACK); c.blob(112, 80, 5, fill=BLACK)
    c.card(180, 110, 0.8); c.line([(165, 100), (195, 100)], BLACK, 2); c.line([(165, 115), (195, 115)], BLACK, 2)


# ---------------------------------------------------------------- Batch 8 (Rares 1 of 2)
def seething(c):
    c.bucket(5, 5, MAROON)
    _g(c); ricky(c, 80, 165)
    c.cloud(80, 50, 0.6, GRAY); flame(c, 150, 70, 0.6)
    c.bolt(190, 60, 0.8); c.enemy(215, 135, 0.6, scared=True)


def rock_bottom(c):
    c.bucket(5, 5, BROWN)
    c.poly([(5, 150), (245, 150), (245, 185), (5, 185)], fill=GRAY, outline=BLACK)
    ricky(c, 125, 150, 0.8)
    c.card(60, 60, 0.6); c.card(190, 60, 0.6)


def blind_rage(c):
    c.bucket(5, 5, RED)
    _g(c); ricky(c, 70, 165)
    c.line([(52, 95), (88, 95)], BLACK, 6)
    for x, y in ((150, 70), (175, 100), (150, 125)): fist(c, x, y, 0.6)
    c.enemy(215, 135, 0.6, scared=True)


def last_stand(c):
    c.bucket(5, 5, NAVY)
    _g(c); ricky(c, 125, 165)
    c.shield(125, 60, 1.1)
    c.drops(90, 120, 4, 10, RED)


def settle_the_score(c):
    _g(c); ricky(c, 60, 165)
    c.text(100, 25, "1-0", BLACK, 22)
    fist(c, 140, 100, 1.0); c.slash(180, 100, 0.8)
    c.enemy(215, 135, 0.7, scared=True)


def rush(c):
    c.bucket(5, 5, YELLOW)
    _g(c); ricky(c, 125, 165)
    c.bolt(60, 60, 1.0); c.bolt(190, 60, 1.0)
    c.drops(125, 100, 4, 15, RED)


def mastermind(c):
    c.bucket(5, 5, TEAL)
    julian(c, 70, 165)
    c.card(150, 60, 0.5); c.card(190, 90, 0.5); c.card(150, 120, 0.5)
    c.arrow(120, 90, 140, 70, BLACK)


def head_of_security(c):
    _g(c); julian(c, 125, 165)
    guy(c, 50, 165, BLUE, 0.8); guy(c, 200, 165, GREEN, 0.8)
    c.shield(50, 60, 0.5); c.shield(125, 50, 0.6); c.shield(200, 60, 0.5)


def masterstroke(c):
    c.bucket(5, 5, PURPLE)
    _g(c); julian(c, 60, 165)
    c.slash(160, 100, 1.6, YELLOW)
    c.enemy(210, 135, 0.8, scared=True)


def bottoms_up(c):
    c.bucket(5, 5, ORANGE)
    _g(c); julian(c, 100, 165)
    drink(c, 170, 70, 1.0)
    c.bolt(210, 120, 0.8)


def calling_the_shots(c):
    _g(c); julian(c, 60, 165)
    c.arrow(90, 90, 160, 90, BLACK)
    c.enemy(180, 135, 0.6, scared=True); c.enemy(225, 135, 0.6, scared=True)
    c.text(150, 25, "NOW", RED, 20)


def chain_reaction(c):
    _g(c); julian(c, 50, 165)
    chain(c, 70, 100, 230, 70); chain(c, 70, 110, 230, 130)
    c.enemy(170, 145, 0.5, scared=True); c.enemy(220, 145, 0.5, scared=True)


def night_shift(c):
    c.bucket(5, 5, NAVY)
    _g(c); c.moon(200, 40)
    for x, col in ((50, ORANGE), (100, GRAY), (150, BLACK)): kitty(c, x, 145, 0.5, col, mad=True)
    c.slash(205, 120, 0.7); c.enemy(225, 135, 0.5, scared=True)


def scrap_genius(c):
    c.bucket(5, 5, TAN)
    _g(c); bubbles(c, 70, 165)
    c.blob(150, 55, 18, fill=YELLOW, outline=BLACK)
    c.line([(140, 100), (200, 100)], SILVER, 5); c.line([(150, 120), (215, 120)], SILVER, 5)


def scrap_cannon(c):
    _g(c); bubbles(c, 50, 165)
    c.poly([(80, 120), (170, 90), (175, 110), (85, 140)], fill=GRAY, outline=BLACK)
    c.blob(200, 95, 12, fill=SILVER); c.blob(225, 80, 8, fill=BROWN)
    c.enemy(215, 140, 0.6, scared=True)


def safe_house(c):
    c.bucket(5, 5, SKY)
    _g(c)
    c.poly([(40, 160), (40, 90), (125, 40), (210, 90), (210, 160)], fill=BROWN, outline=BLACK)
    for x, col in ((90, ORANGE), (125, GRAY), (160, BLACK)): kitty(c, x, 150, 0.4, col)
    c.shield(125, 85, 0.6)


def lucky_cat(c):
    c.bucket(5, 5, RED)
    kitty(c, 110, 140, 1.0, YELLOW)
    c.card(200, 60, 0.6); c.star(50, 40); c.star(200, 140)


def tomcat(c):
    _g(c)
    kitty(c, 90, 145, 1.2, ORANGE, mad=True)
    c.slash(170, 100, 1.0); c.enemy(215, 135, 0.7, scared=True)


def legend_status(c):
    c.bucket(5, 5, PURPLE)
    jroc(c, 125, 165)
    c.poly([(95, 45), (110, 25), (125, 40), (140, 25), (155, 45)], fill=YELLOW, outline=BLACK)
    c.star(50, 60); c.star(200, 60)


def fireworks(c):
    c.bucket(5, 5, NAVY)
    for x, y, col in ((60, 50, RED), (130, 35, YELLOW), (200, 55, LIME)):
        c.spray(x, y, 25, col, 50)
    jroc(c, 125, 175, 0.7)


def showstopper(c):
    _g(c); jroc(c, 70, 165)
    c.text(120, 25, "STOP", RED, 22)
    for y in (80, 100, 120, 140): c.line([(130, y), (180, y - 5)], YELLOW, 3)
    c.enemy(215, 135, 0.7, scared=True)


def remix(c):
    c.bucket(5, 5, PINK)
    c.blob(125, 100, 50, fill=BLACK); c.blob(125, 100, 12, fill=RED)
    c.spiral(125, 100, 40, GRAY)
    c.bolt(210, 50, 0.8)


def world_tour(c):
    c.bucket(5, 5, SKY)
    c.blob(125, 100, 55, fill=BLUE, outline=BLACK); c.blob(110, 85, 20, 15, fill=GREEN, outline=GREEN)
    c.blob(150, 120, 15, 10, fill=GREEN, outline=GREEN)
    jroc(c, 125, 60, 0.4); notes(c, 40, 40, 3, YELLOW)


def standing_ovation(c):
    c.bucket(5, 5, MAROON)
    for x in (40, 85, 165, 210): guy(c, x, 185, PINK, 0.6)
    jroc(c, 125, 130, 0.7)
    c.shield(125, 40, 0.5)


# ---------------------------------------------------------------- Batch 9 (Rares 2 of 2)
def go_kart(c, x, y, s=1.0, color=RED):
    """A junk go-kart, its middle at (x, y)."""
    c.poly([(x - 50 * s, y), (x + 45 * s, y), (x + 55 * s, y + 18 * s), (x - 50 * s, y + 18 * s)], fill=color, outline=BLACK)
    c.blob(x - 35 * s, y + 24 * s, 11 * s, fill=BLACK); c.blob(x + 38 * s, y + 24 * s, 11 * s, fill=BLACK)
    c.line([(x + 20 * s, y), (x + 10 * s, y - 20 * s)], GRAY, 3)


def spite(c):
    c.bucket(5, 5, MAROON)
    _g(c); ricky(c, 90, 165)
    c.text(130, 30, "remember", WHITE, 16)
    c.enemy(205, 130, 0.8)


def eruption(c):
    c.bucket(5, 5, ORANGE)
    c.poly([(60, 185), (125, 70), (190, 185)], fill=BROWN, outline=BLACK)
    flame(c, 125, 45, 1.0); ricky(c, 125, 110, 0.4)
    c.enemy(40, 160, 0.5, scared=True); c.enemy(215, 160, 0.5, scared=True)


def adrenaline(c):
    c.bucket(5, 5, LIME)
    _g(c); ricky(c, 110, 165)
    c.bolt(60, 70, 1.0); c.drops(150, 100, 4, 10, RED)
    c.arrow(190, 130, 190, 60, RED)


def beatdown(c):
    _g(c); ricky(c, 60, 165)
    for x, y in ((140, 70), (165, 95), (140, 120), (175, 60), (180, 125)): fist(c, x, y, 0.5)
    c.enemy(220, 135, 0.6, scared=True)


def dig_in(c):
    c.bucket(5, 5, BROWN)
    c.poly([(5, 140), (245, 140), (245, 185), (5, 185)], fill=TAN, outline=BLACK)
    ricky(c, 110, 160, 0.9); c.shield(180, 80, 0.8)


def ice_pack(c):
    c.bucket(5, 5, SKY)
    _g(c); ricky(c, 90, 165)
    c.poly([(70, 70), (110, 70), (110, 95), (70, 95)], fill=AQUA, outline=BLUE)
    c.shield(180, 90, 0.8)


def iron_liver(c):
    c.bucket(5, 5, GRAY)
    julian(c, 90, 165)
    c.shield(180, 80, 0.8); drink(c, 180, 150, 0.6)


def final_warning(c):
    _g(c); julian(c, 60, 165)
    c.text(110, 25, "LAST TIME", RED, 18)
    c.line([(95, 100), (160, 95)], TAN, 6)
    c.enemy(205, 130, 0.8, scared=True)


def grand_plan(c):
    c.bucket(5, 5, NAVY)
    c.poly([(40, 40), (210, 40), (210, 150), (40, 150)], fill=WHITE, outline=BLACK)
    c.arrow(60, 130, 120, 70, RED); c.arrow(130, 70, 190, 110, RED)
    c.blob(60, 130, 6, fill=BLUE); c.text(175, 55, "X", RED, 22)


def called_it(c):
    _g(c); julian(c, 70, 165)
    c.card(140, 50, 0.4); c.card(170, 50, 0.4)
    c.slash(170, 110, 1.0); c.enemy(215, 135, 0.6, scared=True)


def circle_the_wagons(c):
    c.bucket(5, 5, TAN)
    for x in (60, 125, 190): c.poly([(x - 30, 120), (x + 30, 120), (x + 30, 150), (x - 30, 150)], fill=SILVER, outline=BLACK)
    julian(c, 125, 115, 0.5); c.shield(125, 40, 0.6)


def liquid_courage(c):
    c.bucket(5, 5, PURPLE)
    _g(c); julian(c, 90, 165)
    drink(c, 170, 80, 1.0, spilled=True)
    c.arrow(210, 140, 210, 70, RED)


def turbo(c):
    c.bucket(5, 5, SKY)
    _g(c); go_kart(c, 120, 130)
    for y in (125, 140): c.line([(20, y), (55, y)], GRAY, 2)
    flame(c, 60, 135, 0.5); bubbles(c, 110, 125, 0.5)


def full_rebuild(c):
    _g(c); go_kart(c, 125, 130, 1.1)
    for x, y in ((50, 50), (110, 40), (180, 50)): c.blob(x, y, 9, fill=SILVER, outline=GRAY)
    c.arrow(125, 70, 125, 110, BLACK)


def floor_it(c):
    _g(c); go_kart(c, 100, 130)
    bubbles(c, 95, 125, 0.5)
    for y in (120, 135, 150): c.line([(10, y), (40, y)], GRAY, 2)
    c.enemy(215, 135, 0.7, scared=True)


def catnado(c):
    c.bucket(5, 5, GRAY)
    c.spiral(125, 90, 60, WHITE, turns=4)
    for x, y, col in ((100, 60, ORANGE), (150, 90, BLACK), (115, 120, SILVER)): kitty(c, x, y, 0.4, col, mad=True)
    c.enemy(40, 160, 0.5, scared=True); c.enemy(215, 160, 0.5, scared=True)


def pit_stop(c):
    c.bucket(5, 5, YELLOW)
    _g(c); go_kart(c, 140, 130)
    bubbles(c, 50, 165, 0.8); c.shield(200, 60, 0.5); c.card(140, 50, 0.4)


def cat_cuddles(c):
    c.bucket(5, 5, PINK)
    bubbles(c, 125, 170)
    for x, col in ((90, ORANGE), (160, SILVER)): kitty(c, x, 110, 0.5, col)
    c.shield(125, 40, 0.5)


def back_to_back(c):
    c.bucket(5, 5, PURPLE)
    jroc(c, 90, 165); jroc(c, 160, 165)
    c.card(125, 40, 0.5); notes(c, 40, 50, 3, YELLOW)


def pick_it_back_up(c):
    c.bucket(5, 5, NAVY)
    _g(c); jroc(c, 80, 165, mic=False)
    micro(c, 150, 150); c.arrow(150, 135, 110, 95, YELLOW)
    c.enemy(215, 135, 0.6, scared=True)


def hit_single(c):
    c.bucket(5, 5, SKY)
    c.blob(125, 90, 55, fill=BLACK); c.blob(125, 90, 15, fill=YELLOW)
    c.text(90, 160, "#1", RED, 22); notes(c, 200, 40, 3, PURPLE)


def studio_time(c):
    c.bucket(5, 5, BROWN)
    c.poly([(30, 110), (220, 110), (220, 150), (30, 150)], fill=GRAY, outline=BLACK)
    for x in range(45, 210, 20): c.line([(x, 115), (x, 145)], SILVER, 3)
    jroc(c, 125, 105, 0.5); notes(c, 60, 40, 4, YELLOW)


def spotlight(c):
    c.bucket(5, 5, BLACK)
    c.poly([(110, 5), (140, 5), (200, 185), (50, 185)], fill=YELLOW, outline=YELLOW)
    jroc(c, 125, 170, 0.8)


def flow_state(c):
    c.bucket(5, 5, AQUA)
    _g(c); jroc(c, 60, 165)
    c.wave(100, 90, 90, 40)
    c.enemy(215, 135, 0.6, scared=True)


RECIPES = {f.__name__: f for f in (
    haymaker, big_plan, shove, flip_out, cool_down, fistfight, worked_up, trash_talk, blow_up, bad_idea,
    about_to_snap, seeing_red, grudge, total_meltdown, hot_streak, the_big_score,
    chain_whip, pour_one, steady_hand, cool_customer, top_up, chain_sweep, body_check, got_your_back, mean_drunk,
    down_it, chain_lash, planned_it_out, cheers, steady_pour, last_call, cool_head,
    wrench_whack, here_kitty, rescue_mission, cat_nap, cart_crash, patch_job, spanner_tap, kitty_treats,
    sharp_claws, overprotective, catfight, hiss, sic_em, crazy_cat_man, full_house, stampede,
    mic_drop, hype_up, ad_lib, backup_dancer, double_time, diss_track, keep_it_moving, pump_it_up, on_beat,
    hype_man, drop_the_beat, fade_out, the_hook, platinum_record, grand_finale, in_the_zone,
    strike_ricky, defend_ricky, hothead_strike, square_up, strike_julian, defend_julian, steady_strike, keep_it_level, strike_bubbles, defend_bubbles, wake_the_kitties, litter_shield,
    strike_j_roc, defend_j_roc, freestyle, rest_beat,
    kick_the_door_in, smoke_break, backhand, business_plan, hubcap_toss, feeding_time, on_the_one, sound_check,
    bottle_smash, rough_night, heads_up, quick_sip, nuts_and_bolts, look_out_boys, beatbox, shout_out,
    reckless_swing, walk_it_off, bar_brawl, thick_skull, last_legs, nothing_to_lose, cover_fire, smooth_talk, team_meeting, lookout_duty, designated_driver, run_the_park, shed_walls, guard_cat, duct_tape, neighborhood_watch, protective_instincts, hunker_down, rapid_fire, warm_up, speed_rap, no_pause, double_up, mixtape,
    come_at_me, shoulder_charge, payback, bring_it_on, revenge_plot, never_back_down, notes_for_later, wait_for_it, the_long_game, contingency_plan, cash_in, ten_steps_ahead, scrap_metal, junk_toss, spare_parts, tinker, workshop, junkyard_king, crowd_work, turn_it_up, bring_the_crowd, stage_presence, pass_the_mic, headliner,
    sucker_punch, headbutt, wild_swings, blow_off_steam, chip_on_shoulder, punch_the_wall, hold_a_grudge, double_wrap, fresh_pour, crowbar, bide_time, stare_down, quick_jab, calculated, psst_psst, wrench_throw, fix_the_fence, pounce, cardboard_box, pocket_junk, rusty_nail, bass_drop, interlude, cypher, drop_it, chorus, name_drop, hard_bars,
    losing_it, tantrum, scar_tissue, bleeding_knuckles, second_wind, fuming, lash_out, on_the_rocks, nightcap, training_day, chain_spin, ace_in_the_hole, measured_response, round_on_me, hairball, catnip, hard_hat, scrap_storm, foster_home, cat_pile, recycling, groove, triplet, b_side, echo, last_verse, encore, record_scratch,
    rampage, boiling_point, all_in, hard_living, squared_off, grudge_match, hot_hands, tough_guy_act, open_bar, disarm, steady_aim, back_me_up, organized, hold_the_line, big_payoff, composure, new_litter, toolbox, group_patch, snatch, blowtorch, cat_door, screwdriver, supply_run, battle_rap, sample, roast, outro, rhythm_section, off_beat, feature_verse, spit_bars,
    knuckle_sandwich, heated_argument, bloody_nose, bad_blood, slow_burn, mad_dash, pain_train, even_keel, clean_up, pocket_money, firm_hand, last_round, shot_glass, watch_your_back, junk_wall, tool_belt, kitty_frenzy, alley_cat, taped_glasses, cart_rodeo, spare_room, punchline, hold_the_note, crowd_surf, curtain_call, hot_take, hype_train, ghostwriter,
    seething, rock_bottom, blind_rage, last_stand, settle_the_score, rush, mastermind, head_of_security, masterstroke, bottoms_up, calling_the_shots, chain_reaction, night_shift, scrap_genius, scrap_cannon, safe_house, lucky_cat, tomcat, legend_status, fireworks, showstopper, remix, world_tour, standing_ovation,
    spite, eruption, adrenaline, beatdown, dig_in, ice_pack, iron_liver, final_warning, grand_plan, called_it, circle_the_wagons, liquid_courage, turbo, full_rebuild, floor_it, catnado, pit_stop, cat_cuddles, back_to_back, pick_it_back_up, hit_single, studio_time, spotlight, flow_state)}


def generic(c, char, card_type):
    c.line([(0, 168), (250, 166)], GREEN, 3)
    guy(c, 70, 165, CHAR_COLORS.get(char, GRAY))
    if card_type == "Attack":
        c.enemy(180, 120, 1.2)
        c.slash(180, 115)
    elif card_type == "Skill":
        c.shield(170, 100, 1.4)
    else:
        c.star(170, 80, 22)
        c.spray(170, 80, 40, YELLOW, 80)


def card_art(card_id, char, card_type):
    """Returns (big 1000x760, small 250x190) images."""
    seed = int(hashlib.md5(card_id.encode()).hexdigest(), 16)
    c = Canvas(seed)
    RECIPES.get(card_id, lambda cv: generic(cv, char, card_type))(c)
    # thin black border, like a pasted-in Paint canvas
    c.d.rectangle([0, 0, W - 1, H - 1], outline=BLACK, width=1)
    return c.img.resize((W * 4, H * 4), Image.NEAREST), c.img
