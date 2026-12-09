# Teammate files changed on nilly/beta-build

Every file that exists on `origin/Indev` and differs on this branch, where a teammate wrote part of it. They need the owner's OK before a pull request (AGENTS.md section 4).

Owner = authors of the file on `origin/Indev` (`git log origin/Indev --format=%an -- <file>`), commit counts in brackets. nilly-ctrl is Nilly, Jason_Kimoto is Jason, 1103-Montgomery-Adam is Adam. Rebuild the list with `git diff --name-status origin/Indev...HEAD` (merge base df7935ae4).

Size of the branch: about 10,180 files added, 169 changed, one removed (the empty `Assets/Resources` folder). Of the 169, 114 were written by Nilly alone and are not listed.

## Jason

| File | Authors on Indev | What changed |
|---|---|---|
| Editor/AlphaRunFrameBuilder.cs | nilly-ctrl (5), Jason_Kimoto (2) | canvas scaler set to Expand; result panel gets Back to map and the hex-claim listener |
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
| Tests/EditMode/HoldTheHill.Tests.EditMode.asmdef | nilly-ctrl (1), Jason_Kimoto (1) | one reference added (UI kit) |
| unity/ProjectSettings/ProjectSettings.asset | nilly-ctrl (1), Jason_Kimoto (1) | resizableWindow on |

## Adam

| File | Authors on Indev | What changed |
|---|---|---|
| Editor/AlphaAlmanacBuilder.cs | 1103-Montgomery-Adam (1) | three enemy entries reworded (Basic Beetle, Wasp, Centipede) |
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
| Scenes/Bootstrap.unity | nilly-ctrl (3), Jason_Kimoto (3), 1103-Montgomery-Adam (3) | gains SkillTreeBootstrap, Settings and SFX Director objects (builders) |
| Scenes/Levels/L00_TutorialHill/L00_TutorialHill_Gameplay.unity | nilly-ctrl (9), Jason_Kimoto (2), 1103-Montgomery-Adam (1) | builder reruns: Boot Camp B1, hills, HUD camera |
| Scenes/Levels/L01_Meadow/L01_Meadow_Gameplay.unity | nilly-ctrl (10), Jason_Kimoto (4), 1103-Montgomery-Adam (1) | builder reruns: hills, hazards, HUD camera |
| Scenes/UI.unity | nilly-ctrl (13), 1103-Montgomery-Adam (6), Jason_Kimoto (2) | the whole Beta HUD (HudLayoutBuilder writes it) |
| Tests/EditMode/LevelAudioDirectorTests.cs | Jason_Kimoto (3), 1103-Montgomery-Adam (1) | two tests moved to PlayMode; the rest count plays |

Paths are under `unity/Assets/_Game/` unless they start with `docs/` or `unity/`.

## Not changed, for Nilly to raise

- `unity/Assets/_Recovery/` holds three scenes (`0.unity`, `0 (1).unity`, `0 (2).unity`) from Indev. Nothing on this branch uses them.
- `unity/Assets/_Sandbox/1103-Montgomery-Adam/` and `_Sandbox/MetalBear4-2243/` are teammates' folders and are untouched. `Scenes/UI.unity` still uses one image from Adam's sandbox, so that image ships.

## Rerun order

`Tools > Hold the Hill > Beta > Build All` runs every builder in the order that works (see `Editor/BetaBuildAll.cs`). It leaves out Kingdom Select, Skill Tree and Settings Menu on purpose; rerun those by hand only when their own output must change.
