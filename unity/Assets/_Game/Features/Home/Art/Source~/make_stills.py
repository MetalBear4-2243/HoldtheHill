"""Builds the review page for Nilly: B:\\Scratch\\Inbox\\hth-home-screen\\stills.html (+ stills\\ copies).

Run after build_nest_art.py:  python -I make_stills.py
The page shows the nest and the four rooms at 2x (nearest neighbour), a live preview of the nest life
(ants on the tunnel paths, lantern flicker, room hover glow) and every animation sheet.
"""
import json
import os
import shutil

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.dirname(HERE)
DEST = r"B:\Scratch\Inbox\hth-home-screen"
FONT = r"B:\Projects\GameDev\Games\game-ui-kit\unity\Assets\Skins\HoldTheHill\Font\HoldTheHillPixel-Regular.ttf"

PNGS = ["Nest_View.png", "Room_MapRoom.png", "Room_Workshop.png", "Room_QueensChamber.png", "Room_Surface.png",
        "Ant_Walk.png", "Ant_Carry.png", "Lantern_Flicker.png", "Lantern_Flicker_Small.png", "Queen_Breathe.png",
        "Room_Glow_Surface.png", "Room_Glow_MapRoom.png", "Room_Glow_Workshop.png", "Room_Glow_QueensChamber.png"]

