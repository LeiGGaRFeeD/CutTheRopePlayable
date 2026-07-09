# Cut The Rope — playable ad

Small Cut the Rope style playable built with Unity 6 (6000.3.9f1), URP 2D.

Swipe to cut the ropes and drop the candy into Om Nom's mouth. A win (or three misses) brings up the end card with a store CTA.

All sprites are generated from code at runtime, so the project has zero texture assets — the scene only contains a camera, a light and one Game object. Keeps the build small and the whole thing easy to read.

## Run

Open the project in Unity 6000.3.9f1, open `Assets/Scenes/Game.unity` and press Play.

## Build

Menu: **Build → WebGL Playable**, or from the command line:

    Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod PlayableBuilder.Build

The WebGL build lands in `Builds/WebGL` and then gets packed into a single self-contained `dist/index.html` — loader, wasm and data are inlined as base64. That file opens directly in a browser, no server needed.

Note: raw Unity WebGL doesn't fit the 2-5 MB caps of most ad networks; for production the usual route is exporting through Luna / Unity Playworks. The single-file packing here mirrors that delivery format.

## Structure

- `Assets/Scripts/Game.cs` — entry point: level setup, swipe input, retries
- `Assets/Scripts/Rope.cs` — rope = DistanceJoint2D + sagging line, cut detection against the swipe
- `Assets/Scripts/Candy.cs`, `OmNom.cs`, `Star.cs` — actors
- `Assets/Scripts/GameUI.cs` — tutorial hint, end card with CTA
- `Assets/Scripts/Art.cs` — procedural sprites (circles, rounded rects, star, gradients)
- `Assets/Editor/PlayableBuilder.cs` — WebGL build + single-file packing
