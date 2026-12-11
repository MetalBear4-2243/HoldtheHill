# World Map: Tutorial Start and Hex Buffs Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** "Start here" launches Tutorial Hill and its win claims the start hex; every other hex carries one small general buff, shown on the map, and the totals of owned hexes apply in every later map battle.

**Architecture:** Pure C# sums owned hexes' `HexBuffData` assets into a `BuffTotals` value (EditMode-tested). `MapBattle` carries the totals and gains a tutorial flavour. One `MapBattleBuffs` listener in the persistent UI scene applies totals on every `LevelRun.Started` (Restart reloads the level) and always resets to neutral outside map battles. Two static factors carry damage and attack speed into tower code.

**Tech Stack:** Unity 6000.6.0f1, 2D URP, uGUI + TextMeshPro, NUnit EditMode/PlayMode.

**Spec:** `B:\Scratch\Inbox\hth-world-map\2026-11-20-world-map-tutorial-and-buffs-design.md` (approved 2026-11-20; copy in `docs/superpowers/specs/`). It extends `2026-11-20-world-map-design.md`. Read both.

## Global Constraints

- Branch `nilly/world-map`, worktree `B:\Scratch\Sandbox\hth-world-map`, base head 8f32dee4. Local commits only: no push, no PR without Nilly's yes.
- Follow `AGENTS.md`, `AGENTS.local.md` and `GameDev\Docs\UNITY_RULES.md`. Run Unity only through `bash B:/Projects/GameDev/Tools/unity-session-lock.sh <unity-dir> run <id> "<what>" -- -batchmode ...`, and never while Nilly has the project open (check the lock and running `Unity.exe` first).
- Runtime code in `unity/Assets/_Game/Features/WorldMap/Scripts/`, namespace `HoldTheHill.Features.WorldMap`. Tests in `unity/Assets/_Game/Tests/EditMode/WorldMap/` (tower/tempo tests stay in their existing files).
- Buff values (exact): StartingHoneydew 25, TowerDamagePercent 3, AttackSpeedPercent 3, QueenHealth 10. Boss assets double each (50, 6, 6, 20). Percent stored as whole numbers (3 = 3%). Same kinds add; percentages add, never compound.
- Start hex and Moon carry no buff (`Buff == null`).
- Buffs apply only in non-tutorial map battles. Tutorial Hill and Meadow from the old level buttons play exactly as before, with neutral factors.
- Tutorial level id: `L00_TutorialHill`, with its own waves (no region waves, no scaling).
- Fixed strings: button "Play tutorial", button "Change start", panel buff line "Gives {0}", owned line "Owned: {0}", colony line "Your colony: {0}", empty colony "Your colony: no buffs yet". Buff texts: "+25 Honeydew at start", "+3% tower damage", "+3% attack speed", "+10 Queen health" (boss: "+50 Honeydew at start", "+6% tower damage", "+6% attack speed", "+20 Queen health"). Colony parts: "+{n} Honeydew", "+{n}% damage", "+{n}% speed", "+{n} Queen health", joined with ", ", in that order, zero kinds left out.
- Teammate files touched (allowed under the temporary rule; name each in the devlog row and any PR): `Tower.cs`, `TowerTempo.cs`, `LevelPowerUps.cs`, `AlphaRunFrameBuilder.cs`. `Queen.cs` and `HoneydewWallet.cs` stay unchanged.
- Generated scenes and prefabs come from builders: change `WorldMapBuilder` / `AlphaRunFrameBuilder`, rerun, commit both. After any batch run revert unrelated `ProjectSettings` and the two `Assets/Settings` URP assets.
- Commit trailer: `Co-Authored-By: <the committing model> <noreply@anthropic.com>`. Update the existing devlog row (keep it near 300 characters) rather than adding a second one.

## Review Focus

1. **Frenzy during a buffed battle.** Frenzy ending must return attack speed to the campaign base, not to 1, and Frenzy must still double on top. Test in Task 2.
2. **Meadow from the Home buttons right after a buffed map battle.** Damage and speed factors must be neutral, Honeydew and Queen untouched. Test in Task 3.
3. **Restart in a buffed battle.** The reloaded level gets the same buffs once, not twice (Honeydew 325 not 350 with one +25 hex). Test in Task 3.
4. **Old save whose start was claimed by the old `ChooseStart`.** Loads straight into campaign mode, never back to the tutorial. Test in Task 4.
5. **Tutorial lost, then "Change start".** The old start is forgotten, no hex is owned, the save reflects it. Test in Task 4.

---

### Task 1: Buff data and totals