PAGE = r"""<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Nest Home Stills</title>
<style>
@font-face { font-family: "HTHPixel"; src: url("stills/HoldTheHillPixel-Regular.ttf"); }
:root {
  --bg: #f6efe4; --panel: #fffaf2; --ink: #2b2118; --muted: #6d5c4b; --line: #e2d4c0; --accent: #a05000;
  --chip: #efe2cf;
}
@media (prefers-color-scheme: dark) {
  :root:not([data-theme="light"]) {
    --bg: #17120e; --panel: #211a14; --ink: #f3e9da; --muted: #b6a48f; --line: #3a2e24; --accent: #ecc477;
    --chip: #2e241b;
  }
}
:root[data-theme="dark"] {
  --bg: #17120e; --panel: #211a14; --ink: #f3e9da; --muted: #b6a48f; --line: #3a2e24; --accent: #ecc477;
  --chip: #2e241b;
}
* { box-sizing: border-box; }
body { margin: 0; background: var(--bg); color: var(--ink);
  font: 16px/1.5 system-ui, -apple-system, "Segoe UI", sans-serif; }
main { max-width: 1312px; margin: 0 auto; padding: 24px 16px 64px; }
h1 { font-size: 26px; margin: 0 0 4px; }
h2 { font-size: 20px; margin: 0; }
p { margin: 6px 0; }
.lede { color: var(--muted); max-width: 820px; }
section { background: var(--panel); border: 1px solid var(--line); border-radius: 10px; padding: 16px; margin: 20px 0; }
.head { display: flex; flex-wrap: wrap; gap: 8px 16px; align-items: baseline; justify-content: space-between; margin-bottom: 10px; }
.what { color: var(--muted); font-size: 14px; }
.stage { position: relative; width: 100%; max-width: 1280px; }
canvas.px { display: block; width: 100%; max-width: 1280px; aspect-ratio: 16 / 9; image-rendering: pixelated;
  image-rendering: crisp-edges; border-radius: 4px; background: #000; }
.controls { display: flex; flex-wrap: wrap; gap: 8px; margin-top: 10px; }
button { font: inherit; font-size: 14px; color: var(--ink); background: var(--chip); border: 1px solid var(--line);
  border-radius: 999px; padding: 4px 12px; cursor: pointer; }
button[aria-pressed="true"] { border-color: var(--accent); box-shadow: inset 0 0 0 1px var(--accent); }
.tag { position: absolute; transform: translate(-50%, -100%); pointer-events: none; font-family: "HTHPixel", monospace;
  font-size: 20px; line-height: 1; color: #fff1d6; background: #3b2414; border: 2px solid #ecc477; padding: 4px 8px 3px;
  white-space: nowrap; display: none; image-rendering: pixelated; }
ul.notes { margin: 8px 0 0; padding-left: 20px; color: var(--muted); font-size: 14px; }
.sheets { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(280px, 100%), 1fr)); gap: 16px; }
.sheet { border: 1px solid var(--line); border-radius: 8px; padding: 12px; }
.sheet img { image-rendering: pixelated; display: block; max-width: 100%; background: #6b4a2b; margin: 6px 0; }
.sheet canvas { image-rendering: pixelated; background: #6b4a2b; display: block; max-width: 100%; height: auto; }
.legend { font-size: 13px; color: var(--muted); }
.legend span { display: inline-block; width: 10px; height: 10px; border-radius: 2px; margin: 0 4px 0 10px; vertical-align: -1px; }
.theme { position: fixed; top: 10px; right: 10px; z-index: 2; }
</style>
</head>
<body>
<button class="theme" id="theme" type="button" aria-label="Switch light or dark page">Light / dark</button>
<main>
<h1>The nest home screen: art stills</h1>
<p class="lede">For your approval before anything goes into Unity. Each picture is a 640 x 360 pixel painting, shown here
at 2x with hard pixels. Nothing is wired yet: the ants, lantern flicker, Queen breathing and hover glow below are a
browser preview of the separate animation pieces, so you can judge the calm. Room names on hover are only a sketch of
the in-game label.</p>

<section id="nest">
  <div class="head"><h2>The nest (home screen)</h2><span class="what">Nest_View.png &middot; hover a room to see its glow</span></div>
  <div class="stage"><canvas class="px" id="c-nest" width="640" height="360"></canvas><div class="tag" id="tag"></div></div>
  <div class="controls">
    <button type="button" id="b-life" aria-pressed="true">Ants and lanterns moving</button>
    <button type="button" id="b-rects" aria-pressed="false">Show builder data (outlines, paths)</button>
  </div>
  <ul class="notes">
    <li>Surface (way out) top centre, Map Room left, Workshop right, Queen's Chamber bottom centre, joined by tunnels.</li>
    <li>The two small unlit pockets (seeds, leaf bits) are scenery, not rooms; they never glow.</li>
  </ul>
</section>

<section id="map">
  <div class="head"><h2>Map Room (Play)</h2><span class="what">Room_MapRoom.png &middot; 6 hill pin slots; pins are added in Unity</span></div>
  <div class="stage"><canvas class="px" id="c-map" width="640" height="360"></canvas></div>
  <div class="controls"><button type="button" data-rects="c-map" aria-pressed="false">Show object and pin rects</button></div>
  <ul class="notes"><li>The floor strip at the bottom is kept calm for the hill panel and the "Defend" button.</li></ul>
</section>

<section id="workshop">
  <div class="head"><h2>Workshop (Settings)</h2><span class="what">Room_Workshop.png &middot; music box, easel, lantern</span></div>
  <div class="stage"><canvas class="px" id="c-workshop" width="640" height="360"></canvas></div>
  <div class="controls"><button type="button" data-rects="c-workshop" aria-pressed="false">Show object rects</button></div>
  <ul class="notes"><li>Suggested tabs: music box = Sound, easel = Screen, lantern = Controls or accessibility (the builder decides).</li></ul>
</section>

<section id="queen">
  <div class="head"><h2>Queen's Chamber</h2><span class="what">Room_QueensChamber.png &middot; throne (kingdom), table (upgrades), nursery (brood)</span></div>
  <div class="stage"><canvas class="px" id="c-queen" width="640" height="360"></canvas></div>
  <div class="controls"><button type="button" data-rects="c-queen" aria-pressed="false">Show object rects</button></div>
  <ul class="notes"><li>The Queen dozes and breathes slowly; the three stations say "coming soon" in this project.</li></ul>
</section>

<section id="surface">
  <div class="head"><h2>Surface (Quit)</h2><span class="what">Room_Surface.png &middot; the tunnel up to the grass at dusk</span></div>
  <div class="stage"><canvas class="px" id="c-surface" width="640" height="360"></canvas></div>
  <div class="controls"><button type="button" data-rects="c-surface" aria-pressed="false">Show object rects</button></div>
  <ul class="notes"><li>The tunnel mouth is the button; the "Leave the colony?" pop-up has open sky and soil to sit on.</li></ul>
</section>

<section id="sheets">
  <div class="head"><h2>Animation pieces</h2><span class="what">each sheet is one row of frames; preview runs at the planned speed</span></div>
  <div class="sheets" id="sheet-grid"></div>
</section>

<p class="legend">Builder overlays: <span style="background:#00e5ff"></span>objects and room outlines
<span style="background:#ff40ff"></span>pin slots and ant paths <span style="background:#ffe14d"></span>lanterns
<span style="background:#ff5a5a"></span>calm panel area <span style="background:#5aff7a"></span>Queen sprite</p>
</main>

<script>
const META = __META__;
const IMG = {};
const names = __PNGS__;
let loaded = 0;
names.forEach(n => { const im = new Image(); im.onload = () => { if (++loaded === names.length) start(); }; im.src = "stills/" + n; IMG[n] = im; });

const root = document.documentElement;
document.getElementById("theme").addEventListener("click", () => {
  const dark = root.dataset.theme ? root.dataset.theme === "dark" : matchMedia("(prefers-color-scheme: dark)").matches;
  root.dataset.theme = dark ? "light" : "dark";
});

const reduce = matchMedia("(prefers-reduced-motion: reduce)").matches;
let life = !reduce;
const rectsOn = {};
const SHEETS = META.sheets;

function frameOf(sheet, i) { const f = SHEETS[sheet].frame; return [i * f[0], 0, f[0], f[1]]; }
function drawFrame(ctx, sheet, i, x, y, flip) {
  const [sx, sy, w, h] = frameOf(sheet, i);
  if (flip) { ctx.save(); ctx.translate(Math.round(x) + w, Math.round(y)); ctx.scale(-1, 1); ctx.drawImage(IMG[sheet], sx, sy, w, h, 0, 0, w, h); ctx.restore(); }
  else ctx.drawImage(IMG[sheet], sx, sy, w, h, Math.round(x), Math.round(y), w, h);
}
function rect(ctx, r, c) { ctx.strokeStyle = c; ctx.lineWidth = 1; ctx.strokeRect(r[0] + 0.5, r[1] + 0.5, r[2] - 1, r[3] - 1); }
function inPoly(x, y, poly) {
  let inside = false;
  for (let i = 0, j = poly.length - 1; i < poly.length; j = i++) {
    const [xi, yi] = poly[i], [xj, yj] = poly[j];
    if ((yi > y) !== (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
  }
  return inside;
}
// seeded random so the preview is the same each load
let seed = 7; function rnd() { seed = (seed * 16807) % 2147483647; return seed / 2147483647; }

// ---- nest life
const NV = META.Nest_View;
const ROUTES = [];
NV.tunnels.filter(t => !t.id.endsWith("Exit")).forEach(t => ROUTES.push(t.path));
Object.values(NV.rooms).forEach(r => ROUTES.push(r.floor_path));
function lengthOf(p) { let L = 0; for (let i = 1; i < p.length; i++) L += Math.hypot(p[i][0] - p[i-1][0], p[i][1] - p[i-1][1]); return L; }
function pointAt(p, d) {
  for (let i = 1; i < p.length; i++) {
    const seg = Math.hypot(p[i][0] - p[i-1][0], p[i][1] - p[i-1][1]);
    if (d <= seg) { const t = seg ? d / seg : 0; return [p[i-1][0] + (p[i][0] - p[i-1][0]) * t, p[i-1][1] + (p[i][1] - p[i-1][1]) * t]; }
    d -= seg;
  }
  return p[p.length - 1];
}
const ants = [];
const routeOrder = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 2, 0];
for (let i = 0; i < 9; i++) {
  const path = ROUTES[routeOrder[i] % ROUTES.length];
  const L = lengthOf(path);
  ants.push({ path, L, d: rnd() * L, dir: rnd() < 0.5 ? 1 : -1, speed: 8 + rnd() * 4, carry: i % 3 === 1, phase: rnd() * 4 });
}
let hover = null;
const cNest = document.getElementById("c-nest"), xNest = cNest.getContext("2d");
const tag = document.getElementById("tag");
const LABEL = { Surface: "Surface \u00b7 Quit", MapRoom: "Map Room \u00b7 Play", Workshop: "Workshop \u00b7 Settings", QueensChamber: "Queen's Chamber" };
cNest.addEventListener("mousemove", e => {
  const b = cNest.getBoundingClientRect();
  const x = (e.clientX - b.left) * 640 / b.width, y = (e.clientY - b.top) * 360 / b.height;
  hover = null;
  for (const [k, r] of Object.entries(NV.rooms)) if (inPoly(x, y, r.outline)) hover = k;
  if (hover) {
    const a = NV.rooms[hover].label_anchor;
    tag.textContent = LABEL[hover];
    tag.style.left = (a[0] / 640 * 100) + "%"; tag.style.top = (a[1] / 360 * 100) + "%"; tag.style.display = "block";
  } else tag.style.display = "none";
  cNest.style.cursor = hover ? "pointer" : "default";
});
cNest.addEventListener("mouseleave", () => { hover = null; tag.style.display = "none"; });

function lanternFrame(t, i) { const seq = [0, 1, 0, 3, 2, 0, 1, 3]; return seq[Math.floor(t * 3 + i * 2.7) % seq.length]; }

function drawNest(t, dt) {
  xNest.imageSmoothingEnabled = false;
  xNest.drawImage(IMG["Nest_View.png"], 0, 0);
  if (life) {
    NV.lanterns.forEach((l, i) => drawFrame(xNest, "Lantern_Flicker_Small.png", lanternFrame(t, i), l.rect[0], l.rect[1], false));
    ants.forEach(a => {
      a.d += a.dir * a.speed * dt;
      if (a.d > a.L) { a.d = a.L; a.dir = -1; } if (a.d < 0) { a.d = 0; a.dir = 1; }
      const [x, y] = pointAt(a.path, a.d);
      const f = Math.floor(t * 6 + a.phase) % 4;
      drawFrame(xNest, a.carry ? "Ant_Carry.png" : "Ant_Walk.png", f, x - 8, y - 9, a.dir < 0);
    });
  }
  if (hover) xNest.drawImage(IMG["Room_Glow_" + hover + ".png"], 0, 0);
  if (rectsOn["c-nest"]) {
    xNest.strokeStyle = "#00e5ff";
    Object.values(NV.rooms).forEach(r => { xNest.beginPath(); r.outline.forEach(([x, y], i) => i ? xNest.lineTo(x + .5, y + .5) : xNest.moveTo(x + .5, y + .5)); xNest.closePath(); xNest.stroke(); });
    xNest.strokeStyle = "#ff40ff";
    NV.tunnels.forEach(tn => { xNest.beginPath(); tn.path.forEach(([x, y], i) => i ? xNest.lineTo(x + .5, y + .5) : xNest.moveTo(x + .5, y + .5)); xNest.stroke(); });
    Object.values(NV.rooms).forEach(r => { xNest.beginPath(); xNest.moveTo(r.floor_path[0][0], r.floor_path[0][1] + .5); xNest.lineTo(r.floor_path[1][0], r.floor_path[1][1] + .5); xNest.stroke(); });
    NV.lanterns.forEach(l => rect(xNest, l.rect, "#ffe14d"));
    rect(xNest, NV.title_rect, "#ffffff");
  }
}

// ---- rooms
const ROOMS = { "c-map": "Room_MapRoom", "c-workshop": "Room_Workshop", "c-queen": "Room_QueensChamber", "c-surface": "Room_Surface" };
function drawRoom(id, t) {
  const c = document.getElementById(id), x = c.getContext("2d"), key = ROOMS[id], m = META[key];
  x.imageSmoothingEnabled = false;
  x.drawImage(IMG[key + ".png"], 0, 0);
  if (life) {
    (m.lanterns || []).forEach((l, i) => drawFrame(x, "Lantern_Flicker.png", lanternFrame(t, i + 3), l.rect[0], l.rect[1], false));
    if (m.queen_sprite) {
      const seq = [0, 1, 2, 2, 1, 0, 0, 0];
      drawFrame(x, "Queen_Breathe.png", seq[Math.floor(t * 2) % seq.length], m.queen_sprite.rect[0], m.queen_sprite.rect[1], false);
    }
  }
  if (rectsOn[id]) {
    Object.values(m.objects).forEach(r => rect(x, r, "#00e5ff"));
    (m.pin_slots || []).forEach(s => { rect(x, s.rect, "#ff40ff"); x.fillStyle = "#ff40ff"; x.fillRect(s.point[0] - 1, s.point[1] - 1, 3, 3); });
    (m.lanterns || []).forEach(l => rect(x, l.rect, "#ffe14d"));
    if (m.panel_area) rect(x, m.panel_area, "#ff5a5a");
    if (m.queen_sprite) rect(x, m.queen_sprite.rect, "#5aff7a");
    if (m.tunnel_path) { x.strokeStyle = "#ff40ff"; x.beginPath(); m.tunnel_path.forEach(([px, py], i) => i ? x.lineTo(px + .5, py + .5) : x.moveTo(px + .5, py + .5)); x.stroke(); }
  }
}

// ---- sheets
const SCALE = { "Ant_Walk.png": 8, "Ant_Carry.png": 8, "Lantern_Flicker.png": 4, "Lantern_Flicker_Small.png": 8, "Queen_Breathe.png": 2 };
const sheetCanvases = [];
function buildSheets() {
  const grid = document.getElementById("sheet-grid");
  Object.entries(SHEETS).forEach(([name, s]) => {
    const k = SCALE[name] || 4;
    const d = document.createElement("div"); d.className = "sheet";
    d.innerHTML = `<strong>${name}</strong><div class="what">${s.frames} frames of ${s.frame[0]} x ${s.frame[1]} px, ${s.fps} fps${s.use ? " &middot; " + s.use : ""}</div>`;
    const img = document.createElement("img"); img.src = "stills/" + name; img.width = s.frame[0] * s.frames * Math.min(k, 4); img.alt = name + " sheet";
    const cv = document.createElement("canvas"); cv.width = s.frame[0]; cv.height = s.frame[1];
    cv.style.width = (s.frame[0] * k) + "px"; cv.style.aspectRatio = s.frame[0] + " / " + s.frame[1];
    d.appendChild(img); d.appendChild(cv); grid.appendChild(d);
    sheetCanvases.push({ name, s, cv });
  });
}
function drawSheets(t) {
  sheetCanvases.forEach(({ name, s, cv }) => {
    const x = cv.getContext("2d"); x.imageSmoothingEnabled = false; x.clearRect(0, 0, cv.width, cv.height);
    let i = Math.floor(t * s.fps) % s.frames;
    if (name === "Queen_Breathe.png") { const seq = [0, 1, 2, 2, 1, 0, 0, 0]; i = seq[Math.floor(t * 2) % seq.length]; }
    drawFrame(x, name, i, 0, 0, false);
  });
}

document.getElementById("b-life").addEventListener("click", e => { life = !life; e.target.setAttribute("aria-pressed", life); });
document.getElementById("b-life").setAttribute("aria-pressed", life);
document.getElementById("b-rects").addEventListener("click", e => { rectsOn["c-nest"] = !rectsOn["c-nest"]; e.target.setAttribute("aria-pressed", !!rectsOn["c-nest"]); });
document.querySelectorAll("[data-rects]").forEach(b => b.addEventListener("click", () => {
  const id = b.dataset.rects; rectsOn[id] = !rectsOn[id]; b.setAttribute("aria-pressed", rectsOn[id]);
}));

function start() {
  buildSheets();
  let last = performance.now(), t0 = last;
  function tick(now) {
    const dt = Math.min(0.1, (now - last) / 1000); last = now; const t = (now - t0) / 1000;
    drawNest(t, dt);
    Object.keys(ROOMS).forEach(id => drawRoom(id, t));
    drawSheets(t);
    requestAnimationFrame(tick);
  }
  requestAnimationFrame(tick);
}
</script>
</body>
</html>
"""


def main():
    out = os.path.join(DEST, "stills")
    os.makedirs(out, exist_ok=True)
    for n in PNGS:
        shutil.copy2(os.path.join(ART, n), os.path.join(out, n))
    shutil.copy2(os.path.join(ART, "rooms.json"), os.path.join(out, "rooms.json"))
    shutil.copy2(FONT, os.path.join(out, os.path.basename(FONT)))
    meta = json.load(open(os.path.join(ART, "rooms.json"), encoding="utf-8"))
    page = PAGE.replace("__META__", json.dumps(meta, separators=(",", ":"))).replace("__PNGS__", json.dumps(PNGS))
    with open(os.path.join(DEST, "stills.html"), "w", encoding="utf-8", newline="\n") as f:
        f.write(page)
    print("wrote", os.path.join(DEST, "stills.html"), "and", len(PNGS) + 2, "files in", out)


if __name__ == "__main__":
    main()
