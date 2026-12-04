# KawneerDFM_VR

A Meta Quest VR training prototype that teaches **DFM (design for manufacturability)** for CNC milling a door frame. Built in Unity. **Zone 1** demonstrates CNC milling on a **1.183 m × 2.402 m** door frame: a 3-axis gantry mill with a vertical spindle drills the holes while the trainee watches. **Zone 2** is an **8-hole quiz** where users judge which holes the top spindle can mill — holes **1–6 yes**, holes **7–8 on the inside edge no**. A wrong answer flashes red and sends the trainee back to the mill to watch the demo again; getting all 8 right ends with "Passed! Good job!".

**Videos:** [Portfolio cut (60 s)](Videos/KawneerDFM_VR_Portfolio_v2.mp4) · [Teaser (40 s)](Videos/KawneerDFM_VR_Teaser_v1.mp4) · [narration script](Videos/NARRATION.md)
**Try it on a Quest:** download `KawneerDFM.apk` from the [Releases](../../releases) page.

![CNC mill and instruction screen](Screenshots/Kawneer_4_MillAndScreen.png)
![Zone 2 quiz](Screenshots/Kawneer_3_Quiz.png)

## Authors

- Alex Lin
- Caleb Messer
- Shiho Nakamura

Georgia Tech · ME 8803 XR · Final Project

## Build and run

**Requirements**
- Unity **6000.3.24f1** with **Android Build Support** (OpenJDK + Android SDK & NDK tools)
- Meta Quest 2 / 3 / 3S / Pro with **Developer Mode** enabled
- USB-C cable (or Air Link for wireless debugging)

**Open the project**
1. Clone this repository.
2. Unity Hub → **Add → Add project from disk** → select the `KawneerDFM_VR` folder → open with **6000.3.24f1**.
   The first open takes a while (packages download and the Library folder is rebuilt).
3. Open `Assets/Kawneer/Scenes/KawneerDFM.unity` (it opens automatically on a fresh clone).

**Try it without a headset**
- Press **Play**. The XR Interaction Toolkit **XR simulator** turns on automatically when no headset is connected.
- Keyboard shortcuts in Play mode: **F5** = left screen button, **F6** = right screen button, **F7** = answer YES, **F8** = answer NO.

**Build for Meta Quest (Android standalone)**
1. **Kawneer → Setup → Switch To Android** (or File → Build Profiles → Android → Switch Platform).
2. Plug in the Quest and accept **Allow USB debugging** inside the headset.
3. **File → Build Profiles → Android → Run Device: your Quest → Build And Run.**

**Deploy the prebuilt APK** (from the Releases page)
- **Meta Quest Developer Hub:** Device Manager → *Apps* → drag the `.apk` onto the window, or
- **adb:** `adb install -r KawneerDFM.apk`
- In the headset: App Library → filter **Unknown Sources** → *Kawneer DFM Training*.

## Controls

| Action | Controllers | Hand tracking |
|---|---|---|
| Press a screen button (Start, Replay Demo, Go to Test, **YES / NO**) | Point the controller **ray** at the button and pull the **trigger** | Poke the button with your index finger, or point and **pinch** |
| Move around | **Left thumbstick** (smooth locomotion) | Walk physically |
| Turn | **Right thumbstick** — 45° snap turn | Turn your body |
| Inspect holes | Walk, crouch, kneel and lean in real space | same |

- Travel between Zone 1 and Zone 2 is automatic (fade teleport) — there is no free teleport.
- In Zone 2 you can move in a half-circle in front of the door, but never behind it.
- The welcome screen appears once; a wrong answer replays the demo without it.

## Project structure

```
KawneerDFM_VR/
├─ Assets/
│  ├─ Kawneer/                 # all project-specific content
│  │  ├─ Runtime/
│  │  │  ├─ Core/              # GameFlow, RigTeleporter, ZoneBoundary/ZoneArea, ScreenFX, SoundBank, TrackingOriginFix
│  │  │  ├─ CNC/               # GantryCNC (3-axis motion), MillDemo (drilling program)
│  │  │  ├─ Door/              # DoorHoleData (8 holes from CAD), DoorHoles, HoleMarker (glow states)
│  │  │  ├─ Quiz/              # QuizController (questions, feedback, pass / fail)
│  │  │  ├─ UI/                # InfoScreen, UIFactory (world-space screens)
│  │  │  └─ Util/              # MeshGen, DebugKeyboard (F5–F8), XRSimulatorGuard
│  │  ├─ Editor/               # scene builder, project setup, build stripping, screenshot tool (menu: Kawneer)
│  │  ├─ Scenes/KawneerDFM.unity
│  │  ├─ CAD/                  # door mesh generated from the Kawneer STEP file
│  │  ├─ Audio/                # spindle, cutting, ding / donk / pling, UI sounds
│  │  ├─ Shaders/              # Kawneer/Glow, Kawneer/ScreenFX (URP, single-pass instanced)
│  │  └─ Settings/             # URP asset
│  ├─ XFactory/                # factory environment art (racks, pallets, props, ambience)
│  ├─ Samples/                 # XR Interaction Toolkit + XR Hands samples (rig, hands, simulator)
│  └─ XR/, XRI/                # XR Plug-in Management / OpenXR and XRI settings
├─ CAD_Source/                 # door OBJ (meters) + quiz_holes.json (hole positions and axes)
├─ Packages/                   # Unity package manifest (XRI 3.7, OpenXR 1.19, XR Hands 1.10, URP 17.3)
├─ ProjectSettings/
├─ Screenshots/                # 4K renders used above
├─ Videos/                     # portfolio + teaser videos, narration script
└─ README_KAWNEER.md           # detailed developer notes
```

## Tech

Unity 6 (6000.3.24f1) · Universal Render Pipeline · XR Interaction Toolkit 3.7 · OpenXR (Meta Quest feature, Oculus Touch profiles, hand tracking) · XR Hands · Input System. Door geometry comes from the Kawneer STEP file (inches × 0.0254 → meters: 1.1827 × 2.4019 × 0.0572 m).
