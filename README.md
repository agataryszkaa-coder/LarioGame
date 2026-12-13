# Clean Waters

VR kayak game for Meta Quest built with Unity.

## Required Unity Version
- **Unity `6000.3.24f1`** (everyone on the team must use this exact version).
- Required module: **Android Build Support** (OpenJDK + Android SDK & NDK).

## How to Open the Project
1. Install Git and Git LFS (`git lfs install`).
2. Clone the repository.
3. In Unity Hub, click **Add -> Add project from disk** and select the repository root folder.

## Testing on Meta Quest (macOS)
- Deploy and test on the headset using **Build And Run** (APK over USB-C) and **Meta Quest Developer Hub (MQDH)**.

## Git & Team Rules
- Work on one branch per phase/step (e.g. `phase0-setup`, `phase1-paddle`). Merge into `main` only after review and headset verification.
- Every asset file in `Assets/` has a matching `.meta` file — **always commit both**.
- Only one person edits a `.unity` scene at a time.
