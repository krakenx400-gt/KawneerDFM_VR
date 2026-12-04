# Kawneer DFM Training (Unity 6000.3.24f1, Meta Quest)

## First open (one time, needs internet)
1. Unity Hub > **Add > Add project from disk** > select this `KawneerDFM_VR` folder > open with **6000.3.24f1**.
2. Wait. The project installs its packages by itself (XR Interaction Toolkit, OpenXR, XR Hands, URP, Input System).
   - If Unity asks *"enable the new Input System backends / restart?"* click **Yes**. Setup continues after the restart.
3. Setup then configures URP + OpenXR (Meta Quest, controllers, hand tracking), imports the XRI samples,
   builds the scene `Assets/Kawneer/Scenes/KawneerDFM.unity` and shows **"Kawneer setup complete"**.
4. It switches the build target to Android if **Android Build Support** is installed (Unity Hub > Installs > Add modules).

Progress messages all start with `[Kawneer]` in the Console.

## Run
- Headset: File > Build Profiles > Android > Run Device = your Quest > **Build And Run**.
- **Editor without headset (XR simulator):** the scene contains the XR Interaction Toolkit simulator. It turns on
  automatically when no headset is connected (and is removed from Quest builds / turned off with Quest Link).
  Use the simulator's on-screen help for its controls (move the head/hands with mouse + WASD, switch between
  controllers and hands, trigger/grip to press the screen buttons).
- Shortcut keys (always work in Play mode): **F5** = left screen button, **F6** = right screen button,
  **F7** = answer YES, **F8** = answer NO.

## Menu: Kawneer
- **Rebuild Scene** - regenerates the scene (replaces manual scene edits).
- **Setup > Run Full Setup Again / Configure Project Settings / Import XR Samples / Switch To Android**.

## Where things are
| What | Where |
|---|---|
| Game flow (welcome, instructions, demo, test, retry) | `Assets/Kawneer/Runtime/Core/GameFlow.cs` |
| CNC motion / demo program | `Runtime/CNC/GantryCNC.cs`, `Runtime/CNC/MillDemo.cs` |
| Quiz + explanations | `Runtime/Quiz/QuizController.cs`, `Runtime/Door/DoorHoleData.cs` |
| Hole glow (blue pulse / green / red) | `Runtime/Door/HoleMarker.cs` |
| XR simulator on/off logic | `Runtime/Util/XRSimulatorGuard.cs` |
| Teleport, play-area limits, red vignette | `Runtime/Core/RigTeleporter.cs`, `ZoneBoundary.cs`, `ScreenFX.cs` |
| Scene layout (positions, sizes) | `Assets/Kawneer/Editor/KawneerSceneBuilder.cs` |
| Sounds | `Assets/Kawneer/Audio` |
| Door mesh (from the STEP file) | `Assets/Kawneer/CAD/door_mesh.bytes`; OBJ copy in `CAD_Source/` |

## Door geometry
STEP units = **inch** (`CONVERSION_BASED_UNIT('inch')`), scaled x0.0254.
Size: 46.5625 x 94.5625 x 2.25 in = **1.1827 x 2.4019 x 0.0572 m**. The 8 quiz hole positions are in `CAD_Source/quiz_holes.json`.
