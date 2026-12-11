# The builders are frozen

**Since `65986ee83` (2026-12-08), scenes and prefabs are hand-edited assets.** Open them in the Editor, change them, commit them.

Until then the builders in this folder wrote them: you changed the builder, reran it, and committed its output. A rerun rebuilt the scene or prefab from the builder's code, so anything edited by hand was lost. That stops here (the owner's decision, 2026-12-08). The builder scripts stay in the repo as a record and for bulk data work, but **a builder must never again overwrite a teammate's hand edit**.

## What happens if you run a frozen builder

It refuses, changes nothing, and logs one line that starts `[BuilderFreeze] REFUSED` and names the files it would have rewritten.

- **From a menu** (`Tools > Hold the Hill > ...`): a dialog names the files. **Cancel** is the safe answer. **Run it anyway** unfreezes the builders until the next script reload.
- **From the command line** (`-executeMethod ...BuildFromCommandLine`): pass `-hthUnfreezeBuilders` as well, or it refuses. A refusal does not change Unity's exit code: look for the `[BuilderFreeze] REFUSED` line in the log.
- **From a test:** wrap the call in `using (BuilderFreeze.UnfreezeForTests()) { ... }`.

Override only when you mean to throw away the hand edits in those files, and say so in the commit message.

The guard is one small helper, `BuilderFreeze.cs`, in this folder. Its list (`BuilderFreeze.Frozen`) and this page must match; `BuilderFreezeTests` checks that, and fails when a new builder writes a scene or a prefab without asking the guard.

## Still fine to run (data only)

These write data assets or imported art, never a scene or a prefab. They are not guarded.

| Builder | Menu | Writes |
|---|---|---|
| `KingdomDataBuilder` | Kingdoms > Build Kingdom Data | The kingdom data assets and the roster |
| `KingdomUiKitBuilder` | Kingdoms > Build UI Kits | The UI kit assets and sprite import settings, from the kit art |
| `KingdomQueenArtBuilder` | Kingdoms > Build Queen Portraits | Queen portrait sprites and their import settings |
| `BetaPowerUpsBuilder` | Beta > Build Power-ups | The power-up settings and data assets (weights, looks) |
| `AlmanacPortraitImporter` | Almanac > Import Portraits | Almanac portrait sprites and the entries' portrait fields |
| `AlphaPlayerBuild` | Alpha > Build Development Player | A player build (nothing in `Assets`) |

`Tools > Hold the Hill > Create Example Path` adds one object to the scene you have open. It is a hand tool, not a builder, and is not guarded.

Balance numbers that live in data assets are edited in the asset: `Map_Handmade.asset` (fight and campaign tuning), the tower, enemy and wave data assets, `PowerUpSettings.asset`. No builder is needed for those.

## Frozen (they rewrite authored scenes or prefabs)

Every one of these asks `BuilderFreeze.Allow` at each menu item and command-line method. The files are the ones it opens and saves.

