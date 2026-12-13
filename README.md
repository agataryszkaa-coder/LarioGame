# Clean Waters

VR kayak game for Meta Quest built with Unity.

## Required Unity Version
- **Unity `6000.3.24f1`** (everyone on the team must use this exact version).
- Required module: **Android Build Support** (OpenJDK + Android SDK & NDK).

## How to Open the Project
1. Install Git and Git LFS (`git lfs install`).
2. Clone the repository.
3. In Unity Hub, click **Add -> Add project from disk** and select the repository root folder.

## Project layout
- Unity project = the repository root (made from the Unity **VR template**: URP + OpenXR + XR Interaction Toolkit 3.5).
- All our own work lives in `Assets/_Project/` (Scripts, Data, Prefabs, Scenes, Materials, Tests…).
- Scenes:
  - `Assets/_Project/Scenes/Sandbox_Kayak.unity`: lake, kayak, paddle, 10 trash items (Phases 1–2).
  - `Assets/_Project/Scenes/Sandbox_Szymon.unity`: hello cube (Phase 0).
- Tuning lives in ScriptableObjects, **not** on components:
  `Assets/_Project/Data/KayakSettings.asset`, `TrashSettings.asset`, and `Data/Trash/Trash_*.asset`
  (one per trash kind, from the GDD Trash catalogue). Changes made to these while playing are kept.

## Dialogue and voices (Phase 3)
- **All texts** are in `Assets/_Project/Localization/Dialogue.csv`, columns `id, speaker, it, en, notes`.
  Edit it in Google Sheets / LibreOffice and export as CSV (UTF-8). Rows whose id starts with `#` are comments.
  `{0}` in a text is filled in by the game (e.g. "This time, {0} are enough").
- **Voice files**: put them in `Assets/_Project/Audio/Voice/IT` and `.../EN`, named `LINEID_IT.ogg` / `LINEID_EN.ogg`
  (e.g. `SEB_INTRO_01_IT.ogg`). Unity links them automatically. Mono, under ~8 s.
  A line without a recording still works: the subtitle just stays longer.
- *Clean Waters → Dialogue → Report Missing Recordings* lists the lines still to record.
- Speaker names and colours: `Assets/_Project/Data/DialogueDatabase.asset`. Timing (20 s repeat…): `Data/NarratorSettings.asset`.
- In code: `Narrator.Instance.Say("SEB_L1_START_01")`, `SayInstruction(id, shortRepeatId)`, `Localization.Get(id)`.

## Editor menu: Clean Waters → Setup
- **Apply Project Settings**: Android/Quest player settings, OpenXR features (Meta Quest + Touch controller profile on Android, Touch profile on Windows), 72 Hz physics, Project Validation "Fix All".
- **Build Sandbox Content**: (re)creates materials, trash types + placeholder prefabs, the `Kayak` prefab and both sandbox scenes.
  Settings and trash data assets are only created if missing (your tuning is safe). **Prefabs and sandbox scenes are overwritten.**

## Testing without a headset (Linux)
- Press ▶ in `Sandbox_Kayak`. With no headset the **XR Interaction Simulator** spawns automatically (fake hands on mouse + keyboard).
  On Linux, XR start-up is skipped on purpose (OpenXR has no Linux editor runtime).
- Desk keys for the kayak (the simulator uses most letters): **F1** stroke left, **F2** stroke right, **F3** both,
  **F4** back stroke left, **F5** toggle simple mode (thumbstick).
  Dialogue: **F6** repeat instruction (= B/Y), **F7** switch language IT/EN, **F8** restart the intro.
- Automated checks (EditMode: CSV/voice names; PlayMode: paddle, trash, narrator):
  *Window → General → Test Runner → EditMode / PlayMode → Run All*, or headless (Unity must be closed):
  ```
  Unity -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults results.xml
  ```

## Controls (Quest)
- Hold **both grips**: hold the paddle. Dip a blade and pull back to move. Paddling left turns right.
- Release a grip: aim line from that hand. Point at an outlined (yellow) item, **trigger** = pull it into the kayak.
- Simple mode (tick `simpleMode` in `KayakSettings`): left stick drives.
- **B or Y**: Sebastian repeats the current instruction.

## Testing on Meta Quest (macOS)
- Deploy and test on the headset using **Build And Run** (APK over USB-C) and **Meta Quest Developer Hub (MQDH)**.

## Git & Team Rules
- Work on one branch per phase/step (e.g. `phase0-setup`, `phase1-paddle`). Merge into `main` only after review and headset verification.
- Every asset file in `Assets/` has a matching `.meta` file — **always commit both**.
- Only one person edits a `.unity` scene at a time.
