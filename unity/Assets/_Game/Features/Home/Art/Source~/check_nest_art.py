"""Checks the nest art: sizes, palette-only colours, hard alpha, and rooms.json against the brief.

Run:  python -I check_nest_art.py      (exit code 0 = all checks pass)
"""
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(HERE)
sys.dont_write_bytecode = True
sys.path.insert(0, HERE)
from build_nest_art import PALETTE  # noqa: E402

from PIL import Image  # noqa: E402

PAL = {tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) for c in PALETTE}
ROOMS = ["Surface", "MapRoom", "Workshop", "QueensChamber"]
EXPECT = {
    "Nest_View.png": (640, 360), "Room_MapRoom.png": (640, 360), "Room_Workshop.png": (640, 360),
    "Room_QueensChamber.png": (640, 360), "Room_Surface.png": (640, 360),
    "Ant_Walk.png": (64, 10), "Ant_Carry.png": (64, 10), "Lantern_Flicker.png": (88, 34),
    "Lantern_Flicker_Small.png": (28, 11), "Queen_Breathe.png": (800, 100), "Map_Pin.png": (16, 24),
    "Queen_Breathe_Small.png": (240, 30),
}
for r in ROOMS:
    EXPECT[f"Room_Glow_{r}.png"] = (640, 360)
FULL_OPAQUE = {"Nest_View.png", "Room_MapRoom.png", "Room_Workshop.png", "Room_QueensChamber.png", "Room_Surface.png"}

fails = []


def check(ok, msg):
    print(("  ok   " if ok else "  FAIL ") + msg)
    if not ok:
        fails.append(msg)


print(f"palette: {len(PALETTE)} colours")
for name, size in EXPECT.items():
    p = os.path.join(ART, name)
    if not os.path.exists(p):
        check(False, f"{name} missing")
        continue
    im = Image.open(p).convert("RGBA")
    check(im.size == size, f"{name} size {im.size} == {size}")
    cols = im.getcolors(1 << 20)
    alphas = {a for _, (r, g, b, a) in cols}
    off = {(r, g, b) for _, (r, g, b, a) in cols if a > 0 and (r, g, b) not in PAL}
    check(alphas <= {0, 255}, f"{name} alpha is hard (0/255 only): {sorted(alphas)}")
    check(not off, f"{name} only palette colours ({len({c[1][:3] for c in cols if c[1][3]})} used)"
          + (f" -- off-palette: {sorted(off)[:5]}" if off else ""))
    if name in FULL_OPAQUE:
        check(alphas == {255}, f"{name} fully opaque")

meta = json.load(open(os.path.join(ART, "rooms.json"), encoding="utf-8"))


def in_bounds(rect):
    x, y, w, h = rect
    return x >= 0 and y >= 0 and w > 0 and h > 0 and x + w <= 640 and y + h <= 360


nv = meta["Nest_View"]
check(sorted(nv["rooms"]) == sorted(ROOMS), "Nest_View has the four rooms")
for r in ROOMS:
    room = nv["rooms"][r]
    check(len(room["outline"]) >= 8, f"Nest_View {r} outline polygon ({len(room['outline'])} points)")
    check(in_bounds(room["rect"]), f"Nest_View {r} rect in bounds {room['rect']}")
c = {r: (nv["rooms"][r]["rect"][0] + nv["rooms"][r]["rect"][2] / 2, nv["rooms"][r]["rect"][1] + nv["rooms"][r]["rect"][3] / 2)
     for r in ROOMS}
check(c["Surface"][1] < min(c["MapRoom"][1], c["Workshop"][1]) and abs(c["Surface"][0] - 320) < 20, "Surface is top centre")
check(c["MapRoom"][0] < 320 < c["Workshop"][0], "Map Room left, Workshop right")
check(c["QueensChamber"][1] > max(c["MapRoom"][1], c["Workshop"][1]) and abs(c["QueensChamber"][0] - 320) < 20,
      "Queen's Chamber is bottom centre")
links = {(t["from"], t["to"]) for t in nv["tunnels"]}
for a, b in [("Surface", "MapRoom"), ("Surface", "Workshop"), ("MapRoom", "QueensChamber"), ("Workshop", "QueensChamber")]:
    check((a, b) in links, f"tunnel {a} - {b}")
for t in nv["tunnels"]:
    check(len(t["path"]) >= 2 and all(0 <= x < 640 and 0 <= y < 360 for x, y in t["path"]),
          f"tunnel {t['id']} path in bounds ({len(t['path'])} waypoints)")

mr = meta["Room_MapRoom"]
check(len(mr["pin_slots"]) >= 4, f"Map Room has >= 4 pin slots ({len(mr['pin_slots'])})")
wm = mr["objects"]["wall_map"]
for s in mr["pin_slots"]:
    x, y = s["point"]
    check(wm[0] <= x < wm[0] + wm[2] and wm[1] <= y < wm[1] + wm[3], f"pin {s['id']} point on the wall map")
check("panel_area" in mr, "Map Room has a calm panel area")
check(set(meta["Room_Workshop"]["objects"]) >= {"music_box", "easel", "lantern"}, "Workshop: music box, easel, lantern")
check(set(meta["Room_QueensChamber"]["objects"]) >= {"throne", "nursery", "table", "queen"},
      "Queen's Chamber: throne, nursery, table, Queen")
check("exit" in meta["Room_Surface"]["objects"], "Surface: exit")
for paint in ["Room_MapRoom", "Room_Workshop", "Room_QueensChamber", "Room_Surface"]:
    for k, rect in meta[paint]["objects"].items():
        check(in_bounds(rect), f"{paint}.{k} rect in bounds {rect}")
    objs = [(k, v) for k, v in meta[paint]["objects"].items() if k not in ("map_paper", "queen")]
    for i, (k1, a) in enumerate(objs):
        for k2, b in objs[i + 1:]:
            ov = not (a[0] + a[2] <= b[0] or b[0] + b[2] <= a[0] or a[1] + a[3] <= b[1] or b[1] + b[3] <= a[1])
            check(not ov, f"{paint}: {k1} and {k2} rects do not overlap")

print()
print("ALL CHECKS PASS" if not fails else f"{len(fails)} CHECK(S) FAILED")
sys.exit(1 if fails else 0)
