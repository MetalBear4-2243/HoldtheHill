# World map: design

What this is: the design for Hold the Hill's hex world map, the screen where the player picks a starting area and then spreads across the map battle by battle. Written 2026-11-20 from a brainstorm with Nilly. It is the first piece of the Risk-style campaign she described on 2026-11-16.

## 1. Intent

Today the game goes Home -> level list (Tutorial Hill, Meadow) -> one battle. Nothing carries over between battles.

Nilly wants a campaign. The player opens a hex world map, picks a starting area, and spreads out from it by winning battles on neighbouring hexes. The long-term goal is the Moon corner, where the Moon Ants come from. **The starting area sets which enemies and bosses the player meets first.** That gives the pick weight and makes each start play differently.

The map is the base the rest of the campaign builds on: kingdom choice, secondary hills, freeing kingdoms, the Moon cycle. So the first version has to keep those later pieces possible, but doesn't build them.

## 2. Decisions Nilly made

| Decision | Her pick |
|---|---|
| What the start means | **The first square of a map the player spreads across.** Not a one-time picker |
| Grid | **Hex** |
| Fixed or random map | Torn between them. Agreed path: **Catan-style**: fixed board shape, fixed set of tiles, shuffled under placement rules. The first version uses one hand-made layout; the shuffle comes later and writes the same data |
| Moon | **Fixed in a corner** of the board every game |
| How a start sets enemies | **B: regions.** The board is split into regions. Each region has its own enemy family and boss hex. A start sits in one region, so it decides the early enemies and the first boss. A later shuffle mixes hexes *inside* a region, not across the board |
| Screen layout | **A: big board + side panel.** The board fills the screen. Hovering or clicking a start flag lights up its region and dims the rest. A side panel shows the region's name, enemies, boss and distance to the Moon, plus a "Start here" button. Mockup: `B:\Scratch\Inbox\hth-world-map\.superpowers\brainstorm\6230-1795166275\content\map-layout.html` |
| Build approach | **3: one GameObject per hex, built from map data** (see section 5) |
| Repeat battles | **Harder with distance.** One wave list per region, plus a difficulty step for each hex further from the player's start: more enemies and more health |
| Boss hex | **Opens the next regions.** A region's borders stay closed until its boss is beaten; then the neighbouring regions' hexes become attackable |
| End of v1 | **Moon teaser.** When nothing reachable is left, a "campaign complete for now" panel: the Moon glows, "The Moon Ants stir...". Then start over or keep viewing the map. The Moon hex stays locked |

## 3. Goals, non-goals, anti-goals

**Goals (first version)**
- A World Map screen in Unity with layout A, reached from the Home screen.
- One hand-made board: hexes split into **3 starting regions + the Moon corner**, each region with a start hex and a boss hex.
- Pick a start: that hex becomes owned, and the campaign begins.
- Click an unowned hex that touches owned land: the side panel shows its region, enemies and whether it's a boss hex, with an "Attack" button. That loads a battle. Winning claims the hex; losing changes nothing.
- The map remembers what's owned between sessions (one campaign slot), with a way to start over.
- Each region's enemy family and boss drive the waves of battles in it.

**Non-goals (later work, keep possible)**
- The Catan shuffle (the data shape must allow it; see 5.1).
- Choosing a kingdom before the map, and kingdom art on owned hexes.
- Moon Ants, the Moon cycle, freeing kingdoms, secondary-hill defence, hexes being retaken.
- Attacking the Moon hex: it is shown and locked in the first version.
- New level layouts per hex type and new boss enemies (see 6: content reuse).
- Final art. The first version uses flat coloured hexes like the mockup.

**Anti-goals (a failure even if it works)**
- The starting pick doesn't matter: all regions play the same.
- Map data hard-coded in scripts so a shuffle or a second map means rewriting code. New maps and regions must be data assets, following the project's base-prefab + variant + data-asset rule.
- Breaking the existing Home -> level select -> Tutorial Hill / Meadow path. That path stays and keeps working.

