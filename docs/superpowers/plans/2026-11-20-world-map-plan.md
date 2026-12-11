# World Map Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A hex World Map screen where the player picks one of three starting regions, then claims neighbouring hexes by winning battles, with region-specific waves, a distance difficulty step, boss-gated borders and a Moon teaser ending.

**Architecture:** Plain-C# core (hex math, map rules, campaign save, wave scaling) tested in EditMode. Data in ScriptableObjects (`RegionData`, `MapLayout`). A `WorldMap` scene spawns one `Hex_Base` prefab per layout entry, with a uGUI side panel. Battles reuse the Meadow scene pair; a static hand-off tells the spawner which waves to use, and the win is claimed on `LevelRun.Finished(Won)`.

**Tech Stack:** Unity 6.6, 2D URP, uGUI + TextMeshPro, NUnit (Unity Test Framework), `JsonUtility`.

**Spec:** `B:\Scratch\Inbox\hth-world-map\2026-11-20-world-map-design.md` (approved 2026-11-20). Read it first.

## Global Constraints

- Branch: new `nilly/world-map`, cut from `origin/Indev` **after** the 11-20 Beta. Own worktree under `B:\Scratch\Sandbox\hth-world-map` (copy `Library` in, per the wave-guard note). No push, no PR without Nilly's yes.
- Follow `GameDev\Docs\UNITY_RULES.md` and the repo's `AGENTS.md` / `AGENTS.local.md` (Unity session lock, devlog row before any PR).
- Runtime code goes under `unity/Assets/_Game/Features/WorldMap/` in namespace `HoldTheHill.WorldMap`, in the existing `HoldTheHill.Runtime` assembly. EditMode tests go in `unity/Assets/_Game/Tests/EditMode/WorldMap/` (assembly `HoldTheHill.Tests.EditMode`).
- Teammate files touched: `EnemySpawner.cs` (Jason), `BasicEnemy.cs`, `ResultPanel.cs`, `SceneLoader.cs`, `AlphaHomeAndLevelsBuilder.cs`. Allowed under the temporary rule; name each in the devlog row and the PR body.
- `ProjectSettings/EditorBuildSettings.asset` gets the `WorldMap` scene, but **commit it only after Nilly says yes** (Task 7 stops and asks).
- Revert any other `ProjectSettings` and the two `Assets/Settings` URP assets that a batch run rewrites.
- The old path Home -> level buttons -> Tutorial Hill / Meadow must behave exactly as before.
- Placeholder copy is fine. Fixed strings: Moon teaser title "Campaign complete, for now", body "The Moon Ants stir...". Closed-border panel line: "Border closed: beat the {bossName}".

## Review Focus

1. **Battle opened from the old level select after a map battle.** The hand-off must be cleared once it's used, or Meadow from the Home buttons plays region waves. Test in Task 4.
2. **Quitting from the result panel after a win.** The hex must already be saved. Test in Task 5.
3. **Missing or corrupt save file.** Load returns a fresh campaign, never throws. Test in Task 3.
4. **Clicking the start region's own boss before any other hex.** That's allowed if it's adjacent; the border rule only blocks *other* regions. Test in Task 2.
5. **Double-click on "Attack" while scenes load.** `SceneLoader.Busy` must swallow it, with no second hand-off. Test in Task 5.

---

### Task 1: Hex grid math

**Files:**
- Create: `Features/WorldMap/Scripts/HexCoord.cs`, `Features/WorldMap/Scripts/HexGrid.cs`
- Test: `Tests/EditMode/WorldMap/HexGridTests.cs`

**Interfaces:**
- Produces: `[Serializable] public struct HexCoord : IEquatable<HexCoord> { public int Q; public int R; public HexCoord(int q, int r); }`; `public static class HexGrid { static IReadOnlyList<HexCoord> Neighbours(HexCoord c); static int Distance(HexCoord a, HexCoord b); static Vector2 ToWorld(HexCoord c, float size); static HexCoord FromWorld(Vector2 p, float size); }`. Pointy-top axial coordinates. `size` is the corner radius.

- [ ] **Step 1: Write failing tests**
  - `Neighbours_ReturnsSixDistinctCoordsAtDistanceOne`: for (2,-1), 6 results, each `Distance == 1`.
  - `Distance_Examples`: (0,0)->(3,0) = 3; (0,0)->(2,-3) = 3; (1,2)->(1,2) = 0.
  - `ToWorld_Origin_IsZero` and `ToWorld_Q1_IsSqrt3TimesSize`: (1,0) with size 1 -> (1.732, 0) ±0.001.
  - `FromWorld_RoundTripsEveryCoordInRadius3`: for every coord with distance ≤ 3, `FromWorld(ToWorld(c,0.5f),0.5f) == c`.
