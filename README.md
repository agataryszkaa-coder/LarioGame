# Clean Waters Project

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
  - `Assets/_Project/Scenes/Intro.unity`: language, intro, tutorial, practice (Phase 6), **first in Build Settings**.
  - `Assets/_Project/Scenes/Level1_Lecco.unity` … `Level4_Colico.unity`: the four levels (Phases 4 and 8, greybox).
  - `Assets/_Project/Scenes/Interlude_Night.unity`, `Finale_Feast.unity`: the story scenes (Phase 9).
  - `Assets/_Project/Scenes/Sandbox_Kayak.unity`: lake, kayak, paddle, 10 trash items (Phases 1–2).
  - `Assets/_Project/Scenes/Sandbox_Szymon.unity`: hello cube (Phase 0).
- Tuning lives in ScriptableObjects, **not** on components:
  `Assets/_Project/Data/KayakSettings.asset`, `TrashSettings.asset`, and `Data/Trash/Trash_*.asset`
  (one per trash kind, from the GDD Trash catalogue). Changes made to these while playing are kept.
  Level numbers and Sebastian's line IDs per level: `Data/Levels/Level_Lecco.asset`.

## How a level runs (Phase 4)
Arrival (fade in, Sebastian) → **Collect** (5 min, calm time bar, *Done* button on the deck) → fade to the
**sorting dock** → **Sorting** (one item at a time on the table; grab it and drop it in a bin, or point at a bin +
trigger; wrong bin = it comes back + a hint, after 2 wrong tries the right bin glows) → **Outcome** →
**Treasure** (won only) → **Recap board** (Retry / Continue).

Outcome rule (team decision, `OutcomeCalculator`):
- collect score = collected ÷ target, sort score = items right **on the first try** ÷ collected;
- **Clean** if both ≥ 80 %, **Polluted** if either < 50 %, otherwise **Partial**. Clean or Partial = won;
- not won → the next try needs one item less (never below half). Coins are always kept.

HUD on the deck: counter, time, coins. Mini-map on the bow (yellow dots = trash). Trash card on the right the first
time a kind is collected. Placeholder icons are named `Icon (D)` for D to replace.

## Game memory and menus (Phase 5)
- A **GameManager** starts by itself in every scene (you can press ▶ in any scene) and lives across scene loads.
  It loads `Assets/_Project/Resources/GameConfig.asset` (levels in order, characters, dialogue, stat tuning).
- **Save file**: JSON in `Application.persistentDataPath/save.json` (on Quest: `Android/data/<package>/files/`).
  It holds coins, language, finished levels, treasures, best scores, retry targets, characters + upgrades,
  trash already seen, settings. It is written right after every change. In code, everything goes through `GameSession`.
  *Clean Waters → Save → Delete Save* starts a new game, and *Show Save File* opens its folder. The tests use their own file.
- **Bow buttons** (next to the mini-map): **Characters** and **Lake map**. They appear only between levels,
  when the recap board shows. *Continue / Map* on the recap board also opens the lake map.
- **Lake map**: the screen fades, then a small Lake Como appears. Lecco is open from the start, and each won level opens the next.
  Point at an area to see its card (time, items, story, best score). Trigger on an open area loads it.
  Locked areas only say "Locked". Levels without a scene yet show "Coming soon".
  Technique: while the map is open, the head camera draws only the **Overlay** layer (map, hands, aim lines, subtitles, fade).
- **Characters**: Rune (free), Bob (180), Ada (400) in `Data/Characters/`. Each has two bars out of 6, and upgrades cost 100.
  Speed → `KayakMover.SpeedMultiplier` (push strength and top speed). Overview → mini-map radius.
  The numbers per bar step are in `GameConfig`. Placeholder models are in `Prefabs/Characters/` for E.
- New levels: `Data/Levels/Level_*.asset` (all 4 exist for the map). A level's `sceneName` must be in Build Settings.

