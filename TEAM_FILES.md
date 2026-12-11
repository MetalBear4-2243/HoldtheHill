# Teammate files changed on nilly/beta-build

Every file that exists on `origin/Indev` and differs on this branch, where a teammate wrote part of it. They need the owner's OK before a pull request (AGENTS.md section 4).

Owner = authors of the file on `origin/Indev` (`git log origin/Indev --format=%an -- <file>`), commit counts in brackets. nilly-ctrl is Nilly, Jason_Kimoto is Jason, 1103-Montgomery-Adam is Adam. Rebuild the list with `git diff --name-status origin/Indev...HEAD` (merge base df7935ae4).

Size of the branch at the five-kingdom cut plus the last fixes (2026-12-09): 360 commits ahead of Indev, 5,568 files added, 180 changed, one removed (`Assets/Resources.meta`, with its empty folder). It was about 10,180 added before the cut: the 14 kingdoms that left the Beta took 4,620 files with them, none of them a teammate's. Of the 181 changed or removed, 123 were written by Nilly alone and are not listed.

## Jason

| File | Authors on Indev | What changed |
|---|---|---|
| AGENTS.md | nilly-ctrl (2), Jason_Kimoto (1) | one line of section 3: scenes and prefabs are hand-edited, the builders are frozen (it said to rerun the builder) |
| Editor/AlphaAudioSetupBuilder.cs | Jason_Kimoto (3) | freeze guard only: it asks `BuilderFreeze.Allow` first and stops when refused |
| Editor/AlphaRunFrameBuilder.cs | nilly-ctrl (5), Jason_Kimoto (2) | canvas scaler set to Expand; result panel gets Back to map and the hex-claim listener; freeze guard |
| Features/Enemies/Data/L00_TutorialHill_Waves.asset | nilly-ctrl (4), Jason_Kimoto (1) | First Dig is 3 shorter waves; the wave descriptions are empty (the lessons say them) |
| Features/Enemies/Data/L01_Meadow_Waves.asset | nilly-ctrl (4), Jason_Kimoto (1) | wave descriptions reworded |
| Features/Enemies/Scripts/Basic Enemy/BasicEnemy.cs | Jason_Kimoto (5), nilly-ctrl (1) | status tick walks a copy of the effects (safe against listeners); dead NotifyEnemiesSpawned / OnAnyEnemiesSpawned removed |
| Features/Enemies/Scripts/Basic Enemy/EnemyPath.cs | nilly-ctrl (1), Jason_Kimoto (1) | SetWaypoints (one shared battle scene, many roads) and blocked cells |
| Features/Enemies/Scripts/EnemySubclasses/CentipedeEnemy.cs | Jason_Kimoto (3), nilly-ctrl (2) | ChildrenPerSplit and ChildrenKeepPrefabStats (Wolf Spider); split children registered with the spawner |
| Features/GameFlow/Scripts/Queen.cs | nilly-ctrl (1), Jason_Kimoto (1) | max health through Stats; SecondChanceArmed |
| Features/UI/Scripts/Hud/WaveDescriptionLabel.cs | nilly-ctrl (1), Jason_Kimoto (1) | Say(line, seconds): the Queen's lesson lines share the wave line |
| Scenes/Levels/Hill01/Hill01_Gameplay.unity | nilly-ctrl (6), Jason_Kimoto (2) | builder reruns (template, not shipped) |
| Tests/EditMode/AudioManagerTests.cs | Jason_Kimoto (2) | four tests moved to PlayMode (Awake/OnEnable only run there) |
| Tests/EditMode/EnemySpawnerTests.cs | Jason_Kimoto (2) | tests follow the one tally; the static-event test replaced |
| Tests/EditMode/HoldTheHill.Tests.EditMode.asmdef | nilly-ctrl (1), Jason_Kimoto (1) | two references added (the UI kit's shared assembly; the Editor assembly, for the freeze tests) |
| unity/Assets/Resources.meta | Jason_Kimoto (1) | removed with the empty `Resources` folder (git shows it as a rename to `_Game/Core/Settings.meta`) |
| unity/ProjectSettings/ProjectSettings.asset | nilly-ctrl (1), Jason_Kimoto (1) | resizableWindow on |

## Adam

| File | Authors on Indev | What changed |
|---|---|---|
| Editor/AlphaAlmanacBuilder.cs | 1103-Montgomery-Adam (1) | three enemy entries reworded (Basic Beetle, Wasp, Centipede); freeze guard |
| Editor/AlphaHoneydewDropsBuilder.cs | 1103-Montgomery-Adam (1) | freeze guard only |
| Features/Almanac/Data/AlmanacCatalogue.asset | 1103-Montgomery-Adam (1) | hazard and power-up entries added |
| Features/Almanac/Scripts/AlmanacCategory.cs | 1103-Montgomery-Adam (1) | two new kinds: Hazard, PowerUp |
| Features/Almanac/Scripts/AlmanacEntry.cs | 1103-Montgomery-Adam (1) | enemy stats read from the prefab; the copied numbers are a fallback |
| Features/Almanac/Scripts/AlmanacPanel.cs | 1103-Montgomery-Adam (1) | pages with Back / Next instead of a scroll bar; hazard and power-up sections |
| Features/Almanac/Scripts/AlmanacText.cs | 1103-Montgomery-Adam (1) | strings for the new sections and pages |
| Features/HoneydewDrops/Prefabs/HoneydewCluster.prefab | 1103-Montgomery-Adam (1) | new sprite and one added component (Beta art builder) |
| Features/HoneydewDrops/Scripts/LevelHoneydewDrops.cs | 1103-Montgomery-Adam (1) | a rotten drop tells the hazard announcer |
| Features/Towers/Scripts/TowerData.cs | nilly-ctrl (1), 1103-Montgomery-Adam (1) | cached Id (the asset name) |
| Features/UI/TowerCardAssets/TowerCardBase.prefab | 1103-Montgomery-Adam (6), nilly-ctrl (1) | card rebuilt for the bottom bar and kingdom kits |
| Features/UI/TowerCardScript/TowerCardUI.cs | 1103-Montgomery-Adam (3), nilly-ctrl (1) | locked and too-dear looks, AnyRefused, kingdom tower names, BuildCost |
| Features/UI/TowerListPrefab/TowerList.prefab | 1103-Montgomery-Adam (2), nilly-ctrl (1) | list becomes the bottom bar row |
| Features/Almanac/Data/Entries/ (15 entries: Enemy_Basic, Enemy_Centipede, Enemy_MantisSpawn, Enemy_QueenMantis, Enemy_RhinoBeetle, Enemy_RollyPolly, Enemy_Scarab, Enemy_Silverfish, Enemy_Wasp, Tower_Ant, Tower_BulletAnt, Tower_CarpenterAnt, Tower_CrazyAnt, Tower_FireAnt, Tower_SapAnt) | 1103-Montgomery-Adam (1) | text, icons and stats rewritten by Build Almanac |
| Features/Towers/Data/ (Ant, BulletAnt, CarpenterAnt, CrazyAnt, FireAnt, SapAnt) | nilly-ctrl (2), 1103-Montgomery-Adam (1) | cost, icon and description (balance pass) |

## Jason and Adam

| File | Authors on Indev | What changed |
|---|---|---|
| docs/AI_DEVLOG.md | nilly-ctrl (57), Jason_Kimoto (32), 1103-Montgomery-Adam (8) | new rows only, one per AI session |
| Features/Enemies/Scripts/EnemySpawner/EnemySpawner.cs | Jason_Kimoto (5), nilly-ctrl (2), 1103-Montgomery-Adam (1) | one tally of living enemies (a set fed by EnemyRegistry); SetActiveMap for battlefields; map fight health scaling reads a FightRequest |
| Features/GameFlow/Scripts/LevelAudioDirector.cs | Jason_Kimoto (4), 1103-Montgomery-Adam (1) | boss music listens to BossBars.Appeared (every boss), not only the Mantis |
| Scenes/Bootstrap.unity | nilly-ctrl (3), Jason_Kimoto (3), 1103-Montgomery-Adam (3) | gains SkillTreeBootstrap, Settings and SFX Director objects (written by builders before the freeze) |
| Scenes/Levels/L00_TutorialHill/L00_TutorialHill_Gameplay.unity | nilly-ctrl (9), Jason_Kimoto (2), 1103-Montgomery-Adam (1) | builder reruns before the freeze: Boot Camp B1, hills, HUD camera |
| Scenes/Levels/L01_Meadow/L01_Meadow_Gameplay.unity | nilly-ctrl (10), Jason_Kimoto (4), 1103-Montgomery-Adam (1) | builder reruns before the freeze: hills, hazards, HUD camera |
| Scenes/UI.unity | nilly-ctrl (13), 1103-Montgomery-Adam (6), Jason_Kimoto (2) | the whole Beta HUD (written by HudLayoutBuilder and the other builders until the freeze; hand-edited since: the siege Charge button's key tag, 12-09) |
| Tests/EditMode/LevelAudioDirectorTests.cs | Jason_Kimoto (3), 1103-Montgomery-Adam (1) | two tests moved to PlayMode; the rest count plays |

Paths are under `unity/Assets/_Game/` unless they start with `docs/` or `unity/`, or are `AGENTS.md` at the repo root.

## The three-kingdom build (nilly/three-kingdoms, 2026-12-09 and 12-10)

On top of the rows above. Every change is additive unless it says otherwise. Paths are under `unity/Assets/_Game/`.

### Adam

| File | What changed |
|---|---|
| Features/Towers/Scripts/Tower.cs | `Scaffold` / `IsScaffolded` (a range factor from the Mallet Drummer), `Focus` / `FocusTarget` (the Gas Sapper's order), `TraitTempo` (the Bivouac pack) |
| Features/Towers/Scripts/TargetPicker.cs | `PickWithFocus`: a focused bug in range is picked first |
| Features/Towers/Scripts/TowerPlacer.cs | `SetOffers` (a kingdom's roster), `FreeTokenTowerId` (the free first build is the kingdom's tower 1), `NextBuildFree` (Marching Orders), an upgrade asks the tower gate and raises Refused on a locked level |
| Features/Towers/Scripts/RallyAura.cs | implements `ITowerSupport` (one line) |
| Features/UI/TowerCardScript/TowerCardUI.cs | a card locks on the tower gate and on banking and its hover box says why; the box draws above the HUD and stays on the screen |
| Features/UI/Scripts/Hud/TowerCardPanel.cs | "Level 3: locked" on the upgrade button, with a hover line |
| Scenes/UI.unity | KingdomOffers on the TowerList object; the shop list holds 18 towers (text edit by hand) |
| Features/Almanac/Data/AlmanacCatalogue.asset | 10 tower entries added (18 in all) |
| Features/Almanac/Data/Entries/Tower_*.asset (the 8 old towers) | kingdom name as the title and "<Kingdom> kingdom only." after the description; his flavour text is untouched |
| Features/Towers/Data/TrapJawAnt.asset, Features/Towers/Prefabs/Tower_TrapJawAnt.prefab | Chisel Bite: cost 150 to 80, bite 10 to 12, cheaper upgrades (balance pass) |
| Features/Towers/Prefabs/Tower_FireAnt.prefab | Kiln Brewer: damage 5 to 4 (5.5 and 7 at levels 2 and 3) |
| Features/UI/TowerCardScript/TowerCardUI.cs, TowerCardAssets/TowerCardBase.prefab (FX4, 12-10) | the hover box measures its text at one size and grows to it (auto-size made the last line spill); wider text inset; a tall box stays on screen |
| Features/UI/Scripts/Hud/TowerCardPanel.cs (FX4) | its hover boxes open beside their button, so "Level 3: locked" covers no button |
| Scenes/UI.unity (FX4) | four labels ask for the Army label plate (speed, help, pause, Almanac); the wave banner lists the two boxes it keeps clear of |
| Features/Almanac/Data/Entries/Tower_*.asset (all 18), Enemy_PondSkater, Enemy_Tick, Enemy_Wasp, Enemy_RollyPolly (FX4) | tower pages rewritten by hand (short, kingdom named; the six old flavour lines are gone, in git history); four enemy tips name towers by kingdom name or by what they do |
| Editor/AlphaAlmanacBuilder.cs, Features/Towers/Data/BulletAnt.asset (FX4) | the wasp line and the Column Rifle card line no longer say "Bullet Ant" |
| Features/Towers/Data/TrapJawAnt.asset, Prefabs/Tower_TrapJawAnt.prefab, Tower_CarpenterAnt.prefab (FX4) | Chisel Bite 80 to 70 (upgrades 60 / 90); Timber Major mines 30 / 45 / 65 to 36 / 52 / 74 |

### Jason

| File | What changed |
|---|---|
| Features/Enemies/Scripts/Basic Enemy/BasicEnemy.cs | `OnAnyDying` event (before statuses clear), `Mark` / `IsMarked` / `MarkFactor` (extra damage taken), `TryGetStatusEffect` |
| Scenes/Levels/L00_TutorialHill, B2_KnowYourAnts, B3_WeatherTheHill, B4_RoyalDecree (the four `_Gameplay` scenes) | the placer sells the six teaser towers instead of eight (hand edit) |
| Features/Tutorial/Data/B1 to B4 `_Tutorial.asset` | lesson steps follow the teaser towers; no wave data changed |
| Features/Tutorial/Scripts/LessonStrings.cs | role rows for the 10 new towers; lesson lines name the teaser towers |
| Tests/PlayMode/SiegePlayTests.cs | defenders come from the rival's roster; the Moon share is 1 |
| Features/Tutorial/Scripts/LessonStrings.cs, BootCampPlan.cs, Features/Enemies/Data/L01_Meadow_Waves.asset (FX4, 12-10) | lesson lines, loss hints and the Meadow wasp line use kingdom tower names or say what the tower does (no "Bullet Ants", "Trap-Jaw Ant") |
| Features/Enemies/Data/L00_TutorialHill_Waves, B2_KnowYourAnts_Waves, B3_WeatherTheHill_Waves, B4_RoyalDecree_Waves, L01_Meadow_Waves (.asset; BAL2, 12-11) | more bugs, closer together: 30 to 35, 48 to 67, 40 to 53, 31 to 43, 137 to 193 (owner, play-test round 3). Same kinds in the same order in every wave; wave names and descriptions untouched; First Dig wave 1 untouched. Written by a script from one table, not by a builder |
| Features/Tutorial/Scripts/BootCampPlan.cs (BAL2) | `Levels` carries the same new wave numbers (a test holds the assets to it) |
| Features/Enemies/Prefabs/Enemy_Basic, Enemy_Silverfish, Enemy_Wasp, Enemy_RollyPolly, Enemy_RhinoBeetle, Enemy_Tick, Enemy_Bombardier, Enemy_MedicMite, Enemy_WolfSpider, Enemy_PondSkater (BAL2) | Honeydew per kill: 5 to 4, 6 to 5, 8 to 6, 8 to 6, 12 to 10, 9 to 7, 10 to 8, 12 to 10, 6 to 5, 5 to 4, so more bugs do not flood the purse. Nothing else on the prefabs |
| Editor/AlphaEnemiesBuilder.cs, BetaEnemiesBuilder.cs, AlphaCoreLoopBuilder.cs, QueenMantisBuilder.cs (BAL2) | the frozen builders' tables say the same waves and bounties, so an override run would not undo them; the Queen Mantis slot in Meadow wave 10 moved 8 to 12 (after the Rolly Pollies and Rhino Beetles, as before) |

## Not changed, for Nilly to raise

- `unity/Assets/_Recovery/` holds three scenes (`0.unity`, `0 (1).unity`, `0 (2).unity`) from Indev. Nothing on this branch uses them.
- `unity/Assets/_Sandbox/1103-Montgomery-Adam/` and `_Sandbox/MetalBear4-2243/` are teammates' folders and are untouched. `Scenes/UI.unity` still uses one image from Adam's sandbox, so that image ships.

## The five-kingdom cut and the work after it (2026-12-08 and 12-09)

- **The cut** (Fire, Carpenter, Winter, Army, Sugar stay; 6 x 4 map) changed no teammate code by hand. Builder reruns rewrote `Scenes/UI.unity`, the level gameplay scenes and the 8 tower prefabs (the pads of the 14 kingdoms that left were removed). The tower prefabs are Nilly's alone on Indev, so they are not in the tables.
- **Review fixes, balance and the freeze** touched: `Editor/AlphaRunFrameBuilder.cs`, `Editor/AlphaAudioSetupBuilder.cs` and the EditMode test asmdef (Jason); `Editor/AlphaAlmanacBuilder.cs` and `Editor/AlphaHoneydewDropsBuilder.cs` (Adam); `Scenes/UI.unity` (both); `AGENTS.md` (one line). All are in the tables above.
- **Last fixes (12-09)** touched `Scenes/UI.unity` by hand (one position: the Charge key tag). Nothing else of a teammate's.
- Changed in the same work but new on this branch, so no teammate wrote them: `Scenes/Home.unity` (kingdom page rows and buttons; three labels ask for the heavy font) and `Scenes/Levels/L10_Field/L10_Field_Gameplay.unity` (three siege numbers, by hand).

## The builders are frozen

Since `65986ee83` (2026-12-08) scenes and prefabs are hand-edited assets. `Tools > Hold the Hill > Beta > Build All` and every other builder that writes a scene or a prefab refuse to run. Do not rerun one to change a file in these tables: edit the scene or prefab in the Editor and commit it. The list, the data-only builders that still run and the override are in `unity/Assets/_Game/Editor/BUILDERS_FROZEN.md`.

## The audit fixes (nilly/audit-fixes, 2026-12-11)

On top of the rows above. Paths are under `unity/Assets/_Game/`.

### Adam

| File | What changed |
|---|---|
| Features/Towers/Scripts/Tower.cs | new `SupportStrength`: the level's damage number with only effects aimed at this tower, for the four helper towers |
| Features/Towers/Scripts/RallyAura.cs | the rally reads `SupportStrength`, not `Damage`, so the map's damage bonus no longer speeds it up (War Drum still does) |
