# Replacing a model without breaking its behaviour

This guide explains how to give any object in the game a new 3D model (kayak,
trash, props…) while keeping everything it does: moving, colliding, being
picked up, showing on the mini-map.

The short version: **behaviour lives on the root object; looks live on its
children. Swap the children, leave the root alone.**

---

## 1. The idea

In this project every gameplay object is built the same way:

```
Object root            ← Rigidbody, Collider(s), gameplay scripts   = WHAT IT DOES
├── visual child(ren)  ← MeshFilter + MeshRenderer, no collider     = WHAT IT LOOKS LIKE
└── other children     ← player rig, UI, mini-map icon, …           = leave as they are
```

The scripts talk to the **root** (its Rigidbody, its transform, its collider).
The visual children only render, so you can replace them with any model and
the object keeps working.

---

## 2. General steps (any model)

### Step 1: Find where the behaviour lives

1. Open the object's **prefab** (`Assets/_Project/Prefabs/…`), not a copy in a
   scene. Double-click the prefab to enter Prefab Mode. Changes there apply in
   every scene that uses it.
2. Select the root and look at the Inspector. You'll find the Rigidbody,
   colliders and scripts there.
3. Select each child. Children with **only** a `MeshFilter` + `MeshRenderer`
   (or a `SkinnedMeshRenderer`) are the visuals you'll replace.

### Step 2: Import the new model

1. Put the file in `Assets/_Project/Models/` (create the folder if needed).
   `.fbx`, `.blend`, `.png`, `.psd` and `.tga` go to Git LFS
   automatically, as set in `.gitattributes`. Make sure you ran `git lfs install` once.
2. Select the model and check its **Import Settings**:
   - **Model → Scale Factor / Convert Units**: 1 unit must be 1 meter. Drop the
     model into a scene next to a default cube (1 m) to check.
   - **Model → Import Cameras / Import Lights**: turn off.
   - **Materials → Extract Materials…** if you want to edit its materials.
   - **Rig**: leave on *None* for static objects like boats and trash.

### Step 3: Put the model under the root

1. Drag the model onto the **root** object in the Hierarchy, so it's a direct
   child of the root, not of another visual or of the player rig.
2. Give it the **same layer** as the visuals it replaces (see the table in
   section 4). Unity doesn't change a child's layer when you parent it.

### Step 4: Fit it to the old visuals

Use the old visual children as a template:

- **Position**: same centre and height as the old visuals.
- **Facing**: Unity's **forward is +Z** (blue arrow). The front of the model
  must point that way. Rotate the **model**, not the root.
- **Size**: about the same as the old visuals. Scale the **model**, not the
  root.

> Tip: if the model needs an offset or rotation, put it inside an empty child
> called `Visual` and move or rotate that object. The root's transform stays
> clean and the model is easy to swap again later.

### Step 5: Hide the old visuals

Untick the old visual children (checkbox next to their name in the Inspector),
test everything, and only then delete them.

### Step 6: Fix the colliders

- **Keep the root's collider.** That's what physics, pointing and pickups use.
  Resize it (`Center` / `Size` / `Radius`) if the new model is a different
  shape.
- **Remove colliders that came with the imported model.** A collider on a
  child of a Rigidbody becomes part of the object's physics shape, and it can
  also block hand-pointer raycasts.

### Step 7: Save and test

Save the prefab (Ctrl+S in Prefab Mode), open a scene that uses it, press
Play and check that it still moves, collides and gets picked up or pointed at.

### Shortcut: a single-mesh swap

If the new model is **one mesh**, you can skip steps 3–5: select the old visual
child, drag the new mesh into **MeshFilter → Mesh**, and set new materials on
**MeshRenderer → Materials**. The object, its position and its layer stay the
same. Only fix the scale and rotation if needed.

---

## 3. Example: replacing the kayak model

### How the kayak is built

`Assets/_Project/Prefabs/Kayak.prefab`:

```
Kayak                 ← Rigidbody, BoxCollider, KayakMover, paddle/input,
│                       sounds, cargo, menus…           (the behaviour)
├── Hull         cube 0.6 × 0.3 × 4 m at (0, 0.05, 0)       ┐
├── Bow Marker   cube at (0, 0.22, 1.75), shows the front   ├ visuals only
├── Seat         cube at (0, 0.22, -0.1)                    ┘ (layer: Default)
├── XR Origin    the player, seated at (0, 0.25, -0.1)
└── menus, mini-map, cargo slots, HUD…
```

`KayakMover` moves the **root** Rigidbody and keeps it flat on the water (it
freezes Y position and X/Z rotation). No script looks up `Hull`, `Seat` or
`Bow Marker`, so you can replace them safely.

