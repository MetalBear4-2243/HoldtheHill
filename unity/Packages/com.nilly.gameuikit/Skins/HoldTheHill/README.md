# Hold the Hill skin

The first skin for the kit: the pixel look from Nilly's earlier UI kit.

| What | Where it came from |
|---|---|
| `Sprites\*.png` (18) | Copied 2026-11-11 from the earlier kit (`UiKit\Sprites`, drawn by its `build_ui_sprites.py`). Import settings are set by `Assets\Editor\SkinSpriteImporter.cs` from the file name; do not set them in the Sprite Editor; `ArrowHover.png` was added 2026-11-20 by `tools\build_arrow_hover.py` (the arrow in the hover gold). |
| `Font\HoldTheHillPixel-Regular.ttf` | Copied 2026-11-11 from the earlier kit (built by its `build_pixel_fonts.py`). |
| `Font\HoldTheHillPixel-TMP.asset` | Generated from the TTF by `Assets\Editor\SkinFontBuilder.cs` (Tools > Game UI Kit > Build Skin Fonts). TextMeshPro font for uGUI: size 10, RASTER, 256x256 atlas, Point filter, 295 characters, static. |

The font asset is rebuilt in place by the menu item, so links to it survive a rebuild. The UI Toolkit font asset
and the `.tss` themes were deleted with that side after the tag `bakeoff-final` (2026-11-15).
