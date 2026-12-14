# EscapeWall — Assessment Demonstration Guide & Talking Points

> **Module:** MOD010308 Augmented Reality Development  
> **Project:** EscapeWall (`com.ARUNineOverZero.EscapeWall`, `bundleVersion: 0.4.0`)  
> **Target Engine / SDK:** Unity + AR Foundation `6.3.5` + ARCore `6.3.5` + URP + New Input System  
> **Purpose:** Use this on a second screen or printed out during your demonstration. Remember: **it is not a presentation** — *show* each feature working on device first, *explain* how/why briefly, and point to where it lives in the repo.

---

## 0. Urgent Pre-Demo & Submission Checklist

- [ ] **Tag the exact version you demonstrate:** Your latest git tag is `v0.3.10`, while `HEAD` (`9736e8f`) has your final version (`0.4.0` in `ProjectSettings.asset`). Create and push a tag for the exact commit you build from (e.g. `v0.4.0`) and **submit that exact tag** on Canvas (deadline: **14 Dec 2026, 14:00**).
- [ ] **On-screen version check:** The guide asks you to verify the version number on screen matches your tag. Double-check whether your build shows `0.4.0` on screen (if not, add a tiny `Application.version` label before your final tag, or note it clearly).
- [ ] **Repository root `README.md`:** There is currently no root `README.md` in the repository — consider adding one (or adapting the feature list and architecture sections below) before tagging so the marker can find every feature easily when checking your repo afterwards.
- [ ] **Device ready:** Charged, cool, **Do Not Disturb ON**, background apps closed, APK built from the tagged commit installed and tested. (Bring a second device if you support both phone and tablet.)
- [ ] **Room scouted:** Needs good lighting, a visually textured floor (avoid glossy/blank surfaces), and at least **3m × 3m** of clear space (`WallPlacerController._minSize = 3f`).
- [ ] **Fallback ready:** Unity open with `EscapeWall.unity` and the **XR Simulation Environment** (`com.unity.xr-content.xr-sim-environments`) practice room working, key scripts open in your IDE, plus a short phone screen recording as insurance.
- [ ] **Canvas submission items (by 14 Dec 2026 at 14:00):**
  1. Repository access (kept open through marking and moderation)
  2. Playable build (APK) matching the demonstrated tag (use **only your Student ID** in identifying filenames)
  3. Exact commit / tag / release demonstrated + brief launch instructions
  4. Canvas AI declaration (if AI made a substantive contribution)

---

## 1. On-the-Day Flow (Suggested Order)

1. **Introduce it (~1 min):** What *EscapeCube* is (a 2-player pass-and-play asymmetric AR escape room split by a virtual dividing wall in a real 3m × 3m room), who it's for, how you interpreted Adam's brief, and the biggest changes since Adam's playtest.
2. **Let Adam play from the very start:** Hand over the device immediately for scanning, floor placement, and entering Room 1. Play pass-and-play with Adam and **say as little as possible** — let your onboarding instructions and first-table tutorial do the talking.
3. **Walk through your Feature List (Section 2):** Take the device back and tick off every feature you want marked — always **Show first, Explain second**.
4. **Show the limits (Section 4):** Deliberately trigger or demonstrate wall clipping (`ARCameraInsideLock`), resetting the play area, hand-over/hatch rules, and item recovery. Explaining known limits is direct evidence for **LO2**.
5. **Fill the gaps (Section 5):** Cover approaches you tried and dropped, design trade-offs, and AI-assisted code (opening scripts only where helpful).
6. **Questions & final check:** Be ready to trace or tweak a small piece of code live. Before finishing, glance down your checklist and ask: **"Is there anything you haven't seen?"**

---

## 2. Feature Checklist (In Demo Order)

*Check each item off as you show it so nothing gets missed during pre-marking.*

- [ ] **1. Guided 4-Stage AR Room Setup & Anchoring** — `WallPlacerController.cs`, `SquareArea.cs`  
  *(Scan ≥ 3m × 3m + ≥ 4 scan anchors → tap ground height → tap corner A → live red/green 3m×3m preview → tap corner B → attach `ARAnchor` to `WorldRoot`)*
- [ ] **2. Physical Entry Trigger & Room Reveal** — `UnhideObjectAfterEntering.cs`, `TheWall.cs`, `GameManager.cs`  
  *(Walk into the play zone facing forward to reveal the room; asymmetric room-hiding based on which side of the wall the player is on)*
