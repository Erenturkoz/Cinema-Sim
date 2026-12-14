---
name: asset-intake
description: Use when new or updated 3D models, textures or animations from the developer's Blender session are ready for Cinema Simulator, or when the developer says an asset is finished ("model hazır", "asset bitti", "bunu oyuna tak").
---

# Asset Intake

Source: `C:\Users\erenn\Claude\Blender\cinema` (another session owns it: read only). Copies live in `Game/Assets/_Project/Art/CinemaAssets/`.

1. **Read the delivery notes** in the source: `Customer/README.md`, `Props/README.md`. Sizes, pivots, positions and colliders there are requirements.
2. **Table.** Every asset name needs a line in the `VisualImporter` table (name, size, what it replaces). `unknown:` in the import report means the line is missing.
3. **Import** (close Unity and the game first). The `-File` form cannot pass the list, so use `-Command`:
   `powershell -NoProfile -ExecutionPolicy Bypass -Command "& ./tools/unity.ps1 -Method Cinema.Editor.VisualImporter.ImportFromCommandLine -ExtraArgs '-assetSource','C:\Users\erenn\Claude\Blender\cinema'"`
   `failed:` keeps the previous model. Compare the notes with the table first; if the model itself is wrong, tell the developer the exact measurement to fix in Blender.
4. **Wire** a new model in `Cinema.Editor` greybox code under the prefab's `Visual` child. Only looks change; colliders and scripts change only when the notes say so.
5. **Check** with `unity-check`: rebuild the scene, run both suites, then take `ScreenshotTool` pictures and look at them for floating, clipping, wrong facing and wrong colours.
6. Update the status in `docs/asset-listesi.md`, commit assets with their `.meta` files, and hand over with `playtest-build`.
