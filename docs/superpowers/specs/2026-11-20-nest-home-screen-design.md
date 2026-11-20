# Hold the Hill: the nest home screen (design)

Written 2026-11-20 from a brainstorm with Nilly. This is project 1 of 4 in the UI revamp. Mock-ups of the mood
and the flow are in `.superpowers\brainstorm\1807-1795163897\content\` next to this file
(`cozy-directions.html`, `nest-to-room.html`).

## Why

The home screen today is a dark green page with "Hold the Hill" in the default font and two plain white Unity
buttons (Play, Quit), then a second page of level buttons. Nilly wants it to **feel like a cozy ant colony, not
a menu**. It is the first thing players see in the Beta, and it is the base for the next three projects, which
all live in the Queen's Chamber.

## The four projects, in the order Nilly agreed

1. **The nest home screen** (this document).
2. **Brood loadout**: a revamp of power-ups. A list of brood, and the player picks a few to take into each run.
3. **Kingdom pick**: choose your kingdom in the Queen's Chamber.
4. **Upgrades**: managed in the Queen's Chamber, carried between runs.

Projects 2 to 4 each get their own brainstorm. They all need saving and a between-run currency is needed for 4.
None of that is in this project.

## What the player sees (Nilly's picks)

- **The nest, cut open (her pick A).** A side view of the colony like an ant farm: grass and the hill on top,
  warm soil below, tunnels joining lantern-lit rooms. Ants walk the tunnels. "Hold the Hill" sits on the grass.
- **Each room opens into a close-up room (her pick: "A, but clicking a room expands into a view like B").**
  Clicking a room glides the camera down the tunnel into it, and the room fills the screen as a snug, detailed
  room where the things in it are the choices.
- **The rooms:**
  - **Map Room = Play.** A big wall map with each hill as a pin. Picking a pin shows its name and a
    "Defend <hill>" button that starts the level.
  - **Workshop = Settings.** Objects on a workbench (for example a music box for sound, an easel for the
    screen). Each opens the kit's Settings screen on the matching tab.
  - **Queen's Chamber.** The Queen resting, with three stations for the later projects: kingdom, upgrades,
    brood. In this project they are visible but marked "coming soon".
  - **Surface = Quit.** The tunnel up to the grass. Asks "Leave the colony?" before quitting.

## Goals

- The home screen reads as a living place: ants moving, lanterns flickering, the Queen breathing.
- Every choice is a place or an object in the colony. There is no list of buttons.
- Mouse, keyboard, gamepad and touch all work, as in the kit.
- Pixel art stays crisp at every window size, including during the camera glide.
- The game UI kit's core is finished in the kit and brought into Hold the Hill whole, so projects 2 to 4 and the
  later HUD and menu work build on it.

## Non-goals

- No brood, kingdom or upgrade systems; their stations only say "coming soon".
- No save of game progress, no stars or locked hills on the map (they need saving; they come with a later
  project). Settings are saved, because the kit already does that.
- No change to the in-run HUD or the pause menu, except that "Home" from a level lands back in the nest.
- No audio work (audio is its own track).
- No kit demo Title screen and no kit Gallery (the nest replaces the Title).

## Anti-goals (a failure even if it works)

- It feels like a menu with a brown background.
- It is busy or noisy. Cozy means calm: slow ants, soft light, nothing flashing.
- Pixel art blurs or shimmers, during the glide or at odd window sizes.
- Back does something surprising: it skips a level of the stack, or quits without asking.
- It breaks the team's level flow (`SceneLoader`, `LevelCatalogue`, `LevelButton`).

## How it gets built: approaches considered

| Approach | Trade-off | Picked? |
|---|---|---|
| 1. A living nest scene: the nest is a 2D world with sprites and a real camera glide; only pop-up panels are UI | Feels alive and crisp; more art; keyboard needs a little work | The nest itself is built this way (it is part of 3) |
| 2. All flat UI: the nest is one picture on the canvas, the zoom scales it | Quickest, but pixel art blurs mid-zoom and it feels like a menu | No |
| 3. Option 1 plus a full port of the game UI kit (screen stack, Settings, saved preferences, input detection) | Lays the base for projects 2 to 4; a bigger lift first | **Nilly picked 3** |

The kit is only at milestone 2 step 5 of 17, so the missing core pieces had to be built somewhere:

| Where | Trade-off | Picked? |
|---|---|---|
| Finish the core in the kit repo first, then copy the package into Hold the Hill | Kit stays one clean reusable thing; the nest waits for it | **Nilly picked this** |
| Port the kit now and build the missing pieces inside Hold the Hill | Nest sooner; the two copies drift apart | No |

## Part 1: finish the kit's core (in `B:\Projects\GameDev\Games\game-ui-kit`)

Follow `docs\MILESTONE-2-PLAN.md` and `docs\milestone-2\LEDGER.md` ("Where to pick up"), with the same checks per
step, the same rules (local repo, no remote, Unity only through `tools\unity.sh`), and the kit's ledger.

- **Do:** step 6 (`UiSkin` assets), step 9 (`UiTween`, motion from the skin), step 10 (`ScreenStack`), step 11
  (`UiScreenHost`), step 12 (`UiPopup`), step 13 (toasts), step 14 (her two stepper changes).
- **Also do, reduced:** a built Windows player run at the end, counting focus moves, because the player found
  faults every Editor test missed in milestone 1.
- **Defer (my call, not hers):** step 7 (skin swap at run time) and step 8 (the dark-text gamma try). The nest
  uses only the Hold the Hill skin. They stay on the kit's list.
- **Skip for now:** steps 15 and 16 (demo Title, Gallery) and the Android build in 17. They stay in the kit's plan.
- Add the small "hide these Settings rows" option (see Part 2).
- Write in the kit's ledger which steps were done for this and which were deferred.
- **If a kit step stalls (my call).** A kit gate that needs a ruling stops that step and goes to Nilly; it never
  gets decided silently. Meanwhile the nest art (stills of the nest and each room) can be made alongside Part 1,
  because it does not depend on the kit. The nest scene and its wiring wait for Part 1.

## Part 2: bring the kit into Hold the Hill

- **Branch:** `nilly/nest-home`, cut from `origin/Indev`, in a worktree at `B:\Scratch\Sandbox\hth-nest-home`
  (copy `Library` in from an existing worktree to save the import). Local only: no push, no PR, no Notion or
  Drive changes until Nilly says so.
- Copy `com.nilly.gameuikit` into `unity\Packages\` as an embedded package. The kit has no remote, so a copy is
  the only way the team can get it. Note the kit commit it came from in the package folder and the devlog.
- **Nilly's picks (2026-11-20):** the branch is cut from Indev (not `nilly/dev`), so the Settings sliders wrap
  Jason's audio system. Adding the kit package and small Project Settings changes (resizable window, the kit's
  input actions) are allowed for this project, an exception to the standing "no packages, no settings" rule.
  List every settings change in the hand-over.
- Both projects are on Unity 6000.6.0f1 with the Input System, so no version work is expected.
- The kit's Settings screen runs on the Home scene. Its audio sliders must drive Hold the Hill's audio (Jason's
  system, merged in PR 66) through a small adapter on the Hold the Hill side, not by changing the kit.
  `AudioManager` already has `SetMasterVolume`, `SetSfxVolume` and `SetMusicVolume` for 0 to 1 values.
- **Which Settings rows show (my call).** Only rows Hold the Hill honours: the three volumes, fullscreen, VSync,
  UI size and Reduced motion, plus controls if the kit's Controls tab works unchanged. Rows the game does not
  support yet (auto-start waves, damage numbers, pause on lost focus) are hidden, not shown dead. Hiding needs a
  small general option in the kit ("this host hides these rows"), added in Part 1 with a test, so the package is
  not edited by hand in Hold the Hill.
- **Saved settings apply at start-up (my call).** The saved settings are loaded and applied from the Bootstrap
  scene, so they hold even when a level is started directly. This touches only Bootstrap wiring, not in-run code.

## Part 3: the nest (in Hold the Hill)

**Scene.** `Home.unity` is rebuilt by a builder (the project's pattern: `AlphaHomeAndLevelsBuilder` or a new
`NestHomeBuilder` that replaces its home half). It holds the nest world, a pixel-perfect camera on the kit's
640x360 grid, and the kit canvas. `HomeScreen.cs` and its two pages are replaced. `SceneLoader`, `LevelCatalogue`
and `LevelButton` behaviour are kept: the Map Room lists `LevelCatalogue.All`, and its Defend button calls
`SceneLoader.Current.LoadLevel(id)` as `LevelButton` does now.

**Screens on the kit's stack.** The nest is the bottom screen. Entering a room pushes that room's screen.
Pop-ups (hill info, Settings, "Leave the colony?", "coming soon" toast) go on top. One Back press closes exactly
one thing. Back on the nest itself opens "Leave the colony?" with focus on Stay (the kit's "Back on Title asks to
quit" rule, which Nilly already chose).

**Camera glide.** Entering a room moves and zooms the camera from the nest view to the room's framing in about
half a second, eased, on unscaled time. Leaving reverses it. Zoom steps that are not whole-number pixel scales are
the main risk to crispness; the builder chooses the technique (for example a cross-fade between the two crisp
views, or a render-texture glide at a whole-number scale) and must show a frame-by-frame capture that stays
crisp. With Reduced motion on, the glide becomes a short cross-fade.

**Input.**
- Mouse or touch: hovering a room makes it glow and shows its name; clicking enters it. Right-click is Back.
- Keyboard or gamepad: arrows or the d-pad move the highlight between rooms on the nest and between objects inside
  a room; Enter, Space or South picks; Esc or East is Back. The kit's last-used-device rules apply (one highlight
  at most).

**Coming back from a level.** "Home" from the pause menu or the end screen lands in the Map Room with the hill just
played selected, so playing again is one click (my call). Back from there goes to the nest.

**Room close-ups are their own paintings.** Nilly asked for each room to expand "into a view like B", and B is a
separate, detailed room. So each room close-up is its own full-screen piece of art, drawn at the 640x360 grid. The
nest view is drawn at its own (lower) detail. The glide bridges the two: the camera moves toward the room on the
nest, then hands over to the room painting (for example by cross-fade). The nest art is never magnified to fill
the screen.

**Life in the nest (calm).** 6 to 10 ants on paths along the tunnels, some carrying food; lanterns flicker
slowly; the Queen breathes. Everything runs on unscaled time and stops with Reduced motion except a still frame.

**Art.** Pixel art on the 640x360 grid in warm earth colours, with the UI in the kit's Hold the Hill skin (cream
`#FFF1D6`, gold `#ECC477`, HoldTheHillPixel font). Made by script or Aseprite as with the project's other art. The
mock-ups are mood only. Nilly looks at a still of the nest and of each room before the art is wired in.

