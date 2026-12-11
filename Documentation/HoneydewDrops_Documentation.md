# Honeydew Drops

A killed enemy has a chance (`DropChance`) to leave a **honeydew cluster** on the map. Clicking it adds 25 honeydew straight to the wallet and shows a rising "+25 Honeydew" popup. Built the same way as the power-up drops, without the slot.

Some clusters are **rotten honeydew**: the same sprite under a dark tint. Clicking one has a 1 in 3 chance to poison the supply, taking up to 100 honeydew (never below 0) with a red "Poisoned! -100 Honeydew" popup; otherwise it pays 25 like a good one. Leaving it alone is always safe: it fades away like any cluster.

## Files
- `unity/Assets/_Game/Features/HoneydewDrops/Scripts/`
  - `LevelHoneydewDrops.cs`: in each level's gameplay scene. Rolls a drop on each enemy death (and whether it is rotten), handles the click, pays or poisons the wallet.
  - `HoneydewCluster.cs`: the cluster on the map (bobs, fades over its last quarter of life, then disappears); `IsRotten` and the tint mark a rotten one.
  - `HoneydewPopup.cs`: the "+25 Honeydew" or "Poisoned! -100 Honeydew" text; made in code, no prefab.
  - `HoneydewDropSettings.cs`: the numbers (asset menu `Hold the Hill/Honeydew Drop Settings`).
  - `HoneydewDropRule.cs`: the drop, rot and poison rolls, the poison loss (capped at what is held), the pause rule and the popup texts (tested in `Tests/EditMode/HoneydewDropRuleTests.cs`).
- `Features/HoneydewDrops/Art/HoneydewCluster.png`: the cluster sprite.
- `Features/HoneydewDrops/Data/HoneydewDropSettings.asset` and `Prefabs/HoneydewCluster.prefab`: made by the builder.
- `unity/Assets/_Game/Editor/AlphaHoneydewDropsBuilder.cs`: menu `Tools > Hold the Hill > Alpha > Build Honeydew Drops`.

## How it behaves
- **Which deaths roll:** the same as power-ups, every `EnemyRegistry.EnemyDied`. The roll is separate from the power-up roll, so one kill can drop both. The cluster lands a little to the side (`Scatter`), and the power-up draws on top.
- **Clicks:** one map click does one thing (`MapClick`). Order: silverfish (-10), power-ups (-5), honeydew drops (-4), tower placer (0). A click on the HUD never collects. Clicking a cluster with a tower in hand collects it and does not build.
- **Rotten:** a dropped cluster is rotten on a second roll (`RottenChance`), so rotten ones are part of the drop rate, not extra. The poison roll (`PoisonChance`) happens on the click.
- **Pause:** while paused or after the run ends, clicks are ignored. Clusters stop ageing while paused because they run on game time.

## Tuning
Everything is on `HoneydewDropSettings.asset`: `DropChance` (code default 1/10), `Amount` (25), `Lifetime` (15 s), `Scatter`; for rotten honeydew `RottenChance` (1/4), `PoisonChance` (1/3), `PoisonLoss` (100) and `RottenTint`; and the popups' colours, size, time and rise. The click radius and bob are on the cluster prefab's `HoneydewCluster` component.

## The sprite
The source picture is 2048×2048. The builder sets its pixels per unit to the picture's own width (so the whole picture is 1 unit), shrinks the texture to 128 px with Bilinear filtering, and the prefab is scaled 0.75, so the orb shows at about 0.45 units, the size of a power-up drop. To swap the art, replace the PNG and rerun the builder.