- [ ] **3. First-Table Key & Padlock / Wall Key Socket Mini-Tutorial** — `PhysicalItem.cs`, `Key.cs`, `Padlock.cs`, `WallKeySocket.cs`, `PlayerHand.cs`  
  *(Touch-and-drag pickup with haptics, colour-coded keys/sockets, animated correct vs. incorrect key rejection)*
- [ ] **4. Wall Hatch, Pass-and-Play Hand-Over & Vacuum Item Transfer** — `WallHatch.cs`, `CameraEnterTrigger.cs`, `VaccumTrigger.cs`  
  *(Hatch refuses to close if phone or item is inside; vacuum pulls items cleanly across rooms without needing to throw; items auto-reparent to the receiving room)*
- [ ] **5. Readable Multi-Page Books & Editable Paper Notes** — `Book.cs`, `Paper.cs`, `PlayerHand.cs`, `PlayerController.cs`  
  *(Contextual `Read`/`Write` button via `IButtonInteractable`, hold-lock facing camera, pinch-to-zoom & pan, page turning, on-screen keyboard typing)*
- [ ] **6. Physics Puzzles: Draggable Bookshelf & Weighted Table** — `DraggablePhysicalItem.cs`, `WeightedTable.cs`, `SlidingDoorController.cs`, `SlidingDoor.cs`  
  *(SpringJoint dragging with damping overrides; non-alloc mass-sensing table that lowers dynamically and gates the sliding door alongside hatch & key conditions)*
- [ ] **7. Audio-Visual Morse Code Puzzle** — `MorseLight.cs`, `MorseToneSource.cs`, `MorseMachine.cs`, `PressableButton.cs`, `IndicatorLight.cs`  
  *(Spatial 800Hz sine-wave tone synced with blinking emission light, dot/dash buttons, red/amber/green progress indicators, in-world Morse guide book)*
- [ ] **8. Cooperative Mirrored Lever Puzzle** — `LeverPuzzleController.cs`, `PullLever.cs`, `IndicatorLight.cs`  
  *(Bitmask `LeverLightMask` coupling lights across both sides of the wall, requiring player communication to turn all four lights green)*
- [ ] **9. Procedural Spatial Audio & Custom Transform Animations** — `ProceduralSoundGenerator.cs`, `TransformAnimation.cs`, `LocalTransformTweener.cs`  
  *(Runtime-synthesized 3D SFX for clicks, doors, creaks, chimes, buzzes, hums; custom inspector preview tooling)*
- [ ] **10. Escape Elevator Finale** — `EscapeElevatorSequence.cs`, `GameManager.cs`  
  *(Detaches `ARAnchor`, disables `ARCameraInsideLock`, lowers `XROrigin.CameraFloorOffsetObject` and floors smoothly into the underground exit, then exits cleanly)*
- [ ] **11. Edge-Case Recovery & Safety Systems** *(Easy to miss — show explicitly!)* — `ARCameraInsideLock.cs`, `ReturnItemToPlayerTrigger.cs`, `Player.cs` (`Reset Play Area`)

---

## 3. Covering the Four Learning Outcomes (Show → Explain)

### LO1 — AR Principles (20%)
* **What to Show:**
  * Floor plane detection (`ARPlaneManager`) and live mapped-area/anchor readouts during setup.
  * Tapping the floor to sample height (`ARRaycastManager` with `TrackableType.PlaneWithinPolygon`) and placing the 3m × 3m room.
  * Walking around the room while virtual walls, tables, and props remain locked in real-world space (`ARAnchor`), and crossing sides so `GameManager.GetSideOfTheWall()` tracks your real-world position relative to `WorldRoot`.
* **What to Explain (use exact AR terms):**
  * **6DoF SLAM Tracking (`ARSession` + `XROrigin`):** Tracks device pose in real-world metres so physical walking maps 1:1 to room exploration.
  * **Planes, Raycasts & Anchors:** Scans horizontal `ARPlane` boundaries/extents, attaches spaced scan anchors (`ARAnchorManager.AttachAnchor`), samples ground height via `ARRaycastManager`, then attaches an `ARAnchor` to `WorldRoot` once placed so the room resists drift.
  * **Local-Space Coordinate Transforms:** `InverseTransformPoint` on `WorldRoot` determines which side of the dividing wall the camera is on (`Side.Front` vs `Side.Back`), keeps `ARCameraInsideLock` lock positions valid across anchor adjustments, and drives `UnhideObjectAfterEntering`.