### Steps

1. **Import** your kayak, e.g. `Assets/_Project/Models/Kayak.fbx`. Check that it's
   roughly 4 m long when placed next to a 1 m cube.

2. **Open** `Assets/_Project/Prefabs/Kayak.prefab` (double-click).

3. **Add** the model as a child of the root `Kayak`:
   ```
   Kayak
   ├── Visual            ← new empty object, position (0, 0, 0)
   │   └── Kayak (your model)
   ├── Hull / Bow Marker / Seat   ← will be disabled
   └── XR Origin …
   ```
   Keep the layer as **Default** (same as `Hull`).

4. **Align** the model (move/rotate/scale `Visual` or the model, never `Kayak`):
   - The **nose points to +Z**, where `Bow Marker` is. If the model faces sideways or
     backwards, set its Y rotation to 90, -90 or 180.
   - The **seat** of the model sits around **(0, 0.22, -0.1)**, just under the
     player at `(0, 0.25, -0.1)`. If the seat is off, the player will float
     above the kayak or sit inside the hull. In VR this is very noticeable.
   - The **waterline**: the root sits at water level, so the old hull went from
     about y = -0.1 to y = 0.2. Put the model so it looks like it floats at
     that height.

5. **Disable** `Hull`, `Bow Marker` and `Seat`. Keep `Bow Marker` if you
   still want the coloured front marker.

6. **Colliders**:
   - Select the root `Kayak` → **BoxCollider**. It's `Center (0, 0.05, 0)`,
     `Size (0.6, 0.3, 4)`. Change it to wrap your new hull (Edit Collider
     button shows the green box in the Scene view).
   - Delete any collider components on the imported model and its children.

7. **Save** the prefab, open `Assets/_Project/Scenes/Sandbox_Kayak.unity`,
   press Play and paddle around: the kayak should move, turn, hit the lake
   edges and pick up trash exactly as before. All 8 scenes that use the kayak
   (Intro, Level 1–4, Interlude, Finale, Sandbox) now show the new model.

8. Once everything works, delete `Hull`, `Seat` (and `Bow Marker` if unused).

---

## 4. Per-object notes

| Object | Prefab | Behaviour on the root | Visual children | Layer for the new model |
|---|---|---|---|---|
| Kayak | `Prefabs/Kayak.prefab` | Rigidbody, BoxCollider, `KayakMover`, paddle/input scripts | `Hull`, `Bow Marker`, `Seat` | Default |
| Trash | `Prefabs/Trash/Trash_*.prefab` | `TrashItem`, trigger SphereCollider (r = 0.3, for pointing) | `Model` | **Trash** |

Trash specifics:

- Replace only `Model`. **Don't touch `Minimap Dot`.** It's the mini-map icon,
  on the `MinimapIcons` layer.
- Set the new model and all its children to the **Trash** layer.
- `TrashItem` highlights all child renderers when focused (when its
  `Renderers` list is empty), so the new model highlights automatically.
- Keep the model small enough to fit inside the 0.3 m trigger sphere, or make
  the sphere bigger.
- Bottles and cans lie on their side (rotated 90° on Z) so they float flat.
  Do the same with your model.

---

## 5. ⚠️ Don't run "Build Greybox Content" after swapping

**Clean Waters → Setup → Build Greybox Content** rebuilds the kayak and trash
prefabs from code (`Assets/_Project/Editor/SandboxBuilder.cs`:
`BuildKayakPrefab`, `BuildTrashPrefab`). It puts the cubes and primitives
back and **overwrites your model swap**.

After you replace a model, either:

- don't run that menu item again, or
- update the builder so it loads your model instead of creating primitives.
  In `BuildKayakPrefab`, replace the three `Visual(PrimitiveType.Cube, …)`
  lines with something like:

  ```csharp
  var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Models/Kayak.fbx");
  var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
  model.transform.SetParent(kayak.transform, false);
  model.transform.localPosition = new Vector3(0f, 0f, 0f);   // your values from step 4
  model.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
  foreach (var c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
  ```

---

## 6. Checklist

- [ ] Edited the **prefab**, not a scene copy
- [ ] New model is a child of the **root**; root transform unchanged
- [ ] Model faces **+Z**, right size, right height
- [ ] Same **layer** as the old visuals
- [ ] Old visuals disabled/deleted
- [ ] Root collider resized; model's own colliders removed
- [ ] Tested in Play mode
- [ ] Won't be overwritten by **Build Greybox Content**
- [ ] Model file committed (it goes through Git LFS)
