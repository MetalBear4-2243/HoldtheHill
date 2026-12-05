# Teammate files changed on nilly/skill-tree (need owner OK before PR)

Owner = authors of the file's history up to 468643f6 (`git log 468643f6 --format=%an -- <file>`), commit counts in brackets. nilly-ctrl is Nilly.

## Needs a teammate's OK

| File | Owner | What changed |
|---|---|---|
| unity/Assets/_Game/Features/GameFlow/Scripts/Queen.cs | Jason_Kimoto (1), nilly-ctrl (1) | max health reads through Stats in Awake; SecondChanceArmed holds the hill once at 25% health |
| unity/Assets/_Game/Features/UI/TowerCardScript/TowerCardUI.cs | 1103-Montgomery-Adam (3), nilly-ctrl (1) | cost label uses TowerPlacer.BuildCost and follows the free build token (Ant reads 0) |
| unity/Assets/_Game/Scenes/Bootstrap.unity | Jason_Kimoto (3), 1103-Montgomery-Adam (3), nilly-ctrl (3) | gains a SkillTreeBootstrap object (catalogue assigned) from SkillTreeDataBuilder; after any Alpha builder rerun of Bootstrap, rerun Tools/Hold the Hill/Skill Tree/Build Tree Data |
| unity/Assets/_Game/Scenes/UI.unity | nilly-ctrl (14), 1103-Montgomery-Adam (5), Jason_Kimoto (2) | gains a "Run Perks" object (RunPerks) under the canvas and the result panel's "Amber Earned" and "Amber Breakdown" lines, assigned to ResultPanel _amber and _amberBreakdown (SkillTreeBuilder) |

## Nilly's own (listed so the PR names every pre-existing file it touches)

| File | Owner | What changed |
|---|---|---|
| unity/Assets/_Game/Features/Towers/Scripts/Tower.cs | nilly-ctrl (13) | Range, Damage, ConeDegrees and NextUpgradeCost read through Stats; new TowerId; new RangeFor(towerId) (the placer's range preview); attack/targeting use them; new HitAny event and RaiseHitAny (melee hits and shots), shots launched with the tower as source |
| unity/Assets/_Game/Features/Towers/Scripts/TowerTempo.cs | nilly-ctrl (2) | FireRateFactor is backed by the frenzy source in Stats (same API) |
| unity/Assets/_Game/Features/Towers/Scripts/SapPuddle.cs | nilly-ctrl (1) | the Sap Ant's real slow: SlowMultiplier and the new SlowSeconds / SlowEffect() read SlowStrength and SlowDuration through Stats (no tower id); exactly the authored values with no modifier; SetSource(Tower) and ShouldCountHit: an enemy in the puddle raises HitAny on the source tower once per second (per-enemy timers in a reused dictionary) |
| unity/Assets/_Game/Features/Towers/Scripts/SlowAura.cs | nilly-ctrl (4) | slow strength/duration read through Stats; ScaledMultiplier returns the base untouched at factor 1. NOTE: no prefab or scene uses SlowAura (the Sap Ant slows through SapPuddle) |
| unity/Assets/_Game/Features/Towers/Scripts/PoisonOnHits.cs | nilly-ctrl (1) | poison damage/duration read through Stats |
| unity/Assets/_Game/Features/Towers/Scripts/MineLayer.cs | nilly-ctrl (4) | mine damage reads through Stats; lays mines with Arm(damage, id, this tower) so blasts count as hits |
| unity/Assets/_Game/Features/Towers/Scripts/Mine.cs | nilly-ctrl (2) | blast radius reads through Stats; Arm(damage, towerId), Detonate(delay), static AnyExploded and Live (Chain Reaction); Arm(damage, towerId, Tower source) overload: each blast victim raises HitAny on the source tower (nothing if it is gone) |
| unity/Assets/_Game/Features/Towers/Scripts/TowerPlacer.cs | nilly-ctrl (10) | new BuildCost(TowerData) and RefundFraction used by the card, affordability, charge, spent record and sell value; free build token (FreeBuildTokens, PlacementCost, UsesFreeToken, CostNow, CellSize) for Founding Swarm; range preview uses Tower.RangeFor with the card's id |
| unity/Assets/_Game/Features/Towers/Scripts/Projectile.cs | nilly-ctrl (8) | new Launch(target, damage, Tower source) overload that reports each hit and splash victim to the source tower; the old Launch forwards with null; a hit effect that is a SapPuddle gets the source tower (SetSource) |
| unity/Assets/_Game/Features/Economy/Scripts/Bounty.cs | nilly-ctrl (2) | bounty reads through Stats |
| unity/Assets/_Game/Features/Economy/Scripts/WaveReward.cs | nilly-ctrl (1) | wave reward reads through Stats |
| unity/Assets/_Game/Features/Economy/Scripts/HoneydewWallet.cs | nilly-ctrl (1) | starting honeydew reads through Stats |
| unity/Assets/_Game/Core/Bootstrap/LevelCatalogue.cs | nilly-ctrl (2) | LevelInfo.IsBossLevel and LevelCatalogue.IsBossLevel(id); Meadow is a boss level |
| unity/Assets/_Game/Core/Save/SaveData.cs | nilly-ctrl (3) | save v3 fields amber and ownedNodes |
| unity/Assets/_Game/Core/Save/SaveMigrations.cs | nilly-ctrl (3) | CurrentVersion 3; step 2 to 3 back-pays first-win and boss amber for completed levels; every upgrade drops duplicate owned node ids |
| unity/Assets/_Game/Features/Progression/Scripts/LevelProgressRecorder.cs | nilly-ctrl (2) | pays amber on both outcomes (counts waves cleared) through the pure Settle(...); exposes LastPayout and PayoutRecorded |
| unity/Assets/_Game/Features/UI/Scripts/Hud/ResultPanel.cs | nilly-ctrl (2) | optional amber and breakdown labels |
| unity/Assets/_Game/Features/UI/Scripts/Hud/UiStrings.cs | nilly-ctrl (10) | amber result strings and Amber Sky strings (NeededByCrownFormat names a hidden crown; CrownNameFormat "{0} Crown") |
| unity/Assets/_Game/Features/DebugTools/Scripts/DevConsole.cs | nilly-ctrl (2) | Amber +10, Amber +100 and Reset tree buttons; Reset save file and Reset kingdoms refresh the tree's stats |
| unity/Assets/_Game/Features/UI/Scripts/Home/HomeScreen.cs | nilly-ctrl (2) | Amber Sky button, amber counter and the Skill Tree Page open/close |
| unity/Assets/_Game/Features/UI/Scripts/Home/KingdomSelectPage.cs | nilly-ctrl (1) | amber counter on the kingdom page |
| unity/Assets/_Game/Editor/KingdomSelectBuilder.cs | nilly-ctrl (1) | builds the kingdom page's amber counter |
| unity/Assets/_Game/Scenes/Home.unity | nilly-ctrl (2) | gains the "Skill Tree Page" (Amber Sky), the title page's Amber Sky button and amber counter (SkillTreeBuilder), and the kingdom page's amber counter (KingdomSelectBuilder); Quit moves down one row to -320 |

## Rerun order

After any rerun of Tools/Hold the Hill/Alpha (home and levels, or run frame) or Kingdoms/Build Kingdom Select, rerun Tools/Hold the Hill/Skill Tree/Build Amber Sky Page; after any Alpha rerun of Bootstrap, also rerun Skill Tree/Build Tree Data.
