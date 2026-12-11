# Hold the Hill (team repo)

The rules for every AI tool are in `AGENTS.md`; this file only adds notes for Claude Code.

@AGENTS.md
@AGENTS.local.md

## Claude Code notes
- Open pull requests with `gh pr create --repo MetalBear4-2243/HoldtheHill --base Indev --head <branch>`. Branches live on the team repo; there is no fork since 2026-10-17.
- A push rejected with `GH007` means the commit carries a private email. Fix the repo's local `user.email`; don't change the global one.
- Levels are additive scene pairs: `Levels/<Level>/<Level>_Terrain` (tilemaps) + `<Level>_Gameplay`; `SceneLoader` in `Scenes/Bootstrap` loads the rest on Play. The listed levels are in `Core/Bootstrap/LevelCatalogue.cs`: Boot Camp (`L00_TutorialHill` "First Dig", `B2_KnowYourAnts`, `B3_WeatherTheHill`, `B4_RoyalDecree`) and `L01_Meadow`. `L10_Field` is the one shared battle scene for every World Map fight; the battlefield, waves and siege come from the fight request `CampaignSession` hands to `SceneLoader.LoadLevel`. The other screens are `Home` (the nest) and `WorldMap`. `Hill01` is the old template: its two scenes are still listed in Build Settings but unticked, so no player ships them and nothing loads them.
- **The builders are frozen (2026-12-08): scenes and prefabs are hand-edited assets now.** Edit them in the Editor and commit them; do not rerun a builder to change one. Every builder in `_Game/Editor` that writes a scene or a prefab (`BetaBuildAll` included) refuses to run unless overridden on purpose. Read `unity/Assets/_Game/Editor/BUILDERS_FROZEN.md` for the list, the data-only builders that are still fine, and the override.
- Teammate files this branch changes, by owner: `TEAM_FILES.md`.