- [ ] **Step 2: Run, expect FAIL** (types missing). Run: Unity Test Runner EditMode, filter `HexGridTests` (or the lock-script batch run from `AGENTS.local.md`).
- [ ] **Step 3: Implement** with standard axial formulas; `FromWorld` uses cube rounding.
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Commit** `feat(world-map): hex grid math`.

### Task 2: Map data and rules

**Files:**
- Create: `Features/WorldMap/Scripts/RegionData.cs`, `MapLayout.cs`, `HexKind.cs`, `MapRules.cs`
- Test: `Tests/EditMode/WorldMap/MapRulesTests.cs`

**Interfaces:**
- Consumes: `HexCoord`, `HexGrid` (Task 1).
- Produces:
  - `public enum HexKind { Normal, Start, Boss, Moon }`
  - `[CreateAssetMenu] public class RegionData : ScriptableObject` with fields `string Id`, `string DisplayName`, `Color Colour`, `string EnemiesText`, `string BossName`, `MapWaveDataSO NormalWaves`, `MapWaveDataSO BossWaves`, `string LevelId = "L01_Meadow"`, `float HealthPerStep = 0.10f`, `int ExtraEnemiesPerStep = 1`, `float BossHealthFactor = 1f` (the Dunes stand-in boss uses 3, see Task 7).
  - `[Serializable] public class HexEntry { public HexCoord Coord; public RegionData Region; public HexKind Kind; }` (Region is null for Moon).
  - `[CreateAssetMenu] public class MapLayout : ScriptableObject { public string LayoutId; public List<HexEntry> Hexes; public HexEntry Find(HexCoord c); }`
  - `public enum HexStatus { Owned, Attackable, BorderClosed, Unreachable, Locked }`
  - `public static class MapRules { static IEnumerable<HexEntry> StartHexes(MapLayout m); static HexStatus StatusOf(MapLayout m, CampaignView s, HexCoord c); static bool IsComplete(MapLayout m, CampaignView s); static int StepOf(CampaignView s, HexCoord c); }`
  - `public interface CampaignView { HexCoord Start { get; } bool Owns(HexCoord c); bool BossBeaten(string regionId); }`. This is implemented by `CampaignState` in Task 3; tests use a small fake.
- **Rules (from the spec):**
  - Moon -> `Locked`.
  - Owned -> `Owned`.
  - Not touching any owned hex -> `Unreachable`.
  - Touching, in the start's region -> `Attackable`.
  - Touching, in another region -> `Attackable` only if that region's border is open, else `BorderClosed`. A border is open when some region next to it (sharing an edge) that the player owns hexes in has its boss beaten.
  - `IsComplete`: no hex is `Attackable`.
  - `StepOf` = `HexGrid.Distance(s.Start, c)`.

- [ ] **Step 1: Write failing tests** on a small hand-built layout made in the test with `ScriptableObject.CreateInstance` (two regions A and B side by side, Moon in a corner):
  - `StartHexes_ReturnsOnlyStartKind`
  - `Moon_IsAlwaysLocked`
  - `NeighbourInStartRegion_IsAttackable`
  - `StartRegionBoss_Adjacent_IsAttackable` (Review Focus 4)
  - `NeighbourInOtherRegion_BossNotBeaten_IsBorderClosed`
  - `NeighbourInOtherRegion_AfterOwnBossBeaten_IsAttackable`
  - `FarHex_IsUnreachable`
  - `IsComplete_TrueWhenOnlyMoonAndClosedLeft_FalseOtherwise`
  - `StepOf_IsDistanceFromStart`
- [ ] **Step 2: Run, expect FAIL.**
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Commit** `feat(world-map): map data and claim rules`.

### Task 3: Campaign state and save

**Files:**
- Create: `Features/WorldMap/Scripts/CampaignState.cs`, `CampaignSave.cs`
- Test: `Tests/EditMode/WorldMap/CampaignSaveTests.cs`

