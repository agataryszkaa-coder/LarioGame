# Clean Waters: Build Plan

This is the plan for the programming side (role **A**) of *Clean Waters*.
You write the code. I review it. Each step tells you **what** to build and
**how you know it works**, not the code itself.

How to use this file:
- Do the phases **in order**. Each phase ends with something you can play in the headset.
- Do not start a phase until the one before it is "done" (all its checks pass).
- When you finish a step, send me your scripts and I will review them.
- Phases 0 to 2 are written in small, detailed steps. Later phases are
  written as goals for now. When you get there, we will break them into small
  steps together. (Plans written too early go stale.)

---

## Part A: Words you need to know first

Think of Unity like a box of LEGO.

| Word | What it is (simple) |
|---|---|
| **Scene** | One "room" or "world" of the game. For example: the Lecco level, or the start screen. Saved as a `.unity` file. |
| **GameObject** | Any "thing" in a scene: the kayak, a bottle, the seagull, the sun, the camera. On its own it is an empty LEGO brick. |
| **Component** | A sticker you put on a GameObject to give it a power. A *Mesh Renderer* lets it be seen. A *Rigidbody* lets physics push it. **Your scripts are components too.** |
| **Transform** | The one component every GameObject has: where it is (position), how it is turned (rotation), and how big it is (scale). |
| **Hierarchy** | The list of all GameObjects in the scene. Objects can be inside other objects ("children"). A child moves when its parent moves. |
| **Inspector** | The panel that shows the components of the selected GameObject. You change numbers there. |
| **Prefab** | A saved "recipe" of a GameObject. Make a bottle prefab once, then put 10 copies into a level. Change the recipe, all 10 change. |
| **Script (C#)** | A text file with code. You attach it to a GameObject as a component. |
| **ScriptableObject** | A data file you create in the Project window, like a little form. Good for "the plastic bottle gives 10 coins and goes in Multileggero". No GameObject needed. |
| **Rigidbody** | A component that lets Unity's physics move the object with forces. |
| **Collider** | An invisible shape that says "this is how big I am for touching and hitting". |
| **Play Mode** | Pressing the ▶ button in Unity. The game runs inside the editor. Changes you make while playing are **thrown away** when you stop. |
| **Build / APK** | The real game file that gets installed on the Quest. |
| **XR** | Short for VR + AR. Unity's VR tools are called "XR something". |
| **XR Origin** | The GameObject that *is the player*: it holds the head camera and the two hands. |

Important script functions (Unity calls them for you):
- `Awake` / `Start`: run once when the object appears. Use them to get ready.
- `Update`: runs every frame (72 times a second on Quest). Use for input and visuals.
- `FixedUpdate`: runs every physics step. **All physics forces go here.**

---

## Part B: Big decisions (already made for you)

| Topic | Decision | Why |
|---|---|---|
| Unity version | The newest **Unity 6 LTS** that Unity Hub offers. Everyone on the team uses **exactly the same version** (for example `6000.x.yf1`). Write it down in the README. | LTS = "long-term support", the stable one. Different versions break each other's files. |
| Render pipeline | **URP** (Universal Render Pipeline) | The right choice for Quest: fast and simple. |
| VR system | **OpenXR** + **XR Interaction Toolkit (XRI) 3.x** | Unity's own official VR tools, lots of beginner tutorials, includes a laser pointer, UI pointing, grabbing, a simulator, and a comfort vignette. |
| Build target | **Android**, Meta Quest | Quest is an Android device. |
| Version control | **Git + GitHub + Git LFS** | 4 people on one project need a shared "save history". LFS handles big files (models, audio). |
| Texts and voice lines | **One spreadsheet (CSV)** with a line ID, Italian text, English text | P (story) can edit texts without opening Unity. IDs match the GDD (`SEB_INTRO_01`). |
| Cutscenes | Driven by code (step-by-step sequences), not Unity Timeline | Easier to review and change for a beginner. |
| Save game | A small JSON file on the headset | Simple, built-in tools. |

### How we work: two computers

- **Linux PC (you, no headset):** you write all the code and push it to GitHub.
- **Windows PC (has the Quest):** someone pulls your work and tests it in the
  headset with **Quest Link** (press ▶ in Unity and play straight in the
  headset, no build needed). This PC also makes the real builds (APK) for the Quest.

Rules that make this work:

1. **Never push broken code.** Before every push, on Linux:
   - the **Console has no red errors** (red = the code doesn't even compile,
     and the tester's whole project stops working), and
   - you pressed ▶ once with the **XR Device Simulator** (fake hands moved
     with mouse and keyboard, from XRI samples) and checked that the basic
     logic works: things appear, events fire, debug text changes.
     The simulator can't tell you how paddling *feels*. It can tell you that
     the code runs.
2. **Work on a branch, one branch per step** (for example `phase1-paddle`).
   The tester pulls that branch. When it passes, merge it into `main`.
   `main` must always work.
3. **Every push comes with a test note for the tester.** Copy the ✅ check of
   the step and add anything special ("open scene `Sandbox_Kayak`, paddle
   only on the left, does the kayak turn right?"). A template is in Part G.
4. **Tuning values live in a ScriptableObject** (for example `KayakSettings`),
   not only in fields on components. Why: changes made in Play mode on a
   component are **lost** when the tester presses stop, but changes to a
   ScriptableObject asset **stay**. So the tester can tune paddle strength
   in the headset and simply commit the asset back. This saves you many
   rounds of "try 1.5, no, try 2.0".
5. **Same Unity version on both PCs.** Exactly the same, including the last part.

---

## Part C: The roadmap

| Phase | Name | You can play... |
|---|---|---|
| 0 | Setup | An empty scene with a cube, on the Quest |
| 1 | The kayak | Sitting in a kayak, paddling around on a flat lake |
| 2 | Trash | Pointing at bottles and pulling them into the kayak |
| 3 | Sebastian talks | Lines with subtitles in IT/EN, repeat button |
| 4 | **One full level** (Lecco, grey boxes) | Arrive → collect → timer → sort → result → recap |
| 5 | Game memory and menus | Coins saved, lake map, unlocking, characters shop |
| 6 | Start and tutorial | Language choice, intro, 7 tutorial steps |
| 7 | The lake gets cleaner | Polluted / partial / clean looks, treasure rising, Lario wind and vibration |
| 8 | Levels 2, 3, 4 | Ferry wakes, currents and sinking glass, fog and breeze |
| 9 | Night interlude and Feast finale | The whole story start to end |
| 10 | Accessibility, sound, polish | Settings menu, simple mode everywhere, audio mix, speed checks |
| 11 | Extras (only if time) | Message bottles, lost paddles, night lake |

**Why this order?** The scariest question is "does paddling feel good in
VR?". So we answer it first (Phase 1). Then we build **one complete level with
grey boxes** (Phase 4) before making it pretty, because a full loop with
ugly boxes teaches you much more than one beautiful piece that does not
connect to anything.

---

## Phase 0: Setup

Goal: a grey cube floating in front of you on the Quest, built by you.

### Step 0.1 Install the tools

**On your Linux PC:**
1. Install **Unity Hub** (on Arch Linux: the `unityhub` package from the AUR).
2. In Unity Hub → *Installs* → *Install Editor* → pick the newest **Unity 6 LTS**.
3. Tick the module **Android Build Support** (with OpenJDK and Android SDK & NDK
   inside it). You won't build on Linux, but the project's target is Android,
   and without this module Unity keeps complaining when it opens.
4. Install an editor for C#: **VS Code** with the **Unity** extension, or
   **JetBrains Rider** (free for students/non-commercial). In Unity:
   *Edit → Preferences → External Tools* → choose it.

**On the Windows PC:**
1. Unity Hub + the **same** Unity version + Android Build Support.
2. The **Meta Quest Link** app (from Meta's website).
3. Git with Git LFS (for example GitHub Desktop, which includes LFS).

✅ Done when: both PCs show the same Unity version as installed.

### Step 0.2 Make the headset ready (on the Windows PC)
1. Make a Meta developer account (free) and an "organization".
2. In the **Meta Horizon** phone app → your headset → *Developer Mode* → on.
3. Plug the headset into the PC with a USB-C cable. Put it on. Say **Allow**
   to "USB debugging" (tick "always allow").
4. In the Meta Quest Link app: *Settings → General* → set **OpenXR Runtime**
   to Meta Quest Link (press "Set Meta Quest Link as active").
5. Connect the headset with Link (cable or Air Link) and check you see the
   Link home screen in the headset.

✅ Done when: the headset shows the Link home screen, and building to the
headset is possible (Unity's *Build Profiles → Run Device* lists the Quest).

### Step 0.3 Make the project
1. Unity Hub → *New project* → pick the **VR** template (it already contains
   URP, OpenXR and XR Interaction Toolkit). Name it `CleanWaters`.
2. *File → Build Profiles* (or *Build Settings*) → choose **Android** → *Switch Platform*.
3. *Edit → Project Settings → XR Plug-in Management*. There are **two tabs**
   and both matter:
   - **Android tab** (the real Quest build): **OpenXR** ticked; under OpenXR,
     feature group **Meta Quest Support** on; in *Interaction Profiles* add
     **Oculus Touch Controller Profile**.
   - **Windows/PC tab** (the monitor icon; this is what ▶ Play mode with Link
     uses): **OpenXR** ticked; in *Interaction Profiles* add **Oculus Touch
     Controller Profile** too. If you forget this tab, ▶ on the Windows PC
     shows nothing in the headset.
   - Open **Project Validation** and press **Fix All**. Repeat until it is empty
     or only shows things you understand.
4. *Project Settings → Player → Android*: set Company Name and Product Name.
   Check that *Texture Compression* is **ASTC**.

✅ Done when: Project Validation shows no red errors.

### Step 0.4 Team setup (do this before anyone else touches the project)
1. Make a GitHub repo. Add the official **Unity `.gitignore`**
   (from github.com/github/gitignore). The `Library/` folder must **never** be
   committed: it is a big cache Unity can rebuild.
2. Set up **Git LFS** for: `*.fbx *.blend *.png *.psd *.wav *.ogg *.mp3 *.tga *.exr`.
3. Check *Project Settings → Editor*: *Asset Serialization* = **Force Text**,
   *Version Control* = **Visible Meta Files**.
4. Write a short `README.md`: the exact Unity version, how to open the project.

Team rules (share with P, E, D):
- **Every file has a `.meta` partner file. Always commit both.** A missing
  `.meta` file breaks links in everyone's project.
- **Only one person edits a scene at a time.** Scenes merge badly. Put
  things into **prefabs** so people can work on separate files.
- Everyone has their own `Sandbox_Name` scene for experiments.
- Pull before you start. Commit small and often, with a clear message.

Folder layout (make it now):
```
Assets/
  _Project/            <- all our own stuff lives here
    Scripts/
      Core/            (game manager, save, settings, localization)
      Kayak/           (paddle, kayak movement)
      Trash/           (trash items, pickup, cargo)
      Sorting/
      Dialogue/
      UI/
      Level/           (level flow, timer, environment state)
      Effects/         (Lario, water)
    Data/              (ScriptableObjects: trash types, levels, characters)
    Prefabs/
    Scenes/
    Art/               (E's models, D's UI and textures)
    Audio/  Voice/IT/  Voice/EN/  Music/  SFX/
    Localization/      (the CSV file)
```

### Step 0.5 Hello cube (this tests the whole two-PC chain)
1. **Linux:** make a scene `Scenes/Sandbox_YourName`. Put in an **XR Origin
   (XR Rig)** from the XRI Starter Assets, and a cube 2 m in front of it.
   Also import the **XR Device Simulator** (Package Manager → XR Interaction
   Toolkit → Samples). Press ▶: the simulator lets you look around with the
   mouse and you see the cube. Push to a branch.
2. **Windows:** clone/pull, open the scene, headset connected with Link, press ▶.
3. **Windows:** also try one real build: *Build And Run* with the headset
   plugged in by USB.

✅ Phase 0 done when: the cube you placed on Linux is seen in the headset on
Windows, both with ▶ (Link) and as a real build, and it stays still when the
tester moves their head. **This is the moment the whole chain works. Celebrate.**

---

## Phase 1: The kayak

Goal: you sit in a kayak on a flat lake. You hold the paddle with both hands.
Paddling on the left turns you right. It feels calm, not sickening.

This is the hardest and most important part of the game. The GDD page "Paddle:
how it works" already has a very good design. We follow it.

### Step 1.1 A lake and a kayak (no code)
1. New scene `Sandbox_Kayak`. Add a big flat **Plane** for water (for example
   200 × 200 m) at height **y = 0**. Give it a blue material. Add a few big
   grey cubes far away as "mountains" so you can *see* that you move.
2. Make an empty GameObject `Kayak`. Inside it put a stretched cube as the boat
   body (about 4 m long, 0.6 m wide). Later E's model replaces the cube.
3. Move the **XR Origin inside the Kayak** (as a child), placed at the seat.
   Now when the kayak moves, the player moves with it.
4. On the XR Origin set *Tracking Origin Mode* to **Device** (good for seated
   play) and place the camera at a seated eye height (about 0.7 m above the seat).

✅ Done when: in the headset you sit in a grey boat on blue water, at a
comfortable height.

### Step 1.2 Kayak physics body
Add a **Rigidbody** to `Kayak`:
- *Use Gravity*: **off** (we do not simulate floating, the lake is flat).
- *Constraints*: **freeze position Y**, **freeze rotation X and Z**. Now it can
  only slide on the water and turn left/right. It can never flip over.
- *Interpolate*: **Interpolate**. ⚠️ Very important in VR: without this, the
  world looks jittery because physics and the screen tick at different speeds.
- In Unity 6, "drag" is called **Linear Damping** and "angular drag" is
  **Angular Damping**. Give both a small value to start.

✅ Done when: pressing ▶ does not make the kayak fall or move by itself.

### Step 1.3 Script: `KayakMover` (on the Kayak)
This script is the "boat brain". It does **not** know about paddles. It only
offers: "push me here, with this force". It also keeps the boat behaving like a boat.

What it must do:
1. Offer a public method like `AddPaddleForce(worldPoint, force)` that other
   scripts call. It uses `Rigidbody.AddForceAtPosition`.
   Because a blade on the side is off-centre, the same push also turns the boat.
   This is how "paddle left = turn right" happens **for free**.
2. In `FixedUpdate`: **kill sideways sliding.** Find how fast the boat slides
   to its own side (the boat's velocity in its *local* space, the X part), and
   remove most of it. Then it glides forward like a real kayak, not like a puck on ice.
3. In `FixedUpdate`: **cap the speed** (a max speed number) and **cap the turn
   speed** at about **30 degrees per second** (GDD comfort rule).
4. Has a `speedMultiplier` that the character stats will set later
   (Rune gentle, Bob strong). Use `[SerializeField]` numbers so you can tune
   them in the Inspector without changing code.

✅ Done when: a small temporary test (for example pressing a keyboard key calls
`AddPaddleForce` on the left side) moves the kayak forward and turns it right,
and it slows down by itself when you stop.

### Step 1.4 Script: `PaddleController` (holding the paddle)
1. Read both controllers: their position, and whether **grip** is held. Use
   XRI input actions (look at how the Starter Assets read grip) so it also works
   in the simulator.
2. When **both grips** are held: show the paddle model. Put its middle at the
   midpoint between the hands, and point it from the left hand to the right
   hand. Each blade tip sits a fixed distance past each hand. No physics grab,
   you just set the Transform every frame (GDD point 1).
3. When a grip is released: put the paddle resting across the kayak.
4. Do the paddle placement in `Update` (it is visual).

✅ Done when: in the headset the paddle follows your hands smoothly and does
not shake.

### Step 1.5 Script: `PaddleBlade` (one per blade tip) → the push
1. Each blade has a tip point (empty child GameObject at the tip).
2. The blade is **"in the water"** when the tip is below the water height
   (y = 0). Use a fixed number, not the wavy visual water, so it never flickers
   (GDD point 2).
3. In `FixedUpdate`, for a blade in the water:
   - blade speed = (tip position now − tip position last step) ÷ time step
   - subtract the kayak's own speed at that point (`Rigidbody.GetPointVelocity`)
   - keep only the flat part (set Y to 0)
   - push the kayak the **opposite** way at the tip position, through `KayakMover`.
4. **Ignore tiny movements** (a small threshold) so a shaking hand does not
   move the boat, **but** make sure a slow, weak stroke still gives a minimum
   push (accessibility, GDD point 6).
5. When a blade **enters** the water: a short vibration on that hand and a
   splash sound. This tells the player "your stroke counted".

Things I will check in review: forces only in `FixedUpdate`, no
`GetComponent` / `Find` calls every frame (cache them in `Awake`), numbers are
tunable in the Inspector, nothing allocates memory every frame.

✅ Done when: pulling the left blade back moves you forward and turns you right;
pushing it forward slows you / turns the other way (back stroke).

### Step 1.6 Simple mode (thumbstick)
A setting (just a checkbox for now) that switches to thumbstick control:
left stick forward = target speed, left/right = turn. Same speed and turn caps.
It should feed the **same** `KayakMover`, so there is only one "boat brain".

✅ Done when: with the checkbox on, you can drive around without the paddle.

### Step 1.7 Comfort
1. Add the **Tunneling Vignette** from XRI Starter Assets. It darkens the edges
   of your view while the boat turns. It helps against motion sickness.
2. Test in the headset for 5 minutes. Ask a friend to try. Note who felt sick.

✅ Phase 1 done when: 2–3 people (ideally one from the target group) can
paddle to a cube 30 m away and back, find it fun, and nobody feels sick.
**Tuning numbers here can take days. That is normal** (the GDD guesses 3–5 days).

---

## Phase 2: Trash

Goal: bottles float on the water. When near, they glow. Let go of grip, point,
click trigger, and the bottle flies into the back of the kayak.

### Step 2.1 Trash data: `TrashType` (ScriptableObject)
One data file per trash kind (8 kinds from the Trash catalogue). Fields:
an ID, Italian name, English name, the bin it belongs in (an **enum**:
Multileggero, Vetro, Indifferenziato, RAEE), card text IT/EN (or the line IDs
pointing into the CSV), coins, "years for summary" (with a way to say "not
counted" for RAEE), sinks or floats, and the 3D prefab.

Why: then P can change "10 coins" without touching code, and new trash = new data file, no new code.

### Step 2.2 `TrashItem` (on each trash prefab)
- Knows its `TrashType`.
- Bobs gently on the water (move up and down a little with a sine wave in
  `Update`). Not real physics: cheap and stable.
- Can show/hide an **outline** (start with something simple like turning on a
  glowing material; we choose the final outline method when we get there).
- States: floating → flying to kayak → stored. Keep it simple: an enum.

### Step 2.3 Autofocus
Find trash within **about 4 m** of the kayak and turn its outline on. Don't
check every object every frame against everything; checking a few times per
second is plenty.

### Step 2.4 Pointing and pulling (`TrashPicker`)
- When grip is **released**, show the XRI ray (aim line) from that hand.
- If the ray points at a trash item and the player clicks **trigger** once:
  the item flies (smooth movement over ~0.5 s) to a free spot in the back of the
  kayak and becomes a child of the kayak (so it moves with it), and stops
  being pickable.
- Tell the rest of the game "item collected" through an **event**
  (for example a C# `event` or `UnityEvent` named `OnTrashCollected`). The
  counter, coins, cards and Sebastian will all listen to this later. The picker
  should **not** know about the counter or the coins.

### Step 2.5 `KayakCargo`
Keeps the list of collected items (needed later at the sorting dock), and a
set of spots ("slots") in the back where items are placed.

✅ Phase 2 done when: you paddle around, collect 10 bottles and bags, and they
sit in the back of the kayak. A debug text shows "5 / 10".

---

## Phase 3 to 11: goals (we will split them into small steps later)

### Phase 3: Sebastian talks
- `Localization` loads the CSV and gives text for a line ID in the current language.
- `Narrator` plays one line at a time: voice clip + subtitle (speaker name in
  colour, max two lines). Lines wait in a queue. Remembers the last
  instruction for the **repeat** button (B/Y) and repeats it after 20 s of no
  action (GDD design rule).
- Audio file names: `SEB_INTRO_01_IT.ogg`, `SEB_INTRO_01_EN.ogg`. Missing audio
  must **not** crash: just show the subtitle longer. (You will build everything
  before the voices are recorded.)
- Agree with **P** on the CSV columns now: `id, speaker, it, en`.

### Phase 4: One full level (the vertical slice)
- `LevelData` (ScriptableObject): name, time limit, trash list, treasure, line IDs.
- `LevelFlow`: a simple **state machine**: Arrival → Collect → GoToDock →
  Sorting → Outcome → Treasure (if won) → Recap → Next/Retry. One state at a
  time, each state has "enter" and "exit". This is the spine of the game.
- Timer + HUD on the kayak deck (counter left, time + coins right). HUD is a
  **World Space Canvas** attached to the kayak, never glued to the face.
- Going to the dock: **fade to black, move the kayak, fade in**. Never move
  the player's view smoothly without them paddling (sickness).
- Sorting dock: 4 bins with colour + icon + word. Pick up an item (XRI grab),
  drop on a bin. Right → happy sound, lid flaps. Wrong → item floats back,
  hint line, after 2 wrong tries the right bin glows.
- Outcome calculator: a plain C# class with no Unity parts, so it is easy to
  test (input: collected, total, first-try correct; output: Clean / Partial / Polluted).
- Recap board: the biggest "years" number from the items collected.
- Mini-map: a second top-down camera that draws only icons, into a small
  texture shown on the bow. Its height comes from the character's stat later.

### Phase 5: Game memory and menus
- `GameManager` that survives scene changes (`DontDestroyOnLoad`).
- `SaveData` as JSON in `Application.persistentDataPath`: language, coins,
  bought characters, upgrade levels, finished levels, treasures, best scores,
  settings, current retry target per level.
- Coins (only from trash, practice area gives none after the first items).
- Lake map: top-down view, 4 areas (open / locked / finished), preview card
  on hover, trigger to load the level.
- Characters screen: 3 characters (`CharacterData` ScriptableObjects), buy,
  upgrades (100 coins per step, max 6), spinning model.

### Phase 6: Start and tutorial
- Scene 0: fade in, language panel, voice says both languages.
- Scene 1: wait for ~5 s of looking around, logo rises, Sebastian lands, lines.
- Tutorial: 7 steps as a small step list (each step: show goal, say line,
  wait for condition, next). Skip with B.

### Phase 7: The lake gets cleaner
- `EnvironmentState`: one number per area (polluted → partial → clean) that
  changes sky colour, water colour, fog, birds/people on/off, sounds.
- Changes **add up** across levels (saved).
- Treasure rises from the water after a won level.
- `LarioEffect`: one reusable effect = wind sound + particle gust + ripple
  ring + controller vibration that rises and fades. With a strength/length
  setting so each Lario moment is "a little longer". Skipped if haptics are off.

### Phase 8: Levels 2–4
- Varenna: a ferry on a path; its wake pushes nearby floating trash.
- Como: current zones (push kayak and items gently), glass sinks over 60 s
  with orange outline, rises again after 30 s.
- Colico: 3 fog patches (outlines glow through), a breeze slowly turns the kayak.
- All of these must have an "off" setting from the accessibility menu.

### Phase 9: Interlude and finale
- Night interlude (once, skippable after first time, replayable from map).
- Feast: four stands, point at each, Sebastian's lines, the big Lario moment, credits.

### Phase 10: Accessibility, sound, polish
- Settings menu: simple mode, auto-paddle, waves on/off, haptics on/off,
  subtitle size S/M/L, volume sliders (voice / music / effects), music ducks
  under voice.
- **Speed check on Quest**: must hold **72 frames per second**. Few lights,
  baked lighting, low-poly, no heavy post-processing. Use the Unity
  **Profiler** connected to the headset.
- Playtest with the target group, tune timer and coin numbers.

### Phase 11: Extras (only if there is time left)
Message bottles, lost paddles + golden skin, night lake.

---

## Part D: What the other team members must give you, and when

| Needed by | From | What |
|---|---|---|
| Phase 1 | E | Kayak model and paddle model (can be simple). **1 Unity unit = 1 metre.** Pivot (origin point) in a sensible place. Export as FBX. |
| Phase 2 | E | The 8 trash models. Low-poly (aim for under ~1,000 triangles each). |
| Phase 3 | P + D | The dialogue CSV with all line IDs. Placeholder voice recordings are fine. Audio: `.ogg` or `.wav`, mono for voices. |
| Phase 4 | D | HUD icons, bin icons and colours, card layout. |
| Phase 4 | E | Bins, dock. Lecco greybox layout from P. |
| Phase 7 | E + D | Treasure models, sky/water colours for 3 states. |

---

## Part E: Questions the GDD leaves open (the team must decide)

These change the code, so please answer them **before Phase 4**. None of them
block Phases 0–3.

**Decided (Phase 4):**
- Q1: sorting accuracy counts **first-try** correct answers only.
- Q2 + retry rule: *collect score* = collected ÷ **target** (target = all items on the
  first try, minus 1 per failed try, never below half). *Sort score* = first-try correct ÷ collected.
  **Clean** = both ≥ 80 %, **Polluted** = either < 50 %, otherwise **Partial**.
  **Won (treasure + next level) = Clean or Partial.** Code: `Level/OutcomeCalculator.cs`.
- Q6: mini-map lies **on the bow**.
- Still open: Q3 (Bob nutria/grebe line), Q4 (auto-paddle button), Q5 (snap turn).

**Decided by A in Phase 5 (change if the team disagrees):**
- The lake map is an overlay inside the level scene, not a separate scene. Fade, then the camera draws only the map.
- *Continue* and *Map* on the recap board both open the lake map. Buying a character also chooses it.
- Character bars: speed multiplier = 1 + 0.06 per step (max 1.3 at 6/6). Mini-map radius = 12 m + 7 m per step.
  The numbers live in `GameConfig`, so tune them after playtests.

**Decided by A in Phase 6 (change if the team disagrees):**
- The start is **one Unity scene**, `Intro` (GDD Scene 0 + 1 + 2), and it is also the practice area. Returning
  players skip from the language panel straight to practice, with the menus open.
- **Skip = hold B for 1.5 s**, because a short press of B already repeats the instruction (design rule).
- Step 6 does not wait for the 4 items: step 7 (menu buttons) follows right after Sebastian's line ("optional" in the GDD).
- Practice coins: the first 5 items collected in the practice area are paid (first one 50), counted in the save,
  so skipping the tutorial still lets you earn them, and replaying never pays twice.
- Head look-around: at least 5 s **and** 60° of head turning, or 12 s at most (for players who keep still).

**Decided by A in Phase 7 (change if the team disagrees):**
- The look of the **whole lake** (sky, water, fog, clouds) follows the total progress of all 4 areas, so it adds up
  ("after each level the whole lake keeps the improvement"). Local life (litter → bin, grebe) follows its own area.
- An area keeps its **best** result: replaying worse never makes the lake dirtier. Partly restored counts half.
- The treasure stays at the surface after it was found. Replays don't repeat the treasure lines, only the Lario echo.

**Decided by A in Phase 8 (change if the team disagrees):**
- One comfort switch, **waves on/off**, covers everything that moves the kayak by itself (ferry wake, currents, breeze).
  With waves off, only the trash moves. Glass sinking and fog have no off switch: they already have their GDD safety nets
  (glass comes back after 30 s; fog is light and never hides the mini-map).
- Currents and wakes are modelled as moving water (the kayak drifts with it); the breeze is a gentle turning push.
- Glass starts to sink after floating 20–50 s (random per item), so not all glass sinks at once.
- Como's lakefront lamps stay on once switched on (saved). Colico's fog comes back on replays (it is the level's challenge).
- Varenna's rank is still "Pescatore / Fisherman" from the GDD proposal: the team must confirm.

**Decided by A in Phase 9 (change if the team disagrees):**
- The night and the Feast are **scenes of their own**, loaded by Continue after the win (not cutscenes inside the level).
- The night plays after the **first** Como win only. The Feast plays after **every** Colico win (it is the ending),
  but after the first time it can be skipped to the credits.
- Skip = **hold B** (same as the tutorial). The night's replay is a **moon on the lake map**, shown once it was seen.
- The Feast waits 30 s for the stands, then goes on. Stands stay pointable during the credits, for fun.
- After the night, the player sees the map. Closing it leaves them on the still lake at dawn, and the bow buttons reopen it.
- **Not done yet (cheap to add later):** townspeople throwing cups in bins and waving, fish jumping, a real sparkle
  effect on the water (the `sparkle` slot on FeastFinale is empty), a quieter voice for Sebastian at night (that is in the recording).
- Credits show placeholder names: the team must fill `UI_CREDITS`.

**Decided by A in Phase 10 (change if the team disagrees):**
- Q4: auto-paddle uses the trigger too: **hold** it (0.3 s) to glide, a short **click** still picks trash.
- Q5: there is no stick turning at all (the starter rig's locomotion is off), so the view only turns with the head
  or with the kayak, smoothly, with the comfort vignette. That covers "snap turn only".
- Pause = the settings screen (Menu button or the gear under the mini-map). Settings take effect at once and are saved.
- One comfort vignette, our own (`ComfortVignette`), which the setting can switch off; the XRI tunneling vignette is removed.
- Hearing: important sounds flash a word above the deck (Wind, Seagull, Ferry, Sparkle). Always on, no setting.
- **Still to do on the Windows PC / with the team** (cannot be done on Linux):
  Profiler speed check on the Quest (dev build, read the `[Perf]` log lines), D's audio clips into the `(D)` AudioSources
  and `Level_*.asset → music`, playtest with the target group and tune timer + coin numbers in the data assets.

1. **Sorting accuracy is always 100%.** Wrong items can be retried until right,
   so "80% sorted correctly" would always pass. My suggestion: count only
   **first-try** correct answers.
2. **What exactly is a "won" level?** It gives the treasure and unlocks the
   next level. Is it "Clean" only, or also "Partial"? And how does it connect
   to the retry target ("this time, 9 are enough", which goes down by one each
   failed try, minimum half)? We need one clear rule.
3. **Bob is a nutria**, but Sebastian's line on the characters screen says
   *"Lo svasso è veloce"* (the **grebe** is fast). Which animal is it?
4. **Trigger is used twice:** pickup uses the trigger, and the auto-paddle
   setting says "glides while the player holds the trigger". Which button for auto-paddle?
5. **"Snap turn only"** in the comfort settings: the kayak itself turns
   smoothly when you paddle. I assume snap turn means "turning your view with
   the stick", and paddling turns stay smooth with the vignette. Confirm.
6. **Mini-map position:** the HUD section says "on the bow", the tutorial
   says "top left". Bow is better for VR (nothing glued to the face).

---

## Part F: How code review will work

Send me the scripts (or tell me the files) when a step is done. I will check:
1. **Does it do what the step asks?** (the ✅ checks)
2. **Bugs:** things that break in some situations (null references, wrong order).
3. **VR comfort and speed:** physics in `FixedUpdate`, smooth motion, nothing
   heavy every frame, no memory garbage every frame.
4. **Unity habits:** cached components, Inspector-tunable numbers, scripts
   doing **one job each**, events instead of scripts that know everything.
5. **Readability:** good names, short methods.

I will explain what to change and why, but I will not rewrite it for you.

Also send me the tester's notes when you have them: "it feels wrong" is often
a code problem I can find.

---

## Part G: Test note template (send with every push)

```
Branch:   phase1-paddle
Scene:    Assets/_Project/Scenes/Sandbox_Kayak
What's new: one or two sentences.

Please check:
[ ] ...the ✅ check from the plan...
[ ] ...anything special to try...
[ ] Console in Unity: any red errors or yellow warnings during play? (copy them)
[ ] Did anything feel uncomfortable or sickening?

Tuning (if needed): change values in Data/KayakSettings while playing,
write down the good ones or commit the asset.
```