**Files:**
- Create: `Scripts/HexBuffKind.cs`, `Scripts/HexBuffData.cs`, `Scripts/BuffTotals.cs`, `Scripts/HexBuffs.cs`
- Modify: `Scripts/MapLayout.cs` (`HexEntry` gains `public HexBuffData Buff;`), `Scripts/WorldMapStrings.cs` (the fixed strings above)
- Test: `Tests/EditMode/WorldMap/HexBuffsTests.cs`

**Interfaces:**
- Produces: `public enum HexBuffKind { StartingHoneydew, TowerDamagePercent, AttackSpeedPercent, QueenHealth }`; `[CreateAssetMenu] public class HexBuffData : ScriptableObject { public HexBuffKind Kind; public int Amount; public Sprite Icon; public string DisplayText; }`; `[Serializable] public struct BuffTotals { public int Honeydew; public int DamagePercent; public int SpeedPercent; public int QueenHealth; public bool IsEmpty { get; } public float DamageFactor => 1 + DamagePercent/100f; public float SpeedFactor => 1 + SpeedPercent/100f; public static BuffTotals None; }`; `public static class HexBuffs { static BuffTotals Sum(MapLayout m, ICampaignView s); static BuffTotals Add(BuffTotals t, HexBuffData b); static string ColonyLine(BuffTotals t); }`.

- [ ] **Step 1: Write failing tests**
  - `Sum_NothingOwned_IsEmpty`
  - `Sum_TwoDamageHexes_Gives6Percent` (two owned +3 hexes -> `DamagePercent == 6`, `DamageFactor` 1.06 ±0.0001)
  - `Sum_IgnoresUnownedAndNullBuffs` (owned start with null buff, one unowned +25 hex -> empty)
  - `Sum_BossAssetCountsItsOwnAmount` (owned boss +50 Honeydew -> 50)
  - `ColonyLine_Empty` == "Your colony: no buffs yet"
  - `ColonyLine_MixedKinds_OrderedAndZeroOmitted` (Honeydew 50, Damage 6, Queen 10 -> "Your colony: +50 Honeydew, +6% damage, +10 Queen health")
- [ ] **Step 2: Run EditMode filter `HexBuffsTests`, expect FAIL** (types missing).
- [ ] **Step 3: Implement.** Build test layouts with `ScriptableObject.CreateInstance` and destroy them in `TearDown`.
- [ ] **Step 4: Run, expect PASS.**
- [ ] **Step 5: Commit** `feat(world-map): hex buff data and totals`.

### Task 2: Damage and attack-speed hooks in tower code

**Files:**
- Modify: `Features/Towers/Scripts/TowerTempo.cs`, `Features/Towers/Scripts/Tower.cs` (line ~103 `Damage`, line ~364 in `Attack`), `Features/PowerUps/Scripts/LevelPowerUps.cs` (lines ~114, ~214, ~299)
- Test: `Tests/EditMode/TowerTempoTests.cs` (extend), `Tests/EditMode/TowerDamageFactorTests.cs` (new)

**Interfaces:**
- Produces: `TowerTempo.CampaignFactor { get; set; }` (clamped ≥ 1, default 1), `TowerTempo.FrenzyFactor { get; set; }` (clamped ≥ 1, default 1), `TowerTempo.FireRateFactor` getter returns `CampaignFactor * FrenzyFactor`; its setter stays and writes `FrenzyFactor` (keeps existing callers and tests compiling). `Tower.DamageFactor` static `{ get; set; }` clamped ≥ 1, default 1; `public static float ScaledDamage(float baseDamage) => baseDamage * DamageFactor;` used by both `Damage` and the `Attack` line that reads `_damage`. Both statics reset to 1 in a `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` method (domain reload is off on this machine).

- [ ] **Step 1: Write failing tests**
  - `FireRateFactor_IsCampaignTimesFrenzy` (campaign 1.06, frenzy 2 -> 2.12)
  - `FrenzyEnding_ReturnsToCampaignBase` (campaign 1.06, set `FrenzyFactor` 2 then 1 -> `FireRateFactor` 1.06)
  - `CampaignFactor_ClampsBelowOne` (0.5 -> 1)
  - `ScaledDamage_UsesDamageFactor` (factor 1.06, base 10 -> 10.6 ±0.0001)
  - `DamageFactor_DefaultsToOne_AfterReset`
  - Every test's `TearDown` sets both factors back to 1.
- [ ] **Step 2: Run, expect FAIL.**
- [ ] **Step 3: Implement.** In `LevelPowerUps`, the three writes go to `TowerTempo.FrenzyFactor`.
- [ ] **Step 4: Run all EditMode tests, expect PASS** apart from the 10 known Indev failures (3 AudioManagerTests, 3 EnemySpawnerTests, 4 LevelAudioDirectorTests).
- [ ] **Step 5: Commit** `feat(towers): campaign damage and fire-rate factors kept apart from Frenzy`.

