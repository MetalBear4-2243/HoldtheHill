# World Map: tutorial start and hex buffs (design addendum)

Date: 2026-11-20. Adds to `2026-11-20-world-map-design.md`. Branch `nilly/world-map` (worktree `B:\Scratch\Sandbox\hth-world-map`), head 8f32dee4.

## 1. Intent

Nilly played the map (Campaign works) and wants two changes:

1. **The start square triggers the tutorial wave.** Picking a start no longer claims it for free. "Start here" launches Tutorial Hill; winning it claims the start hex, and then the player can expand.
2. **Each owned hex gives a small general buff** that helps the player for the rest of the campaign run. Not kingdom-specific yet; kingdom buffs come later and should slot into the same shape.

Why: the tutorial teaches the game before the campaign opens, and buffs make spreading across the map feel like collecting, with a reason to choose one neighbour over another.

## 2. Her decisions (do not relitigate)

- Start square = Tutorial Hill battle; the win claims the start; then expansion opens.
- Each hex carries one general buff, shown on the hex (option B: each hex shows its own buff, not one buff for every hex).
- Build approach 1: one data asset per buff, hexes point at it, one applier at battle start.

## 3. Calls Claude made (she can change any)

- **Four buff kinds, small values:** +25 starting Honeydew; +3% tower damage; +3% attack speed; +10 Queen health (the Queen has 100).
- **Boss hexes give double** (a separate "x2" asset per kind, not a multiplier in code).
- **The start hex gives no buff**; winning the tutorial is its reward.
- **Buff placement is fixed per hex** in `Map_Handmade`, mixed so neighbours differ. A shuffled board can shuffle buffs later.
- **Buffs apply only to map battles.** The tutorial battle has none (nothing is owned yet). Meadow and Tutorial Hill launched from the old level buttons play exactly as before.
- **Buffs add up:** amounts of the same kind sum. Percentages add (two +3% = +6%), not compound.
- **The tutorial win shows nothing extra**: the normal result panel plus Back to map; the map then opens.
- **The colony total counts every owned hex**, boss hexes at their x2 value, whether or not that region's boss is beaten (owning the boss hex means it was beaten).
- **Losing the tutorial** claims nothing; the start stays chosen, and the side panel offers "Play tutorial" again or "Change start".

## 4. Behaviour

### 4.1 Tutorial start

- Choosing-start mode: hovering a start shows its region as now. The button reads **"Start here"**. Pressing it records the chosen start (saved) and loads `L00_TutorialHill` as a map battle with the **tutorial's own waves** (no region waves, no scaling).
- New mode between choosing and campaign: **start chosen, tutorial not won.** The start hex is highlighted as chosen but not owned; the panel shows "Play tutorial" and "Change start". No other hex is attackable.
- A win claims the start hex and saves; the Back to map button returns to a map in campaign mode.
- Restart in the tutorial replays it; Home / Back to map clears the hand-off, as for other map battles.
- An old save whose start is owned (made before this change) keeps working: its start counts as already won.

### 4.2 Hex buffs

- Every non-start, non-Moon hex has one buff. The hex tile shows the buff's small icon; the side panel shows the buff line ("Gives +3% tower damage"), and for an owned hex "Owned: +3% tower damage".
- A colony total line sits on the map (side panel or a corner strip): e.g. "Your colony: +50 Honeydew, +6% damage, +3% speed, +10 Queen health". Kinds with zero are left out; with nothing owned the line reads "Your colony: no buffs yet".
- At the start of every map battle (not the tutorial), the totals from owned hexes are applied:
  - **Honeydew:** the wallet starts with its starting amount plus the total; Restart resets to that same buffed amount.
  - **Tower damage:** every tower deals damage times (1 + total%). Applies to projectiles and ability damage that read `Tower.Damage`.
  - **Attack speed:** a campaign base fire-rate factor (1 + total%) that Frenzy multiplies on top of, so Frenzy ending does not wipe it. Back to 1 when the battle ends or a non-map level loads.
  - **Queen health:** max and current health raised by the total at battle start; Restart keeps it.
