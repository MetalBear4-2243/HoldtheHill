# Hold the Hill: nest home screen — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the Home scene's two-page button menu with a cozy, cut-open ant nest. Rooms zoom into close-up paintings (Map Room = Play, Workshop = Settings, Queen's Chamber = coming soon, Surface = Quit), running on the game UI kit.

**Architecture:** The kit package is copied into `unity/Packages/`. Saved settings load in Bootstrap. `Home.unity` holds the nest as a pixel-art world: sprites, ants, a camera that glides. Each room close-up is a kit screen on the kit's stack. The screen shows a full-window painting with its objects as kit buttons, so focus, brackets, Back and input devices come from the kit. Plain C# holds the nest's own rules.

**Tech Stack:** Unity 6000.6.0f1, URP 17.6 2D Renderer, uGUI 2.6.0, Input System 1.20.0, TextMeshPro, NUnit, Python/Aseprite for art.

**Spec:** `B:\Scratch\Inbox\hth-home-screen\2026-11-20-nest-home-screen-design.md`. Depends on `B:\Projects\GameDev\Games\game-ui-kit\docs\superpowers\plans\2026-11-20-kit-core-for-nest.md`: Task 1 here may run any time, Tasks 2 to 9 start after that plan's Task 10.

## Global Constraints

- Branch `nilly/nest-home` from `origin/Indev`, worktree `B:\Scratch\Sandbox\hth-nest-home`, local only: no push, PR, Notion or Drive changes.
- Allowed for this project (Nilly, 2026-11-20): the embedded kit package and small ProjectSettings changes. List every ProjectSettings change in `HANDOVER.md`.
- Unity runs only through `B:/Projects/GameDev/Tools/unity-session-lock.sh B:/Scratch/Sandbox/hth-nest-home/unity run nest-home "<what>" -- ...`; screenshots need a windowed run.
- Revert `ProjectSettings` and the two URP assets in `Assets/Settings` after batch runs and builds, except the listed intended changes.
- Follow `GameDev\Docs\UNITY_RULES.md` (no `?.` on Unity objects, unscaled time for UI, no per-frame allocation, builders idempotent).
- Teammates' files may be edited (rule lifted 2026-11-19), but each one is named in the devlog row and hand-over.
- UI look: kit Hold the Hill skin (cream `#FFF1D6`, gold `#ECC477`, HoldTheHillPixel font), 640x360 grid, whole-number scale.
- Copy: "Hold the Hill" (title), "Map Room", "Workshop", "Queen's Chamber", "Surface", "Defend {hill title}", "Leave the colony?", "Stay", "Leave", "Coming soon". Put them in `UiStrings`.
- Cozy means calm: no flashing, slow ants, everything on unscaled time, Reduced motion stills it.

## Review Focus

- Clicking a nest room while a room screen or popup is open must do nothing. `OnMouse*` fires through UI on 6000.4+, so hotspots use EventSystem pointer events with a `Physics2DRaycaster` (Task 7 test).
- Clicking twice or pressing Back during the glide must not open two rooms or leave the camera between views (Task 7 test).
- Window sizes 1280x720, 1024x768 (4:3), 2560x1080 (21:9) and 800x450: whole-number scale, letterboxed, no blur (Task 9 captures).
- Pressing Play directly in a level scene, then Home: there is no last level, so the game lands on the nest overview with no error (Task 3 test).
- A missing or corrupt settings file: defaults are used and the game still starts (Task 2 test).

---

### Task 1: Nest art stills (may run alongside the kit plan)

**Files:**
- Create: `unity/Assets/_Game/Features/Home/Art/Source~/build_nest_art.py` (plus `.aseprite` sources beside it)
- Create: `unity/Assets/_Game/Features/Home/Art/` PNGs: `Nest_View.png` (640x360), `Room_MapRoom.png`, `Room_Workshop.png`, `Room_QueensChamber.png`, `Room_Surface.png` (each 640x360), `Ant_Walk.png` (4 frames), `Ant_Carry.png` (4 frames), `Lantern_Flicker.png` (4 frames), `Queen_Breathe.png` (4 frames), `Room_Glow_*.png` (one hover-glow outline per nest room)
- Create: `unity/Assets/_Game/Features/Home/Art/SOURCES.md` (tool, date, script for each file: UNITY_RULES 30)