| Builder | Rewrites |
|---|---|
| `AlphaAlignmentBuilder` | Scenes/Bootstrap.unity, Scenes/UI.unity and the L00_TutorialHill and L01_Meadow gameplay scenes |
| `AlphaAlmanacBuilder` | Scenes/UI.unity (the Almanac panel) |
| `AlphaAudioSetupBuilder` | Scenes/Bootstrap.unity and the Hill01, L00_TutorialHill and L01_Meadow gameplay scenes |
| `AlphaBossesBuilder` | Enemy_Centipede.prefab and Enemy_QueenMantis.prefab |
| `AlphaCoreLoopBuilder` | Hill01_Gameplay.unity, Enemy_Basic.prefab and the tower prefabs in Features/Towers/Prefabs (Mine_Carpenter.prefab too) |
| `AlphaEnemiesBuilder` | The enemy prefabs in Features/Enemies/Prefabs and the L00_TutorialHill and L01_Meadow gameplay scenes |
| `AlphaHazardsBuilder` | Scenes/UI.unity, the L00_TutorialHill and L01_Meadow gameplay scenes, Enemy_Wasp.prefab and the Hazard_BirdShadow, Hazard_DiatomaceousEarth, Hazard_PesticideHuman and Hazard_WaspStinger prefabs |
| `AlphaHomeAndLevelsBuilder` | Scenes/Bootstrap.unity, Scenes/Home.unity and every listed level's Terrain and Gameplay scenes (copied fresh from the Hill01 template) |
| `AlphaHoneydewDropsBuilder` | HoneydewCluster.prefab and the L00_TutorialHill and L01_Meadow gameplay scenes |
| `AlphaPlaytestToolsBuilder` | Scenes/Bootstrap.unity, Scenes/UI.unity, the L00_TutorialHill and L01_Meadow gameplay scenes and Enemy_Centipede.prefab |
| `AlphaPowerUpsBuilder` | Scenes/UI.unity, the L00_TutorialHill and L01_Meadow gameplay scenes and PowerUp_Pickup.prefab |
| `AlphaRunFrameBuilder` | Scenes/UI.unity and Hill01_Gameplay.unity |
| `AlphaSellAndHelpBuilder` | Scenes/UI.unity |
| `AlphaShopBindingBuilder` | Scenes/UI.unity |
| `AlphaSpritesBuilder` | The enemy, tower and shot prefabs (Features/Enemies/Prefabs, Features/Towers/Prefabs) |
| `AlphaTowerRolesBuilder` | The tower prefabs in Features/Towers/Prefabs |
| `AlphaTowersBuilder` | Scenes/UI.unity and the Hill01, L00_TutorialHill and L01_Meadow gameplay scenes |
| `BattlefieldBuilder` | The L10_Field Terrain and Gameplay scenes |
| `BetaArtBuilder` | Scenes/UI.unity, every level's gameplay scene (Hill01, L00, L01, B2, B3, B4, L10_Field), the enemy and hazard prefabs, HoneydewCluster.prefab and PowerUp_Pickup.prefab |
| `BetaBuildAll` | Everything its steps write: Scenes/UI.unity, Scenes/Home.unity, Scenes/WorldMap.unity, Scenes/Bootstrap.unity, every level scene, and the enemy, hazard, tower, siege and tower-card prefabs |
| `BetaEconomyBuilder` | L01_Meadow_Gameplay.unity and L10_Field_Gameplay.unity (the Honeydew numbers on their level runs) |
| `BetaEnemiesBuilder` | The enemy prefabs in Features/Enemies/Prefabs, Hazard_DiatomaceousEarth.prefab and Hazard_SandPit.prefab |
| `BetaHazardsBuilder` | The Beta hazard prefabs (Wind Gust, Sap Drip and its puddle, Sunbeam, Eclipse, Sand Pit, Diatomaceous Earth) and Fx_SapPuddle.prefab |
| `BetaSfxBuilder` | Scenes/Bootstrap.unity (the audio manager's clip lists) |
| `BootCampBuilder` | The B2_KnowYourAnts, B3_WeatherTheHill and B4_RoyalDecree Terrain and Gameplay scenes, L01_Meadow_Gameplay.unity and Scenes/UI.unity |
| `HudLayoutBuilder` | Scenes/UI.unity, TowerCardBase.prefab, TowerList.prefab and the six level gameplay scenes (L00, L01, B2, B3, B4, L10_Field) |
| `KingdomSelectBuilder` | Scenes/Home.unity, Scenes/UI.unity, TowerCardBase.prefab and TowerList.prefab |
| `KingdomTowerArtBuilder` | The Tower_*.prefab files, TowerCardBase.prefab, TowerList.prefab, Scenes/UI.unity and the Hill01, L00_TutorialHill and L01_Meadow gameplay scenes |
| `MapArtBuilder` | The L00_TutorialHill and L01_Meadow Terrain and Gameplay scenes |
| `NestHomeBuilder` | Scenes/Home.unity and Scenes/Bootstrap.unity |
| `QueenMantisBuilder` | Enemy_QueenMantis.prefab, Enemy_MantisSpawn.prefab, Scenes/Bootstrap.unity and Scenes/UI.unity |
| `SettingsMenuBuilder` | VolumeSettingsPanel.prefab, Scenes/Bootstrap.unity, Scenes/Home.unity and Scenes/UI.unity |
| `SiegeBuilder` | L10_Field_Gameplay.unity, the Siege_*.prefab defenders and the siege ant prefabs |
| `SkillTreeBuilder` | Scenes/Home.unity and Scenes/UI.unity |
| `SkillTreeDataBuilder` | Scenes/Bootstrap.unity (and the skill tree data) |
| `WorldMapBuilder` | Scenes/WorldMap.unity and Hex_Base.prefab (and the map data in Map_Handmade.asset) |

Some frozen builders also write data (`WorldMapBuilder` writes the board into `Map_Handmade.asset`, `SkillTreeDataBuilder` the tree data, `SiegeBuilder` the unit catalogue). If you need only the data half, split that part into its own data-only builder first; do not unfreeze the whole thing for it.

The Almanac's 18 tower pages are written by hand (2026-12-10): each says what the tower does now and names its kingdom, and its old flavour line is gone. `AlphaAlmanacBuilder` (Build Almanac) only sets a tower page's category and tower, and fills an enemy page's name and description while they are empty, so it does not overwrite them. `BootCampBuilder` rewrites the enemy pages from `LessonStrings`. Keep it that way: no builder may write a tower page's description.

`KingdomThemeBuilder` has no menu item or command-line method of its own. It dresses `TowerCardBase.prefab` and `TowerList.prefab` when `KingdomSelectBuilder` or `HudLayoutBuilder` calls it, so it is frozen through them.

## Adding a builder

- Data only: no guard needed. Add it to the table above.
- Writes a scene or a prefab: think twice, since those are hand-edited now. If it must exist, add it to `BuilderFreeze.Frozen`, call `BuilderFreeze.Allow(nameof(YourBuilder))` first in every entry point and return when it says no, and list it here with its files.