**Interfaces:**
- Consumes: `HexCoord`, `CampaignView` (Task 2).
- Produces:
  - `[Serializable] public class CampaignState : CampaignView`, with fields `string LayoutId`, `bool HasStart`, `HexCoord Start`, `List<HexCoord> Owned`, `List<string> BeatenBosses`, and methods `void ChooseStart(HexCoord c)` (sets `Start`, adds it to `Owned`), `void Claim(HexCoord c)`, `void MarkBossBeaten(string regionId)`.
  - `public static class CampaignSave { static string DefaultPath { get; } /* persistentDataPath/campaign.json */ static CampaignState Load(string path); static void Save(CampaignState s, string path); static void Delete(string path); }`

- [ ] **Step 1: Write failing tests** using a temp file path:
  - `SaveThenLoad_RoundTripsStartOwnedAndBosses`
  - `Load_MissingFile_ReturnsFreshStateWithoutStart`
  - `Load_CorruptJson_ReturnsFreshState_NoThrow` (Review Focus 3)
  - `Claim_Twice_StoresOnce`
  - `Delete_ThenLoad_IsFresh`
- [ ] **Step 2: Run, expect FAIL.**
- [ ] **Step 3: Implement** with `JsonUtility`; catch exceptions on load and return `new CampaignState()`.
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Commit** `feat(world-map): campaign state and save`.

### Task 4: Battle hand-off, wave scaling, spawner hook

**Files:**
- Create: `Features/WorldMap/Scripts/MapBattle.cs`, `WaveScaler.cs`
- Modify: `Features/Enemies/Scripts/EnemySpawner/EnemySpawner.cs` (`Start`, ~line 275), `Features/Enemies/Scripts/Basic Enemy/BasicEnemy.cs` (add one method)
- Test: `Tests/EditMode/WorldMap/WaveScalerTests.cs`, `Tests/EditMode/WorldMap/MapBattleTests.cs`

**Interfaces:**
- Consumes: `RegionData`, `HexCoord`, `MapRules.StepOf`.
- Produces:
  - `public static class WaveScaler { static List<Wave> Scale(IReadOnlyList<Wave> source, int step, int extraEnemiesPerStep, bool hasBossAtEnd); static float HealthFactor(int step, float healthPerStep) /* 1 + step*healthPerStep */ }`. `Scale` deep-copies the waves and adds `step * extraEnemiesPerStep` copies of each wave's last entry. When `hasBossAtEnd` is true, the final entry of the final wave is the boss: copies go just before it and the boss stays last. The source asset is never modified.
  - Boss health: on a boss battle, `MapBattle.Begin` also records `region.BossHealthFactor`, and the spawner hook multiplies the *last spawned enemy of a boss list* by it on top of the step factor.
  - `public static class MapBattle { static bool HasPending { get; } static HexCoord Target { get; } static bool IsBoss { get; } static string RegionId { get; } static float HealthFactor { get; } static IReadOnlyList<Wave> Waves { get; } static void Begin(HexCoord target, RegionData region, bool isBoss, int step); static bool TryConsume(out IReadOnlyList<Wave> waves, out float healthFactor); static void Clear(); }`. `TryConsume` hands out the waves once and keeps `Target`/`IsBoss`/`RegionId` for the result listener (Task 5) until `Clear`. Statics are reset in a `SubsystemRegistration` method, like `SceneLoader`.
  - `BasicEnemy.ScaleMaxHealth(double factor)` multiplies `_maxHealth` and `_currentHealth` by `factor`.
  - **Spawner hook:** in `EnemySpawner.Start`, before `LoadMapConfiguration`: if `MapBattle.TryConsume(out waves, out factor)`, set `activeWaves` to `waves` and skip `LoadMapConfiguration`. Then subscribe to `onEnemySpawned` to call `ScaleMaxHealth(factor)` on a `BasicEnemy` when `factor != 1`. Otherwise the spawner is unchanged.

