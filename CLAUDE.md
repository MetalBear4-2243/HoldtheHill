# Hold the Hill (team repo)

The rules for every AI tool are in `AGENTS.md`; this file only adds notes for Claude Code.

@AGENTS.md
@AGENTS.local.md

## Claude Code notes
- Open pull requests with `gh pr create --repo MetalBear4-2243/HoldtheHill --base Indev --head <branch>`. Branches live on the team repo; there is no fork since 2026-10-17.
- A push rejected with `GH007` means the commit carries a private email. Fix the repo's local `user.email`; don't change the global one.
- Levels are additive scene pairs: `Levels/<Level>/<Level>_Terrain` (tilemaps) + `<Level>_Gameplay`; `SceneLoader` in `Scenes/Bootstrap` loads the rest on Play. The listed levels are in `Core/Bootstrap/LevelCatalogue.cs`: Boot Camp (`L00_TutorialHill` "First Dig", `B2_KnowYourAnts`, `B3_WeatherTheHill`, `B4_RoyalDecree`) and `L01_Meadow`. `L10_Field` is the one shared battle scene for every World Map fight; the battlefield, waves and siege come from the fight request `CampaignSession` hands to `SceneLoader.LoadLevel`. The other screens are `Home` (the nest) and `WorldMap`. `Hill01` is the old template: its two scenes are still listed in Build Settings but unticked, so no player ships them and nothing loads them.
- Scenes and prefabs are written by builders in `_Game/Editor` (menus under `Tools > Hold the Hill`: Alpha, Beta, Boot Camp, Battlefields, Kingdoms, Skill Tree, World Map). Change the builder, rerun it, and commit both. `Beta > Build All` (`BetaBuildAll.cs`) runs them in the one order that works; `HudLayoutBuilder` is last and is the only builder that places HUD pieces. The builders read the level list from `Editor/LevelList.cs`.
- Teammate files this branch changes, by owner: `TEAM_FILES.md`.
