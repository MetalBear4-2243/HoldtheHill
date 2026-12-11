"""Hold the Hill: nest home screen art (Task 1 of the nest home screen plan).

Draws, on a fixed palette (Cartridge 64 plus the Hold the Hill skin's cream and gold):
  Nest_View.png, Room_MapRoom.png, Room_Workshop.png, Room_QueensChamber.png, Room_Surface.png  (640x360)
  Ant_Walk.png, Ant_Carry.png, Lantern_Flicker.png, Lantern_Flicker_Small.png, Queen_Breathe.png,
  Queen_Breathe_Small.png  (4 frames each)
  Room_Glow_<Room>.png  (640x360, transparent, one hover-glow outline per nest room)
  rooms.json  (rects, map pin slots, room outlines, tunnel paths, lantern and sprite placements)

Run from anywhere:  python -I build_nest_art.py
Writes into the folder above this script (the Art folder). Re-runnable; the output is the same every run
(seeded randomness). Needs Pillow and numpy.
"""
import json
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.dirname(HERE)
W, H = 640, 360

FONT_TITLE = r"B:\Projects\GameDev\Source\2D\hold-the-hill-fonts\TTF\HoldTheHillPixel-Bold.ttf"

# ---------------------------------------------------------------- palette
# Cartridge 64 (general-styles c64), same order as the ant kingdom kit (antkit.py), then the two
# Hold the Hill skin tones from the game UI kit: cream #FFF1D6 (index 64) and gold #ECC477 (index 65).
CART64 = [
    "#000000", "#161616", "#484848", "#808080", "#bebebe", "#ffffff",
    "#6f0003", "#9c0007", "#cc000c", "#f72524", "#ff7264",
    "#a05000", "#ca6800", "#f68000", "#ffaf78",
    "#ac9800", "#cbb400", "#e9d23e", "#fff19b",
    "#004510", "#006f20", "#009b30", "#2fc84e", "#7bef87",
    "#5b8300", "#78ab00", "#99d42f", "#c7f884",
    "#00423c", "#00756c", "#00ada0", "#66e3d4",
    "#0d2656", "#0e3c96", "#1a58d1", "#3579ff", "#71a3ff",
    "#007590", "#009ec2", "#30c7f2", "#ace9ff",
    "#28245c", "#493fa7", "#6d63e8", "#9797ff",
    "#431d5e", "#6c2d98", "#9547cd", "#bc6cf9", "#d5a6ff",
    "#8c1370", "#c631a1", "#f862ce", "#ffb7e6",
    "#352517", "#583d22", "#7c5833", "#9f754b", "#c19469",
    "#8b5241", "#ae6d59", "#cf8b76", "#edac97", "#ffd3c5",
]
CREAM, GOLD = "#fff1d6", "#ecc477"
PALETTE = CART64 + [CREAM, GOLD]
IDX = {c: i for i, c in enumerate(PALETTE)}
RGB = np.array([[int(c[1:3], 16), int(c[3:5], 16), int(c[5:7], 16)] for c in PALETTE], np.uint8)

INK = "#161616"
# ramps, dark -> light
SOIL = ["#161616", "#352517", "#583d22", "#7c5833", "#9f754b"]
WALL = ["#352517", "#583d22", "#7c5833", "#8b5241", "#ae6d59", "#cf8b76", "#ffaf78"]
TUNNEL = ["#352517", "#583d22", "#7c5833", "#8b5241", "#ae6d59"]
FLOOR = ["#352517", "#583d22", "#7c5833", "#9f754b", "#c19469"]
WOOD = ["#161616", "#352517", "#6f0003", "#a05000", "#ca6800", "#ffaf78"]
BRASS = ["#352517", "#a05000", "#ca6800", GOLD, CREAM]
PAPER = ["#c19469", "#edac97", "#ffd3c5", CREAM]
GLOWGLASS = ["#ca6800", "#f68000", "#ffaf78", "#fff19b"]
MOSS = ["#004510", "#006f20", "#5b8300", "#78ab00", "#99d42f"]
GRASS = ["#004510", "#006f20", "#009b30", "#5b8300", "#78ab00"]
LEAF = ["#004510", "#5b8300", "#78ab00", "#99d42f"]
CLOTH = ["#352517", "#6f0003", "#9c0007", "#cc000c", "#f72524"]
STRAW = ["#583d22", "#a05000", "#ac9800", "#cbb400", "#e9d23e"]
EGG = ["#cf8b76", "#edac97", "#ffd3c5", CREAM]
QUEEN = ["#161616", "#352517", "#583d22", "#8b5241", "#ae6d59", "#cf8b76"]
SKY = ["#28245c", "#431d5e", "#6c2d98", "#8b5241", "#ae6d59", "#cf8b76", "#ffaf78", "#fff19b"]

BAYER4 = (np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) + 0.5) / 16


def ix(ramp):
    return np.array([IDX[c] for c in ramp], np.int16)