Until the branch exists, build in `B:\Projects\GameDev\Source\2D\hold-the-hill-nest\` and copy the files in during Task 2.

- [ ] **Step 1:** Write `build_nest_art.py`. It draws the five 640x360 pieces in warm earth colours and the ant, lantern and Queen sheets. "Hold the Hill" is lettered on the grass above the nest in the HoldTheHillPixel font, as part of `Nest_View`. Room objects sit where the room screens will put buttons: Map Room wall map with room for at least 4 pins, a Workshop bench with 3 objects, the Queen's Chamber with 3 stations, the Surface tunnel exit. Write each object's pixel rectangle to `rooms.json` beside the PNGs. Task 6 reads it.
- [ ] **Step 2:** Run it. Check every PNG with `python -I` for size and that only palette colours are used.
- [ ] **Step 3:** Make `stills.html` (the nest and the four rooms at 2x, nearest-neighbour) in `B:\Scratch\Inbox\hth-home-screen\` and send it to Nilly. **Gate: Nilly approves the stills before Task 6 wires them.** Redraw on her notes.
- [ ] **Step 4:** Commit in the source folder's notes (no git there). Files go into the repo in Task 2.

### Task 2: Branch, kit package, settings at boot

**Files:**
- Create: `unity/Packages/com.nilly.gameuikit/` (copied whole from the kit commit named in its ledger) + `KIT_SOURCE.txt` (kit commit hash and date)
- Create: `unity/Assets/_Game/Core/Settings/SettingsAudio.cs` (plain C#)
- Create: `unity/Assets/_Game/Core/Settings/GameSettingsBridge.cs` (MonoBehaviour on Bootstrap)
- Modify: `unity/Assets/_Game/HoldTheHill.Runtime.asmdef` (reference the kit's Shared and UGui assemblies)
- Modify: `unity/ProjectSettings/ProjectSettings.asset` (`resizableWindow: 1`)
- Modify: an Editor builder that wires Bootstrap (`AlphaHomeAndLevelsBuilder.WireBootstrap` or a new `NestHomeBuilder.WireBootstrap`): adds `SettingsHost` + `GameSettingsBridge` to Bootstrap
- Copy in: Task 1 art + `SOURCES.md`; this plan and the spec to `docs/superpowers/plans/` and `docs/superpowers/specs/`
- Test: `unity/Assets/_Game/Tests/EditMode/SettingsAudioTests.cs`, `unity/Assets/_Game/Tests/PlayMode/SettingsBootTests.cs`

**Interfaces:**
- Consumes: kit `SettingsHost.Open(string path)`, `SettingsHost.Model`, `SettingsModel.Changed`, `SettingsApplier.Apply(SettingsModel)`; `AudioManager.SetMasterVolume/SetMusicVolume/SetSfxVolume(float linear01)`.
- Produces:
  - `public readonly struct AudioLevels { public float Master, Music, Sfx; }` and `public static AudioLevels SettingsAudio.From(float master, float music, float sfx, bool muted)`: muted gives Master 0, values clamped to 0..1.
  - `GameSettingsBridge` with serialized `SettingsHost _host` and `AudioManager _audio`. In `Start` it opens `Path.Combine(Application.persistentDataPath, "settings.json")`, then applies on start and on every `Changed`.
  - The `SettingsRows` Hold the Hill hides: `AutoStartWaves | DamageNumbers | PauseOnFocusLoss`. Expose it as `public const SettingsRows GameSettingsBridge.HiddenRows` for Task 9.

- [ ] **Step 1:** `git worktree add B:/Scratch/Sandbox/hth-nest-home -b nilly/nest-home origin/Indev`. Copy `unity/Library` from `B:\Scratch\Sandbox\hth-beta-playtest\unity\Library`. Run the EditMode and PlayMode suites once and save their counts to `hth-nest-home-out\baseline.txt`.
- [ ] **Step 2:** Copy the package, write `KIT_SOURCE.txt`, set `resizableWindow`, add the asmdef references. Compile through the lock. Expected: compiles, the kit's own EditMode tests pass in this project.
- [ ] **Step 3: Write the failing tests.** `SettingsAudioTests`: `From(0.5f,0.8f,0.6f,false)` → (0.5, 0.8, 0.6); `From(0.5f,0.8f,0.6f,true)` → Master 0, Music 0.8, Sfx 0.6; `From(1.4f,-0.2f,0.6f,false)` → (1, 0, 0.6). `SettingsBootTests`: `CorruptSettingsFile_StartsWithDefaults` writes `{not json` to the settings path, loads Bootstrap, asserts `_host.Model.MasterVolume == 1f` and that no exception was logged; `SavedVolume_AppliesInLevelStartedDirectly` saves master 0.3, loads `L01_Meadow_Gameplay` straight away and asserts the mixer's `MasterVolume` matches 0.3 converted the way `AudioManager.SetVolume` converts it.
- [ ] **Step 4:** Run them. Expected: FAIL.
- [ ] **Step 5:** Implement `SettingsAudio`, `GameSettingsBridge` and the Bootstrap wiring.
- [ ] **Step 6:** Run the new tests and both suites. Expected: new PASS; no failures beyond `baseline.txt`.
- [ ] **Step 7: Commit** `Nest home: kit package, settings saved and applied from Bootstrap`.

### Task 3: Remember the last level played

**Files:**
- Modify: `unity/Assets/_Game/Core/Bootstrap/SceneLoader.cs`
- Test: `unity/Assets/_Game/Tests/PlayMode/SceneLoaderLastLevelTests.cs`

**Interfaces:**
- Produces: `public string SceneLoader.LastLevelId { get; private set; }`, set in `LoadLevel` to the id it loads, never cleared by `GoHome`. It is null when no level was loaded through `LoadLevel`.

- [ ] **Step 1: Write the failing tests:** `LoadLevelThenHome_KeepsLastLevel` (LoadLevel `L01_Meadow`, wait for not `Busy`, GoHome, wait → `LastLevelId == "L01_Meadow"`); `DirectPlayInLevel_HasNoLastLevel` (open `L00_TutorialHill_Gameplay` the way pressing Play there does, GoHome → `LastLevelId == null`, no error logged).
- [ ] **Step 2:** Run. Expected: FAIL (no member).
- [ ] **Step 3:** Add the property.
- [ ] **Step 4:** Run. Expected: PASS.
- [ ] **Step 5: Commit** `SceneLoader remembers the last level played`.

### Task 4: Nest rules (plain C#)

**Files:**
- Create: `unity/Assets/_Game/Features/Home/Scripts/NestRoom.cs`, `NestNavigation.cs`
- Test: `unity/Assets/_Game/Tests/EditMode/NestNavigationTests.cs`

**Interfaces:**
- Produces:
  - `public enum NestRoom { Surface, MapRoom, Workshop, QueensChamber }`
  - `public static NestRoom NestNavigation.Move(NestRoom from, Vector2Int direction)`: the layout is Surface at the top, Map Room on the left, Workshop on the right, Queen's Chamber at the bottom. A move with no room that way returns `from`.

- [ ] **Step 1: Write the failing test** as a table: from MapRoom → right Workshop, up Surface, down QueensChamber, left MapRoom. From Workshop → left MapRoom, up Surface, down QueensChamber, right Workshop. From Surface → down QueensChamber, left MapRoom, right Workshop, up Surface. From QueensChamber → up Surface, left MapRoom, right Workshop, down QueensChamber.
- [ ] **Step 2:** Run `-testFilter NestNavigationTests`. Expected: FAIL.
- [ ] **Step 3:** Implement it with a `switch`; no allocation.
- [ ] **Step 4:** Run. Expected: PASS.
- [ ] **Step 5: Commit** `Nest rules: room layout and moves`.

### Task 5: Nest scene builder

**Files:**
- Create: `unity/Assets/_Game/Editor/NestHomeBuilder.cs` (menu `Tools/Hold the Hill/Build Nest Home`)
- Modify: `unity/Assets/_Game/Editor/AlphaHomeAndLevelsBuilder.cs` (its `BuildHome` calls `NestHomeBuilder.Build()`; `EnsureHomeScreen` is deleted)
- Delete: `unity/Assets/_Game/Features/UI/Scripts/Home/HomeScreen.cs` (+ `.meta`)
- Modify: `unity/Assets/_Game/Scenes/Home.unity` (generated)

**What the builder makes (and only what is missing):**
- A Home camera with URP's `PixelPerfectCamera` (reference 640x360, assets PPU = the art's PPU, crop frame letterbox).
- `Nest World`: the `Nest_View` sprite, four `NestRoomHotspot` children (one per `NestRoom`, `PolygonCollider2D` from the room shape, glow sprite off), ant path objects, lanterns and the Queen. Sorting layers are used, not z.
- A `Physics2DRaycaster` on the camera, so hotspots get EventSystem pointer events and UI blocks them. Home adds no EventSystem; the UI scene's one is used.
- The kit root: a canvas with `UiPixelCanvasScaler`, a `UiScreenHost` and the kit's Settings, Popup and Toast prefabs, plus the four room screens from Task 6.

- [ ] **Step 1:** Write the builder. Run it twice through the lock. Expected: second `git status` clean.
- [ ] **Step 2:** Windowed Play from Bootstrap. Screenshot at 1920x1080. Expected: the nest drawn crisp, no default buttons, no errors. Look at it and compare it with the approved still.
- [ ] **Step 3:** Run both suites. Expected: no failures beyond the baseline. Fix any test that referenced `HomeScreen`, and say so.
- [ ] **Step 4: Commit** `Nest home: scene builder, old home pages removed`.

### Task 6: Room screens

**Files:**
- Create: `unity/Assets/_Game/Features/Home/Scripts/NestRoomScreen.cs` (holds the painting `Image`, the room's `UiButton`s and a `UiScreen`)
- Create: `unity/Assets/_Game/Features/Home/Scripts/MapRoom.cs`, `Workshop.cs`, `QueensChamber.cs`
- Modify: `NestHomeBuilder.cs` (builds the four room screens from `rooms.json` rectangles)
- Test: `unity/Assets/_Game/Tests/PlayMode/NestRoomTests.cs`

**Interfaces:**
- Consumes: kit `UiScreenHost`, `UiPopup` and `Toast` (APIs from the kit ledger), `SettingsScreen.HiddenRows`, `SettingsScreen.Open(int tabIndex)`; `LevelCatalogue.All`; `SceneLoader.Current.LoadLevel`, `.LastLevelId`; `GameSettingsBridge.HiddenRows`.
- Produces:
  - `MapRoom.Select(string levelId)`: focuses that pin and shows the hill panel: title, then a "Defend {title}" button. `Defend` calls `SceneLoader.Current.LoadLevel(levelId)`. One pin per `LevelCatalogue.All` entry, in order, placed in the map's pin slots from `rooms.json`.
  - `Workshop`: the music box opens Settings at tab 0 (Audio), the easel at tab 1 (Display), the lantern at tab 2 (Accessibility). Settings opens with `HiddenRows = GameSettingsBridge.HiddenRows`.
  - `QueensChamber`: three stations (Throne · Kingdom, Nursery · Brood, Table · Upgrades). Each calls `Toast("Coming soon")`.
  - Surface: opens the popup "Leave the colony?" with Stay (safe, focused) and Leave. Leave quits (`Application.Quit`, or stops Play Mode in the Editor).

- [ ] **Step 1: Write the failing tests:** `MapRoom_HasOnePinPerLevel`; `Defend_LoadsTheSelectedLevel` (select `L01_Meadow`, press Defend → `SceneLoader.Current.OpenLevelId == "L01_Meadow"` once not `Busy`); `Workshop_EaselOpensDisplayTab`; `Workshop_SettingsHasNoGameplayTab`; `QueenStation_ShowsComingSoonToast`; `Surface_AsksBeforeQuitting_FocusOnStay`; `LeaveColony_BackAnswersStay` (popup open, Back → popup closed, still in Home).
- [ ] **Step 2:** Run. Expected: FAIL.
- [ ] **Step 3:** Implement. Rebuild Home through the builder.
- [ ] **Step 4:** Run. Expected: PASS.
- [ ] **Step 5: Commit** `Nest home: Map Room, Workshop, Queen's Chamber, Surface`.

### Task 7: Nest input and the glide

**Files:**
- Create: `unity/Assets/_Game/Features/Home/Scripts/NestRoomHotspot.cs` (`IPointerEnterHandler`, `IPointerExitHandler`, `IPointerClickHandler`; shows glow and name)
- Create: `unity/Assets/_Game/Features/Home/Scripts/NestHome.cs` (the nest is the bottom screen: highlight, keyboard/gamepad moves through `NestNavigation.Move`, enter, Back on the nest → Surface popup)
- Create: `unity/Assets/_Game/Features/Home/Scripts/NestCamera.cs`
- Test: `unity/Assets/_Game/Tests/PlayMode/NestInputTests.cs`

**Interfaces:**
- Produces:
  - `NestCamera.GlideTo(NestRoom room, Action arrived)` and `NestCamera.GlideHome(Action arrived)`: 0.5 s ease-in-out on unscaled time toward the room's framing, then a 0.15 s cross-fade to the room painting. With Reduced motion on, only a 0.15 s cross-fade. `IsGliding` is true from the call until `arrived`.
  - `NestHome.Enter(NestRoom room)` is ignored while `IsGliding` or while any screen is above the nest.
  - On enable: if `SceneLoader.Current.LastLevelId != null`, enter the Map Room with no glide and `MapRoom.Select(lastLevelId)`. Otherwise show the nest with the Map Room highlighted.
  - Right-click is Back, as in the kit.

- [ ] **Step 1: Write the failing tests:** `ArrowRight_FromMapRoom_HighlightsWorkshop`; `South_EntersHighlightedRoom`; `DoubleClickDuringGlide_OpensOneRoom` (two clicks 0.1 s apart → stack depth 1 above the nest); `BackDuringGlide_EndsOnNest` (enter, Back at 0.2 s → after 1 s the camera is at the nest framing, nothing is open); `ClickOnRoomUnderPopup_DoesNothing` (Surface popup open, pointer click on the Workshop hotspot's screen position → the popup is still top, Workshop not open); `BackOnNest_OpensLeaveColony`; `HomeFromLevel_LandsInMapRoomWithHill` (LoadLevel `L01_Meadow`, GoHome → Map Room open, Meadow pin focused); `ReducedMotion_NoCameraMove` (camera position unchanged during entry).
- [ ] **Step 2:** Run. Expected: FAIL.
- [ ] **Step 3:** Implement. Keep the camera on whole pixels during the move (snap to the pixel grid each frame), so nothing shimmers.
- [ ] **Step 4:** Run. Expected: PASS.
- [ ] **Step 5:** Windowed capture: 12 frames across one glide at 1920x1080. Look at every frame for blur or shimmer and save them to `hth-nest-home-out\glide\`.
- [ ] **Step 6: Commit** `Nest home: room input and camera glide`.

### Task 8: Life in the nest

**Files:**
- Create: `unity/Assets/_Game/Features/Home/Scripts/NestAnt.cs` (follows a waypoint path, 12 px/s, flips facing, some carry food)
- Create: `unity/Assets/_Game/Features/Home/Scripts/NestAmbience.cs` (lantern flicker period 3 s, Queen breathe period 2.5 s, 8 ants)
- Modify: `NestHomeBuilder.cs` (paths along the tunnels in `rooms.json`)
- Test: `unity/Assets/_Game/Tests/PlayMode/NestAmbienceTests.cs`

- [ ] **Step 1: Write the failing tests:** `Ants_MoveWhileTimeScaleZero` (timeScale 0, 1 s → an ant has moved); `ReducedMotion_FreezesEverything` (positions and sprite frames unchanged over 1 s); `Ants_StayOnTunnels` (over 10 s every ant stays within 2 px of its path).
- [ ] **Step 2:** Run. Expected: FAIL.
- [ ] **Step 3:** Implement on unscaled time, with no per-frame allocation and positions snapped to whole pixels.
- [ ] **Step 4:** Run. Expected: PASS.
- [ ] **Step 5: Commit** `Nest home: ants, lanterns and the Queen`.

### Task 9: Checks, player run and hand-over

- [ ] **Step 1:** Windowed captures of the nest, each room, Settings, the popup and the toast at 1920x1080, 1280x720, 1024x768, 2560x1080 and 800x450, in `hth-nest-home-out\shots\`. Look at each one: whole-number scale, letterboxed, crisp, nothing cut off.
- [ ] **Step 2:** Both suites. Expected: every new test passes; failures equal `baseline.txt`.
- [ ] **Step 3:** Windows Development build to `B:\Projects\GameDev\Builds\hold-the-hill\windows\nest-home\`. In the player, walk with the mouse, then the keyboard, then the gamepad if one is connected: nest → each room → Back. Then Defend Meadow → pause → Home → lands in the Map Room. Count focus moves; `Player.log` has no errors. Revert the build's ProjectSettings and URP changes except `resizableWindow`.
- [ ] **Step 4:** `docs/AI_DEVLOG.md` row (about 300 characters; names the teammate files touched: `SceneLoader.cs`, `AlphaHomeAndLevelsBuilder.cs`, Bootstrap, Home scenes).
- [ ] **Step 5:** Write `hth-nest-home-out\HANDOVER.md`: what was built, how to play it, what was verified and what was only compiled, every ProjectSettings change, the kit commit, and what to look for when Nilly plays: is it cozy, are the rooms readable, does the glide feel right, does she find Settings.
- [ ] **Step 6: Commit** `Nest home: checks and hand-over`. Do not push.