### Task 3: Battle hand-off carries buffs; applier; tutorial claim

**Files:**
- Modify: `Scripts/MapBattle.cs`, `Scripts/MapBattleResult.cs`, `Editor/AlphaRunFrameBuilder.cs` (add `MapBattleBuffs` beside `MapBattleResult`, same object)
- Create: `Scripts/MapBattleBuffs.cs`
- Test: `Tests/EditMode/WorldMap/MapBattleTests.cs`, `MapBattleResultTests.cs` (extend), `MapBattleBuffsTests.cs` (new)

**Interfaces:**
- Consumes: `BuffTotals` (Task 1); `TowerTempo.CampaignFactor`, `Tower.DamageFactor` (Task 2); `Queen.SetMaxHealth(double, bool)`, `Queen.MaxHealth`, `HoneydewWallet.Honeydew.Earn(int)`.
- Produces: `MapBattle.Begin(HexCoord target, RegionData region, bool isBoss, int step, BuffTotals buffs)` (the old 4-argument overload goes; update the one caller); `MapBattle.BeginTutorial(HexCoord start)`; `MapBattle.IsTutorial`; `MapBattle.Buffs` (`BuffTotals.None` for the tutorial and after `Clear`); `MapBattle.Active` true from either Begin until `Clear` (back it with its own flag). `public class MapBattleBuffs : LevelRunListener` with `public static void ApplyTo(HoneydewWallet wallet, Queen queen, BuffTotals t)` and `public static void ResetFactors()`. `MapBattleResult.Apply` claims `state.Start` when `MapBattle.IsTutorial`, else `MapBattle.Target`.

`Bind(run)`: if `MapBattle.Active && !MapBattle.IsTutorial`, set `Tower.DamageFactor = t.DamageFactor`, `TowerTempo.CampaignFactor = t.SpeedFactor`, then `ApplyTo(run.Wallet, run.Queen, t)`; otherwise `ResetFactors()`. `Unbind`: `ResetFactors()`. `ApplyTo` adds `t.Honeydew` with `Earn` (skipped at 0) and calls `SetMaxHealth(MaxHealth + t.QueenHealth, true)` (skipped at 0); null wallet or queen is skipped.

- [ ] **Step 1: Write failing tests**
  - `BeginTutorial_IsActive_HasNoPendingWaves_AndNoBuffs` (`Active`, `!HasPending`, `IsTutorial`, `Buffs.IsEmpty`, `TryConsume` false)
  - `Begin_CarriesBuffs_AndClearResetsThem`
  - `Apply_TutorialWin_ClaimsStart` (state with `HasStart`, start unowned -> owned after a won tutorial)
  - `Apply_TutorialLoss_ClaimsNothing`
  - `ApplyTo_AddsHoneydewAndQueenHealth` (wallet starting 300 + 25 -> 325; queen 100 + 10 -> max 110, current 110)
  - `ApplyTo_CalledOncePerFreshLevel_DoesNotStack` (a fresh wallet/queen pair, as after Restart, ends at 325 / 110 again)
  - `Bind_OutsideMapBattle_ResetsFactors` (factors set to 1.06 beforehand -> 1 after Bind with no active battle). Use a `LevelRun`-free seam if `Bind` needs one: an `internal static void ApplyForBattle(HoneydewWallet, Queen)` that `Bind` calls is fine.
- [ ] **Step 2: Run, expect FAIL.**
- [ ] **Step 3: Implement**, then extend `AlphaRunFrameBuilder` and rerun it (Build Run Frame), confirm its log shows `MapBattleBuffs present`.
- [ ] **Step 4: Run all EditMode + PlayMode, expect PASS** (known 10 aside).
- [ ] **Step 5: Commit** `feat(world-map): map battles carry buffs; tutorial win claims the start`.

### Task 4: Tutorial-pending mode on the map screen

**Files:**
- Modify: `Scripts/CampaignState.cs`, `Scripts/WorldMapScreen.cs`, `Scripts/MapSidePanel.cs` (second button "Change start", hidden unless shown; buff line; colony line)
- Test: `Tests/EditMode/WorldMap/WorldMapScreenTests.cs`, `CampaignSaveTests.cs` (extend)

**Interfaces:**
- Consumes: `MapBattle.BeginTutorial` (Task 3), `HexBuffs.Sum/ColonyLine` (Task 1).
- Produces: `CampaignState.ChooseStart` no longer claims; `CampaignState.TutorialWon => HasStart && Owns(Start)`; `CampaignState.ClearStart()` (HasStart false, Owned and BeatenBosses emptied). `WorldMapScreen.Mode` gains `TutorialPending`; `public static Mode ModeFor(CampaignState s, bool completeAndNotDismissed)` returns ChoosingStart / TutorialPending / Complete / Campaign in that order of checks (TutorialPending before Complete). `ActionFor` gains a `bool tutorialPending` parameter: in that mode the chosen start hex gets ("Play tutorial", true, "") and every other hex ("Locked", false, ""). `MapSidePanel.ShowRegion` gains `string buffLine` and `ShowColony(string line)`; `ShowSecondary(string label, bool visible)` plus `event Action SecondaryPressed`.