## Start and tutorial (Phase 6)
- `Assets/_Project/Scenes/Intro.unity` is the **first scene** of the game (top of Build Settings): the headset starts here.
- **Scene 0**: fade in, the language panel (Italiano / English), the narrator says both. Point + trigger. The choice is saved.
- **Scene 1**: the lake is grey and still and the kayak does not move. After about 5 s of looking around, the logo rises
  in front of you, a gull cry plays, and Sebastian (greybox gull) lands on the bow and gives the mission.
  Then the **Lario hint** plays (ripple ring + soft vibration), and he hops onto the San Nicolò statue.
- **Scene 2, the tutorial** (`Intro/Tutorial.cs`, 7 steps: goal → line → wait → next):
  circle ahead → circle right → circle left → first bottle (point + trigger) → card + 50 coins →
  4 more items + the mini-map → the Characters / Lake map buttons. Glowing dots on the controllers show the
  grip (step 1) or the trigger (step 4). If the player does nothing for 20 s, Sebastian repeats the instruction.
- **Skip**: hold **B** for 1.5 s (a short press of B still repeats the instruction). A bar on the deck shows it filling.
- **Practice**: after the tutorial (or a skip), the area stays open for free practice: trash comes back slowly.
  Coins: the very first item gives 50, the next 4 their normal value, then nothing (no farming).
- **Returning players** (tutorial done) go from the language panel straight to practice, with the menus open.
- `LarioEffect` (on the kayak) is the one reusable Lario moment: the intro and every won level use it.

## The lake gets cleaner (Phase 7)
- **One number per area**: its best result so far (polluted → partly restored → clean), from the save.
  The whole lake = the 4 areas added up (0..1, partly restored counts half). A worse replay never makes it dirty again.
  Code: `World/EnvironmentState`.
- **Look**: `World/EnvironmentController` (one per scene) blends sky, water colour, fog, sunlight, ambient light and
  cloud cover between 3 looks in `Data/EnvironmentPalette.asset` (**D: tune the colours there**, it is never overwritten).
  At the start of a scene the lake shows its state at once. After a won level it blends slowly to the new look.
- **Life that comes back** (`World/ProgressFeature`, greybox marked `(E)`): on the Lecco side, the picnic litter on the shore
  goes away and the family uses a new bin (Lecco partly restored), a grebe surfaces near the kayak (Lecco clean), birds
  return (a quarter of the lake, more at 60 %), and a heron stands on the shore (half the lake). Bird song and church bells
  play with them once D adds the clips (empty AudioSources are ready).
- **Lake map weather**: a full cloud over unfinished areas, a thin one over partly restored areas, none over clean ones.
  Partly restored areas are a greyer blue.
- **Treasure**: it rises after the first win and then stays at the surface on later visits. Replays skip the
  "the lake gives something back" lines.
- **Lario moment** (`LarioEffect`, on the kayak): ripple ring, a gust of light particles, wind sound (D) and soft vibration.
  Each level's strength and length are in its `Level_*.asset`: intro 2 s, Lecco 2.5 s, Varenna 3 s, Como 3.5 s, Colico 4.5 s.
- **Preview without playing**: *Clean Waters → Lake State → Next Area → Partly Restored / Clean, Whole Lake Clean,
  Back To Polluted*. It works live during Play, or changes the save file outside Play.

## Levels 2–4 (Phase 8)
Scenes `Level2_Varenna`, `Level3_Como`, `Level4_Colico` (greybox, built by the builder, all in Build Settings).
Every level: kayak at the start facing the town, sorting dock on the right, treasure rising ahead of the dock.
- **Varenna** (12 items along the shore, first RAEE): colourful houses, Villa Monastero gardens.
  A **ferry** crosses about once a minute (`Hazards/Ferry`). Its wake pushes nearby trash a few metres away,
  and the mini-map shows where it went. Sebastian comments the first ferry and the first RAEE item (once per game).
  Treasure: a marble statue.
- **Como** (14 items, first glass and ceramic): Volta temple, seaplanes, the funicular.
  Two soft **currents** (`Hazards/CurrentZone`): arrows move on the water and on the mini-map, and they carry trash and the kayak.
  **Glass sinks** (`Hazards/GlassSinking`): after floating for a while it turns orange, sinks over 60 s, and can still be picked
  while sinking. At the bottom it is out of reach, and after 30 s it comes back up. Treasure: Volta's electric machine.
  After it has risen, point at it + trigger: sparks, and the lakefront lamps switch on one by one (they stay on).
  The Lario vibration rolls from the left hand to the right.
