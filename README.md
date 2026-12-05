# KawneerDFM_VR

**Can the mill reach it?** A Meta Quest VR training prototype that teaches **DFM (design for manufacturability)** for CNC milling a Kawneer door frame. Built in Unity 6.

- **Zone 1 — CNC mill demo:** a 3-axis gantry mill machines a **1.183 m × 2.402 m** door frame lying flat, face up. The vertical spindle plunges straight down to make holes 1–6.
- **Zone 2 — 8-hole test:** the door stands upright and each hole glows in turn. Judge whether the top spindle can mill it: holes **1–6 yes**, holes **7–8 on the inside edge no**. A wrong answer flashes red and sends you back to the mill to watch again. All 8 right ends with "Passed! Good job!".

[![Watch the film on YouTube](Videos/KawneerDFM_VR_Thumbnail.jpg)](https://youtu.be/RcgKq4grViQ)

▶ **Watch:** [YouTube (1 min)](https://youtu.be/RcgKq4grViQ) · [Final film MP4](Videos/KawneerDFM_VR_Portfolio_v5_Final.mp4) · [Teaser (40 s)](Videos/KawneerDFM_VR_Teaser_v1.mp4)
📦 **Download:** [Release v1.0 — Quest APK](../../releases/tag/v1.0)

**Team:** Alex Lin · Caleb Messer · Shiho Nakamura — Georgia Tech · ME 8803 XR final project

---

## Contents

1. [Pick your path](#1-pick-your-path)
2. [Option A — Play it on a Meta Quest (no Unity, ~10 min)](#2-option-a--play-it-on-a-meta-quest-no-unity-10-min)
3. [Option B — Open and run the Unity project (~30–45 min)](#3-option-b--open-and-run-the-unity-project-3045-min)
4. [Build your own APK for the Quest](#4-build-your-own-apk-for-the-quest)
5. [Controls](#5-controls)
6. [Troubleshooting](#6-troubleshooting)
7. [Project structure](#7-project-structure)
8. [Tech and credits](#8-tech-and-credits)

---

## 1. Pick your path

| You want to… | Do this | You need |
|---|---|---|
| **Try the training** in a headset | [Option A](#2-option-a--play-it-on-a-meta-quest-no-unity-10-min) — install the ready-made APK | Meta Quest 2 / 3 / 3S / Pro, a USB-C cable, a PC or Mac |
| **See or change the scene** on your computer (no headset needed) | [Option B](#3-option-b--open-and-run-the-unity-project-3045-min) — open the project in Unity | Windows 10/11 or macOS, ~15 GB free disk, Unity 6000.3.24f1 |
| **Make your own Quest build** | Option B, then [section 4](#4-build-your-own-apk-for-the-quest) | Both of the above |

---

## 2. Option A — Play it on a Meta Quest (no Unity, ~10 min)

### A1. Turn on Developer Mode (one time)
1. Create (or join) a free developer organization at <https://developer.oculus.com/manage/organizations/create/> with the Meta account the headset uses.
2. On your phone, open the **Meta Horizon** app → **Devices** → select your headset → **Headset settings** → **Developer mode** → turn **On**.
3. Restart the headset.

### A2. Download the APK
Open the [Release v1.0 page](../../releases/tag/v1.0) and download **`KawneerDFM.apk`** (76 MB).

![Release page with the Quest APK](Docs/SOP/02_release_apk.png)

### A3. Install it (pick one)
- **Meta Quest Developer Hub (easiest):** install [Meta Quest Developer Hub](https://developers.meta.com/horizon/downloads/) (free, Windows/Mac), plug in the headset, put it on and choose **Allow USB debugging** → **Always allow from this computer**. In MQDH go to **Device Manager → Apps** and drag `KawneerDFM.apk` onto the window.
- **SideQuest:** install SideQuest, connect the headset, click the **Install APK** icon (box with an arrow) and pick `KawneerDFM.apk`.
- **adb (command line):** `adb install -r KawneerDFM.apk`

### A4. Launch
In the headset: **App Library** → filter dropdown (top right) → **Unknown Sources** → **Kawneer DFM Training**.
Stand in an open space, press **Start** on the welcome screen and follow the instructions.

---

## 3. Option B — Open and run the Unity project (~30–45 min)

This is everything needed to fully replicate the scene on another computer. All project content (scene, scripts, art, CAD-derived door, XR settings) is in this repo; Unity downloads the packages automatically.

### B1. Install Unity Hub and the exact Unity version
1. Install **Unity Hub**: <https://unity.com/download>.
2. Install **Unity 6000.3.24f1** (Unity 6.3 LTS). Fastest way: open <https://unity.com/releases/editor/archive>, find **6000.3.24f1** and click **Install (Unity Hub)**.
3. In the module list tick **Android Build Support** together with **OpenJDK** and **Android SDK & NDK Tools** (needed only for Quest builds, but recommended). Windows: **Windows Build Support (IL2CPP)** is optional.

> Already have Unity 6000.3.24f1 without Android? Unity Hub → **Installs** → **Manage** (gear) → **Add modules** → Android Build Support.

![Unity Hub Installs page showing 6000.3.24f1 with the Android module](Docs/SOP/03_hub_installs.png)

Using a different Unity version is not recommended: the project is set up and tested on **6000.3.24f1**.

### B2. Download the project
**Option 1 — ZIP (no Git needed):** on the repo page click the green **Code** button → **Download ZIP**, then unzip it.

![GitHub Code button and Download ZIP](Docs/SOP/01_download_zip.png)

**Option 2 — Git:**
```bash
git clone https://github.com/krakenx400-gt/KawneerDFM_VR.git
```

> **Tip (Windows):** unzip/clone to a **short path** such as `C:\Projects\KawneerDFM_VR`. Very long folder paths can cause Unity/Android build errors. The download is ~800 MB because it includes the videos in `Videos/`.

### B3. Add the project to Unity Hub
Unity Hub → **Projects** → **Add** ▾ → **Add project from disk** → select the `KawneerDFM_VR` folder (the one that contains `Assets`, `Packages` and `ProjectSettings`). Make sure the editor version column shows **6000.3.24f1**, then click the project to open it.

![Unity Hub — Add project from disk](Docs/SOP/04_hub_add_project.png)

The **first open takes 5–15 minutes**: Unity downloads the packages (XR Interaction Toolkit, OpenXR, XR Hands, URP…) and builds the `Library` folder. Later opens take under a minute. Wait until the progress bar in the bottom-right corner is gone.

### B4. Check the scene
The main scene **`Assets/Kawneer/Scenes/KawneerDFM.unity`** opens automatically. The **Hierarchy** should show `--- Managers ---`, `--- World ---` and `--- XR ---`, and the Scene view shows the factory with the CNC mill.

![Unity editor with the KawneerDFM scene open](Docs/SOP/05_unity_editor.png)

If you see an empty grey scene instead: **Project** window → `Assets/Kawneer/Scenes` → double-click **KawneerDFM**.

### B5. Press Play (no headset needed)
Press **Play** (or **Ctrl+P** / **Cmd+P**). With no headset connected, the **XR Interaction Toolkit simulator** turns on automatically and you see the welcome screen with two virtual controllers:

![Play mode with the XR simulator](Docs/SOP/08_play_mode_simulator.png)

- Move the simulated head and hands with the **mouse + WASD**; the simulator's on-screen panel (bottom-left) lists all its keys.
- Shortcut keys that always work in Play mode: **F5** = left screen button, **F6** = right screen button, **F7** = answer **YES**, **F8** = answer **NO**.
- To play it in a real headset from the editor, connect a Quest with **Quest Link / Air Link** before pressing Play (the simulator turns off automatically).

### The Kawneer menu
Project tools live under the **Kawneer** menu in the editor:

![Kawneer menu](Docs/SOP/06_kawneer_menu.png)

| Menu item | What it does |
|---|---|
| **Rebuild Scene** | Regenerates the whole scene from code (replaces manual edits) |
| **Setup → Switch To Android** | Switches the platform for Quest builds |
| **Setup → Configure Project Settings** | Re-applies XR / URP / Android settings if something was changed |
| **Setup → Import XR Samples** | Re-imports the XRI and XR Hands samples |
| **Restart Unity** | Restarts the editor (handy after the first package import) |
| **Capture Screenshots** (Play mode) | Saves 4K screenshots to `Screenshots/` |

---

## 4. Build your own APK for the Quest

1. Do Option B first, and enable **Developer Mode** on the headset ([A1](#a1-turn-on-developer-mode-one-time)).
2. **Kawneer → Setup → Switch To Android** (or File → Build Profiles → Android → **Switch Platform**). The first switch re-imports assets and can take several minutes.
3. Plug in the Quest with a USB-C data cable, put it on and accept **Allow USB debugging**.
4. **File → Build Profiles** → **Android** (marked *Active*) → **Run Device:** pick your Quest (click **Refresh** if it isn't listed) → **Build And Run**. Choose a file name such as `KawneerDFM.apk`.

![Build Profiles — Android, Run Device, Build And Run](Docs/SOP/07_build_profiles.png)

Unity installs and starts the app on the headset when the build finishes (first build: 5–10 minutes). The app also appears under **App Library → Unknown Sources**.

Already set in the project, no changes needed: OpenXR with the **Meta Quest** feature group, Oculus Touch + hand-tracking profiles, IL2CPP / ARM64, package name `edu.gatech.kawneerdfm`, and the `KAWNEER_READY` scripting define.

---

## 5. Controls

| Action | Controllers | Hand tracking |
|---|---|---|
| Press a screen button (Start, Replay Demo, Go to Test, **YES / NO**) | Point the controller **ray** at the button and pull the **trigger** | Poke the button with your index finger, or point and **pinch** |
| Move around | **Left thumbstick** (smooth locomotion) | Walk physically |
| Turn | **Right thumbstick** — 45° snap turn | Turn your body |
| Inspect holes | Walk, crouch, kneel and lean in real space | same |

- Travel between Zone 1 and Zone 2 is automatic (fade teleport); there is no free teleport.
- In Zone 2 you can move in a half-circle in front of the door, but never behind it.
- The welcome screen appears once; a wrong answer replays the demo without it. **Start Over** on the final screen returns to the welcome screen.

---

## 6. Troubleshooting

| Problem | Fix |
|---|---|
| Empty grey scene / Hierarchy has no `World` and `XR` | Open `Assets/Kawneer/Scenes/KawneerDFM.unity` (double-click it in the Project window). |
| Red errors right after the first open | Let the package import finish, then **Kawneer → Restart Unity**. Errors usually disappear after the restart. |
| Pink / magenta materials | **Kawneer → Setup → Configure Project Settings** (re-assigns the URP asset in `Assets/Kawneer/Settings`). |
| Console says "No headset – using the XR simulator" | Normal in the editor without a headset. |
| Quest not listed under **Run Device** | Use a data-capable USB-C cable, accept **Allow USB debugging** in the headset, click **Refresh**. Check that Developer Mode is on. |
| Build fails: Android SDK / NDK / JDK not found | Unity Hub → Installs → 6000.3.24f1 → **Add modules** → Android Build Support with OpenJDK and SDK & NDK Tools. |
| Build fails with "path too long" errors (Windows) | Move the project to a short path like `C:\Projects\KawneerDFM_VR`. |
| View starts at floor level or the world moves with your head | Hold the **Meta button** on the right controller to recenter; make sure the headset's boundary/floor is set up. |
| App isn't in the App Library | Look under the **Unknown Sources** filter. |
| No sound in the headset | Check the headset volume; audio is built in (no setup). |

---

## 7. Project structure

```
KawneerDFM_VR/
├─ Assets/
│  ├─ Kawneer/                 # all project-specific content
│  │  ├─ Runtime/
│  │  │  ├─ Core/              # GameFlow, RigTeleporter, ZoneBoundary/ZoneArea, ScreenFX, SoundBank, TrackingOriginFix
│  │  │  ├─ CNC/               # GantryCNC (3-axis motion), MillDemo (drilling program)
│  │  │  ├─ Door/              # DoorHoleData (8 holes from CAD), DoorHoles, HoleMarker (glow states)
│  │  │  ├─ Quiz/              # QuizController (questions, feedback, pass / fail, Start Over)
│  │  │  ├─ UI/                # InfoScreen, UIFactory (world-space screens)
│  │  │  └─ Util/              # MeshGen, DebugKeyboard (F5–F8), XRSimulatorGuard, POV/Cine recorders (editor only)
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
├─ Docs/SOP/                   # screenshots used in this guide
├─ Packages/                   # package manifest + lock file (XRI 3.7, OpenXR 1.19, XR Hands 1.10, URP 17.3)
├─ ProjectSettings/            # Unity 6000.3.24f1 project settings (XR, Android, URP)
├─ Screenshots/                # 4K renders of the app
├─ Videos/                     # final film, teaser, thumbnail, narration script
└─ README_KAWNEER.md           # detailed developer notes
```

More developer detail (game flow, where each feature lives, door geometry) is in [README_KAWNEER.md](README_KAWNEER.md).

![CNC mill and instruction screen](Screenshots/Kawneer_4_MillAndScreen.png)
![Zone 2 quiz](Screenshots/Kawneer_3_Quiz.png)

---

## 8. Tech and credits

Unity 6 (6000.3.24f1) · Universal Render Pipeline 17.3 · XR Interaction Toolkit 3.7 · OpenXR 1.19 (Meta Quest feature, Oculus Touch profiles, hand tracking) · XR Hands 1.10 · Input System.
Door geometry comes from the Kawneer STEP file (inches × 0.0254 → meters: 1.1827 × 2.4019 × 0.0572 m).

**Authors:** Alex Lin · Caleb Messer · Shiho Nakamura — Georgia Tech, ME 8803 XR.
Kawneer, Georgia Tech, Meta Quest and Unity names and logos belong to their respective owners; this is a student project.
