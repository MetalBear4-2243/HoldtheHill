# Almanac

An in-run reference list of every tower and enemy (bosses included). An **Almanac** button sits at the bottom left of the HUD and opens an opaque scrolling window, a quarter of the screen wide, along the left edge.

## Files
- `unity/Assets/_Game/Features/Almanac/Scripts/`
  - `AlmanacEntry.cs`: one tower or enemy (asset menu `Hold the Hill/Almanac Entry`).
  - `AlmanacCatalogue.cs`: the ordered list of entries the panel shows.
  - `AlmanacPanel.cs`: the button and the window; makes the rows from the catalogue at runtime.
  - `AlmanacText.cs`: the words, the stat formats and the show/hide rule (tested in `Tests/EditMode/AlmanacTextTests.cs`).
  - `AlmanacCategory.cs`: Tower or Enemy.
- `unity/Assets/_Game/Features/Almanac/Data/`: `AlmanacCatalogue.asset` and `Entries/` (one asset per tower and enemy).
- `unity/Assets/_Game/Editor/AlphaAlmanacBuilder.cs`: menu `Tools > Hold the Hill > Alpha > Build Almanac`.

## How it behaves
- Shown only while a run is being played, like the rest of the HUD: hidden on the home screen, while paused, and once the run is won or lost.
- Opening it does **not** pause the game. Clicks on the window do not place towers.
- The almanac is drawn above the rest of the HUD, so the open window covers the tutorial controls box and the tower card.
- Sections: **Towers** (by cost), then **Enemies** (bosses last, tagged BOSS).

## Each entry
| Field | Tower | Enemy |
|---|---|---|
| Name, icon, description | Read from its `TowerData`, unless filled in on the entry | Filled in by the builder; edit freely |
| Stats | Cost, read live from `TowerData` | Health, damage, speed, copied from the prefab by the builder |
| Personality | Written by hand; hidden while empty | Written by hand; hidden while empty |

## Changing it
- **Writing a personality or changing a description:** edit the entry asset in `Data/Entries/`. No rebuild needed.
- **After rebalancing an enemy:** rerun Build Almanac to copy the new stats (the enemy class keeps damage and speed private).
- **New tower or enemy:** a new `TowerData` in `Features/Towers/Data` is picked up by a rerun. A new enemy needs a line in `EnemySpecs` in the builder, or make an entry by hand in `Data/Entries/` and rerun to add it to the catalogue.
- **Size and position:** constants at the top of the builder (the HUD objects are only made when missing, so delete the Almanac object under HUD before rerunning); the window's look (colours, font sizes, icon height) is on the `AlmanacPanel` component.