- [ ] **Step 1: Write failing tests:**
  - `Scale_Step0_SameCountsAsSource_AndIsACopy` (changing the result doesn't change the source)
  - `Scale_Step2_Extra1_AddsTwoEnemiesPerWave`
  - `Scale_BossList_BossStaysLast`
  - `HealthFactor_Step3_Tenth_Is1_3`
  - `TryConsume_SecondCall_ReturnsFalse` (Review Focus 1: a later normal Meadow launch gets nothing)
  - `Clear_ResetsHasPending`
- [ ] **Step 2: Run, expect FAIL.**
- [ ] **Step 3: Implement** the two classes, the `BasicEnemy` method and the spawner hook.
- [ ] **Step 4: Run all EditMode tests.** Expect the new tests PASS and the totals equal to the Indev baseline plus the new ones; the known Indev failures are unchanged.
- [ ] **Step 5: Commit** `feat(world-map): battle hand-off and wave scaling (touches EnemySpawner, BasicEnemy)`.

### Task 5: Claiming the win and getting back to the map

**Files:**
- Create: `Features/WorldMap/Scripts/MapBattleResult.cs` (a `LevelRunListener`)
- Modify: `Core/Bootstrap/SceneLoader.cs`, `Features/UI/Scripts/Hud/ResultPanel.cs`
- Test: `Tests/EditMode/WorldMap/MapBattleResultTests.cs`

**Interfaces:**
- Consumes: `MapBattle`, `CampaignState`, `CampaignSave`, `RunOutcome`.
- Produces:
  - `SceneLoader.OpenWorldMap()`: same as `GoHome` but loads the scene in a new `[SerializeField] string _worldMapScene = "WorldMap"`. Implement by generalising `SwitchRoutine` to take a target scene name for non-level screens. `GoHome` stays and behaves the same.
  - `public static class MapBattleResult` logic entry: `static void Apply(RunOutcome outcome, CampaignState state, string savePath)`. On `Won`: `Claim(MapBattle.Target)`, `MarkBossBeaten(MapBattle.RegionId)` if `IsBoss`, save. On loss: nothing. The `MonoBehaviour` wrapper calls it from `Finished` when `MapBattle.HasPending`, then `MapBattle.Clear()` on unbind.
  - `ResultPanel` gets an optional `[SerializeField] Button _backToMap`, shown only while `MapBattle.HasPending`, which calls `SceneLoader.Current.OpenWorldMap()`.

- [ ] **Step 1: Write failing tests:**
  - `Apply_Won_ClaimsAndSavesBeforeAnySceneChange` (Review Focus 2: after `Apply`, `CampaignSave.Load(path).Owns(target)` is true)
  - `Apply_WonBoss_MarksBossBeaten`
  - `Apply_Lost_ChangesNothing`
- [ ] **Step 2: Run, expect FAIL.**
- [ ] **Step 3: Implement**, including the loader method and the panel button. In the World Map screen, "Attack" calls `MapBattle.Begin` only when `!SceneLoader.Current.Busy` (Review Focus 5); that guard is in Task 6's controller and its test.
- [ ] **Step 4: Run all EditMode tests, expect PASS** with the baseline unchanged.
- [ ] **Step 5: Commit** `feat(world-map): claim on win, back-to-map (touches SceneLoader, ResultPanel)`.

### Task 6: World Map screen

**Files:**
- Create: `Features/WorldMap/Scripts/HexTile.cs`, `HexMapView.cs`, `MapSidePanel.cs`, `WorldMapScreen.cs`, `WorldMapStrings.cs`
- Test: `Tests/EditMode/WorldMap/WorldMapScreenTests.cs`

**Interfaces:**
- Consumes: everything above.
- Produces:
  - `HexTile : MonoBehaviour`: `void Show(HexEntry e, HexStatus status, bool regionHighlighted, bool dimmed)`; fill colour from the region (Moon: `#4a4f7a`), gold outline `#ffd84a` when Owned, alpha 0.35 when dimmed, a start flag / boss skull / Moon icon child turned on by `Kind`; `PolygonCollider2D` for clicks; `event Action<HexTile> Clicked, Hovered`.
  - `HexMapView`: spawns `Hex_Base` per `MapLayout` entry at `HexGrid.ToWorld(c, hexSize)` and centres the board for the camera.
  - `MapSidePanel` (uGUI): `void ShowRegion(RegionData r, HexKind kind, int distanceToMoon, string actionLabel, bool actionEnabled, string note)`, `event Action ActionPressed`.
  - `WorldMapScreen`: loads `CampaignSave`; mode `ChoosingStart` if `!HasStart`, else `Campaign`, else `Complete` when `MapRules.IsComplete`.
    - ChoosingStart: only Start hexes respond; hover highlights the region and dims the others; the action reads "Start here".
    - Campaign: the action reads "Attack" (enabled for `Attackable`), "Locked" (Moon/Unreachable) or is disabled with the note `"Border closed: beat the {BossName}"`. Attack calls `MapBattle.Begin(coord, region, kind == Boss, MapRules.StepOf(state, coord))` then `SceneLoader.Current.LoadLevel(region.LevelId)`, guarded by `Busy`.
    - Complete: a teaser panel with "Campaign complete, for now" / "The Moon Ants stir..." and buttons "Start over" (`CampaignSave.Delete`, reload) and "Keep viewing".
    - A small "Home" button and a "New campaign" button (with a confirm) are always there.
  - Put the pure decision in `public static (string label, bool enabled, string note) WorldMapScreen.ActionFor(HexStatus status, HexKind kind, bool choosingStart, RegionData region)` so it's testable.

- [ ] **Step 1: Write failing tests** for `ActionFor`: start hex while choosing -> ("Start here", true); attackable -> ("Attack", true); border closed -> ("Attack", false, "Border closed: beat the Queen Mantis"); Moon -> ("Locked", false); and `AttackWhileBusy_DoesNotBeginBattle` (Review Focus 5; wrap the guard as `static bool CanAttack(bool loaderBusy, HexStatus s)`).
- [ ] **Step 2: Run, expect FAIL.**
- [ ] **Step 3: Implement** the four components and the strings.
- [ ] **Step 4: Run all EditMode tests, expect PASS.**
- [ ] **Step 5: Commit** `feat(world-map): map screen, hex tiles and side panel`.

### Task 7: Content, scene builder, Home button, play check

**Files:**
- Create: `Editor/WorldMapBuilder.cs` (menu `Tools/Hold the Hill/World Map/Build World Map`); generated assets under `Features/WorldMap/Data/` (`Region_Garden.asset`, `Region_Swamp.asset`, `Region_Dunes.asset`, six wave assets, `Map_Handmade.asset`), `Features/WorldMap/Prefabs/Hex_Base.prefab`, `Scenes/WorldMap.unity`
- Modify: `Editor/AlphaHomeAndLevelsBuilder.cs` (add a "Campaign" button calling `SceneLoader.Current.OpenWorldMap()`), `ProjectSettings/EditorBuildSettings.asset` (**ask first**)
- Test: `Tests/EditMode/WorldMap/WorldMapContentTests.cs`

**Content (the builder's call, written down here):**
- **Garden:** Basic, Rolly Polly, Mantis Spawn. Boss: Queen Mantis (her current Meadow wave-end entry).
- **Swamp:** Silverfish, Wasp, Basic. Boss: Centipede.
- **Dunes:** Scarab, Rhino Beetle. Boss: stand-in "Rhino Brute", a Rhino Beetle as the last entry of the boss list, with `BossHealthFactor = 3` on `Region_Dunes` (Garden and Swamp keep 1).
- Normal wave lists: copies of `L01_Meadow_Waves` with the Queen Mantis removed and each entry's prefab swapped to the region's family, round-robin. Boss lists: the normal list with the boss appended to the last wave.
- `Map_Handmade`: the mockup board, 8 columns × 6 rows converted to axial. Moon at the top-right corner. Swamp top-left, Garden bottom-left, Dunes bottom-right. Starts at the three outer corners: Swamp (col 0,row 0), Garden (0,5), Dunes (7,5). Bosses at (3,1), (2,4), (6,3). Each start at least 5 hexes from the Moon.

- [ ] **Step 1: Write failing content tests** that load the generated assets:
  - `ThreeRegions_EachHasOneStartAndOneBoss`
  - `MoonIsOneHex_InACorner`
  - `EveryStart_AtLeast5FromMoon`
  - `NormalWaves_ContainNoQueenMantis`
  - `BossWaves_EndWithTheBoss`
- [ ] **Step 2: Run, expect FAIL** (assets missing).
- [ ] **Step 3: Implement `WorldMapBuilder`** (load data assets *after* opening the scene, per the OpenScene-unload note), run it, and rerun the Home builder for the Campaign button.
- [ ] **Step 4: Run all EditMode + PlayMode tests, expect PASS**, baseline unchanged. Revert `ProjectSettings` / URP assets the run touched, except the build-settings line.
- [ ] **Step 5: Stop and ask Nilly** whether `EditorBuildSettings.asset` (the WorldMap scene added) may be committed.
- [ ] **Step 6: Scripted play check** in a windowed Editor:
  1. Home -> Campaign.
  2. Hover each start: its region lights up.
  3. Pick Garden: one hex is owned.
  4. Attack a neighbour, force a win through the debug keys, and confirm "Back to map" shows the hex owned.
  5. Quit and reload: still owned.
  6. Open Meadow from the Home buttons: it uses its normal waves.

  Screenshot the map in choose-start, campaign and border-closed states into `B:\Scratch\Inbox\hth-world-map\captures\`.
- [ ] **Step 7: Commit** `feat(world-map): hand-made map, regions, scene and Home entry` plus a devlog row naming the teammate files touched.