* **Compare Against Approaches You Didn't Take (for higher marks):**
  * **Runtime Image Tracking (`PaperMarkerCapture.cs`) vs. Plane + Anchor Placement:** Tried `ARTrackedImageManager` + `MutableRuntimeReferenceImageLibrary` (capturing a hand-drawn paper marker via `XRCpuImage`), but dropped it (`5e60573`) because tracking was too inconsistent for a room-scale game.
  * **Single-Point `TapToPlace.cs` vs. 4-Stage Two-Point `WallPlacerController` + `SquareArea`:** A single tap couldn't guarantee a safe 3m × 3m footprint or deterministic player orientation; two corners calculate exact diagonal/side length (`DiagonalLength / √2`) and facing direction.
  * **Mathematical `UnityEngine.Plane.Raycast` vs. Continuous `ARRaycastManager`:** After sampling `_groundHeight` once from a real `ARPlane`, corner previews raycast against a mathematical plane at `_groundHeight` so aiming never drops out over gaps in ARCore's detected plane polygons.
  * **Single-Device Pass-and-Play vs. Cloud Anchors / Networked Multi-Device:** Avoids cloud re-localisation failure/latency and requires only one phone while preserving true asymmetric hidden rooms via `TheWall`.

---

### LO2 — Opportunities and Challenges of AR Development (20%)
* **What to Show:**
  * **Opportunities (what flat screens can't do):** Physically walking around an escape room at 1:1 scale, leaning in to inspect books/clues, peering through the wall hatch, passing the phone to a partner across a real room, and feeling the virtual floor drop beneath you in the elevator finale.
  * **Challenges (show live or trigger intentionally):** Pushing the phone into a virtual wall (`ARCameraInsideLock`), poor/untextured floor scanning, resetting the play area if drift occurs, and passing items across the wall.
* **How Each Challenge Shaped Your Design & Code:**
  * **No physical barrier stops players walking through virtual walls:** Built `ARCameraInsideLock` (`Physics.OverlapSphere` + lowered camera near-clip plane in `d923928`). Entering solid geometry moves `WorldRoot` to `WorldHidden`, stops peeking/cheating, and shows a distance-scaled 3D return ball + off-screen directional arrow until line-of-sight is restored.
  * **AR Anchors vs. Scripted Movement & Physics:**
    * During the finale, `EscapeElevatorSequence.DetachWorldRootFromARAnchor()` destroys the `ARAnchor` and disables `ARCameraInsideLock` so moving `CameraFloorOffsetObject` downward doesn't fight ARCore or trigger a wall-clip lock.
    * `WeightedTable` monitors parent transform movement (`_isParentMoving`) and temporarily turns off rigidbody interpolation so minor AR anchor adjustments don't destabilise stacked physics objects.
  * **Throwing physics items on a touchscreen in AR is frustrating:** Removed the 2-finger throw (`PlayerController.cs`) and built `VaccumTrigger` to gently pull items through the wall hatch + `ReturnItemToPlayerTrigger` to respawn any item that escapes play bounds.
  * **Room-swapping mid-interaction:** Added `OnDisable()` safety cleanup in `WallKeySocket`, `Book`, `Paper`, and `WallHatch` so deactivating a room during hand-over never leaves a key stuck or a book locked to the camera.
  * **Mobile rendering & GC performance:** Replaced non-mobile-friendly preview materials (`fc6efb1`), used `MaterialPropertyBlock` for per-object colours/emissions (`Padlock`, `WallKeySocket`, `MorseLight`), and used `OverlapBoxNonAlloc` in `WeightedTable`.
* **What You Would Do With More Time:**
  * Smooth distance-based black/gradient fade on `ARCameraInsideLock` (from Adam's note #10).
  * Explicit `ARSession.stateChanged` tracking-loss banner and guided re-localisation flow.
  * Dedicated settings/accessibility menu (audio volume, text size, colour-blind symbols alongside colour coding).
  * Multi-device synchronised play (ARCore Cloud Anchors) so both players can explore simultaneously.

---

### LO3 — Implementation with SDK & Game Engine (35% — Highest Weighting)
* **What to Show:** The complete interaction loop running reliably on device from your tagged build (placement → grab/key → hatch/vacuum → book/paper → draggable shelf & weighted table → Morse machine → cooperative levers → elevator escape).
* **Architecture to Explain (open scripts only if helpful):**
  * **Central Coordinator:** `GameManager.cs` wires AR Foundation components (`ARSession`, `XROrigin`, `ARPlaneManager`, `ARRaycastManager`, `ARAnchorManager`, `ARTrackedImageManager`), tracks wall side, and manages plane visibility/scene lifecycle.
  * **State Separation:** `Player.cs` cleanly switches between `WallPlacerController` (placement mode) and `PlayerController` (gameplay mode), toggling `ARCameraInsideLock` and the `Reset Play Area` button automatically.
  * **Extensible Interaction System:**
    * `PlayerInputHandler.cs` wraps Unity's New Input System (`InputSystem.cs`) for multi-touch tracking (`OnFingerDown/Move/Up`) and interact button events.
    * `InteractionManager.cs` decouples input from gameplay using `IInteractable` (drag/tap/return) and `IButtonInteractable` (contextual HUD button like `Read`/`Close`, `Write`/`Done`).
    * `PlayerHand.cs` uses velocity-driven rigidbody hovering (so held objects still collide naturally), hold-locking with camera-facing angular velocity, pinch-to-zoom/pan inspection, and `Handheld.Vibrate()` haptics.
  * **Puzzle & Object Hierarchy:**
    * `PhysicalItem` → extended by `Key`, `Book`, `Paper`, and `DraggablePhysicalItem` (`SpringJoint` + damping overrides for heavy furniture like the bookshelf).
    * Event-driven puzzles (`UnityEvent`s in `MorseMachine`, `WeightedTable`, `WallKeySocket`, `LeverPuzzleController`, `SlidingDoorController`, `EscapeElevatorSequence`) so level wiring is modular and easy to extend.
  * **Zero-Asset Procedural Audio & Custom Editor Tools:**
    * `ProceduralSoundGenerator.cs` synthesises 10 spatialised audio presets at runtime (44.1kHz PCM waveforms + envelopes + low-pass filtering).
    * `TransformAnimation.cs` + custom PropertyDrawer & live Scene Preview (`Assets/Editor/Animation/`), plus `SnapRectTransformAnchorsToBounds.cs` and `PortableAndroidTools.cs`.
* **Be Ready for Live Code Questions:** Know how to quickly trace or tweak:
  * Room size / anchor thresholds (`WallPlacerController._minSize`, `_minScanAnchors`)
  * Morse target code (`MorseMachine._entries`) or lever bitmasks (`LeverPuzzleController._levers`)
  * Wall-side math (`GameManager.GetSideOfTheWall`)
  * Hand hover / inspect zoom (`PlayerHand.HandleHoveringPhysical`)

---

### LO4 — User-Centred AR Design (25%)
* **What to Show:**
  * A new player starting cold (step-by-step placement prompts + live metre/anchor feedback + red-to-green area preview).
  * Readable world-space text (opening a `Book` locks it at `0.4m`, faces the camera, and supports pinch-to-zoom `0.25m–0.7m` and pan).
  * Clear affordances & multimodal feedback: distinct room colours, colour-matched keys/sockets/padlocks, red/amber/green `IndicatorLight`s, 3D audio cues, and haptics.
  * Safe, intuitive pass-and-play hand-over (the opposite room stays hidden via `TheWall`, and `CameraEnterTrigger` stops the hatch closing on the phone).
* **Design Decisions to Explain:**
  * **Comfort & Safety:** Enforcing a 3m × 3m minimum stops players cramming virtual props into real furniture; pass-and-play naturally breaks up arm fatigue from holding the phone up; `ARCameraInsideLock` warns when stepping into virtual obstacles.
  * **Changes Made After Adam's Playtest (`Assets/Notes/AdamNotes.md`):**
    1. *Hand-holding setup* → Added explicit step-by-step instructions and live mapped-area/anchor progress in `WallPlacerController`.
    2. *Vacuum instead of throwing* → Built `VaccumTrigger` (and lowered/fixed local-space force after testing in `5485d8e`, `fc103bd`).
    3. *Morse code sound* → Built `MorseToneSource` (800Hz spatial tone synced to `MorseLight`, tuned volume in `41ca2f2`).
    4. *Morse difficulty & self-contained puzzles (Notes 4 & 9)* → Added an in-world Morse code reference book and filled in in-world puzzle hints (`15a3e51`, `19e44b5`) plus red/amber/green feedback lights on `MorseMachine`.
    5. *Visual affordances & room colours (Notes 6 & 7)* → Colour-coded interactive props/keys/locks and gave each room distinct materials (`41ca2f2`, `5c6349a`) so players immediately know which side they're in.
    6. *First keys right in front of player (Note 8)* → Placed the opening keys on a table directly ahead as a zero-text mini-tutorial.
    7. *Higher-res poster / replacement (Note 5)* → Mention how you updated/replaced the visual clue in-scene.
  * **Playtest Feedback Deferred / Trade-Offs (Equally Important to Mention!):**
    * *Note 10 (Gradient fade instead of abrupt screen hide when clipping):* Currently uses `WorldHidden` layer hide + 3D guidance ball/arrow + text prompt so the player immediately sees the real room (camera passthrough stays visible for safety) and knows which way to step back; a distance-driven fade gradient is the next polish item.

---

## 4. "Making Sure It All Counts" — Things Easy to Forget

Make sure you explicitly show or point out these five areas (highlighted in the assessment guide):

1. **Work Outside Normal Play:**
   * `Reset Play Area` button (`Player.EnterWallPlacementControllerMode()`) + `ARCameraInsideLock.SetLockPosition()` fix (`d820c8a`) so resetting never locks the player out.
   * `ARCameraInsideLock` wall-clip recovery (ball + arrow).
   * `ReturnItemToPlayerTrigger` rescuing dropped/out-of-bounds items back to their start positions.
   * `WallPlacerController.StepBack()` for undoing a placement tap.
   * Phone vs. tablet compatibility (be honest about what you tested on — e.g., Android portrait/landscape safe areas, aspect ratio `1–2.4` in `ProjectSettings.asset`, and `SnapRectTransformAnchorsToBounds`).
2. **Adam's Playtest Iteration:** Explicitly reference `Assets/Notes/AdamNotes.md` and connect each change (plus any deferred item) back to playtesting.
3. **Code Organisation for Future Development:** Folder/namespace separation (`Animation`, `Audio`, `Interactive`, `Items`, `PlayerComponents`, `WallPlacer`), interface abstraction (`IInteractable`, `IButtonInteractable`), UnityEvents, and Editor preview/utility scripts.
4. **On-Device Testing Evidence:** Mention real bugs only caught on hardware:
   * Plane preview material failing on mobile shaders (`fc6efb1`)
   * Vacuum force launching items too fast (`fc103bd`) and needing local-space axes (`5485d8e`)
   * Camera near-clip plane tightened for accurate sphere overlap (`d923928`)
   * `PaperMarkerCapture` proving too inconsistent on real hardware (`5e60573`)
   * Resetting `WorldRoot` leaving `ARCameraInsideLock` stuck in the old position (`d820c8a`)
   * Morse audio volume too loud on device (`41ca2f2`)
5. **AI Contribution & Review:** Be transparent about where AI helped (e.g. commit `ca339ff` for book page navigation/UI/hand locking, plus any other AI-assisted scripts recorded in your Canvas AI declaration), how you reviewed/edited the code, and how you tested it on device.

---

## 5. Gaps to Mark & Open in Code (If Needed)

Mark any of these that aren't yet written up in a repo `README.md`:
- [ ] **Why `PaperMarkerCapture.cs` & `TapToPlace.cs` still exist in the repo** → Early prototypes superseded by `WallPlacerController` (`5e60573`, `e347e93`).
- [ ] **How `ARCameraInsideLock` prevents wall-peeking without blocking passthrough** → Swaps `WorldRoot` to `WorldHidden` layer rather than rendering a solid black quad, keeping the real room visible for safety.
- [ ] **How `WeightedTable` survives AR anchor micro-shifts** → Tracks parent movement and pauses kinematic interpolation during parent motion.
- [ ] **How `EscapeElevatorSequence` moves the player downward in AR** → Detaches `ARAnchor`, disables `ARCameraInsideLock`, and offsets `XROrigin.CameraFloorOffsetObject` in sync with kinematic floor Rigidbodies.
- [ ] **How `LeverPuzzleController` enforces cross-room cooperation** → `LeverLightMask` `[Flags]` bitmask toggles lights on *both* sides of the wall.
- [ ] **AI-assisted code verification** → Have those specific files ready to walk through line-by-line if asked.

---

## 6. If Something Goes Wrong Live

1. **Narrate the cause accurately:** e.g. *"ARCore lost floor features on this glossy/plain patch — that's why our setup requires 4 spaced scan anchors before placing."* Accurate diagnosis earns **LO2** marks.
2. **Use your built-in recovery:** Tap **Reset Play Area**, move to a better-lit/textured floor spot, or restart the app.
3. **Switch smoothly to fallback:** Open `EscapeWall.unity` in the Unity **XR Simulation Environment** practice room (or play your short device screen recording) and keep walking through your feature list and code.