## 4. Constraints

- Unity 6.6, 2D URP, uGUI for screens (the Home screen and HUD are uGUI). Unity rules in `GameDev\Docs\UNITY_RULES.md`.
- Scenes load through `SceneLoader` (additive). A level is a scene pair `<id>_Terrain` + `<id>_Gameplay` (`LevelScenes.cs`); the level list is `LevelCatalogue.cs`.
- A battle's waves come from a `MapWaveDataSO` on the `EnemySpawner` in the Gameplay scene (the Meadow scene sets it through `activeMapConfigOverride`; the spawner reads it in `Start`, before `LevelRun`). **The win moment is the per-run `LevelRun.Finished(RunOutcome)`.** The static `LevelRun.Ended` fires in `OnDisable` when the scene unloads and carries no outcome, so it must not be used to claim a hex.
- `SceneLoader` only knows Home and level scene pairs (`GoHome`, `SwitchRoutine(null)` = Home). The World Map needs a new loader entry point in Bootstrap code.
- Existing content: 2 levels; 6 normal enemies (Basic, Wasp, Silverfish, Scarab, Rhino Beetle, Rolly Polly) plus Mantis Spawn, which the Queen Mantis summons; 2 bosses, Queen Mantis and Centipede. Bosses are not separate battles: `AlphaBossesBuilder` appends each to the end of a level's last wave (Centipede ends Tutorial Hill, Queen Mantis ends Meadow, and `L01_Meadow_Waves` contains her). Only enough content to make about two regions truly different (see 6).
- `EnemySpawner.cs` is Jason's file. Under the temporary teammate rule the edit is allowed but must be flagged in the PR.
- Adding the `WorldMap` scene means editing `ProjectSettings/EditorBuildSettings.asset`, which is committed only with Nilly's yes.
- Team repo. Build on teammates' Indev code rather than replacing it. Work on its own branch after the 11-20 Beta; no push or PR without Nilly's yes.
- 64 px battlefield art scale for later hex art (kingdom homes: castle 4x4, outpost 3x3, hill 2x2 cells).

## 5. The build (approach 3)

### 5.1 Data

- **`RegionData` (ScriptableObject):** id, display name, colour, enemy family list for the panel text, the boss name, the wave list for normal battles (`MapWaveDataSO`), the wave list for its boss battle, and the level scene id battles here use.
- **`MapLayout` (ScriptableObject):** board size, plus a list of hex entries. Each entry has an axial coordinate (q, r), its `RegionData` (or Moon), and a kind (Normal, Start, Boss, Moon).
  - The hand-made first map is one `MapLayout` asset.
  - The later shuffle is code that *produces* a `MapLayout`-shaped result from a tile pool and rules (Moon corner fixed, starts on the edge, no boss next to a start, shuffle inside a region only). Nothing in the screen depends on where the data came from.