- **Colico** (16 items, all six kinds, the widest): beach, reeds, the fort on the hill, windsurfers.
  **3 fog patches** (`Hazards/FogPatches`) hide items from the eye, never from the mini-map. Outlined items glow through the fog.
  A light **breeze** (`Hazards/Breeze`) slowly turns the kayak. Winning blows the fog away. Treasure: a bronze cannon.
- **Comfort: waves on/off** (`ComfortSettings.WavesOn`, saved; switched in the Settings screen, Phase 10).
  Off = wakes, currents and the breeze never move or turn the kayak. Only the trash moves.
- Currents and wakes are "moving water": the kayak is carried along (sideways too), and paddling works on top.

## Night interlude and the Feast (Phase 9)
Two story scenes, `Interlude_Night` and `Finale_Feast` (built by the builder, in Build Settings). Scripts in `Scripts/Story`.
A level's `LevelData.afterWinScene` says which one plays when you press **Continue** after a win
(Como → the night, only the first time; Colico → the Feast, after every win). Seen = flag `SEEN_<scene>` in the save.
- **The night** (`NightInterlude`, ~90 s): night near Como, stars, moon, lakefront lamps. The kayak does not move.
  Sebastian lands on the bow and tells the legend. The Lario is only felt: wind, the ring of waves, brighter moonlight,
  soft vibration. Then three gusts toward Colico, each drawing a path of moonlight on the water (`MoonPath`).
  Dawn, then the lake map opens with Colico unlocked.
  The first time there is no skip. After that, **hold B** skips to the map. A **moon on the lake map**
  (between Como and Colico, `MapStoryMarker`) replays it once it has been seen.
- **The Feast** (`FeastFinale`): the kayak at the sunny Lecco shore (always the clean look), four stands with the
  treasures and a sign each, flags, townspeople walking. Sebastian lands. **Point at a stand + trigger**: he tells
  its story and the stand lights up. After all four (or 30 s): the kind lines, "Look over there", the big Lario
  (flags flutter, people cheer, the treasures glint, the longest soft vibration), the last lines. He flies off, the logo
  rises again, then the credits panel: **Play again** (lake map) / **Quit**. Hold B skips to the credits after the first time.
- Credits names are placeholders: edit `UI_CREDITS` in `Localization/Dialogue.csv` (`<br>` = new line).

## Accessibility, sound, polish (Phase 10)
- **Settings screen** (`Meta/SettingsScreen`, on the kayak): open it with the **Menu button** (left controller) anywhere,
  or the gear button under the mini-map. The game **pauses** while it is open (timer, Sebastian, the lake; picking trash,
  skipping and the repeat button wait too, `Core/GamePause`). Every change is saved at once (`Core/GameSettings`).
  - **Simple mode**: the left thumbstick drives, no paddle. Any face button (A/B/X/Y) repeats Sebastian's instruction.
  - **Auto-paddle** (tired arms): **hold** a trigger (0.3 s) and the kayak turns and glides toward the nearest trash, slowing
    down ~3 m in front of it. A short trigger click still picks trash, so both work with the same button (Q4).
  - **Waves and wakes**, **Vibration**, **Dark edges when moving** (comfort vignette, `Kayak/ComfortVignette`; the only
    vignette, the old XRI one is gone), **Subtitles S / M / L**, **Voice / Music / Effects** volume (6 steps), **Language**.
- **Sound mix** without an AudioMixer: every sound plays through `Core/SoundMix` on its channel (voice / music / effects),
  so its inspector volume is the maximum and the slider scales it. Loops (wind, water, ambience) follow the slider live.
- **Music** (`Core/MusicPlayer`, on the kayak): one loop per level in `Level_*.asset → music`, or the `sceneClip` on the
  kayak instance in Intro / night / Feast. It **ducks under the voice** automatically. No clip = silence.