Behaviour: "Start here" -> `ChooseStart`, save, `MapBattle.BeginTutorial(start)`, `loader.LoadLevel("L00_TutorialHill")` (respect `loader.Busy`). In TutorialPending the start tile shows as chosen (reuse the highlight), statuses for other hexes are Unreachable, the secondary button "Change start" calls `ClearStart`, saves, refreshes. The colony line is refreshed in `RefreshAll` from `HexBuffs.Sum`. Attack passes `HexBuffs.Sum(_layout, _state)` into `MapBattle.Begin`.

- [ ] **Step 1: Write failing tests**
  - `ChooseStart_DoesNotClaim`
  - `ModeFor_StartChosenNotWon_IsTutorialPending_EvenWhenNothingAttackable`
  - `ModeFor_OldSaveWithOwnedStart_IsCampaign` (JSON from the current format with the start in `Owned` round-trips through `CampaignSave` and gives Campaign)
  - `ActionFor_TutorialPending_StartHexPlaysTutorial_OthersLocked`
  - `ClearStart_ForgetsStartAndOwned`
- [ ] **Step 2: Run, expect FAIL.**
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all EditMode tests, expect PASS** (known 10 aside).
- [ ] **Step 5: Commit** `feat(world-map): start square plays the tutorial before the map opens`.

### Task 5: Buff content, map visuals, rebuild and play check

**Files:**
- Modify: `Editor/WorldMapBuilder.cs`; generated `Features/WorldMap/Data/Buff_*.asset` (8), buff icon PNGs under the builder's art folder, `Map_Handmade.asset`, `Prefabs/Hex_Base.prefab` (icon child), `Scenes/WorldMap.unity` (panel buff line, colony line, Change start button); `Scripts/HexTile.cs` (show `Entry.Buff?.Icon`, hidden when null); `docs/AI_DEVLOG.md` (update the existing world-map row)
- Test: `Tests/EditMode/WorldMap/WorldMapContentTests.cs` (extend)

**Content (the builder's call, written down):** assets `Buff_Honeydew`, `Buff_Damage`, `Buff_Speed`, `Buff_Queen` and `Buff_*_Boss` with the exact amounts and texts in Global Constraints. Simple drawn placeholder icons in the map's existing art style (a drop, a sword, a chevron, a crown). Assign in `WriteLayout` by cycling the four normal kinds through non-start, non-boss, non-Moon hexes in a pattern that gives no hex a neighbour with its own kind where possible; boss hexes get the boss asset of a kind chosen by region (Garden Honeydew, Swamp Damage, Dunes Speed).

- [ ] **Step 1: Write failing content tests**
  - `EveryNormalAndBossHex_HasABuff_StartAndMoonHaveNone`
  - `BossHexes_UseDoubledAssets`
  - `AllFourKinds_AppearOnTheMap`
  - `MostNeighbours_HaveDifferentBuffKinds` (at least 80% of adjacent buffed pairs differ)
- [ ] **Step 2: Run, expect FAIL.**
- [ ] **Step 3: Implement the builder changes**, load data assets after opening the scene, run Build World Map (batch entry, which also rebuilds Home), revert unrelated settings.
- [ ] **Step 4: Run all EditMode + PlayMode, expect PASS** (known 10 aside).
- [ ] **Step 5: Scripted windowed play check** (reuse `B:\Scratch\Sandbox\hth-world-map-out\WorldMapPlayCheck.cs.txt` as the base, not committed):
  1. Fresh save -> Campaign -> Start here on Garden -> Tutorial Hill loads with its own waves.
  2. Force a tutorial win -> Back to map -> start owned, campaign mode, colony line "no buffs yet".
  3. Attack a +25 Honeydew neighbour, win -> colony line shows +25.
  4. Attack another hex -> wallet starts at base + 25; Restart -> still base + 25.
  5. Go Home -> Meadow from the level buttons -> base Honeydew, `Tower.DamageFactor` and `TowerTempo.CampaignFactor` both 1.
  6. Fresh save -> Start here -> lose the tutorial -> Change start -> back to choosing.

  Screenshots into `B:\Scratch\Inbox\hth-world-map\captures\round2\`: tutorial-pending map, campaign map with buff icons and colony line, side panel on a buffed hex.
- [ ] **Step 6: Commit** `feat(world-map): hex buffs on the map, colony total, tutorial start` with the rebuilt assets and the devlog row update.