- A battle's own win claims the hex; its buff applies from the **next** battle on.

## 5. Shape of the code (approach 1)

- `HexBuffData` ScriptableObject (WorldMap feature): `Kind` (enum `HexBuffKind { StartingHoneydew, TowerDamagePercent, AttackSpeedPercent, QueenHealth }`), `Amount`, `Icon`, `DisplayText`. Eight assets: one normal and one boss (x2) per kind.
- `HexEntry` gains `HexBuffData Buff` (null for Start and Moon).
- `HexBuffs` (pure, testable): sums owned hexes' buffs into a `BuffTotals` value; formats the colony line.
- Hand-off: `MapBattle.Begin` carries the totals. A tutorial flavour (`BeginTutorial(start)`) carries no waves and no buffs; `TryConsume` then returns false and the spawner uses the level's own waves. `Active` must stay true for it (separate flag, since `Active` is `s_source != null` today), and the result claim for a tutorial win claims `state.Start`, not `Target`.
- One applier component lives in the persistent `UI.unity` beside `MapBattleResult` (added by `AlphaRunFrameBuilder`), not in the battle scene. It listens to `LevelRun.Started`, which fires after `Awake` on every load including Restart (Restart reloads the level scenes, so wallet and Queen are recreated). It **always** sets the factors: the map battle's totals when a non-tutorial map battle is active, otherwise damage x1, speed x1, no bonus, so a non-map level never inherits them. It also resets the static factors on `LevelRun.Ended`.
- Hooks in teammate files, each small and named in the PR:
  - `HoneydewWallet` (economy): probably none; the applier adds the bonus to the counter at `Started`. Add a wallet hook only if adding at `Started` shows on the HUD wrongly.
  - `Tower` (towers): a static damage multiplier applied in `Attack`, which reads the private `_damage` directly (projectiles and melee), and in `Damage` (read by `MineLayer` and `PoisonOnHits`). Tower cards keep showing base numbers.
  - `TowerTempo` (towers): `FireRateFactor` returns campaign base x Frenzy factor, so `Tower`, `MineLayer` and `TowerAttackAnimation` need no change. Check its existing tests.
  - `LevelPowerUps` (power-ups): its three `TowerTempo.FireRateFactor = 1f / 2f` writes go to the Frenzy part only, so Frenzy ending returns to the campaign base.
  - `Queen` (game flow): no change; the applier calls `SetMaxHealth(max + bonus, true)` at `Started`.
- `WorldMapScreen` / `MapRules` traps for the new mode: `ChooseStart` must stop claiming the start; `RefreshAll` must check "start chosen, not won" before `IsComplete` (with nothing owned, nothing is attackable, so it would show the Complete teaser); the chosen start hex needs its own status/action branch (today it is Unreachable and shows "Locked"). Old saves need no new field: start owned = tutorial won, start not owned = tutorial pending.
- `WorldMapBuilder` creates the buff assets and icons, assigns buffs in `Map_Handmade`, and adds the tile icon and colony line. Rerun it and the run-frame builder; commit both.

## 6. Non-goals

- Kingdom-specific buffs, buff choice screens, buffs in non-map levels, buff balancing beyond the starting values, shuffled placement.

## 7. Anti-goals

- Old level buttons (Meadow, Tutorial Hill) change behaviour.
- A buff leaks into a later non-map battle (static factors not reset).
- Frenzy ending removes the attack-speed buff, or the buff makes Frenzy weaker.

## 8. Left to the builder

- Icon art (simple placeholder icons are fine, matching the map's look).
- Exact panel wording beyond the lines above, and where the colony line sits.
- Which hex gets which buff, as long as neighbours are mixed and boss hexes carry the x2 assets.
