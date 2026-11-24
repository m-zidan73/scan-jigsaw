# Scan Jigsaw: notes for Claude

Unity 6000.4.9f1 (URP) project in `unity/`. All game code is in `unity/Assets/ScanJigsaw/`.

## Folders

- `Core/`: the cutter, in pure C# that runs on a worker thread (MeshData, seeds, regions, knobs, splitting, merging, thickening, `PuzzleCutter`).
- `Import/`: GLB/glTF loading (glTFast) and OBJ loading, plus normalisation into `ScanModel`.
- `Game/`:
  - session and builder;
  - camera rig;
  - interaction state machine and controller;
  - snap system, scatter layout, clue capture, sound hooks.
- `FX/`: shaders (`Piece`, `Ghost`, `Outline`), glow, ripple and highlight drivers, `FxMaterials.asset`.
- `UI/`: uGUI built in code (`GameFlow` owns the screens).
- `Editor/`:
  - `SceneBuilder` rebuilds `Scenes/Main.unity` and the material assets;
  - `CutPreview` renders PNGs to `.preview/` in batch mode.
- `Tests/EditMode`, `Tests/PlayMode`.

## Commands

- Tests: `unity test "<repo>\unity" --mode EditMode` and `--mode PlayMode`.
- Rebuild the scene, or render previews. Run these in batch mode without `-quit`; the methods exit by themselves:
  - `Unity.exe -batchmode -projectPath <repo>\unity -executeMethod ScanJigsaw.Editor.SceneBuilder.BuildAndExit`
  - `... -executeMethod ScanJigsaw.Editor.CutPreview.RenderPreview` (also `RenderScene`, `RenderSnapFrames`)

## Rules

- Keep Unity object APIs out of `Core`, so it stays safe on a worker thread. The one main-thread exception is `MeshDataUnity.ToMesh`.
- Lit shaders need `#pragma multi_compile _ _CLUSTER_LIGHT_LOOP` (Forward+).
- Dictionaries keyed by packed edge ids use `EdgeIdComparer`, and exact-position keys use `PositionComparer`. The default hashes collide badly.
- Keep the README credit line as it is.
