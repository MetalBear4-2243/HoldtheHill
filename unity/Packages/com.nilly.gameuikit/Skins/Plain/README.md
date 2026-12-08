# Plain skin

The second skin, made for the bake-off to measure what a skin swap costs (`docs\bakeoff\SPEC.md`, "Plain skin").
A placeholder: flat boxes and one-colour shapes, light background, dark text.

| What | Where it came from |
|---|---|
| `Sprites\*.png` (18) | Drawn 2026-11-11 by `tools\build_plain_skin.py` from the shapes of the Hold the Hill sprites: same file names and sizes, so `Assets\Editor\SkinSpriteImporter.cs` gives them the same slice borders. Run the script again to redraw them; `ArrowHover.png` comes from `tools\build_arrow_hover.py` (accent blue). |
| Font | None of its own. It uses the Hold the Hill font asset. |

The uGUI side has no file here: its skin is the `Plain` entry in `Assets\Editor\UGuiSkin.cs` and a scene built
from it.

Colours: text `#20262E`, dim text `#56606B`, title `#1F5FA8`, background `#E9E7E2`.
