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


RECIPES = {f.__name__: f for f in (
    haymaker, big_plan, shove, flip_out, cool_down, fistfight, worked_up, trash_talk, blow_up, bad_idea,
    about_to_snap, seeing_red, grudge, total_meltdown, hot_streak, the_big_score,
    chain_whip, pour_one, steady_hand, cool_customer, top_up, chain_sweep, body_check, got_your_back, mean_drunk,
    down_it, chain_lash, planned_it_out, cheers, steady_pour, last_call, cool_head)}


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