- **`CampaignState` (plain C#, saved as JSON in `Application.persistentDataPath`):** the chosen start, the set of owned coordinates, the beaten region bosses, the layout id (later also the shuffle seed). One slot.

### 5.2 Screen

- New scene `WorldMap`, loaded additively through `SceneLoader` like Home.
- `HexMapView` reads the `MapLayout` and spawns one hex prefab per entry at its world position. Pointy-top axial hex math lives in a small plain-C# `HexGrid` (coordinate <-> world, neighbours, distance), tested in EditMode.
- **Hex prefab:** `Hex_Base` with a `HexTile` component. It handles fill colour, dimming, the owned outline, hover highlight, and start / boss / Moon markers, plus a 2D polygon collider for clicks. Variants come later for art.
- **Side panel** (uGUI): region name, enemies, boss, distance to the Moon, and one action button. The button reads "Start here" before a start is chosen, then "Attack" for a reachable hex; it's disabled and labelled "Locked" for the Moon or unreachable hexes.
- **States:**
  - *Choosing a start:* only start hexes can be picked. Hover lights up that region and dims the others.
  - *Campaign:* owned hexes outlined gold. A hex can be attacked if it touches owned land **and** it is in the start region or a region whose border is open. A region's border opens when the boss of a region next to it that the player owns is beaten. The panel shows "Border closed: beat the <boss>" on closed hexes.
  - *Complete:* no attackable hex is left. Show the Moon teaser panel (start over / keep viewing).
- **Difficulty step:** the battle's wave list is scaled by the hex's distance from the start hex (`HexGrid` distance). The builder picks the curve (for example +10% enemy health and one extra enemy per wave per step), set as numbers on `RegionData` or one shared settings asset so it can be tuned without code.

### 5.3 Battle hand-off

- "Attack" stores the target hex in a small static or service the battle can read, then loads the region's level scene pair.
- Before the first wave, the Gameplay scene's spawner takes the region's wave list (the boss list on a boss hex) instead of its built-in one. When the battle isn't launched from the map, the spawner keeps its built-in list, so the old level select is unchanged.
- On `LevelRun.Finished(Won)`, the hex is claimed and saved right away, so quitting from the result panel can't lose the win. Either way, the result panel offers "Back to map" (through the new `SceneLoader` entry point) instead of, or beside, the existing buttons.

### 5.4 Entry

- Home gets a "Campaign" button that opens the World Map. Existing level buttons stay.

## 6. Content reuse in the first version (builder's call within these lines)

There aren't enough levels or bosses yet for three distinct regions, so the first version reuses:
- **Level layout:** all regions use the Meadow scene pair (Tutorial Hill stays a tutorial). New layouts per region are later art and level work.
- **Enemies:** split the 6 normal enemies into 3 families with a little overlap, so each region feels different. Mantis Spawn belongs to the Queen Mantis region. Normal wave lists are built from the current Meadow waves **with the Queen Mantis removed**.
- **Bosses:** a boss battle is that region's normal waves with the boss added to the end of the last wave, the way `AlphaBossesBuilder` does it today. Queen Mantis is one region's boss and the Centipede another's. The third region's boss is a stand-in (a strengthened existing enemy) until a new boss exists.

## 7. Approaches considered

1. **Hexes as UI images on a Canvas.** Lives with the panel, but clicks are rectangles near hex edges, pixel art scales poorly, and per-hex effects are awkward. Dropped.
2. **Unity hex Tilemap.** Built-in hex math and paint-in-editor, but per-hex state (owner outline, dimming, boss marker, claim animation) needs extra overlay layers, and the shuffle would rewrite tiles. Dropped.
3. **One GameObject per hex built from map data (picked).** Fits the base-prefab + variant + data-asset pattern; each hex is a game piece with its own state and room for the kingdom-homes animations; the hand-made map and the later shuffle share one data shape. Cost: about 30 lines of hex math to write and test, and no paint view until an editor tool is added.

## 8. Left to the builder

- Board size and the exact region split of the hand-made map (the mockup's 8x6 is an example). Keep the Moon in a corner and each start at least ~5 hexes from it.
- Which 6 enemies go in which family, and the stand-in third boss.
- How the hex target is handed to the battle (static, ScriptableObject, or a service on Bootstrap), within the project's rules.
- Save-file format details and an "abandon campaign" confirm.
- How a difficulty step scales a wave list (copy and scale at runtime, or a multiplier the spawner reads), as long as the numbers are tunable without code.
- Whether Mantis Spawn waves stay in the Queen Mantis region's normal battles or only in its boss battle.

**My calls, for Nilly to check:**
- Region assets hold the enemies shown in the panel as text; the waves are the real source.
- A loss changes nothing and costs nothing.
- One campaign save slot.
- The doc lives in `B:\Scratch\Inbox\hth-world-map\` until a branch exists after Beta, then moves to the repo's `docs/superpowers/specs/`.
- Tests: `HexGrid` math, neighbour and reachability rules, `CampaignState` save/load round-trip, and the spawner override (map launch uses region waves; normal launch unchanged).