def bayer(w, h):
    return np.tile(BAYER4, (h // 4 + 1, w // 4 + 1))[:h, :w]


def levels(v, n, sharp=3.0):
    """Quantise v (0..1) to n bands. Bands are flat; only a narrow seam between two bands is
    ordered-dithered (sharp sets how narrow). Returns int band indices."""
    h, w = v.shape
    s = np.clip(v, 0, 1) * (n - 1)
    b = np.floor(s)
    f = s - b
    f2 = np.clip((f - 0.5) * sharp + 0.5, 0, 1)
    return np.clip(b + (f2 > bayer(w, h)), 0, n - 1).astype(int)


# ---------------------------------------------------------------- canvas and masks
class Cv:
    def __init__(self, w=W, h=H):
        self.w, self.h = w, h
        self.a = np.full((h, w), -1, np.int16)

    def fill(self, m, c):
        self.a[m] = -1 if c is None else IDX[c]

    def fill_levels(self, m, L, ramp):
        self.a[m] = ix(ramp)[np.clip(L, 0, len(ramp) - 1)][m]

    def px(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.a[y, x] = IDX[c]

    def get(self, x, y):
        return PALETTE[self.a[y, x]] if self.a[y, x] >= 0 else None

    def blit(self, o, x, y):
        x0, y0 = max(0, x), max(0, y)
        x1, y1 = min(self.w, x + o.w), min(self.h, y + o.h)
        if x1 <= x0 or y1 <= y0:
            return
        src = o.a[y0 - y:y1 - y, x0 - x:x1 - x]
        dst = self.a[y0:y1, x0:x1]
        dst[src >= 0] = src[src >= 0]

    def image(self):
        out = np.zeros((self.h, self.w, 4), np.uint8)
        ok = self.a >= 0
        out[ok, :3] = RGB[self.a[ok]]
        out[ok, 3] = 255
        return Image.fromarray(out, "RGBA")


def grid(w=W, h=H):
    return np.mgrid[0:h, 0:w]


def _mask(draw_fn, w=W, h=H):
    im = Image.new("1", (w, h), 0)
    draw_fn(ImageDraw.Draw(im))
    return np.array(im, bool)


def mpoly(pts, w=W, h=H):
    return _mask(lambda d: d.polygon([tuple(p) for p in pts], fill=1, outline=1), w, h)


def mell(x0, y0, x1, y1, w=W, h=H):
    return _mask(lambda d: d.ellipse([x0, y0, x1, y1], fill=1, outline=1), w, h)


def mrect(x, y, rw, rh, w=W, h=H):
    m = np.zeros((h, w), bool)
    m[max(0, y):max(0, y + rh), max(0, x):max(0, x + rw)] = True
    return m


def mline(pts, width, w=W, h=H):
    pts = [tuple(p) for p in pts]

    def fn(d):
        if width <= 1:
            d.line(pts, fill=1, width=1)
            return
        d.line(pts, fill=1, width=width, joint="curve")
        r = width / 2
        for x, y in pts:
            d.ellipse([x - r + 0.5, y - r + 0.5, x + r - 0.5, y + r - 0.5], fill=1)
    return _mask(fn, w, h)


def shift(m, dx, dy):
    h, w = m.shape
    out = np.zeros_like(m)
    ys, yd = (slice(0, h - dy), slice(dy, h)) if dy >= 0 else (slice(-dy, h), slice(0, h + dy))
    xs, xd = (slice(0, w - dx), slice(dx, w)) if dx >= 0 else (slice(-dx, w), slice(0, w + dx))
    out[yd, xd] = m[ys, xs]
    return out


def dil(m, r=1, diag=False):
    for _ in range(r):
        o = m | shift(m, 1, 0) | shift(m, -1, 0) | shift(m, 0, 1) | shift(m, 0, -1)
        if diag:
            o |= shift(m, 1, 1) | shift(m, -1, 1) | shift(m, 1, -1) | shift(m, -1, -1)
        m = o
    return m


def ero(m, r=1):
    return ~dil(~m, r)


def outer(m, diag=False):
    return dil(m, 1, diag) & ~m


def lightmap(lights, amb=0.0, w=W, h=H):
    yy, xx = grid(w, h)
    v = np.zeros((h, w)) + amb
    for L in lights:
        x, y, r, i = L[:4]
        sx = L[4] if len(L) > 4 else 1.0
        sy = L[5] if len(L) > 5 else 1.0
        d = np.sqrt(((xx - x) / sx) ** 2 + ((yy - y) / sy) ** 2) / r
        v += i * np.clip(1 - d, 0, 1) ** 1.6
    return v


def vnoise(w, h, scale, rng):
    gw, gh = w // scale + 3, h // scale + 3
    g = rng.random((gh, gw)).astype(np.float32)
    im = Image.fromarray(g, "F").resize((gw * scale, gh * scale), Image.BICUBIC)
    return np.clip(np.asarray(im)[:h, :w], 0, 1)


def soil(cv, m, v, ramp, rng, pebbles=0.0008, strata=8, grain=0.003, noise=0.05, sharp=3.0):
    """Earth fill: banded light, a little low-frequency variation, dashed strata, sparse pebbles."""
    h, w = m.shape
    n = len(ramp)
    nz = vnoise(w, h, 22, rng)
    L = levels(v + (nz - 0.5) * noise * 2, n, sharp)
    xs = np.arange(w)
    for _ in range(strata):
        y0 = rng.integers(0, h)
        ys = (y0 + rng.uniform(1, 3) * np.sin(xs / rng.uniform(30, 70) + rng.random() * 6.28)).astype(int)
        dash = np.sin(xs / rng.uniform(4, 9) + rng.random() * 6.28) + np.sin(xs / rng.uniform(17, 31)) > 0.6
        ok = (ys >= 0) & (ys < h) & dash
        L[ys[ok], xs[ok]] -= 1
    g = rng.random((h, w)) < grain
    L[g] += rng.choice([-1, 1], size=int(g.sum()))
    ys_m, xs_m = np.nonzero(m)
    count = int(len(ys_m) * pebbles)
    for _ in range(count):
        k = rng.integers(len(ys_m))
        px0, py0 = xs_m[k], ys_m[k]
        pw, ph = int(rng.integers(2, 6)), int(rng.integers(2, 4))
        for dy in range(ph):
            for dx in range(pw):
                if ((dx + 0.5 - pw / 2) / (pw / 2)) ** 2 + ((dy + 0.5 - ph / 2) / (ph / 2)) ** 2 > 1.15:
                    continue
                X, Y = px0 + dx, py0 + dy
                if 0 <= X < w and 0 <= Y < h:
                    L[Y, X] = L[py0, px0] + (1 if (dy == 0 or dx == 0) else 0)
        if 0 <= py0 + ph < h:
            for dx in range(pw):
                if px0 + dx < w:
                    L[py0 + ph, px0 + dx] = L[py0, px0] - 1
    cv.fill_levels(m, np.clip(L, 0, n - 1), ramp)


def shade(cv, m, ramp, tolight=(-0.6, -0.8), base=0.5, k=0.9, blur=2.5, sharp=3.0, outline=INK,
          extra=None, diag=False):
    """Fill a mask with a soft round-ish shading from its own silhouette (lit from tolight), banded."""
    if not m.any():
        return
    im = Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(blur))
    b = np.asarray(im, float) / 255
    gy, gx = np.gradient(b)
    lit = -(gx * tolight[0] + gy * tolight[1])
    mx = np.abs(lit[m]).max() + 1e-6
    v = base + k * 0.5 * lit / mx
    v -= (1 - np.clip(b, 0, 1)) * 0.25
    if extra is not None:
        v = v + extra
    cv.fill_levels(m, levels(v, len(ramp), sharp), ramp)
    if outline:
        cv.fill(outer(m, diag), outline)


def boxshade(cv, x, y, w, h, ramp, outline=INK, top=True):
    """A flat box: mid tone, light top/left edge, dark bottom/right edge, outline."""
    n = len(ramp)
    mid = n // 2
    m = mrect(x, y, w, h, cv.w, cv.h)
    cv.fill(m, ramp[mid])
    cv.fill(mrect(x, y, w, 1, cv.w, cv.h), ramp[min(n - 1, mid + 1)] if top else ramp[mid])
    cv.fill(mrect(x, y, 1, h, cv.w, cv.h), ramp[min(n - 1, mid + 1)])
    cv.fill(mrect(x, y + h - 1, w, 1, cv.w, cv.h), ramp[max(0, mid - 1)])
    cv.fill(mrect(x + w - 1, y + 1, 1, h - 1, cv.w, cv.h), ramp[max(0, mid - 1)])
    if outline:
        cv.fill(outer(m), outline)
    return m


def chamber_poly(cx, cy, w, h, top_exp=2.0, bot_exp=5.0, bot_frac=0.42, n=48):
    """An ant chamber: a round dome on top, a flatter floor below. Returns integer points."""
    rx, ht, hb = w / 2, h * (1 - bot_frac), h * bot_frac
    pts = []
    for i in range(n):
        t = 2 * math.pi * i / n
        c, s = math.cos(t), math.sin(t)
        e = top_exp if s < 0 else bot_exp
        y = cy - ht * abs(s) ** (2 / e) if s < 0 else cy + hb * abs(s) ** (2 / e)
        x = cx + rx * math.copysign(abs(c) ** (2 / e), c)
        pts.append((int(round(x)), int(round(y))))
    out = []
    for p in pts:
        if not out or out[-1] != p:
            out.append(p)
    return out


def catmull(pts, step=2.0):
    """Smooth a control polyline (Catmull-Rom), sampled roughly every `step` pixels."""
    P = [pts[0]] + list(pts) + [pts[-1]]
    out = []
    for i in range(1, len(P) - 2):
        p0, p1, p2, p3 = (np.array(P[j], float) for j in (i - 1, i, i + 1, i + 2))
        seg = max(2, int(np.linalg.norm(p2 - p1) / step))
        for s in range(seg):
            t = s / seg
            q = 0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t
                       + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3)
            out.append((float(q[0]), float(q[1])))
    out.append(tuple(map(float, pts[-1])))
    return out


def resample(path, every):
    """Pick points about `every` px apart along a dense path; keep both ends. Integer points."""
    out = [path[0]]
    acc = 0.0
    for a, b in zip(path, path[1:]):
        acc += math.dist(a, b)
        if acc >= every:
            out.append(b)
            acc = 0.0
    if out[-1] != path[-1]:
        out.append(path[-1])
    return [[int(round(x)), int(round(y))] for x, y in out]


def bbox(m):
    ys, xs = np.nonzero(m)
    return [int(xs.min()), int(ys.min()), int(xs.max() - xs.min() + 1), int(ys.max() - ys.min() + 1)]


def text_mask(text, path, size):
    f = ImageFont.truetype(path, size)
    im = Image.new("L", (size * len(text) + 20, size * 2), 0)
    d = ImageDraw.Draw(im)
    d.fontmode = "1"
    d.text((4, 4), text, font=f, fill=255)
    a = np.array(im) > 127
    x, y, w, h = bbox(a)
    return a[y:y + h, x:x + w]


def carve(cv, m, v, ramp, outline=INK):
    """A hollow (room or tunnel) cut into the soil: banded light, darker ceiling, lit trodden floor."""
    n = len(ramp)
    L = levels(v, n)
    top = m & ~shift(m, 0, 1)
    top2 = m & ~shift(m, 0, 2) & ~top
    bottom = m & ~shift(m, 0, -1)
    sides = m & (~shift(m, 1, 0) | ~shift(m, -1, 0)) & ~top & ~bottom
    L[top] -= 2
    L[top2] -= 1
    L[sides] -= 1
    L[bottom] += 1
    cv.fill_levels(m, np.clip(L, 0, n - 1), ramp)
    if outline:
        cv.fill(outer(m), outline)


def ceiling_y(m, x):
    ys = np.nonzero(m[:, x])[0]
    return int(ys.min())


def floor_y(m, x):
    ys = np.nonzero(m[:, x])[0]
    return int(ys.max())


# ---------------------------------------------------------------- sprites
def lantern(w, h, frame):
    """A brass lantern with a candle flame, w x h incl. a 1 px outline. frame 0..3 changes the flame."""
    cv = Cv(w, h)
    grow = [1.0, 1.12, 0.9, 1.05][frame]
    bright = [0.0, 0.07, -0.1, 0.03][frame]
    cx = (w - 1) / 2
    ring_h = max(2, round(h * 0.09))
    cap_h = max(2, round(h * 0.17))
    base_h = max(2, round(h * 0.11))
    body_t = 1 + ring_h + cap_h
    body_b = h - 2 - base_h
    # ring (hook)
    rw = max(3, round(w * 0.22)) | 1
    rx0 = int(round(cx - rw // 2))
    ring = mell(rx0, 1, rx0 + rw - 1, 1 + ring_h + 1, w, h) & ~mell(rx0 + 1, 2, rx0 + rw - 2, ring_h + 1, w, h) \
        if rw >= 5 else mrect(rx0, 1, rw, ring_h, w, h) & ~mrect(rx0 + 1, 1, rw - 2, ring_h - 1, w, h)
    cv.fill(ring, BRASS[2])
    # cap: trapezoid
    capt = [(cx - w * 0.22, 1 + ring_h), (cx + w * 0.22, 1 + ring_h), (w - 2, body_t - 1), (1, body_t - 1)]
    capm = mpoly(capt, w, h)
    cv.fill(capm, BRASS[2])
    cv.fill(capm & ~shift(capm, 0, 1), BRASS[3])
    cv.fill(capm & ~shift(capm, 0, -1), BRASS[1])
    # glass + posts
    glass = mrect(1, body_t, w - 2, body_b - body_t + 1, w, h)
    yy, xx = grid(w, h)
    fy = body_t + (body_b - body_t) * 0.62
    d = np.sqrt(((xx - cx) / (w * 0.5)) ** 2 + ((yy - fy) / (h * 0.42)) ** 2)
    gv = 1.0 - d + bright
    cv.fill_levels(glass, levels(gv, len(GLOWGLASS), 2.5), GLOWGLASS)
    post = 2 if w >= 16 else 1
    cv.fill(mrect(1, body_t, post, body_b - body_t + 1, w, h), BRASS[1])
    cv.fill(mrect(w - 1 - post, body_t, post, body_b - body_t + 1, w, h), BRASS[1])
    if w >= 16:
        cv.fill(mrect(1, body_t, 1, body_b - body_t + 1, w, h), BRASS[2])
        mid = int(round(cx))
        cv.fill(mrect(mid, body_t, 1, body_b - body_t + 1, w, h) & ~mrect(mid, int(fy) - 6, 1, 12, w, h), BRASS[1])
    # flame
    fh = max(3, (body_b - body_t) * 0.5 * grow)
    fw = max(1, w * 0.17)
    fx = cx
    if w >= 16:
        flame_out = mpoly([(fx, fy - fh), (fx + fw, fy - fh * 0.25), (fx + fw * 0.8, fy + fh * 0.25),
                           (fx, fy + fh * 0.32), (fx - fw * 0.8, fy + fh * 0.25), (fx - fw, fy - fh * 0.25)], w, h)
        flame_in = mpoly([(fx, fy - fh * 0.62), (fx + fw * 0.5, fy - fh * 0.05), (fx, fy + fh * 0.2),
                          (fx - fw * 0.5, fy - fh * 0.05)], w, h)
        cv.fill(flame_out, "#f68000")
        cv.fill(ero(flame_out) | flame_in, "#fff19b")
        cv.fill(flame_in & ero(flame_in | ero(flame_out)), CREAM)
        wick = int(round(fy + fh * 0.32))
        cv.fill(mrect(int(round(cx)) - 1, wick, 3, body_b - wick + 1, w, h), CREAM)
        cv.fill(mrect(int(round(cx)) + 1, wick, 1, body_b - wick + 1, w, h), "#cf8b76")
    else:
        top = int(round(fy - fh * 0.7))
        cv.fill(mrect(int(cx), top, 1, int(round(fy)) - top + 1, w, h), CREAM)
        if frame in (1, 3):
            cv.px(int(cx), top - 1, "#fff19b")
    # base
    baset = [(1, body_b + 1), (w - 2, body_b + 1), (cx + w * 0.32, h - 2), (cx - w * 0.32, h - 2)]
    basem = mpoly(baset, w, h) | mrect(1, body_b + 1, w - 2, 1, w, h)
    cv.fill(basem, BRASS[2])
    cv.fill(basem & ~shift(basem, 0, -1), BRASS[1])
    cv.fill(mrect(1, body_b + 1, w - 2, 1, w, h), BRASS[3])
    body = cv.a >= 0
    cv.fill(outer(body) & ~ring, INK)
    return cv


def queen_frame(d, s=1.0, w=160, h=80):
    """The Queen resting, side view facing right, eyes closed. d (0..2) = breath (gaster swell)."""
    cv = Cv(w, h)

    def S(v):
        return v * s
    ground = S(70)
    # folded legs (behind body, drawn first)
    legs = Cv(w, h)
    for (x0, y0, x1, y1, x2, y2) in [(100, 52, 92, 64, 84, 70), (110, 54, 112, 64, 104, 70), (116, 52, 126, 62, 132, 70)]:
        m = mline([(S(x0), S(y0)), (S(x1), S(y1)), (S(x2), S(y2))], max(1, round(S(3))), w, h)
        legs.fill(m, "#352517")
        legs.fill(outer(m), INK)
    cv.blit(legs, 0, 0)
    # gaster: bottom stays on the bed, grows upward with the breath
    gr = S(40) + d * 0.5
    gry = S(23) + d
    gcx, gcy = S(52), ground - S(23) - d - S(1)
    gaster = mell(gcx - gr, gcy - gry, gcx + gr, gcy + gry, w, h)
    petiole = mell(S(88), S(44), S(98), S(54), w, h)
    thorax = mell(S(94), S(36), S(124), S(58), w, h)
    head = mell(S(120), S(30), S(146), S(55), w, h)
    for part in (gaster, petiole, thorax, head):
        shade(cv, part, QUEEN, base=0.44, k=1.2, blur=max(1.2, S(4)), outline=None, sharp=6)
    # gaster segment bands
    if s >= 0.6:
        yy, xx = grid(w, h)
        for bx in (S(36), S(54), S(72)):
            bow = ((yy - gcy) / gry) ** 2 * S(6)
            band = gaster & (np.abs(xx - bx + bow) < 0.8) & (yy < gcy + gry - S(2)) & (yy > gcy - gry + S(2))
            cv.fill(band, "#352517")
            cv.fill(shift(band, 1, 0) & gaster & ~band, "#8b5241")
    body = gaster | petiole | thorax | head
    cv.fill(outer(body) & ~(legs.a >= 0), INK)
    # closed eye: a soft arc
    if s >= 0.6:
        for (x, y) in [(134, 41), (135, 42), (136, 42), (137, 42), (138, 41)]:
            cv.px(int(S(x)), int(S(y)), INK)
        cv.px(int(S(136)), int(S(43)), "#cf8b76")
    else:
        cv.px(int(S(136)), int(S(42)), INK)
    # mandible
    mand = mline([(S(144), S(50)), (S(149), S(52)), (S(146), S(55))], max(1, round(S(2))), w, h)
    cv.fill(mand, "#352517")
    cv.fill(outer(mand) & ~body, INK)
    # antennae drooping forward
    ant = mline([(S(136), S(32)), (S(141), S(20)), (S(151), S(17)), (S(157), S(25))], 1, w, h)
    cv.fill(ant & ~body, INK)
    # crown
    if s >= 0.6:
        cr = mpoly([(S(124), S(33)), (S(124), S(25)), (S(127), S(28)), (S(130), S(22)), (S(133), S(28)),
                    (S(136), S(25)), (S(137), S(33))], w, h)
    else:
        cr = mrect(int(S(126)), int(S(26)), max(3, int(S(10))), max(2, int(S(6))), w, h)
    cv.fill(cr, GOLD)
    cv.fill(cr & ~shift(cr, 0, -1), "#a05000")
    cv.fill(cr & ~shift(cr, 1, 0) & ~shift(cr, 0, 1), CREAM)
    cv.fill(outer(cr) & ~body, INK)
    if s >= 0.6:
        cv.px(int(S(130)), int(S(29)), "#cc000c")
    return cv


ANT_BODY = [
    # 16 x 10, side view facing right. o = ink, h = brown sheen, e = eye glint. Legs are added per frame.
    "................",
    "................",
    ".............oo.",
    "............o..o",
    "..ooo......ooo..",
    ".ohhoo..ohoohoo.",
    ".oooooooooooeoo.",
    "..ooo...........",
    "................",
    "................",
]
ANT_BODY_CARRY_ANTENNA = [(12, 3), (11, 2), (10, 2)]  # antennae swept back while carrying


def ant_frame(f, carry=False):
    """Walk cycle: tripod gait; front and back feet move together, the middle foot opposite."""
    cv = Cv(16, 10)
    cmap = {"o": INK, "h": "#583d22", "e": "#8b5241"}
    for y, row in enumerate(ANT_BODY):
        for x, ch in enumerate(row):
            if ch in cmap:
                if carry and y in (2, 3):
                    continue
                cv.px(x, y, cmap[ch])
    off = [1, 0, -1, 0][f]
    for hip, base, sign in [(10, 12, 1), (9, 9, -1), (8, 6, 1)]:
        foot = base + sign * off
        knee = (hip + foot + (1 if foot > hip else 0)) // 2
        cv.px(hip, 7, INK)
        cv.px(knee, 8, INK)
        cv.px(foot, 9, INK)
    if carry:
        for (x, y) in ANT_BODY_CARRY_ANTENNA:
            cv.px(x, y, INK)
        for (x, y, c) in [(14, 3, "#e9d23e"), (15, 3, "#cbb400"), (14, 4, "#fff19b"), (15, 4, "#e9d23e"),
                          (14, 5, "#cbb400"), (15, 5, "#ac9800")]:
            cv.px(x, y, c)
    return cv


def sheet(frames):
    w, h = frames[0].w, frames[0].h
    s = Cv(w * len(frames), h)
    for i, f in enumerate(frames):
        s.blit(f, i * w, 0)
    return s


def hang_lantern(cv, m_room, x, top_len, sprite, lantern_list, name):
    """Chain from the room ceiling at column x, then the lantern sprite. Records its rect."""
    cy = ceiling_y(m_room, x)
    y = cy + top_len
    for yy_ in range(cy, y):
        cv.px(x, yy_, "#352517" if (yy_ - cy) % 3 else "#a05000")
    sx = x - sprite.w // 2
    cv.blit(sprite, sx, y)
    lantern_list.append({"id": name, "rect": [int(sx), int(y), sprite.w, sprite.h]})
    return (x, y + sprite.h * 0.6)


# ---------------------------------------------------------------- shared room scenery
def roots(cv, m_from, rng, count, xr, maxlen=40, colors=("#352517", "#7c5833"), limit=None):
    """Thin roots hanging down from the top edge of m_from (soil above a hollow, or grass)."""
    for _ in range(count):
        x = int(rng.integers(*xr))
        col = np.nonzero(m_from[:, x])[0]
        y = int(col.min()) if len(col) else 0
        length = int(rng.integers(maxlen // 3, maxlen))
        fx = float(x)
        for i in range(length):
            fx += rng.uniform(-0.45, 0.45) + (0.15 if i % 9 < 4 else -0.15)
            X, Y = int(round(fx)), y + i
            if not (0 <= X < cv.w and 0 <= Y < cv.h):
                break
            if limit is not None and not limit[Y, X]:
                break
            cv.px(X, Y, colors[0])
            if i % 4 == 1 and i < length - 3:
                cv.px(X + 1, Y, colors[1])
            if i > length * 0.5 and rng.random() < 0.08:
                cv.px(X - 1, Y + 1, colors[0])


def room_base(rng, lights, amb=0.12, cav=None, floor_line=298, wall=WALL):
    cv = Cv()
    if cav is None:
        cav = chamber_poly(320, 200, 720, 392, top_exp=2.3, bot_exp=6.0, bot_frac=0.33)
    cm = mpoly(cav)
    yy, xx = grid()
    lv = lightmap(lights, 0.0)
    # cut soil around the chamber (dark, a frame)
    soil(cv, ~cm, 0.1 + lv * 0.35 - (yy / H) * 0.05, SOIL, rng, pebbles=0.0006, strata=14)
    # back wall
    wallm = cm & (yy < floor_line)
    rim = cm & ~ero(cm, 4)
    bl = np.asarray(Image.fromarray((cm * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(26)), float) / 255
    v = amb + lv - rim * 0.12 - np.clip(1 - bl, 0, 1) * 0.5
    soil(cv, wallm, v, wall, rng, pebbles=0.0005, strata=12, noise=0.012)
    # floor (seen slightly from above)
    floorm = cm & (yy >= floor_line)
    fv = 0.22 + lv * 0.75 - (yy - floor_line) * 0.004
    soil(cv, floorm, fv, FLOOR, rng, pebbles=0.0009, strata=3, grain=0.002, noise=0.03)
    cv.fill(floorm & (yy == floor_line), "#c19469")
    edge = cm & (yy == floor_line - 1)
    cv.fill(edge, "#583d22")
    cv.fill(outer(cm), INK)
    return cv, cm, lv


def floor_shadow(cv, x0, x1, y, depth=3):
    """A soft contact shadow on the floor under an object (dithered)."""
    for dy in range(depth):
        for x in range(x0 - dy, x1 + dy):
            if (x + dy) % 2 == 0 or dy == 0:
                if 0 <= x < cv.w and 0 <= y + dy < cv.h:
                    cv.px(x, y + dy, "#583d22" if dy else "#352517")


# ---------------------------------------------------------------- Nest_View
def draw_nest(rng, small_lantern, meta):
    cv = Cv()
    yy, xx = grid()
    # sky
    horizon = 76
    sv = 1 - (yy / horizon) ** 1.15
    sky = yy < horizon + 4
    L = levels(1 - sv, len(SKY) - 1, 2.5)
    cv.fill_levels(sky, L, SKY[:-1])
    for (x, y) in [(38, 6), (71, 15), (122, 4), (188, 11), (472, 7), (536, 15), (590, 5), (612, 19), (24, 22), (447, 18)]:
        cv.px(x, y, "#fff19b" if (x + y) % 3 else "#ffffff")
    # soft cloud streaks near the horizon
    for (x0, y0, ln) in [(30, 52, 60), (60, 55, 34), (480, 50, 70), (520, 54, 40), (150, 60, 28)]:
        cv.fill(mrect(x0, y0, ln, 1), "#cf8b76")
        cv.fill(mrect(x0 + 4, y0 + 1, ln - 10, 1), "#edac97" if y0 < 54 else "#cf8b76")
    # far hills
    far = (yy > horizon - 6 + 3 * np.sin(xx / 47) + 2 * np.sin(xx / 19 + 1)) & (yy < 90)
    cv.fill(far, "#8b5241")
    cv.fill(far & ~shift(far, 0, 1), "#ae6d59")
    near = (yy > horizon - 1 + 2 * np.sin(xx / 31 + 2)) & (yy < 90)
    cv.fill(near, "#583d22")
    # ground line and the mound
    ground = 81 + np.round(1.2 * np.sin(xx[0] / 53) + 0.8 * np.sin(xx[0] / 23)).astype(int)
    MX, MW, MTOP = 320, 86, 52
    gl = ground.copy()
    for x in range(W):
        t = (x - MX) / MW
        if abs(t) < 1:
            gl[x] = min(gl[x], int(round(81 - (81 - MTOP) * (math.cos(t * math.pi / 2) ** 1.5))))
    under = yy >= gl[None, :]
    # underground soil, darker with depth, warm near the rooms
    rooms = {}
    R = dict(
        Surface=dict(c=(320, 116), wh=(78, 38), bf=0.42),
        MapRoom=dict(c=(122, 198), wh=(172, 86), bf=0.42),
        Workshop=dict(c=(518, 198), wh=(172, 86), bf=0.42),
        QueensChamber=dict(c=(320, 296), wh=(206, 88), bf=0.42),
    )
    room_masks = {}
    for k, r in R.items():
        poly = chamber_poly(r["c"][0], r["c"][1], r["wh"][0], r["wh"][1], bot_frac=r["bf"], n=36)
        rooms[k] = poly
        room_masks[k] = mpoly(poly)
    tunnels = {
        "Surface-MapRoom": [(294, 128), (268, 135), (243, 150), (222, 176), (207, 206), (194, 226)],
        "Surface-Workshop": [(346, 128), (372, 135), (397, 150), (418, 176), (433, 206), (446, 226)],
        "MapRoom-QueensChamber": [(172, 228), (190, 244), (207, 268), (224, 300), (242, 330)],
        "Workshop-QueensChamber": [(468, 228), (450, 244), (433, 268), (416, 300), (398, 330)],
    }
    shaft = [(320, 104), (320, 84), (320, 58)]
    pockets = {"SeedStore": ((98, 306), (58, 26)), "LeafStore": ((542, 306), (58, 26))}
    pocket_links = {"SeedStore": [(124, 312), (160, 306), (196, 290), (212, 280)],
                    "LeafStore": [(516, 312), (480, 306), (444, 290), (428, 280)]}
    tm = np.zeros((H, W), bool)
    dense = {}
    for k, p in tunnels.items():
        d = catmull(p, 1.5)
        dense[k] = d
        tm |= mline([(round(x), round(y)) for x, y in d], 11)
    shaft_m = mline(shaft, 7)
    pm = np.zeros((H, W), bool)
    for k, (c, wh) in pockets.items():
        pm |= mpoly(chamber_poly(c[0], c[1], wh[0], wh[1], bot_frac=0.4, n=28))
        pm |= mline([(round(x), round(y)) for x, y in catmull(pocket_links[k], 1.5)], 7)
    all_rooms = np.zeros((H, W), bool)
    for m in room_masks.values():
        all_rooms |= m
    hollow = all_rooms | tm | shaft_m | pm

    lanterns_nest = []
    lights = []
    lantern_x = {"Surface": [300], "MapRoom": [80, 166], "Workshop": [474, 560], "QueensChamber": [262, 378]}
    for k, xs in lantern_x.items():
        for x in xs:
            cy = ceiling_y(room_masks[k], x)
            lights.append((x, cy + 10, 95 if k != "Surface" else 70, 0.5))
    lv = lightmap(lights, 0.0)
    depth = np.clip((yy - 84) / 276, 0, 1)
    soilv = 0.42 - depth * 0.3 + lv * 0.5
    soil(cv, under, soilv, SOIL, rng, pebbles=0.0008, strata=26)
    # topsoil band and grass
    topband = under & (yy < gl[None, :] + 10)
    tb = levels(np.full((H, W), 0.55) - (yy - gl[None, :]) * 0.03, 3)
    cv.fill_levels(topband & ~(np.abs(xx - MX) < MW), tb, ["#352517", "#583d22", "#7c5833"])
    mound = under & (np.abs(xx - MX) < MW) & (yy < 84)
    mt = (yy - MTOP) / (84 - MTOP)
    mv = 0.75 - mt * 0.5 - (xx - MX) / MW * 0.25
    soil(cv, mound, mv, ["#352517", "#583d22", "#7c5833", "#9f754b", "#c19469"], rng, pebbles=0.004, strata=4,
         grain=0.012, noise=0.06)
    cv.fill(mound & ~shift(mound, 0, 1), "#c19469")
    grass = under & (yy < gl[None, :] + 4) & ~mound
    gv = 1 - (yy - gl[None, :]) / 4
    cv.fill_levels(grass, levels(gv, 4), ["#004510", "#006f20", "#009b30", "#5b8300"])
    # grass tufts along the ground line
    for x in range(W):
        if mound[:, x].any() and abs(x - MX) < MW - 12:
            continue
        r = rng.random()
        hgt = 0 if r < 0.35 else 1 if r < 0.7 else 2 if r < 0.9 else 3
        for i in range(1, hgt + 1):
            cv.px(x, gl[x] - i, "#78ab00" if i == hgt else "#009b30")
    # tall blades at the edges (ant scale: grass is huge)
    for (bx, top, lean, wid) in [(14, 18, 10, 5), (30, 34, -6, 4), (46, 46, 8, 3), (596, 22, -12, 5), (618, 36, 6, 4),
                                 (578, 50, -5, 3), (226, 58, 5, 3), (414, 56, -4, 3)]:
        base = int(gl[bx])
        pts = [(bx - wid // 2, base), (bx + wid // 2 + 1, base), (bx + lean // 2 + 1, (base + top) // 2), (bx + lean, top),
               (bx + lean // 2 - 1, (base + top) // 2)]
        bm = mpoly(pts) & (yy <= base)
        cv.fill(bm, "#006f20")
        cv.fill(bm & ~shift(bm, -1, 0), "#009b30")
        cv.fill(bm & ~shift(bm, 1, 0), "#004510")
    # roots from the grass
    roots(cv, under, rng, 14, (8, 632), maxlen=34, limit=~hollow)
    # a big buried stone between the rooms, and an old acorn
    stone = mell(292, 184, 348, 214)
    shade(cv, stone, ["#161616", "#352517", "#484848", "#808080", "#bebebe"], base=0.42, k=1.0, blur=3,
          extra=lv * 0.35)
    stone2 = mell(340, 204, 362, 218)
    shade(cv, stone2, ["#161616", "#352517", "#484848", "#808080"], base=0.4, k=1.0, blur=2, extra=lv * 0.3)
    acorn = mell(446, 104, 462, 122)
    shade(cv, acorn, ["#352517", "#a05000", "#ca6800", "#ffaf78"], base=0.45, k=1.0, blur=2, extra=lv * 0.2)
    cap = mell(444, 98, 464, 110) & (yy < 107)
    cv.fill(cap, "#583d22")
    cv.fill(cap & ((xx + yy) % 3 == 0), "#7c5833")
    cv.fill(outer(cap) & ~acorn, INK)
    cv.fill(mrect(453, 94, 2, 5), "#583d22")
    # the hollows
    inside_v = 0.12 + lv * 1.5 - depth * 0.1
    carve(cv, tm | shaft_m, 0.45 + lv * 0.7 - depth * 0.15, TUNNEL)
    pv = 0.25 - depth * 0.1 + lv * 0.4
    carve(cv, pm & ~(tm | all_rooms), pv, TUNNEL[:4])
    for k, m in room_masks.items():
        carve(cv, m, inside_v, WALL)
    # re-open joins: tunnel/room union should have no outline inside it
    cv.fill(outer(hollow) & ~hollow, INK)
    # floors of rooms: a packed band
    room_meta = {}
    for k, m in room_masks.items():
        fl = max(floor_y(m, x) for x in range(W) if m[:, x].any())
        band = m & (yy >= fl - 2)
        cv.fill(band, "#7c5833")
        cv.fill(m & (yy == fl - 2), "#c19469")
        room_meta[k] = {"floor": fl}
    # mound hole (the way out)
    hole = mell(313, 50, 327, 56)
    cv.fill(hole, INK)
    cv.fill(hole & ~shift(hole, 0, -1) & (yy > 53), "#352517")
    cv.fill(outer(hole) & (yy <= 52), "#c19469")

    # --- room contents, nest scale
    # Map Room: wall map, table with a scroll
    fx0, fy0 = 96, 172
    cv.fill(mrect(fx0 - 2, fy0 - 2, 56, 34), "#a05000")
    cv.fill(outer(mrect(fx0 - 2, fy0 - 2, 56, 34)), INK)
    cv.fill(mrect(fx0 - 2, fy0 - 2, 56, 1), "#ca6800")
    paper = mrect(fx0, fy0, 52, 30)
    cv.fill(paper, "#ffd3c5")
    cv.fill(paper & ((xx - fx0 + yy - fy0) % 7 == 0) & (xx > fx0 + 30), "#edac97")
    cv.fill(mline([(fx0 + 3, fy0 + 24), (fx0 + 14, fy0 + 18), (fx0 + 22, fy0 + 23), (fx0 + 34, fy0 + 12), (fx0 + 47, fy0 + 7)], 1)
            & ((xx % 2) == 0), "#8b5241")
    for (hx, hy) in [(fx0 + 3, fy0 + 24), (fx0 + 22, fy0 + 23), (fx0 + 34, fy0 + 12), (fx0 + 47, fy0 + 7)]:
        hm = mell(hx - 3, hy - 2, hx + 3, hy + 2) & (yy <= hy)
        cv.fill(hm, "#78ab00")
        cv.px(hx, hy - 3, "#cc000c")
    cv.fill(mline([(fx0 + 4, fy0 + 3), (fx0 + 12, fy0 + 9), (fx0 + 10, fy0 + 15), (fx0 + 19, fy0 + 29)], 1), "#3579ff")
    flm = room_meta["MapRoom"]["floor"]
    boxshade(cv, 52, flm - 14, 22, 3, WOOD[1:])
    cv.fill(mrect(55, flm - 11, 2, 9), "#352517")
    cv.fill(mrect(69, flm - 11, 2, 9), "#352517")
    cv.fill(mrect(56, flm - 18, 12, 4), "#ffd3c5")
    cv.fill(mrect(56, flm - 18, 12, 1), CREAM)
    cv.fill(mrect(67, flm - 18, 1, 4), "#cf8b76")
    cv.fill(outer(mrect(56, flm - 18, 12, 4)), INK)
    # basket of rolled maps on the right
    for (sx, sh) in [(146, 14), (150, 17), (154, 12)]:
        cv.fill(mrect(sx, flm - 3 - sh, 3, sh), "#ffd3c5")
        cv.px(sx, flm - 3 - sh, CREAM)
        cv.fill(outer(mrect(sx, flm - 3 - sh, 3, sh)), INK)
    boxshade(cv, 143, flm - 9, 16, 7, STRAW[1:])

    # Workshop: bench with music box, easel, lantern; shelf of jars
    flw = room_meta["Workshop"]["floor"]
    bt = flw - 16
    boxshade(cv, 466, bt, 100, 4, WOOD[1:])
    for lx in (470, 560):
        cv.fill(mrect(lx, bt + 4, 3, flw - bt - 5), "#6f0003")
        cv.fill(outer(mrect(lx, bt + 4, 3, flw - bt - 5)) & (yy > bt + 3), INK)
    boxshade(cv, 476, bt - 8, 16, 8, ["#352517", "#6f0003", "#a05000", "#ca6800"])
    cv.fill(mrect(477, bt - 6, 14, 1), GOLD)
    cv.fill(mpoly([(476, bt - 9), (491, bt - 9), (494, bt - 15), (479, bt - 15)]), "#a05000")
    cv.fill(outer(mpoly([(476, bt - 9), (491, bt - 9), (494, bt - 15), (479, bt - 15)])) & (yy < bt - 8), INK)
    cv.fill(mline([(508, bt - 1), (514, bt - 24)], 1) | mline([(526, bt - 1), (518, bt - 24)], 1), "#a05000")
    cv.fill(mline([(517, bt - 1), (516, bt - 22)], 1), "#6f0003")
    canvas_m = mrect(505, bt - 22, 24, 15)
    cv.fill(canvas_m, CREAM)
    cv.fill(outer(canvas_m), INK)
    cv.fill(mrect(506, bt - 21, 22, 6), "#cf8b76")
    cv.fill(mrect(506, bt - 15, 22, 1), "#ffaf78")
    cv.fill(mell(509, bt - 15, 525, bt - 4) & (yy < bt - 8) & canvas_m, "#78ab00")
    cv.px(522, bt - 19, "#fff19b")
    cv.px(523, bt - 19, "#fff19b")
    # bench lantern (small, static)
    bl = small_lantern
    cv.blit(bl, 543, bt - bl.h)
    meta_bench_lantern = [543, bt - bl.h, bl.w, bl.h]
    # shelf with jars
    cv.fill(mrect(448, 176, 44, 2), "#a05000")
    cv.fill(outer(mrect(448, 176, 44, 2)), INK)
    for (jx, c1, c2, jh) in [(452, "#f68000", "#ffaf78", 7), (461, "#cbb400", "#fff19b", 5), (469, "#ae6d59", "#cf8b76", 8),
                             (480, "#f68000", "#ffaf78", 6)]:
        jm = mrect(jx, 176 - jh, 6, jh)
        cv.fill(jm, c1)
        cv.fill(mrect(jx + 1, 176 - jh + 1, 1, jh - 2), c2)
        cv.fill(mrect(jx, 176 - jh, 6, 1), "#352517")
        cv.fill(outer(jm) & (yy < 176), INK)

    # Queen's Chamber: small queen on a moss bed, throne, eggs, table
    flq = room_meta["QueensChamber"]["floor"]
    bed = mell(272, flq - 14, 370, flq + 6) & (yy < flq - 1)
    shade(cv, bed, MOSS[:4], base=0.25, k=0.9, blur=2, sharp=6)
    qs = queen_frame(0, s=0.36, w=60, h=30)
    qx, qy = 292, flq - 14 - 24
    NEST_QUEEN_UNDER["at"] = (qx, qy)
    NEST_QUEEN_UNDER["under"] = cv.a[qy:qy + qs.h, qx:qx + qs.w].copy()  # for Queen_Breathe_Small (Task 8)
    cv.blit(qs, qx, qy)
    meta_queen_small = [qx, qy, qs.w, qs.h]
    # throne
    th = mrect(238, flq - 30, 12, 28)
    boxshade(cv, 238, flq - 30, 4, 28, WOOD[1:])
    boxshade(cv, 238, flq - 12, 14, 4, WOOD[1:])
    cv.fill(mrect(250, flq - 8, 2, 6), "#352517")
    cv.fill(mrect(239, flq - 15, 12, 3), "#cc000c")
    cv.fill(mrect(239, flq - 15, 12, 1), "#f72524")
    cv.px(239, flq - 32, GOLD)
    cv.px(240, flq - 33, GOLD)
    cv.px(241, flq - 32, GOLD)
    # eggs
    for (ex, ey) in [(382, flq - 6), (389, flq - 6), (386, flq - 11), (394, flq - 5), (376, flq - 5)]:
        em = mell(ex - 3, ey - 3, ex + 3, ey + 3)
        cv.fill(em, "#ffd3c5")
        cv.px(ex - 1, ey - 1, CREAM)
        cv.px(ex - 1, ey - 2, CREAM)
        cv.fill(outer(em) & ~dil(em, 0), "#ae6d59")
    # pockets: seeds and leaf bits
    for (x, y) in [(84, 314), (90, 314), (96, 314), (102, 314), (108, 315), (88, 310), (94, 310), (100, 310), (91, 306), (97, 306), (114, 315)]:
        sm = mell(x - 2, y - 2, x + 2, y + 1)
        cv.fill(sm, "#cbb400")
        cv.px(x - 1, y - 1, "#fff19b")
        cv.fill(outer(sm) & ~hollow, "#352517")
    for (x, y, c) in [(530, 314, "#5b8300"), (538, 313, "#78ab00"), (546, 314, "#5b8300"), (554, 315, "#78ab00"), (535, 309, "#78ab00"),
                      (545, 308, "#5b8300"), (541, 304, "#99d42f")]:
        lm = mpoly([(x - 4, y), (x, y - 3), (x + 5, y - 1), (x + 1, y + 2)])
        cv.fill(lm, c)
        cv.px(x, y - 1, "#99d42f")

    # Surface antechamber: doormat of leaves, a pebble step
    fls = room_meta["Surface"]["floor"]
    cv.fill(mrect(332, fls - 4, 14, 2), "#5b8300")
    cv.fill(mrect(333, fls - 4, 12, 1), "#78ab00")

    # lanterns
    lantern_rects = []
    for k, xs in lantern_x.items():
        for j, x in enumerate(xs):
            hang_lantern(cv, room_masks[k], x, 5, small_lantern, lantern_rects, f"{k}_{j}")
    lantern_rects.append({"id": "Workshop_bench", "rect": meta_bench_lantern})

    # title, lettered over the grass
    tm_ = text_mask("Hold the Hill", FONT_TITLE, 30)
    th_, tw_ = tm_.shape
    tx, ty = (W - tw_) // 2, 12
    big = np.zeros((H, W), bool)
    big[ty:ty + th_, tx:tx + tw_] = tm_
    cv.fill(outer(big, diag=True) | shift(outer(big, diag=True), 1, 1) | shift(big, 1, 2) | shift(big, 2, 2), "#28245c")
    cv.fill(outer(big, diag=True), "#352517")
    cv.fill(shift(big, 0, 2) & ~big & ~outer(big, diag=True), "#352517")
    cv.fill(big, CREAM)
    cv.fill(big & (yy >= ty + th_ - 7), GOLD)
    cv.fill(big & (yy >= ty + th_ - 3), "#ca6800")
    cv.fill(big & (yy == ty), "#ffffff")

    # metadata
    meta["title_rect"] = [int(tx), int(ty), int(tw_), int(th_)]
    meta["rooms"] = {}
    for k, poly in rooms.items():
        m = room_masks[k]
        bx, by, bw, bh = bbox(m)
        fl = room_meta[k]["floor"]
        meta["rooms"][k] = {
            "outline": [list(p) for p in poly],
            "rect": [bx, by, bw, bh],
            "label_anchor": [bx + bw // 2, by - 4],
            "floor_y": fl - 3,
            "floor_path": [[bx + 10, fl - 3], [bx + bw - 11, fl - 3]],
            "glow": f"Room_Glow_{k}.png",
        }
    meta["rooms"]["Surface"]["exit_point"] = [320, 53]
    meta["tunnels"] = []
    for k, d in dense.items():
        a, b = k.split("-")
        walk = [(x, y + 4) for x, y in d]
        meta["tunnels"].append({"id": k, "from": a, "to": b, "width": 11, "path": resample(walk, 10)})
    meta["tunnels"].append({"id": "Surface-Exit", "from": "Surface", "to": "Exit", "width": 7,
                            "path": [[320, 104], [320, 84], [320, 58]], "note": "vertical shaft; ants climb it"})
    for k, links in pocket_links.items():
        meta["tunnels"].append({"id": f"{k}-link", "from": k, "to": "tunnel", "width": 7, "decor": True,
                                "path": resample([(x, y + 2) for x, y in catmull(links, 1.5)], 10)})
    meta["decor_pockets"] = {k: {"centre": list(c), "size": list(wh)} for k, (c, wh) in pockets.items()}
    meta["lanterns"] = lantern_rects
    meta["queen"] = {"rect": meta_queen_small, "note": "nest-scale Queen, frame 0 of Queen_Breathe_Small.png is baked here"}
    return cv, room_masks


def glow_png(m):
    g = Cv()
    yy, xx = grid()
    r1 = outer(m)
    r2 = outer(m | r1)
    r3 = outer(m | r1 | r2)
    r4 = outer(m | r1 | r2 | r3)
    inner = m & ~ero(m)
    g.fill(inner & ((xx + yy) % 2 == 0), GOLD)
    g.fill(r1, CREAM)
    g.fill(r2, GOLD)
    g.fill(r3 & ((xx + yy) % 2 == 0), GOLD)
    g.fill(r4 & (xx % 2 == 0) & (yy % 2 == 0), GOLD)
    return g


# ---------------------------------------------------------------- Room_MapRoom
def draw_map_room(rng, lant, meta):
    lx = [96, 544]
    lights = [(x, 46, 230, 0.62) for x in lx] + [(320, 140, 300, 0.2)]
    cv, cm, lv = room_base(rng, lights, amb=0.2)
    yy, xx = grid()
    lanterns = []
    roots(cv, ~cm, rng, 18, (10, 630), maxlen=46, limit=cm & (yy < 120))
    # the wall map
    FX, FY, FW, FH = 148, 40, 344, 198
    frame = mrect(FX, FY, FW, FH)
    inner = mrect(FX + 7, FY + 7, FW - 14, FH - 14)
    fr = frame & ~inner
    fv = 0.55 + lv * 0.3 - ((yy - FY) / FH) * 0.25
    L = levels(fv, len(WOOD) - 1)
    cv.fill_levels(fr, L, WOOD[1:])
    cv.fill(frame & ~shift(frame, 0, 1), "#ca6800")
    cv.fill(inner & ~ero(inner) | outer(inner), "#352517")
    cv.fill(outer(frame), INK)
    # carved corner studs
    for (sx, sy) in [(FX + 2, FY + 2), (FX + FW - 6, FY + 2), (FX + 2, FY + FH - 6), (FX + FW - 6, FY + FH - 6)]:
        st = mrect(sx, sy, 4, 4)
        cv.fill(st, GOLD)
        cv.px(sx, sy, CREAM)
        cv.fill(mrect(sx + 3, sy + 1, 1, 3) | mrect(sx + 1, sy + 3, 3, 1), "#a05000")
    PX, PY, PW, PH = FX + 8, FY + 8, FW - 16, FH - 16
    paper = mrect(PX, PY, PW, PH)
    # a curled corner (bottom right)
    curl = mpoly([(PX + PW - 1, PY + PH - 17), (PX + PW - 1, PY + PH - 1), (PX + PW - 17, PY + PH - 1)])
    paper_m = paper & ~curl
    nz = vnoise(W, H, 16, rng)
    edge_d = np.minimum.reduce([xx - PX, PX + PW - 1 - xx, yy - PY, PY + PH - 1 - yy]).astype(float)
    pv = 0.62 + lv * 0.35 + (nz - 0.5) * 0.12 - np.clip(1 - edge_d / 9, 0, 1) * 0.35
    cv.fill_levels(paper_m, levels(pv, len(PAPER)), PAPER)
    flap = mpoly([(PX + PW - 1, PY + PH - 17), (PX + PW - 17, PY + PH - 1), (PX + PW - 12, PY + PH - 12)])
    cv.fill(curl & ~flap, "#352517")
    cv.fill(flap, "#edac97")
    cv.fill(outer(flap) & curl, "#ae6d59")
    # map drawing: a river, a lake, trees, hills along a dotted route (pin slots)
    river = [(PX + 8, PY + 18), (PX + 50, PY + 30), (PX + 92, PY + 22), (PX + 128, PY + 50), (PX + 150, PY + 96),
             (PX + 196, PY + 118), (PX + 238, PY + 112), (PX + 276, PY + 140), (PX + 300, PY + PH - 6)]
    rd = [(round(x), round(y)) for x, y in catmull(river, 1.0)]
    rm = mline(rd, 4)
    cv.fill(dil(rm) & paper_m & ~rm, "#007590")
    cv.fill(rm, "#ace9ff")
    cv.fill(mline(rd[::1], 1) & (((xx + yy) % 5) == 0), "#30c7f2")
    lake = mell(PX + 236, PY + 14, PX + 300, PY + 46)
    cv.fill(outer(lake) & paper_m, "#007590")
    cv.fill(lake, "#ace9ff")
    cv.fill(lake & (((xx * 2 + yy) % 9) == 0) & (yy % 3 == 0), "#30c7f2")
    slots = [(PX + 40, PY + 150), (PX + 92, PY + 108), (PX + 128, PY + 150), (PX + 196, PY + 86),
             (PX + 236, PY + 150), (PX + 286, PY + 82)]
    route = catmull(slots, 1.0)
    for i, (x, y) in enumerate(route):
        if (i // 3) % 2 == 0:
            X, Y = int(round(x)), int(round(y + 2))
            if paper_m[Y, X] and not rm[Y, X]:
                cv.px(X, Y, "#8b5241")
    # trees (sparse, ink outline)
    tree_spots = [(PX + 20, PY + 60), (PX + 30, PY + 74), (PX + 160, PY + 40), (PX + 172, PY + 52), (PX + 62, PY + 132),
                  (PX + 210, PY + 140), (PX + 262, PY + 112), (PX + 300, PY + 124), (PX + 112, PY + 76),
                  (PX + 18, PY + 120), (PX + 150, PY + 132), (PX + 312, PY + 60)]
    for (tx, ty) in tree_spots:
        cm_ = mell(tx - 4, ty - 5, tx + 4, ty + 3)
        cv.fill(mrect(tx, ty + 3, 1, 3), "#583d22")
        shade(cv, cm_, ["#006f20", "#009b30", "#78ab00"], base=0.55, k=1.0, blur=1.2, outline="#583d22")
    # hatch ticks (grass marks)
    for i in range(46):
        x = int(PX + 8 + rng.random() * (PW - 20))
        y = int(PY + 10 + rng.random() * (PH - 20))
        if paper_m[y, x] and not dil(rm, 3)[y, x] and not lake[y, x]:
            cv.px(x, y, "#cf8b76")
            cv.px(x + 2, y - 1, "#cf8b76")
    pin_slots = []
    for i, (hx, hy) in enumerate(slots):
        hm = mell(hx - 15, hy - 11, hx + 15, hy + 11) & (yy <= hy + 4)
        shade(cv, hm, ["#5b8300", "#78ab00", "#99d42f", "#c7f884"], base=0.5, k=1.0, blur=2, outline="#583d22")
        # little ant-hill on top
        mh = mell(hx - 4, hy - 13, hx + 4, hy - 5) & (yy <= hy - 8)
        cv.fill(mh, "#9f754b")
        cv.fill(mh & (xx > hx), "#7c5833")
        cv.px(hx, hy - 12, "#352517")
        cv.fill(outer(mh) & ~hm, "#583d22")
        pin_slots.append({"id": f"slot{i + 1}", "point": [int(hx), int(hy - 12)],
                          "rect": [int(hx - 8), int(hy - 34), 16, 24]})
    # compass rose: a little four-point star, north in red
    cx_, cy_ = PX + 214, PY + 28
    starN = mpoly([(cx_, cy_ - 10), (cx_ + 2, cy_ - 2), (cx_ - 2, cy_ - 2)])
    starR = mpoly([(cx_ + 2, cy_ - 2), (cx_ + 10, cy_), (cx_ + 2, cy_ + 2), (cx_, cy_ + 10), (cx_ - 2, cy_ + 2),
                   (cx_ - 10, cy_), (cx_ - 2, cy_ - 2)])
    cv.fill(starR, "#8b5241")
    cv.fill(starR & ((xx < cx_) & (yy > cy_) | (xx > cx_) & (yy > cy_)), "#583d22")
    cv.fill(starN, "#cc000c")
    cv.fill(starN & (xx > cx_), "#9c0007")
    cv.px(cx_, cy_, GOLD)
    # hanging lanterns
    for j, x in enumerate(lx):
        hang_lantern(cv, cm, x, 26, lant, lanterns, f"lantern{j + 1}")
    # left: a basket of rolled maps
    floor_line = 298
    bx0 = 46
    for (sx, sh, c) in [(bx0 + 8, 38, "#ffd3c5"), (bx0 + 16, 46, CREAM), (bx0 + 25, 34, "#ffd3c5"), (bx0 + 33, 42, "#edac97")]:
        sm = mrect(sx, floor_line - 18 - sh, 7, sh)
        cv.fill(sm, c)
        cv.fill(mrect(sx + 5, floor_line - 18 - sh, 2, sh), "#cf8b76")
        cv.fill(mrect(sx, floor_line - 18 - sh, 7, 2), "#edac97")
        cv.fill(mrect(sx + 2, floor_line - 18 - sh, 3, 1), "#ae6d59")
        cv.fill(mrect(sx, floor_line - 30 - sh // 3, 7, 2), "#cc000c")
        cv.fill(outer(sm), INK)
    basket = mpoly([(bx0, floor_line - 24), (bx0 + 48, floor_line - 24), (bx0 + 44, floor_line - 1), (bx0 + 4, floor_line - 1)])
    L = levels(0.55 + lv * 0.3 - ((yy - floor_line + 24) / 24) * 0.3, len(STRAW))
    cv.fill_levels(basket, L, STRAW)
    cv.fill(basket & ((yy - floor_line) % 4 == 0), "#a05000")
    cv.fill(basket & (((xx + (yy // 4) * 3) % 6) == 0), "#a05000")
    cv.fill(basket & ~shift(basket, 0, 1), "#e9d23e")
    cv.fill(outer(basket), INK)
    floor_shadow(cv, bx0 + 4, bx0 + 44, floor_line)
    # right: a small table with an ink pot, a quill and an open book
    tx0, ty0 = 528, 254
    boxshade(cv, tx0, ty0, 76, 6, WOOD[1:])
    for lxx in (tx0 + 6, tx0 + 66):
        cv.fill(mrect(lxx, ty0 + 6, 4, floor_line - ty0 - 6), "#6f0003")
        cv.fill(mrect(lxx, ty0 + 6, 1, floor_line - ty0 - 6), "#a05000")
        cv.fill(outer(mrect(lxx, ty0 + 6, 4, floor_line - ty0 - 6)) & (yy > ty0 + 6), INK)
    floor_shadow(cv, tx0 + 4, tx0 + 72, floor_line)
    book = mpoly([(tx0 + 30, ty0 - 1), (tx0 + 50, ty0 - 1), (tx0 + 52, ty0 - 7), (tx0 + 41, ty0 - 5), (tx0 + 30, ty0 - 7), (tx0 + 28, ty0 - 1)])
    cv.fill(book, CREAM)
    cv.fill(book & (xx == tx0 + 40), "#cf8b76")
    cv.fill(book & (yy == ty0 - 3) & (xx % 2 == 0) & (xx != tx0 + 40), "#ae6d59")
    cv.fill(outer(book) & (yy < ty0), INK)
    pot = mell(tx0 + 10, ty0 - 9, tx0 + 20, ty0)
    shade(cv, pot & (yy < ty0), ["#161616", "#28245c", "#493fa7"], base=0.45, blur=1.2)
    cv.fill(mrect(tx0 + 13, ty0 - 11, 5, 2), "#352517")
    quill = mline([(tx0 + 16, ty0 - 10), (tx0 + 22, ty0 - 22), (tx0 + 27, ty0 - 32)], 1)
    vane = mpoly([(tx0 + 19, ty0 - 17), (tx0 + 27, ty0 - 33), (tx0 + 29, ty0 - 31), (tx0 + 23, ty0 - 16)])
    cv.fill(vane, CREAM)
    cv.fill(vane & (xx > tx0 + 24) & (yy > ty0 - 26), "#ffd3c5")
    cv.fill(outer(vane) & ~pot, "#ae6d59")
    cv.fill(quill, "#ae6d59")

    meta["objects"] = {"wall_map": [FX, FY, FW, FH], "map_paper": [PX, PY, PW, PH]}
    meta["pin_slots"] = pin_slots
    meta["panel_area"] = [176, 300, 288, 54]
    meta["calm_note"] = "panel_area is a calm floor strip for the hill panel; keep UI there"
    meta["lanterns"] = lanterns
    meta["decor"] = {"map_basket": bbox(basket | dil(mrect(bx0 + 8, floor_line - 64, 32, 46))),
                     "ink_table": [tx0, ty0 - 34, 76, floor_line - ty0 + 34]}
    return cv


# ---------------------------------------------------------------- Room_Workshop
def big_lantern(frame=0):
    return lantern(40, 62, frame)


def draw_workshop(rng, lant, meta):
    BX0, BX1, BT = 96, 548, 236
    lights = [(110, 48, 220, 0.6), (456, 206, 260, 0.7), (300, 150, 300, 0.18)]
    cv, cm, lv = room_base(rng, lights, amb=0.2)
    yy, xx = grid()
    lanterns = []
    floor_line = 298
    roots(cv, ~cm, rng, 16, (10, 630), maxlen=40, limit=cm & (yy < 110))
    hang_lantern(cv, cm, 110, 30, lant, lanterns, "lantern1")
    # shelf with jars and a spool (back wall, right)
    SY = 124
    shelf = mrect(372, SY, 220, 5)
    boxshade(cv, 372, SY, 220, 5, WOOD[1:])
    for bxx in (392, 570):
        br = mpoly([(bxx, SY + 5), (bxx + 4, SY + 5), (bxx + 4, SY + 16)])
        cv.fill(br, "#6f0003")
        cv.fill(outer(br) & (yy > SY + 4), INK)
    jars = [(384, 24, 18, "#a05000", "#f68000", "#ffaf78"), (410, 18, 14, "#ac9800", "#e9d23e", "#fff19b"),
            (430, 28, 16, "#6f0003", "#ae6d59", "#cf8b76"), (458, 20, 20, "#a05000", "#f68000", "#ffaf78")]
    for (jx, jh, jw, c0, c1, c2) in jars:
        jm = mrect(jx, SY - jh, jw, jh)
        jv = 0.5 + lv * 0.3 + (1 - np.abs(xx - jx - jw * 0.35) / jw) * 0.3
        cv.fill_levels(jm, levels(jv, 3), [c0, c1, c2])
        cv.fill(mrect(jx + 2, SY - jh + 4, 1, jh - 7), CREAM)
        cv.fill(mrect(jx - 1, SY - jh - 3, jw + 2, 4), "#cf8b76")
        cv.fill(mrect(jx - 1, SY - jh - 3, jw + 2, 1), "#edac97")
        cv.fill(mrect(jx - 1, SY - jh, jw + 2, 1), "#8b5241")
        cv.fill(outer(jm | mrect(jx - 1, SY - jh - 3, jw + 2, 4)) & (yy < SY), INK)
    # spool of thread and a small clay pot
    sp = mrect(494, SY - 22, 16, 22)
    cv.fill(sp, "#9c0007")
    cv.fill(sp & (yy % 2 == 0), "#cc000c")
    cv.fill(mrect(494, SY - 22, 16, 3) | mrect(494, SY - 3, 16, 3), "#ca6800")
    cv.fill(mrect(494, SY - 22, 16, 1), "#ffaf78")
    cv.fill(outer(sp) & (yy < SY), INK)
    pot = mpoly([(522, SY - 20), (546, SY - 20), (542, SY - 1), (526, SY - 1)])
    shade(cv, pot, ["#583d22", "#8b5241", "#ae6d59", "#cf8b76"], base=0.5, blur=2)
    cv.fill(mrect(520, SY - 23, 28, 4), "#ae6d59")
    cv.fill(mrect(520, SY - 23, 28, 1), "#cf8b76")
    cv.fill(outer(mrect(520, SY - 23, 28, 4)) & ~pot, INK)
    for (sx, top) in [(528, SY - 40), (534, SY - 46), (540, SY - 36)]:
        cv.fill(mline([(sx, SY - 23), (sx + (sx - 534) // 3, top)], 1), "#5b8300")
        lm = mell(sx - 3 + (sx - 534) // 3, top - 3, sx + 3 + (sx - 534) // 3, top + 2)
        cv.fill(lm, "#78ab00")
        cv.fill(lm & (xx < sx + (sx - 534) // 3), "#99d42f")
        cv.fill(outer(lm), "#004510")
    # tool rack (back wall, left)
    RX, RY = 160, 92
    boxshade(cv, RX, RY, 120, 4, WOOD[1:])
    for px_ in range(RX + 14, RX + 120, 26):
        cv.fill(mrect(px_, RY + 4, 2, 4), "#352517")
    # hammer
    ham = mrect(RX + 14, RY + 8, 2, 38)
    cv.fill(ham, "#ca6800")
    cv.fill(mrect(RX + 15, RY + 8, 1, 38), "#a05000")
    cv.fill(outer(ham), INK)
    hh = mrect(RX + 6, RY + 44, 18, 8)
    boxshade(cv, RX + 6, RY + 44, 18, 8, ["#161616", "#484848", "#808080", "#bebebe"])
    # saw
    saw = mpoly([(RX + 36, RY + 14), (RX + 50, RY + 14), (RX + 50, RY + 54), (RX + 40, RY + 54)])
    cv.fill(saw, "#bebebe")
    cv.fill(saw & (xx == RX + 49), "#ffffff")
    cv.fill(saw & (xx < RX + 42 + (yy - RY - 14) * 0) & (yy % 3 == 0), "#808080")
    cv.fill(outer(saw), INK)
    for y in range(RY + 16, RY + 54, 3):
        cv.px(RX + 35 - (0 if y % 2 else 0), y, INK)
    hd = mrect(RX + 38, RY + 6, 14, 9)
    boxshade(cv, RX + 38, RY + 6, 14, 9, WOOD[1:])
    cv.fill(mrect(RX + 42, RY + 9, 6, 3), "#352517")
    # coil of rope
    rope = mell(RX + 64, RY + 8, RX + 92, RY + 36) & ~mell(RX + 71, RY + 15, RX + 85, RY + 29)
    shade(cv, rope, STRAW, base=0.55, k=1.0, blur=1.5)
    cv.fill(rope & (((xx + yy) % 4) == 0), "#a05000")
    cv.fill(mline([(RX + 78, RY + 36), (RX + 76, RY + 50), (RX + 80, RY + 58)], 2), "#cbb400")
    # pliers / tongs
    cv.fill(mline([(RX + 104, RY + 8), (RX + 100, RY + 40)], 2) | mline([(RX + 106, RY + 8), (RX + 112, RY + 40)], 2), "#808080")
    cv.px(RX + 105, RY + 14, "#bebebe")

    # the bench
    top = mrect(BX0, BT, BX1 - BX0, 8)
    tv = 0.6 + lv * 0.35
    cv.fill_levels(top, levels(tv, len(WOOD) - 1), WOOD[1:])
    cv.fill(mrect(BX0, BT, BX1 - BX0, 1), "#ffaf78")
    cv.fill(top & (yy == BT + 4) & ((xx // 7) % 5 != 0), "#a05000")
    apron = mrect(BX0 + 6, BT + 8, BX1 - BX0 - 12, 10)
    cv.fill_levels(apron, levels(0.35 + lv * 0.25, len(WOOD) - 1), WOOD[1:])
    cv.fill(mrect(BX0 + 6, BT + 8, BX1 - BX0 - 12, 1), "#352517")
    # drawer fronts with brass pulls
    for dx0 in (BX0 + 60, BX0 + 196, BX0 + 332):
        cv.fill(outer(mrect(dx0, BT + 10, 60, 6)) & apron, "#352517")
        cv.fill(mrect(dx0 + 28, BT + 12, 4, 2), GOLD)
    for lx_ in (BX0 + 10, BX1 - 22):
        leg = mrect(lx_, BT + 18, 12, floor_line - BT - 18 + 2)
        cv.fill_levels(leg, levels(0.35 + lv * 0.3 - (yy - BT) * 0.002, len(WOOD) - 1), WOOD[1:])
        cv.fill(mrect(lx_, BT + 18, 2, floor_line - BT - 16), "#ca6800")
        cv.fill(outer(leg) & (yy > BT + 17), INK)
    cv.fill(outer(top | apron) & (yy <= BT + 18), INK)
    floor_shadow(cv, BX0 + 4, BX1 - 4, floor_line + 1, 4)
    # a crate under the bench
    boxshade(cv, 380, 262, 54, 36, ["#352517", "#6f0003", "#a05000", "#ca6800"])
    cv.fill(mrect(382, 272, 50, 1) | mrect(382, 284, 50, 1), "#352517")
    for i in range(6):
        cv.px(386 + i * 8, 266 + (i % 2) * 2, "#ca6800")
    # wood shavings on the floor
    for (sx, sy) in [(200, 312), (214, 318), (470, 314), (486, 320), (250, 326), (232, 309)]:
        cv.px(sx, sy, "#ffaf78")
        cv.px(sx + 1, sy, "#ca6800")
        cv.px(sx + 2, sy - 1, "#ffaf78")

    # --- object 1: music box (left)
    MX0, MY0, MW_, MH_ = 150, 198, 84, 38
    body = mrect(MX0, MY0, MW_, MH_)
    bv = 0.45 + lv * 0.3 + (1 - (xx - MX0) / MW_) * 0.2
    MBOX = ["#161616", "#352517", "#6f0003", "#9c0007", "#a05000", "#ca6800"]
    cv.fill_levels(body, levels(bv, len(MBOX)), MBOX)
    cv.fill(mrect(MX0, MY0, MW_, 2), "#ca6800")
    cv.fill(mrect(MX0 + 4, MY0 + 6, MW_ - 8, 1) | mrect(MX0 + 4, MY0 + MH_ - 6, MW_ - 8, 1), GOLD)
    cv.fill(mrect(MX0 + 4, MY0 + 6, 1, MH_ - 11) | mrect(MX0 + MW_ - 5, MY0 + 6, 1, MH_ - 11), GOLD)
    rose = mell(MX0 + MW_ // 2 - 7, MY0 + 13, MX0 + MW_ // 2 + 7, MY0 + 27)
    cv.fill(outer(rose) & ~rose, GOLD)
    cv.fill(mell(MX0 + MW_ // 2 - 2, MY0 + 18, MX0 + MW_ // 2 + 2, MY0 + 22), "#cc000c")
    cv.px(MX0 + MW_ // 2 - 1, MY0 + 19, "#ff7264")
    # feet
    for fx_ in (MX0 + 4, MX0 + MW_ - 10):
        cv.fill(mrect(fx_, MY0 + MH_, 6, 2), GOLD)
    # open lid, tilted back
    lid = mpoly([(MX0, MY0 - 1), (MX0 + MW_ - 1, MY0 - 1), (MX0 + MW_ + 8, MY0 - 30), (MX0 + 9, MY0 - 30)])
    cv.fill(lid, "#6f0003")
    lin = mpoly([(MX0 + 5, MY0 - 4), (MX0 + MW_ - 6, MY0 - 4), (MX0 + MW_ + 3, MY0 - 27), (MX0 + 13, MY0 - 27)])
    cv.fill_levels(lin, levels(0.5 + lv * 0.4, 3), ["#9c0007", "#cc000c", "#f72524"])
    cv.fill(lin & (((xx * 3 + yy * 2) % 11) == 0), "#9c0007")
    star = [(0, -4), (-1, -1), (1, -1), (-4, 0), (4, 0), (-1, 1), (1, 1), (0, 4), (0, -1), (0, 1), (-1, 0), (1, 0), (0, 0),
            (-2, 0), (2, 0), (0, -2), (0, 2), (0, -3), (0, 3), (-3, 0), (3, 0)]
    scx, scy = MX0 + MW_ // 2 + 5, MY0 - 16
    for (dx, dy) in star:
        cv.px(scx + dx, scy + dy, GOLD if (dx, dy) != (0, 0) else CREAM)
    cv.fill(outer(lid) & (yy < MY0), INK)
    # comb and cylinder visible over the front edge
    cyl = mrect(MX0 + 12, MY0 - 5, 36, 5)
    cv.fill(cyl, GOLD)
    cv.fill(mrect(MX0 + 12, MY0 - 5, 36, 1), CREAM)
    cv.fill(cyl & (yy == MY0 - 2) & (xx % 3 == 0), "#a05000")
    cv.fill(outer(cyl) & (yy < MY0) & ~lid, INK)
    # crank on the right side
    cv.fill(mrect(MX0 + MW_, MY0 + 16, 6, 2), GOLD)
    cv.fill(mrect(MX0 + MW_ + 5, MY0 + 8, 2, 10), GOLD)
    cv.fill(mrect(MX0 + MW_ + 4, MY0 + 6, 6, 3), "#ca6800")
    cv.fill(outer(mrect(MX0 + MW_, MY0 + 16, 6, 2) | mrect(MX0 + MW_ + 5, MY0 + 8, 2, 10) | mrect(MX0 + MW_ + 4, MY0 + 6, 6, 3)) & ~body, INK)
    cv.fill(outer(body) & ~lid & (yy > MY0), INK)
    music = [MX0 - 2, MY0 - 48, MW_ + 14, MH_ + 50]

    # --- object 2: easel with a little painting (centre)
    EX = 324
    eb = BT - 1
    for (x0, x1) in [(EX - 26, EX - 14), (EX + 26, EX + 14)]:
        lg = mline([(x0, eb), (x1, eb - 110)], 4)
        shade(cv, lg, WOOD[1:], base=0.55, k=1.0, blur=1.2)
    back = mline([(EX, eb - 104), (EX + 4, eb)], 3)
    cv.fill(back, "#6f0003")
    ledge = mrect(EX - 34, eb - 34, 68, 5)
    boxshade(cv, EX - 34, eb - 34, 68, 5, WOOD[1:])
    CW, CH = 76, 60
    cx0, cy0 = EX - CW // 2, eb - 34 - CH
    canv = mrect(cx0, cy0, CW, CH)
    cv.fill(canv, CREAM)
    pic = mrect(cx0 + 4, cy0 + 4, CW - 8, CH - 8)
    pv = (yy - cy0 - 4) / (CH - 8)
    cv.fill_levels(pic, levels(pv, 4, 2.5), ["#431d5e", "#8c1370", "#cf8b76", "#ffaf78"])
    sun = mell(cx0 + 46, cy0 + 22, cx0 + 62, cy0 + 38) & pic
    cv.fill(sun, "#fff19b")
    cv.fill(sun & (yy > cy0 + 32), "#ffaf78")
    hill = mell(cx0 - 6, cy0 + 30, cx0 + 60, cy0 + 80) & pic
    cv.fill(hill, "#006f20")
    cv.fill(hill & ~shift(hill, 0, 1) | hill & ~shift(hill, 0, 2), "#009b30")
    hill2 = mell(cx0 + 36, cy0 + 40, cx0 + 100, cy0 + 84) & pic
    cv.fill(hill2, "#004510")
    cv.fill(hill2 & ~shift(hill2, 0, 1), "#006f20")
    mound = mell(cx0 + 18, cy0 + 26, cx0 + 32, cy0 + 40) & (yy <= cy0 + 34)
    cv.fill(mound, "#9f754b")
    cv.fill(mound & (xx > cx0 + 25), "#7c5833")
    cv.fill(mrect(cx0 + 4, cy0 + 4, CW - 8, 1) | mrect(cx0 + 4, cy0 + 4, 1, CH - 8), "#ffd3c5")
    cv.fill(outer(canv), INK)
    cv.fill(mrect(EX - 4, cy0 - 6, 8, 6), "#a05000")
    cv.fill(outer(mrect(EX - 4, cy0 - 6, 8, 6)) & (yy < cy0), INK)
    # brushes in a cup on the ledge... on the bench beside the easel
    cup = mrect(EX + 40, BT - 16, 12, 16)
    boxshade(cv, EX + 40, BT - 16, 12, 16, ["#352517", "#8b5241", "#ae6d59", "#cf8b76"])
    for (bx_, tip, c) in [(EX + 43, BT - 34, "#cc000c"), (EX + 47, BT - 38, "#1a58d1"), (EX + 50, BT - 31, "#e9d23e")]:
        cv.fill(mline([(bx_, BT - 16), (bx_ + (bx_ - EX - 46) // 2, tip + 3)], 1), "#ca6800")
        cv.px(bx_ + (bx_ - EX - 46) // 2, tip + 2, c)
        cv.px(bx_ + (bx_ - EX - 46) // 2, tip + 1, c)
    easel = [EX - 40, cy0 - 7, 80, eb - cy0 + 8]

    # --- object 3: desk lantern (right)
    bl = big_lantern(0)
    LX, LY = 436, BT - bl.h
    cv.blit(bl, LX, LY)
    lantern_obj = [LX - 4, LY - 4, bl.w + 8, bl.h + 4]
    # a little stack of seed-coins beside it
    for i in range(4):
        c = mrect(488, BT - 3 - i * 3, 12, 3)
        cv.fill(c, GOLD)
        cv.fill(mrect(488, BT - 3 - i * 3, 12, 1), CREAM)
        cv.fill(outer(c) & ~dil(mrect(488, BT - 12, 12, 12), 0), "#a05000")

    meta["objects"] = {"music_box": music, "easel": easel, "lantern": lantern_obj}
    meta["object_tabs_hint"] = {"music_box": "Sound", "easel": "Screen / display", "lantern": "Controls or accessibility (builder's call)"}
    meta["bench"] = [BX0, BT, BX1 - BX0, floor_line - BT]
    meta["panel_area"] = [96, 300, 448, 54]
    meta["lanterns"] = lanterns
    meta["desk_lantern_sprite"] = {"rect": [LX, LY, bl.w, bl.h], "note": "40x62, static in the painting"}
    return cv


# ---------------------------------------------------------------- Room_QueensChamber
def draw_queens_chamber(rng, lant, queen0, meta):
    lx = [196, 444]
    lights = [(x, 46, 230, 0.62) for x in lx] + [(330, 200, 300, 0.22)]
    cv, cm, lv = room_base(rng, lights, amb=0.2)
    yy, xx = grid()
    floor_line = 298
    lanterns = []
    roots(cv, ~cm, rng, 16, (10, 630), maxlen=44, limit=cm & (yy < 110))
    # a garland of leaves and little flowers, draped in two swags under the ceiling
    for (x0, x1, y0, sag) in [(150, 330, 14, 34), (330, 510, 14, 34)]:
        pts = []
        for i in range(0, 61):
            t = i / 60
            pts.append((x0 + (x1 - x0) * t, y0 + sag * 4 * t * (1 - t)))
        cv.fill(mline([(round(x), round(y)) for x, y in pts], 1), "#583d22")
        for i in range(2, 59, 4):
            x, y = int(round(pts[i][0])), int(round(pts[i][1]))
            if i % 12 == 6:
                for (dx, dy, c) in [(0, 0, "#e9d23e"), (-1, 0, CREAM), (1, 0, CREAM), (0, -1, CREAM), (0, 1, "#ffd3c5")]:
                    cv.px(x + dx, y + 1 + dy, c)
            else:
                side = 1 if (i // 4) % 2 else -1
                for (dx, dy, c) in [(0, 1, "#5b8300"), (side, 1, "#78ab00"), (side, 2, "#5b8300"), (2 * side, 2, "#99d42f")]:
                    cv.px(x + dx, y + dy, c)
    for j, x in enumerate(lx):
        hang_lantern(cv, cm, x, 28, lant, lanterns, f"lantern{j + 1}")
    # woven rug on the floor
    rug = mell(150, 300, 500, 336)
    yr = (yy - 318)
    rv = (np.sqrt(((xx - 325) / 175.0) ** 2 + (yr / 18.0) ** 2))
    band = (np.floor(rv * 5) % 2 == 0)
    cv.fill(rug, "#9c0007")
    cv.fill(rug & band, "#ca6800")
    cv.fill(rug & (rv > 0.8), "#6f0003")
    cv.fill(rug & (rv > 0.8) & ((xx // 3 + yy) % 2 == 0), "#a05000")
    cv.fill(rug & (np.abs(rv - 0.4) < 0.05), GOLD)
    cv.fill(outer(rug), "#352517")

    # banner (kingdom) on the wall behind the throne
    BX, BY = 60, 56
    rod = mrect(BX - 8, BY, 96, 4)
    boxshade(cv, BX - 8, BY, 96, 4, BRASS)
    ban = mpoly([(BX, BY + 4), (BX + 79, BY + 4), (BX + 79, BY + 106), (BX + 40, BY + 124), (BX, BY + 106)])
    bv = 0.5 + lv * 0.3 + np.sin((xx - BX) / 6.0) * 0.08
    cv.fill_levels(ban, levels(bv, len(CLOTH)), CLOTH)
    cv.fill(ban & ((yy == BY + 10) | (np.abs(xx - BX - 3) < 1) | (np.abs(xx - BX - 76) < 1)), GOLD)
    trim = outer(mpoly([(BX + 3, BY + 8), (BX + 76, BY + 8), (BX + 76, BY + 103), (BX + 40, BY + 119), (BX + 3, BY + 103)])) & ban
    cv.fill(trim, GOLD)
    cv.fill(outer(ban) & (yy > BY + 3), INK)
    # emblem: an ant crest in gold
    ecx, ecy = BX + 40, BY + 56
    for (cx_, cy_, rx, ry) in [(ecx, ecy - 16, 7, 6), (ecx, ecy - 3, 6, 6), (ecx, ecy + 15, 10, 12)]:
        em = mell(cx_ - rx, cy_ - ry, cx_ + rx, cy_ + ry)
        cv.fill(em, GOLD)
        cv.fill(em & (xx < cx_ - rx // 3) & (yy < cy_), CREAM)
        cv.fill(em & (xx > cx_ + rx // 3) & (yy > cy_), "#a05000")
    for side in (-1, 1):
        for (y0, y1, dx) in [(ecy - 3, ecy - 14, 14), (ecy - 1, ecy + 4, 16), (ecy + 1, ecy + 18, 14)]:
            cv.fill(mline([(ecx, y0), (ecx + side * dx, y1)], 2), GOLD)
        cv.fill(mline([(ecx + side * 3, ecy - 21), (ecx + side * 9, ecy - 30)], 1), GOLD)
    # tassels
    for tx_ in (BX + 2, BX + 77):
        cv.fill(mrect(tx_ - 1, BY + 106, 3, 10), GOLD)
        cv.px(tx_, BY + 116, "#a05000")

    # --- station 1: throne (kingdom), left
    TX0, TW = 40, 108
    seat_y = 246
    backm = mpoly([(TX0 + 14, seat_y), (TX0 + 14, 150), (TX0 + 30, 132), (TX0 + TW // 2, 122), (TX0 + TW - 30, 132),
                   (TX0 + TW - 14, 150), (TX0 + TW - 14, seat_y)])
    shade(cv, backm, WOOD[1:], base=0.5, k=0.8, blur=3, extra=lv * 0.25)
    inset = mpoly([(TX0 + 26, seat_y - 4), (TX0 + 26, 156), (TX0 + 38, 144), (TX0 + TW // 2, 138), (TX0 + TW - 38, 144),
                   (TX0 + TW - 26, 156), (TX0 + TW - 26, seat_y - 4)])
    shade(cv, inset, CLOTH, base=0.45, k=0.7, blur=2, outline="#352517", extra=lv * 0.2)
    cv.fill(inset & ((xx - TX0 - TW // 2 + yy) % 10 == 0) & ((xx - TX0 - TW // 2 - yy) % 10 == 0), GOLD)
    for side in (TX0 + 9, TX0 + TW - 9):
        fin = mell(side - 6, 136, side + 6, 148)
        post = mrect(side - 5, 146, 10, seat_y - 146 + 50)
        shade(cv, post & (yy < floor_line), WOOD[1:], base=0.5, k=0.9, blur=1.5, extra=lv * 0.2)
        shade(cv, fin, BRASS, base=0.55, k=1.0, blur=1.5)
    crown = mpoly([(TX0 + TW // 2 - 10, 124), (TX0 + TW // 2 - 10, 110), (TX0 + TW // 2 - 5, 116), (TX0 + TW // 2, 106),
                   (TX0 + TW // 2 + 5, 116), (TX0 + TW // 2 + 10, 110), (TX0 + TW // 2 + 10, 124)])
    shade(cv, crown, BRASS, base=0.55, k=1.0, blur=1.5)
    cv.px(TX0 + TW // 2, 116, "#cc000c")
    cv.px(TX0 + TW // 2, 117, "#9c0007")
    seat = mrect(TX0 + 4, seat_y, TW - 8, 12)
    boxshade(cv, TX0 + 4, seat_y, TW - 8, 12, WOOD[1:])
    cush = mell(TX0 + 10, seat_y - 9, TX0 + TW - 10, seat_y + 3) & (yy < seat_y + 1)
    shade(cv, cush, CLOTH, base=0.55, k=1.0, blur=2)
    cv.px(TX0 + 18, seat_y - 4, GOLD)
    cv.px(TX0 + TW - 18, seat_y - 4, GOLD)
    for lx_ in (TX0 + 10, TX0 + TW - 18):
        lg = mrect(lx_, seat_y + 12, 8, floor_line - seat_y - 11)
        cv.fill_levels(lg, levels(0.35 + lv * 0.3, len(WOOD) - 1), WOOD[1:])
        cv.fill(outer(lg) & (yy > seat_y + 11), INK)
    floor_shadow(cv, TX0 + 6, TX0 + TW - 6, floor_line + 1, 3)
    throne = [TX0, 104, TW, floor_line - 104 + 2]

    # --- station 3: table with a chest (upgrades), between throne and Queen
    TB0, TBY = 150, 256
    boxshade(cv, TB0, TBY, 78, 6, WOOD[1:])
    ped = mrect(TB0 + 35, TBY + 6, 8, floor_line - TBY - 8)
    cv.fill_levels(ped, levels(0.4 + lv * 0.3, len(WOOD) - 1), WOOD[1:])
    cv.fill(outer(ped) & (yy > TBY + 5), INK)
    foot = mrect(TB0 + 25, floor_line - 3, 28, 4)
    boxshade(cv, TB0 + 25, floor_line - 3, 28, 4, WOOD[1:])
    floor_shadow(cv, TB0 + 23, TB0 + 55, floor_line + 2, 2)
    # chest
    CX0, CY0, CWd, CHt = TB0 + 10, TBY - 30, 56, 30
    chest = mrect(CX0, CY0 + 10, CWd, CHt - 10)
    lidm = mpoly([(CX0, CY0 + 10), (CX0, CY0 + 4), (CX0 + 5, CY0), (CX0 + CWd - 6, CY0), (CX0 + CWd - 1, CY0 + 4), (CX0 + CWd - 1, CY0 + 10)])
    cv.fill_levels(chest, levels(0.45 + lv * 0.3, len(WOOD) - 1), WOOD[1:])
    shade(cv, lidm, WOOD[1:], base=0.6, k=0.8, blur=2, outline=None)
    for bxx in (CX0 + 6, CX0 + CWd - 9):
        cv.fill(mrect(bxx, CY0, 3, CHt), GOLD)
        cv.fill(mrect(bxx, CY0, 1, CHt), CREAM)
    cv.fill(mrect(CX0, CY0 + 10, CWd, 2), GOLD)
    cv.fill(mrect(CX0, CY0 + 10, CWd, 1), CREAM)
    cv.fill(mrect(CX0 + CWd // 2 - 4, CY0 + 11, 8, 8), GOLD)
    cv.fill(mrect(CX0 + CWd // 2 - 4, CY0 + 18, 8, 1), "#a05000")
    cv.px(CX0 + CWd // 2, CY0 + 14, "#352517")
    cv.px(CX0 + CWd // 2, CY0 + 15, "#352517")
    cv.px(CX0 + CWd // 2 - 1, CY0 + 15, "#352517")
    cv.fill(outer(chest | lidm), INK)
    # a gleam of seed-coins peeking out and two in front
    for (gx, gy) in [(CX0 + 63, TBY - 3), (CX0 + 58, TBY - 2)]:
        cv.fill(mrect(gx - 3, gy - 1, 6, 2), GOLD)
        cv.px(gx - 2, gy - 1, CREAM)
        cv.fill(outer(mrect(gx - 3, gy - 1, 6, 2)) & (yy < TBY), "#a05000")
    scroll = mrect(TB0 + 2, TBY - 4, 8, 4)
    cv.fill(scroll, "#ffd3c5")
    cv.fill(mrect(TB0 + 2, TBY - 4, 8, 1), CREAM)
    cv.fill(outer(scroll) & (yy < TBY), INK)
    table = [TB0 - 2, CY0 - 4, 84, floor_line - CY0 + 6]

    # --- the Queen on her moss bed (centre)
    bed = mell(232, 246, 452, 308) & (yy < floor_line + 4)
    shade(cv, bed, MOSS, base=0.4, k=0.9, blur=4, sharp=6, extra=lv * 0.15)
    rngt = np.random.default_rng(11)
    tuft = bed & (rngt.random((H, W)) < 0.012) & ero(bed, 3)
    cv.fill(tuft, "#78ab00")
    cv.fill(shift(tuft, 1, 1) & bed & ~tuft, "#004510")
    bv_ = bed & ~shift(bed, 0, 1)
    rng2 = np.random.default_rng(7)
    for x in range(234, 451):
        if bv_[:, x].any():
            y = int(np.nonzero(bv_[:, x])[0][0])
            if rng2.random() < 0.45:
                cv.px(x, y - 1, "#5b8300" if rng2.random() < 0.6 else "#78ab00")
    for (fx_, fy_) in [(250, 270), (430, 266), (300, 292), (404, 294), (262, 286)]:
        for (dx, dy, c) in [(0, -1, "#ffd3c5"), (-1, 0, "#ffd3c5"), (1, 0, "#ffd3c5"), (0, 1, "#ffd3c5"), (0, 0, "#e9d23e")]:
            cv.px(fx_ + dx, fy_ + dy, c)
    floor_shadow(cv, 250, 436, floor_line + 2, 3)
    QX, QY = 236, 170
    cv.blit(queen0, QX, QY)
    queen_rect = [QX, QY, queen0.w, queen0.h]

    # --- station 2: nursery (brood), right
    NX0, NX1 = 468, 612
    crib = mpoly([(NX0, 252), (NX1, 252), (NX1 - 8, floor_line - 2), (NX0 + 8, floor_line - 2)])
    L = levels(0.55 + lv * 0.3 - ((yy - 252) / 46) * 0.3, len(STRAW))
    cv.fill_levels(crib, L, STRAW)
    cv.fill(crib & ((((xx + yy) % 7) == 0) | (((xx - yy) % 7) == 0)) & (yy > 257), "#a05000")
    rimb = crib & (yy <= 257)
    cv.fill(rimb, "#cbb400")
    cv.fill(rimb & (yy == 252), "#e9d23e")
    cv.fill(rimb & (((xx + yy * 2) % 6) < 2) & (yy > 252), "#ac9800")
    cv.fill(outer(crib), INK)
    floor_shadow(cv, NX0 + 6, NX1 - 6, floor_line, 3)
    # moss lining peeking over the rim
    lining = mell(NX0 + 2, 240, NX1 - 2, 262) & (yy < 253)
    shade(cv, lining, MOSS, base=0.6, k=0.8, blur=2, outline=None)
    # eggs piled
    eggs = [(498, 236), (512, 238), (526, 236), (505, 228), (519, 228), (540, 238), (533, 229), (512, 220)]
    for (ex, ey) in eggs:
        em = mell(ex - 6, ey - 8, ex + 6, ey + 8)
        shade(cv, em, EGG, base=0.6, k=1.0, blur=1.5, outline="#8b5241")
    # two curled larvae
    for (lx_, ly_) in [(566, 238), (586, 242)]:
        lm = mell(lx_ - 10, ly_ - 7, lx_ + 10, ly_ + 7) & ~mell(lx_ - 1, ly_ - 13, lx_ + 15, ly_ + 1)
        shade(cv, lm, EGG, base=0.6, k=1.0, blur=1.5, outline="#8b5241")
        for k_ in range(-7, 4, 3):
            ys_ = np.nonzero(lm[:, lx_ + k_])[0]
            if len(ys_):
                cv.fill(mrect(lx_ + k_, int(ys_.min()) + 1, 1, max(1, len(ys_) - 3)) & lm, "#edac97")
        cv.px(lx_ + 9, ly_ - 1, "#8b5241")
    # a small knitted blanket over the rim
    blk = mpoly([(560, 250), (608, 250), (604, 270), (566, 266)])
    cv.fill(blk, "#c631a1")
    cv.fill(blk & (((xx + yy) % 4) < 2), "#f862ce")
    cv.fill(blk & ((yy - 250) % 6 == 0), "#8c1370")
    cv.fill(outer(blk), INK)
    nursery = [NX0 - 2, 210, NX1 - NX0 + 4, floor_line - 210 + 2]

    meta["objects"] = {"throne": throne, "nursery": nursery, "table": table, "queen": queen_rect}
    meta["stations"] = {"throne": "kingdom", "nursery": "brood", "table": "upgrades"}
    meta["queen_sprite"] = {"rect": queen_rect, "sheet": "Queen_Breathe.png", "note": "frame 0 is baked into the painting"}
    meta["panel_area"] = [150, 304, 340, 50]
    meta["lanterns"] = lanterns
    return cv


# ---------------------------------------------------------------- Room_Surface
def draw_surface(rng, lant, meta):
    cv = Cv()
    yy, xx = grid()
    G = 160  # ground line
    # sky
    sv = (yy / G) ** 1.05
    sky = yy < G + 6
    cv.fill_levels(sky, levels(sv, len(SKY) - 1, 2.5), SKY[:-1])
    # low sun on the right, half set
    SX, SY, SR = 486, G - 22, 30
    sun = mell(SX - SR, SY - SR, SX + SR, SY + SR) & sky
    d = np.sqrt((xx - SX) ** 2 + (yy - SY) ** 2) / SR
    cv.fill_levels(sun, levels(1.15 - d * 0.7, 3), ["#ffaf78", "#fff19b", CREAM])
    halo = (d > 1) & (d < 1.5) & sky & ~sun
    cv.fill(halo & ((xx + yy) % 2 == 0) & (yy > SY - SR), "#ffaf78")
    for (x, y) in [(40, 8), (96, 20), (150, 6), (230, 14), (300, 4), (380, 18), (612, 10), (560, 26), (20, 36), (344, 30)]:
        cv.px(x, y, "#fff19b" if (x // 2) % 2 else "#ffffff")
    for (x0, y0, ln) in [(60, 92, 90), (100, 96, 50), (400, 86, 60), (250, 104, 40)]:
        cv.fill(mrect(x0, y0, ln, 1), "#cf8b76")
        cv.fill(mrect(x0 + 6, y0 + 1, ln - 14, 1), "#edac97")
    # distant hills (one with a little ant hill on it, far away)
    far = (yy > G - 18 + 6 * np.sin(xx / 71) + 3 * np.sin(xx / 23 + 2)) & (yy < G + 4)
    cv.fill(far, "#8b5241")
    cv.fill(far & ~shift(far, 0, 1), "#ae6d59")
    near = (yy > G - 7 + 3 * np.sin(xx / 41 + 1)) & (yy < G + 4)
    cv.fill(near, "#583d22")
    cv.fill(near & ~shift(near, 0, 1), "#7c5833")
    # ground + soil
    under = yy >= G
    depth = np.clip((yy - G) / (H - G), 0, 1)
    # tunnel from the exit hole down to the bottom right
    HX = 156
    tun_c = [(HX, G - 4), (HX + 6, G + 30), (HX + 50, G + 76), (HX + 150, G + 108), (HX + 280, G + 144), (HX + 390, G + 206)]
    td = [(round(x), round(y)) for x, y in catmull(tun_c, 1.0)]
    tunm = mline(td, 36) & (yy >= G - 1)
    lantern_spot = (HX + 196, G + 90)
    lights = [(lantern_spot[0], lantern_spot[1] + 14, 190, 0.6), (HX, G, 120, 0.35)]
    lv = lightmap(lights)
    soil(cv, under & ~tunm, 0.34 - depth * 0.22 + lv * 0.45, SOIL, rng, pebbles=0.0013, strata=16)
    # buried stones (bigger)
    for (sx, sy, rx, ry) in [(70, 268, 22, 13), (560, 214, 16, 10), (180, 330, 14, 9), (610, 318, 18, 12)]:
        st = mell(sx - rx, sy - ry, sx + rx, sy + ry)
        shade(cv, st, ["#161616", "#484848", "#808080", "#9f754b"], base=0.45, k=1.0, blur=3, extra=lv * 0.2)
    carve(cv, tunm, 0.18 + lv * 1.1 - depth * 0.15, TUNNEL + ["#cf8b76"])
    # steps worn into the tunnel floor
    for sx in range(HX + 60, 600, 30):
        if not tunm[:, sx].any():
            continue
        fy = floor_y(tunm, sx)
        cv.fill(mrect(sx - 8, fy - 2, 12, 1), "#c19469")
        cv.fill(mrect(sx - 8, fy - 1, 12, 1), "#7c5833")
    # topsoil + grass
    gl = G + np.round(1.2 * np.sin(xx[0] / 37)).astype(int)
    topband = under & (yy < gl[None, :] + 12) & ~tunm
    cv.fill_levels(topband, levels(np.full((H, W), 0.6) - (yy - gl[None, :]) * 0.045, 3), ["#352517", "#583d22", "#7c5833"])
    grass = under & (yy < gl[None, :] + 5) & ~tunm
    gv = 1 - (yy - gl[None, :]) / 5
    cv.fill_levels(grass, levels(gv, 4), ["#004510", "#006f20", "#009b30", "#5b8300"])
    roots(cv, under, rng, 22, (6, 634), maxlen=60, limit=under & ~tunm)
    # rim mound around the hole
    rim = (mell(HX - 60, G - 12, HX - 6, G + 10) | mell(HX + 6, G - 11, HX + 58, G + 10)) & (yy < G + 2) & ~tunm
    rimv = 0.62 - ((yy - (G - 12)) / 14.0) * 0.3 + (xx - HX) / 120.0 * 0.15
    soil(cv, rim, rimv, ["#352517", "#583d22", "#7c5833", "#9f754b", "#c19469"], rng, pebbles=0.08, strata=0,
         grain=0.08, noise=0.05)
    cv.fill(outer(rim) & (yy < G) & ~tunm, "#352517")
    mouth = np.zeros((H, W), bool)
    cv.fill(outer(tunm) & (yy >= G) & ~rim, INK)
    cv.fill(outer(tunm) & rim, INK)
    # tufts
    for x in range(W):
        if abs(x - HX) < 46:
            continue
        r = rng.random()
        hgt = 0 if r < 0.3 else 1 if r < 0.6 else 2 if r < 0.85 else 4
        for i in range(1, hgt + 1):
            cv.px(x, gl[x] - i, "#78ab00" if i == hgt else "#009b30")
    # big grass blades with rim light from the sun (right)
    blades = [(30, 30, 18, 9), (54, 70, -10, 7), (78, 46, 14, 8), (110, 96, -6, 6), (150, 86, 12, 6), (196, 112, -8, 5),
              (360, 104, 10, 6), (394, 64, -16, 8), (420, 92, 8, 6), (580, 40, -20, 9), (606, 74, 10, 7), (628, 20, -6, 8),
              (548, 98, 6, 6)]
    for (bx, top, lean, wid) in blades:
        base = int(gl[bx]) + 1
        mid = (base + top) // 2
        pts = [(bx - wid // 2, base), (bx + wid // 2, base), (bx + wid // 3 + lean // 2, mid), (bx + lean, top),
               (bx - wid // 3 + lean // 2, mid)]
        bm = mpoly(pts) & (yy <= base)
        cv.fill(bm, "#004510")
        cv.fill(bm & ~shift(bm, -1, 0), "#006f20")
        cv.fill(bm & ~shift(bm, -1, 0) & (yy < mid + 10), "#5b8300")
        cv.fill(bm & ~shift(bm, -1, 0) & (yy < top + 12), "#78ab00")
        cv.fill(mline([(bx, base), (bx + lean // 2, mid), (bx + lean, top + 2)], 1) & bm & (yy < base - 6), "#006f20")
    # a little mushroom on the left
    MUX = 30
    stem = mrect(MUX - 4, G - 22, 9, 23)
    shade(cv, stem, EGG, base=0.55, k=0.8, blur=1.5, tolight=(0.8, -0.6))
    capm = mell(MUX - 20, G - 40, MUX + 20, G - 12) & (yy < G - 20)
    shade(cv, capm, ["#6f0003", "#9c0007", "#cc000c", "#f72524", "#ff7264"], base=0.5, k=1.0, blur=2.5, tolight=(0.8, -0.6))
    for (dx, dy) in [(-10, -30), (2, -35), (10, -27), (-3, -25), (14, -33)]:
        dot = mell(MUX + dx - 2, G + dy - 2, MUX + dx + 2, G + dy + 1) & capm
        cv.fill(dot, CREAM)
    cv.fill(mrect(MUX - 14, G - 21, 29, 1) & dil(capm), "#ffd3c5")
    # dandelion clock on the right
    DX, DY = 452, G - 74
    cv.fill(mline([(DX, DY + 8), (DX - 4, G - 30), (DX - 2, G + 1)], 2), "#006f20")
    cv.fill(mline([(DX + 1, DY + 8), (DX - 3, G - 30)], 1), "#5b8300")
    puff = mell(DX - 12, DY - 12, DX + 12, DY + 12)
    cv.fill(puff & ((xx + yy) % 2 == 0) & ~mell(DX - 9, DY - 9, DX + 9, DY + 9), CREAM)
    cv.fill(puff & ((xx * 3 + yy * 5) % 7 == 0) & mell(DX - 9, DY - 9, DX + 9, DY + 9), "#ffd3c5")
    cv.fill(mell(DX - 2, DY - 2, DX + 2, DY + 2), "#cf8b76")
    # signpost by the hole
    SPX = 76
    post = mrect(SPX, G - 36, 4, 38)
    cv.fill(post, "#6f0003")
    cv.fill(mrect(SPX, G - 36, 1, 38), "#a05000")
    cv.fill(outer(post), INK)
    plank = mpoly([(SPX - 26, G - 34), (SPX + 14, G - 34), (SPX + 20, G - 28), (SPX + 14, G - 22), (SPX - 26, G - 22)])
    shade(cv, plank, WOOD[1:], base=0.55, k=0.6, blur=1.5)
    for (x, y) in [(SPX - 20, G - 28), (SPX - 12, G - 28), (SPX - 4, G - 28), (SPX + 4, G - 28)]:
        cv.px(x, y, "#352517")
        cv.px(x + 1, y, "#352517")
    cv.fill(mline([(SPX + 6, G - 30), (SPX + 10, G - 28), (SPX + 6, G - 26)], 1), "#352517")
    # fireflies (still; could twinkle in Unity)
    flies = [(330, 120), (520, 70), (96, 110), (600, 128), (250, 84)]
    for (x, y) in flies:
        cv.px(x, y, "#fff19b")
        for (dx, dy) in [(1, 0), (-1, 0), (0, 1), (0, -1)]:
            if cv.get(x + dx, y + dy) is not None:
                cv.px(x + dx, y + dy, "#e9d23e" if (dx + dy) > 0 else "#cbb400")
    # lantern hanging in the tunnel
    lanterns = []
    lxp = lantern_spot[0]
    cy = ceiling_y(tunm, lxp)
    hook = cy - 1
    hang_lantern(cv, tunm, lxp, 3, lant, lanterns, "lantern1")
    # a pebble bench at the tunnel bend and a seed someone dropped
    for (sx, c1) in [(292, "#808080"), (304, "#9f754b")]:
        fy = floor_y(tunm, sx)
        st = mell(sx - 7, fy - 8, sx + 7, fy + 1) & (yy <= fy)
        shade(cv, st, ["#484848", c1, "#bebebe"], base=0.5, blur=1.5, extra=lv * 0.2)
    meta["objects"] = {"exit": [HX - 54, G - 40, 108, 76]}
    meta["exit_hole"] = [HX - 20, G - 6, 40, 12]
    meta["tunnel_path"] = resample([(x, y + 14) for x, y in catmull(tun_c, 1.0)][::-1], 12)
    meta["panel_area"] = [216, 150, 240, 90]
    meta["panel_note"] = "the Leave the colony? popup sits over the sky/ground; the tunnel mouth stays visible to its left"
    meta["lanterns"] = lanterns
    meta["fireflies"] = [list(p) for p in flies]
    return cv


# ---------------------------------------------------------------- Map_Pin
# What the nest picture holds under its small Queen, kept by draw_nest for queen_breathe_small (Task 8).
NEST_QUEEN_UNDER = {}

# Breath of the nest-scale Queen per frame (rest, full, full, rest): the gaster's top rises 2 * d pixels, so
# d = 0.5 is a 1-pixel rise, as gentle as the room-scale sheet looks at its size. At 0.36 scale every d from
# 0.15 to 0.5 draws the same pixels, so there is no in-between frame: half the cycle up, half down.
NEST_QUEEN_BREATH = (0.0, 0.5, 0.5, 0.0)


def queen_breathe_small():
    """Queen_Breathe_Small.png: 4 frames of 60x30, the nest Queen breathing, laid over Nest_View.png at
    Nest_View.queen.rect. Added 2026-11-20 (Task 8, ruling K17 amended). Frame 0 is the baked Queen pixel for
    pixel. A later frame also keeps, from the picture under the Queen, every pixel that frame 0 covers and it does
    not, so the baked Queen never shows through the overlay. Uses no random numbers."""
    under = NEST_QUEEN_UNDER["under"]
    rest = queen_frame(0, s=0.36, w=60, h=30)
    frames = []
    for d in NEST_QUEEN_BREATH:
        q = queen_frame(d, s=0.36, w=60, h=30)
        f = Cv(60, 30)
        f.a[:] = under
        f.blit(q, 0, 0)
        keep = (rest.a >= 0) | (q.a >= 0)
        f.a[~keep] = -1
        frames.append(f)
    return sheet(frames)


def map_pin():
    """A push pin for the Map Room's hills, 16x24: red head with a cream glint, gold collar, steel needle.
    The needle's tip is the bottom-centre pixel (8, 23), so a pin placed at a pin slot's rect points at the hill.
    Added 2026-11-20 (Task 6): the Map Room painting has the hills but no pin art. Uses no random numbers, so
    every other file stays byte-identical."""
    w, h = 16, 24
    cv = Cv(w, h)
    head = mell(2, 1, 13, 12, w, h)
    yy, xx = grid(w, h)
    d = np.sqrt(((xx - 6.0) / 6.5) ** 2 + ((yy - 4.5) / 6.5) ** 2)
    cv.fill_levels(head, levels(1.0 - d, 3, 2.0), ["#9c0007", "#cc000c", "#f72524"])
    cv.fill(mrect(5, 3, 2, 2, w, h), CREAM)
    cv.px(4, 5, CREAM)
    collar = mrect(5, 13, 6, 2, w, h)
    cv.fill(collar, GOLD)
    cv.fill(mrect(9, 13, 2, 2, w, h), "#ca6800")
    needle = mrect(7, 15, 2, 7, w, h) | mrect(8, 22, 1, 2, w, h)
    cv.fill(needle, "#bebebe")
    cv.fill(mrect(8, 15, 1, 7, w, h), "#808080")
    body = cv.a >= 0
    cv.fill(outer(body) & ~needle & ~shift(needle, 0, 1), INK)
    return cv


# ---------------------------------------------------------------- main
def save(cv, name):
    p = os.path.join(OUT, name)
    cv.image().save(p, optimize=True)
    return name


def main():
    os.makedirs(OUT, exist_ok=True)
    files = []
    # sheets
    lant_frames = [lantern(22, 34, f) for f in range(4)]
    small_frames = [lantern(7, 11, f) for f in range(4)]
    queen_frames = [queen_frame(d, s=1.25, w=200, h=100) for d in (0, 1, 2, 1)]
    files.append(save(sheet([ant_frame(f) for f in range(4)]), "Ant_Walk.png"))
    files.append(save(sheet([ant_frame(f, carry=True) for f in range(4)]), "Ant_Carry.png"))
    files.append(save(sheet(lant_frames), "Lantern_Flicker.png"))
    files.append(save(sheet(small_frames), "Lantern_Flicker_Small.png"))
    files.append(save(sheet(queen_frames), "Queen_Breathe.png"))

    meta = {
        "_doc": ("Pixel coordinates in each 640x360 painting, origin top-left, x right, y down. rect = [x, y, w, h] "
                 "(w, h in pixels, inclusive of the outline). point = [x, y]. outline = polygon [[x, y], ...]. "
                 "Paths are ordered waypoint lists along a tunnel floor (where an ant's feet go). "
                 "Sprite sheets are one row of equal frames, left to right."),
        "_generator": "Source~/build_nest_art.py (python -I, Pillow + numpy), 2026-11-20",
        "palette": "Cartridge 64 + #fff1d6 cream + #ecc477 gold (66 colours; see SOURCES.md)",
        "sheets": {
            "Ant_Walk.png": {"frame": [16, 10], "frames": 4, "fps": 6, "faces": "right", "feet_y": 9},
            "Ant_Carry.png": {"frame": [16, 10], "frames": 4, "fps": 6, "faces": "right", "feet_y": 9},
            "Lantern_Flicker.png": {"frame": [22, 34], "frames": 4, "fps": 3, "use": "room paintings (hanging lanterns)"},
            "Lantern_Flicker_Small.png": {"frame": [7, 11], "frames": 4, "fps": 3, "use": "Nest_View lanterns"},
            "Queen_Breathe.png": {"frame": [200, 100], "frames": 4, "fps": 2, "order": "rest, in, full, in"},
        },
    }
    rng = np.random.default_rng(20261120)
    nest_meta = {}
    nest, room_masks = draw_nest(rng, small_frames[0], nest_meta)
    files.append(save(nest, "Nest_View.png"))
    meta["Nest_View"] = nest_meta
    for k, m in room_masks.items():
        files.append(save(glow_png(m), f"Room_Glow_{k}.png"))
    for name, fn in [("Room_MapRoom", lambda r, mm: draw_map_room(r, lant_frames[0], mm)),
                     ("Room_Workshop", lambda r, mm: draw_workshop(r, lant_frames[0], mm)),
                     ("Room_QueensChamber", lambda r, mm: draw_queens_chamber(r, lant_frames[0], queen_frames[0], mm)),
                     ("Room_Surface", lambda r, mm: draw_surface(r, lant_frames[0], mm))]:
        mm = {}
        cv = fn(np.random.default_rng(abs(hash(name)) % 1000 if False else sum(map(ord, name))), mm)
        files.append(save(cv, name + ".png"))
        meta[name] = mm
    files.append(save(map_pin(), "Map_Pin.png"))
    files.append(save(queen_breathe_small(), "Queen_Breathe_Small.png"))
    meta["sheets"]["Queen_Breathe_Small.png"] = {"frame": [60, 30], "frames": 4, "fps": 2, "order": "rest, full, full, rest",
                                                 "use": "Nest_View queen (laid over Nest_View.queen.rect)"}
    meta["Room_MapRoom"]["pin_sprite"] = {"file": "Map_Pin.png", "size": [16, 24], "tip": [8, 23],
                                          "note": "placed at pin_slots[i].rect, one per level in order"}
    with open(os.path.join(OUT, "rooms.json"), "w", encoding="utf-8") as f:
        json.dump(meta, f, indent=1)
        f.write("\n")
    files.append("rooms.json")
    print("wrote", len(files), "files to", OUT)
    for n in files:
        print("  ", n)


if __name__ == "__main__":
    main()