- **Sound cues** (GDD "Audio"), empty AudioSources named `(D)` waiting for D's clips: pickup and coin (`Sounds` on the kayak),
  water lapping (loop), right / wrong bin, paddle splash, gull cry, Lario wind, ferry horn, treasure sparkle.
- **Hearing: visual flash** (`UI/SoundFlash`, above the deck HUD): important sounds also flash a word with a wave icon:
  *Wind* (every Lario), *Seagull* (Sebastian arrives), *Ferry* (it sets off), *Sparkle* (the treasure surfaces).
  Code raises them with `SoundCues.Raise(...)`, even before the clip exists.
- **Speed check**: development builds on the headset write a `[Perf]` line to the log every 10 s (fps, slowest frame,
  % of frames over the 72 Hz budget). Read it with MQDH or `adb logcat -s Unity`, next to the Unity Profiler.
  Rendering is the VR template's *Performance URP Config* (no HDR, MSAA 4×, 2.5 m shadows, no post-processing).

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
- **Build Greybox Content**: (re)creates materials, trash types + placeholder prefabs, the `Kayak` prefab (with HUD,
  cards, recap board, fade, mini-map, lake map, characters screen, Lario effect, controller hints), `Intro`,
  `Level1_Lecco` to `Level4_Colico` and both sandbox scenes, and sets the Build Settings scene list (`Intro` first).
  Settings, trash, level and character data assets are only created if missing (your tuning is safe).
  **Prefabs and these scenes are overwritten** — P: when you start dressing Lecco, save it under a new name first.

## Testing without a headset (Linux)
- Press ▶ in `Intro` (the start of the game: language, intro, tutorial), `Level1_Lecco` (full level) or `Sandbox_Kayak` (free paddling).
  To see the intro and tutorial as a new player again: *Clean Waters → Save → Delete Save* first. With no headset the **XR Interaction Simulator** spawns automatically (fake hands on mouse + keyboard).
  On Linux, XR start-up is skipped on purpose (OpenXR has no Linux editor runtime).
- Desk keys for the kayak (the simulator uses most letters): **F1** stroke left, **F2** stroke right, **F3** both,
  **F4** back stroke left, **F5** toggle simple mode (thumbstick).
  Dialogue: **F6** repeat instruction (= B/Y). In `Sandbox_Kayak` only: **F7** switch language IT/EN, **F8** restart the intro.
  In `Intro`: hold **F7** to skip the intro and tutorial (= hold B).
  **F9**: +100 coins (editor and development builds only, to test the shop).
  **F10**: open / close the settings screen (= Menu button). Hold **F11**: auto-paddle trigger (with auto-paddle on).
- Automated checks (EditMode: CSV/voice names, outcome rule; PlayMode: paddle, trash, narrator, whole Lecco level sped up):
  *Window → General → Test Runner → EditMode / PlayMode → Run All*, or headless (Unity must be closed):
  ```
  Unity -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults results.xml
  ```

## Controls (Quest)
- Hold **both grips**: hold the paddle. Dip a blade and pull back to move. Paddling left turns right.
- Release a grip: aim line from that hand. Point at an outlined (yellow) item, **trigger** = pull it into the kayak.
- Simple mode (Settings screen): left stick drives. Auto-paddle (Settings screen): hold a trigger to glide to the nearest trash.
- **Menu button**: settings and pause.
- **B or Y** (simple mode: any face button): Sebastian repeats the current instruction. **Hold B**: skip the intro and tutorial.
- Buttons (Done, Retry, Continue, card X, Characters, Lake map, map areas): point + **trigger**.
- Sorting dock: **grip** near the item on the table to pick it up, let go over a bin. Or point at a bin + **trigger**.

## Testing on Meta Quest (macOS)
- Deploy and test on the headset using **Build And Run** (APK over USB-C) and **Meta Quest Developer Hub (MQDH)**.

## Git & Team Rules
- Work on one branch per phase/step (e.g. `phase0-setup`, `phase1-paddle`). Merge into `main` only after review and headset verification.
- Every asset file in `Assets/` has a matching `.meta` file — **always commit both**.
- Only one person edits a `.unity` scene at a time.