**Checks.**
- EditMode tests for the plain rules (which room is next for each direction, what Back does at each depth).
- PlayMode tests on the stack: enter each room, Back out, quit popup, Defend starts the level, Home lands in the
  Map Room.
- Windowed screenshots at several sizes, looked at.
- A built Windows player run with mouse, keyboard and gamepad paths, counting focus moves.
- The project's EditMode and PlayMode suites show no new failures against the Indev base.

## Left to the builder

- Exact room shapes, sizes, positions and the art itself (inside the constraints above).
- How the glide stays crisp, shown by capture.
- Whether the home half of `AlphaHomeAndLevelsBuilder` is rewritten or replaced by a new builder.
- How the kit's Settings audio sliders are adapted to Jason's audio system.
- Which Settings tab each Workshop object opens.
- How "Home" hands the last-played hill to the nest (`SceneLoader.GoHome()` takes no level id today).
- Making sure only one EventSystem is live when Home and the persistent UI scene are both open.

## Calls I made (for Nilly to check)

- Defer kit steps 7 and 8, skip 15 and 16 and the Android build.
- Map Room shows hills only, with no stars or locks until progress is saved.
- Home from a level lands in the Map Room with that hill selected.
- The three Queen's Chamber stations show a "coming soon" toast for now.
- Room close-ups are separate paintings; the nest art is never magnified.
- Settings shows only the rows the game honours (others hidden through a small kit option); saved settings apply
  from Bootstrap.
- Nest art may start alongside the kit work; a kit gate that needs a ruling stops and asks.
