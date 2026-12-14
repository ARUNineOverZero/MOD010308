# EscapeCube — Assessment Demonstration Guide & Class Map

> **Module:** MOD010308 Augmented Reality Development  
> **Game:** EscapeCube | **Version:** `0.5.1`  
> **Stack:** Unity + AR Foundation `6.3.5` + ARCore `6.3.5` + URP + New Input System  
> **1-Minute Pitch:** *EscapeCube* is a two-player pass-and-play asymmetric AR escape room. You and a partner summon the cube into existence in a real room; one player steps inside while the other is transported into the opposite chamber across a virtual dividing wall. Together, through verbal communication, passing items, and sharing clues, you solve interconnected puzzles and escape.

## 1. Feature List (In Demo Order)

*One line per feature — tick off with the marker as you show each one (Show first, Explain second).*

### Core Features (Your Walk-Through Order)
- [ ] **1. Two-point AR room creation** — 4-stage guided setup (`Scan` → `Ground Height` → `Corner A` → `Corner B`) calculating a 3m × 3m `SquareArea` with live red/green preview (`WallPlacerController.cs`, `SquareArea.cs`).
- [ ] **2. Anchoring during AR plane scanning & placement** — spaced scan `ARAnchor`s attached via `ARAnchorManager.AttachAnchor` while scanning horizontal `ARPlane`s, then an `ARAnchor` locked onto `WorldRoot` on placement (`WallPlacerController.cs`).
- [ ] **3. Back wall sealing when the player isn't looking (+ door close trigger)** — camera enters local zone and faces forward (`Vector3.Dot >= 0.65`), firing `OnPassLine` / `OnHide` to close the entry door and seal the back wall behind you (`UnhideObjectAfterEntering.cs`, `SlidingDoor.cs`).
- [ ] **4. Morse code blinking light & procedural sound generation** — `MorseLight` blinks emission/light in sync with `MorseToneSource` (800Hz spatial sine wave), and pauses/stops cleanly across room swaps (`MorseLight.cs`, `MorseToneSource.cs`, `MorseMachine.cs`).
- [ ] **5. Modular interaction system** — multi-touch New Input System → `PlayerController` raycasts → `InteractionManager` dispatches `IInteractable` (touch/drag) and `IButtonInteractable` (contextual HUD button) (`PlayerInputHandler.cs`, `PlayerController.cs`, `InteractionManager.cs`, `IInteractable.cs`).
- [ ] **6. Items that can be picked up** — physics-driven hover in front of camera with velocity tracking, distance clamping, and haptics (`PhysicalItem.cs`, `Key.cs`, `PlayerHand.cs`).
- [ ] **7. Items that can be dragged** — heavy props (e.g., bookshelf) pulled using a dynamic `SpringJoint` anchor with damping overrides and floor-slide tuning (`DraggablePhysicalItem.cs`).
- [ ] **8. Items that can be read** — multi-page `Book` with `Read`/`Close` HUD button, animated cover opening, hold-lock facing camera, pinch-to-zoom/pan, and page navigation (`Book.cs`, `PlayerHand.cs`, `PlayerController.cs`).
- [ ] **9. Items that can be written on** — editable `Paper` with `Write`/`Done` button, camera-facing hold-lock, mobile `TouchScreenKeyboard` + desktop typing, and `Clear` (`Paper.cs`, `PlayerHand.cs`).
- [ ] **10. Vacuum hatch (cross-room item transfer)** — `VaccumTrigger` drops held items and pulls them cleanly through the hatch along a local axis; `CameraEnterTrigger` blocks closing while a phone/item is inside and re-parents items to the receiving room (`VaccumTrigger.cs`, `WallHatch.cs`, `CameraEnterTrigger.cs`).
- [ ] **11. Usable objects (locks, sockets, handles/hatches, levers, buttons)** — colour-coded `Padlock` & `WallKeySocket`, hinged `WallHatch`, spring-return `PullLever`, and `PressableButton` (`Padlock.cs`, `WallKeySocket.cs`, `WallHatch.cs`, `PullLever.cs`, `PressableButton.cs`).
- [ ] **12. Animated interactive items (padlocks, books, key holes, panels)** — keyframe `TransformAnimation` (with custom Inspector drawer & scene preview), two-pose `LocalTransformTweener`, and coroutine-driven book/door/lever animations (`TransformAnimation.cs`, `LocalTransformTweener.cs`).
- [ ] **13. Event-driven triggering** — `UnityEvent`s and C# events connect buttons, sockets, tables, hatches, Morse machine, levers, doors, sounds, and the finale with zero hard-coded scene coupling.
- [ ] **14. Indicators driven by single or multiple actions** — red/amber/green `IndicatorLight`s (`MaterialPropertyBlock`) driven by `MorseMachine` (per-letter progress), `WeightedTable` (mass threshold), `WallKeySocket`, and `LeverPuzzleController` (cross-room `[Flags]` bitmask).
- [ ] **15. Reset Play Area** — returns the player to `WallPlacerController` cleanly, removes the old `ARAnchor`, re-enables plane visuals, and resets `ARCameraInsideLock` so the player can't get locked out (`Player.cs`, `WallPlacerController.cs`, `ARCameraInsideLock.cs`).

### Don't Miss These Extra Features Already in Your Build!
- [ ] **16. Out-of-bounds / wall-clipping lock & 2-stage guidance UI** — detects camera overlapping solid geometry, hides `WorldRoot` on `WorldHidden` (keeping real camera passthrough visible for safety), shows a 3D arrow + distance-scaled return ball, and switches HUD text from *"follow the arrow"* → *"walk the phone into the ball"* once on screen (`ARCameraInsideLock.cs`).
- [ ] **17. Asymmetric room switching (pass-and-play)** — hides the opposite player's chamber based on which side of `WorldRoot` the camera is on (`TheWall.cs`, `GameManager.cs`).
- [ ] **18. Weighted Table physics puzzle** — non-alloc mass detection (`OverlapBoxNonAlloc`) that lowers dynamically and pauses kinematic interpolation if the AR parent shifts (`WeightedTable.cs`).
- [ ] **19. Multi-condition Sliding Door controller** — requires correct active wall side + closed hatches + key socket / weighted table conditions (`SlidingDoorController.cs`, `SlidingDoor.cs`).
- [ ] **20. Out-of-bounds item rescue** — automatically returns dropped/escaped items to their start position and zeros velocity (`ReturnItemToPlayerTrigger.cs`, `PhysicalItem.ReturnToStart()`).
- [ ] **21. Runtime procedural spatial audio** — synthesises 10 3D SFX types (`Beep`, `Click`, `Swoosh`, `DoorSlide`, `HatchCreak`, `UnlockChime`, `ErrorBuzz`, `PageFlip`, `Hum`, `Pop`) at runtime with zero audio file bloat (`ProceduralSoundGenerator.cs`).
- [ ] **22. Escape Elevator Finale** — detaches `ARAnchor`, disables `ARCameraInsideLock`, smoothly lowers `XROrigin.CameraFloorOffsetObject` + kinematic floors into the underground exit, reveals exit UI, and quits cleanly (`EscapeElevatorSequence.cs`, `GameManager.QuitGame()`).
- [ ] **23. Custom Unity Editor tooling** — `TransformAnimationDrawer`, `TransformAnimationPreview`, `SnapRectTransformAnchorsToBounds`, `PortableAndroidTools`.

---

## 2. High-Level Connection Diagram

```mermaid
flowchart TD
    GM["GameManager\nARSession, XROrigin, AR Managers\nGetSideOfTheWall"] --> P["Player\nMode Switcher"]
    P -->|Placement Mode| WPC["WallPlacerController\n+ SquareArea"]
    P -->|Play Mode| PC["PlayerController"]
    P -->|Play Mode| LOCK["ARCameraInsideLock\nArrow + Ball + Guidance UI"]
    PIH["PlayerInputHandler\nNew Input System"] --> WPC
    PIH --> PC

    WPC -->|Attaches ARAnchor| WR["WorldRoot"]
    WR --> TW["TheWall\nPlayer 1 & Player 2 Sides"]
    WR --> UOE["UnhideObjectAfterEntering\nSeals Back Wall & Closes Door"]

    PC -->|Physics Raycast| IM["InteractionManager\nIInteractable & IButtonInteractable"]
    IM --> PH["PlayerHand\nHover, HoldLock, PinchZoom"]
    IM --> PI["PhysicalItem\nKey, Book, Paper, Draggable"]
    IM --> INT["Interactive Controls\nWallHatch, PressableButton, PullLever"]

    INT -->|Events| PUZ["Puzzle Controllers\nMorseMachine, LeverPuzzleController\nSlidingDoorController, WeightedTable"]
    PI -->|Triggers| SOCK["Padlock, WallKeySocket\nVaccumTrigger, ReturnItemTrigger"]
    SOCK -->|Events| PUZ
    PUZ -->|Drives| OUT["Outputs\nIndicatorLight, SlidingDoor\nLocalTransformTweener, ProceduralSoundGenerator"]
    PUZ -->|Final OnSolved| ELEV["EscapeElevatorSequence\nDetaches Anchor & Lowers XROrigin"]
```

---

## 3. Fast Class Breakdown & How They Connect

*Use this table to open the exact script and explain how it links to neighbours in under 30 seconds.*

### A. Core, Setup & AR Anchoring (Features 1, 2, 15, 17)
| Feature | Class(es) to Open | Key Methods / Fields | How It Connects |
|---|---|---|---|
| **Core AR Hub** | `GameManager.cs` | `ArSession`, `XrOrigin`, `PlaneManager`, `RaycastManager`, `AnchorManager`, `GetSideOfTheWall()`, `SetPlaneVisibility()`, `QuitGame()` | Singleton referenced by almost every system. Initializes `Player` into placement mode in `Awake()` and computes which side of `WorldRoot` (`Front`/`Back`) the camera is on using `InverseTransformPoint`. |
| **Mode Switching & Reset** | `Player.cs` | `EnterWallPlacementControllerMode()`, `EnterPlayerControllerMode()`, `_resetWorldButton` | Switches cleanly between `WallPlacerController` and `PlayerController`, starts/stops `ARCameraInsideLock`, and toggles the `Reset Play Area` button. |
| **2-Point Room Creation & Anchors** | `WallPlacerController.cs`<br>`SquareArea.cs` | `PlacementStage` enum, `ScanAreaRoutine()`, `CollectAnchorsAndMeasureCoverage()`, `TryCollectVirtualAnchor()`, `TryGetHorizontalARPlaneHit()`, `TryRaycastGroundPlane()`, `FinalizePlacement()`, `AttachWorldRootAnchor()` | Listens to `PlayerInputHandler.OnFingerDown/Move`. Scans `ARPlaneManager` planes and attaches scan anchors (`ARAnchorManager.AttachAnchor`), samples `_groundHeight` via `ARRaycastManager`, uses mathematical `Plane.Raycast` + `SquareArea` (`SideLength = Diagonal / √2`) for red/green preview, then positions `WorldRoot`, adds `ARAnchor`, and calls `Player.EnterPlayerControllerMode()`. |
| **Asymmetric Rooms** | `TheWall.cs` | `ActivatePlayerOne/Two()`, `DeactivePlayerOne/Two()`, `DeactivateNonPlayerSide()`, `ActivePlayerSide` | Lives on `WorldRoot`. Reads `GameManager.CameraSideOfWall` and toggles Player 1 / Player 2 room hierarchies so neither player sees the opposite side. |

### B. Entry Trigger, Anti-Clipping & Safety (Features 3, 16, 20)
| Feature | Class(es) to Open | Key Methods / Fields | How It Connects |
|---|---|---|---|
| **Back Wall Seal & Door Close** | `UnhideObjectAfterEntering.cs` | `Update()`, `_forwardDotThreshold`, `OnPassLine`, `OnHide` | Runs while `!_arCameraInsideLock.IsLocked`. Checks camera local bounds inside the room (`InverseTransformPoint`) and `Vector3.Dot(camera.forward, transform.forward) >= 0.65`. Fires `OnPassLine` / `OnHide` (wired to `SlidingDoor.Close()`), activates the sealing back wall `_object`, and destroys itself. |
| **Wall-Clip Lock & Guidance UI** | `ARCameraInsideLock.cs` | `Update()`, `IsSphereOverlapping()`, `HasLineOfSight()`, `UpdateIndicators()`, `UpdateGuidanceUI()`, `SetLock()`, `SetLockPosition()` | Checks `Physics.OverlapSphere` around `arCamera` (ignoring `ARCameraLockIgnore` tag). On overlap, swaps `WorldRoot` to `WorldHidden` layer, shows `_ball` at last valid local point, shows `_arrow` when off-screen, and swaps `_guidanceText` between `_followArrowMessage` and `_walkToBallMessage`. Unlocks once clear with line of sight. |
| **Item Rescue** | `ReturnItemToPlayerTrigger.cs` | `OnTriggerExit()` | Calls `PlayerHand.Drop(interactable)` and `interactable.ReturnToStart()`, then zeros `linearVelocity` / `angularVelocity`. |

### C. Interaction System & Items (Features 5, 6, 7, 8, 9)
| Feature | Class(es) to Open | Key Methods / Fields | How It Connects |
|---|---|---|---|
| **Input → Raycast → Dispatch** | `PlayerInputHandler.cs`<br>`PlayerController.cs`<br>`InteractionManager.cs`<br>`IInteractable.cs` | `OnFingerDown/Move/Up`, `OnInteractPressed`, `TryIteract()`, `GetButtonIteract()`, `HoverInteract()`, `BeginInteraction()`, `HandleLockedInspectGestures()` | `InputSystem` (New Input) → `PlayerInputHandler` events → `PlayerController` physics-raycasts from touch/screen centre → `InteractionManager` calls `IInteractable` (`BeginInteract`/`MoveInteract`/`EndInteraction`) and shows the HUD button for `IButtonInteractable`. |
| **Pickup & Inspect Hand** | `PlayerHand.cs`<br>`PhysicalItem.cs`<br>`Key.cs` | `SetInHand()`, `HandleHoveringPhysical()`, `SetHoldLocked()`, `PanLockedScreenPosition()`, `AdjustLockedDistance()`, `Drop()`, `ReturnToStart()` | `PhysicalItem` implements `IInteractable` and hands itself to `PlayerHand.SetInHand()`. `PlayerHand` drives `_rigidbody.linearVelocity` toward the touch ray (with `Handheld.Vibrate()`), and supports hold-locked camera-facing + pinch-zoom/pan driven by `PlayerController`. `Key` extends `PhysicalItem` with an `ID`. |
| **Draggable Heavy Items** | `DraggablePhysicalItem.cs` | `BeginInteract()`, `CreateAnchorAndJoint()`, `FixedUpdate()`, `_verticalPullMultiplier`, `_maxPullDistance` | Inherits `PhysicalItem`, overrides `BeginInteract` to spawn a kinematic anchor + `SpringJoint` at the exact raycast hit point instead of putting the item in `PlayerHand`. |
| **Readable Books** | `Book.cs` | `Interact()`, `Open()`, `Close()`, `NextPage()`, `PreviousPage()`, `Animate()`, `OnDisable()` | Inherits `PhysicalItem` + implements `IButtonInteractable` (`Read`/`Close`). Locks to `PlayerHand` facing camera (`0.25m–0.7m` zoom), animates `_pagesLeft`/`_pagesRight`, and safely closes/drops on `OnDisable()`. |
| **Editable Paper** | `Paper.cs` | `Interact()`, `BeginWriting()`, `EndWriting()`, `StartDirectTyping()`, `IsAnyPaperWriting` | Inherits `PhysicalItem` + implements `IButtonInteractable` (`Write`/`Done`). Locks to `PlayerHand`, opens mobile `TouchScreenKeyboard` (or desktop keyboard), and sets `IsAnyPaperWriting` so `PlayerInputHandler` ignores game taps while typing. |

### D. Hatch, Vacuum & Usable Objects (Features 10, 11, 12)
| Feature | Class(es) to Open | Key Methods / Fields | How It Connects |
|---|---|---|---|
| **Vacuum Transfer & Hatch** | `VaccumTrigger.cs`<br>`WallHatch.cs`<br>`CameraEnterTrigger.cs` | `VaccumTrigger.OnTriggerEnter()`, `WallHatch.Unlock/Open/Close/PreventClose()`, `CameraEnterTrigger.Update/OnTriggerExit()` | `VaccumTrigger` drops a held item (`PlayerHand.Drop`), checks which side of its local axis the body is on, and applies a controlled `VelocityChange` impulse through the wall. `CameraEnterTrigger` calls `WallHatch.PreventClose()` while a phone/item is inside and re-parents items to `_player1Transform` or `_player2Transform` on exit. |
| **Locks & Key Sockets** | `Padlock.cs`<br>`WallKeySocket.cs` | `OnTriggerEnter()`, `UseKey()`, `PlayCorrectKey()`, `PlayIncorrectKey()`, `OnUnlocked` / `OnActivated`, `OnDisable()` | Trigger detects `Key`, drops it from `PlayerHand`, compares `key.ID == _keyId`, plays `_correctKey` or `_incorrectKey` `TransformAnimation`, and fires `OnUnlocked` (Padlock drops as `PhysicalItem`) or `OnActivated` (WallKeySocket latches and feeds `SlidingDoorController`). |
| **Buttons & Levers** | `PressableButton.cs`<br>`PullLever.cs` | `Press()` / `Release()`, `StartPull()` / `ReleasePull()`, `OnPressed`, `OnTriggered` | Both implement `IInteractable`, animate in local space, trigger haptics + audio (`MorseToneSource` / `ProceduralSoundGenerator`), and fire both C# `event Action` and Inspector `UnityEvent`s. |
| **Animations & Editor Preview** | `TransformAnimation.cs`<br>`LocalTransformTweener.cs`<br>`TransformAnimationDrawer.cs`<br>`TransformAnimationPreview.cs` | `Play(target, onComplete)`, `AnimateToA/B()`, `Toggle()` | `TransformAnimation` runs multi-keyframe local pos/rot sequences (used by `Padlock`, `WallKeySocket`). `LocalTransformTweener` eases between Pose A & B with sound + `OnReachedA/B` events (used by `MorseMachine` hatch/panel). |

### E. Puzzles, Indicators, Audio & Finale (Features 4, 13, 14, 18, 19, 21, 22)
| Feature | Class(es) to Open | Key Methods / Fields | How It Connects |
|---|---|---|---|
| **Morse Light, Tone & Machine** | `MorseLight.cs`<br>`MorseToneSource.cs`<br>`MorseMachine.cs` | `PlayText()`, `BlinkMorseLoop()`, `Stop()` / `PausePlayback()`, `GenerateToneClip()`, `SubmitSymbol()`, `RefreshLights()` | `MorseLight` drives emission + `MorseToneSource.SetTone()` (synthesized 800Hz sine wave); `_isStopped` ensures solving from the other room keeps it permanently off on `OnEnable()`. `MorseMachine` subscribes to dot/dash `PressableButton`s, updates per-entry `IndicatorLight`s (Red → Amber → Green), and fires `OnSolved`. |
| **Indicators** | `IndicatorLight.cs` | `SetRed()`, `SetAmber()`, `SetGreen()`, `ApplyColor()` | Uses `MaterialPropertyBlock` + optional point light so shared materials aren't duplicated; driven via direct refs or `UnityEvent`s from `MorseMachine`, `LeverPuzzleController`, `WeightedTable`, `WallKeySocket`, and `SlidingDoorController`. |
| **Weighted Table & Sliding Door** | `WeightedTable.cs`<br>`SlidingDoorController.cs`<br>`SlidingDoor.cs` | `EvaluateMass()`, `UpdateParentMovementStateFixed()`, `AreConditionsMet`, `EvaluateDoorState()`, `Open()`/`Close()` | `WeightedTable` sums non-held `Rigidbody.mass` via `OverlapBoxNonAlloc`, lowers smoothly, and fires `OnWeightReached`. `SlidingDoorController` checks `ActiveSide == _requiredSide`, `IsHatchClosed`, `_keySocket.IsActivated`, and `_weightedTable.IsTriggered` before calling `SlidingDoor.Open()/Close()`. |
| **Cooperative Lever Puzzle** | `LeverPuzzleController.cs` | `LeverLightMask` `[Flags]`, `TriggerLever()`, `ToggleMask()`, `OnSolved` | Subscribes to 4 `PullLever`s (2 per room). Pulling a lever XOR-toggles its bitmask of lights across **both** rooms; all 4 green fires `OnSolved` → `EscapeElevatorSequence.StartEscapeSequence()`. |
| **Procedural Spatial Audio** | `ProceduralSoundGenerator.cs` | `SoundType` (10 presets), `GenerateClip()`, `Play()`, `PlayLooping()` | Synthesises 44.1kHz PCM `AudioClip`s at runtime (oscillators + noise + envelope + low-pass filter) attached to 3D `AudioSource`s across doors, levers, buttons, hatches, and elevator. |
| **Escape Finale** | `EscapeElevatorSequence.cs` | `StartEscapeSequence()`, `EscapeRoutine()`, `DetachWorldRootFromARAnchor()`, `ApplyDropOffset()` | Destroys `WorldRoot`'s `ARAnchor`, calls `ARCameraInsideLock.EndCapture()`, lowers `XROrigin.CameraFloorOffsetObject` + kinematic floors together over `_descentDuration`, plays loop/arrival procedural sounds, reveals underground & exit UI, and connects to `GameManager.QuitGame()`. |

---

## 4. Your Gaps (Things to Talk Through Explicitly)

*These are the key decisions, workarounds, and AI collaboration points your docs/code alone don't fully tell:*

1. **AI Collaboration (Phase 2 — Be Transparent & Own the Code):**
   - The whole of **Phase 2** was a collaborative effort between **you and Gemini**: you designed the features and interactions in writing, then reviewed, integrated, and confirmed everything in code and on-device testing, while Gemini provided guidance on technical construction, implementation patterns, and how to test.
   - Show that you understand the result by walking through the class connections above (Section 3) and explaining *why* edge-case guards exist (e.g., `OnDisable()` cleanups, `MorseLight._isStopped`, `WeightedTable._isParentMoving`).
   - Make sure this aligns with your **Canvas AI declaration**.
2. **Approaches Tried & Dropped (LO1 & LO2 gold!):**
   - **Runtime Image Marker (`PaperMarkerCapture.cs`)** — tested `ARTrackedImageManager` + `MutableRuntimeReferenceImageLibrary` (`5e60573`), dropped because tracking was too inconsistent for room-scale play; switched to horizontal plane scanning + two-point `SquareArea` anchoring.
   - **Single-point `TapToPlace.cs`** — replaced with 4-stage `WallPlacerController` so a safe 3m × 3m room footprint and facing orientation are guaranteed before play starts.
   - **Throwing items across the wall** — removed (`PlayerController.cs` line 199) after Adam's playtest; replaced with `VaccumTrigger` so players don't fight touchscreen throwing physics.
3. **AR Challenges Designed Around (LO2):**
   - **No physical walls in AR** → `ARCameraInsideLock` hides `WorldRoot` on `WorldHidden` (keeping real camera feed visible for safety) and guides players back via arrow → ball + dynamic 2-stage HUD prompt. *(Note Adam's feedback #10 on a distance gradient fade as your next polish step.)*
   - **AR anchor fighting movement/physics** → `EscapeElevatorSequence` detaches the `ARAnchor` before lowering `CameraFloorOffsetObject`; `WeightedTable` pauses kinematic interpolation when the parent moves; `WallPlacerController` switches from `ARRaycastManager` to a mathematical `Plane.Raycast` once `_groundHeight` is sampled so plane polygon gaps never break placement.
   - **Deactivating rooms mid-interaction** → `MorseLight._isStopped` (keeps light/tone stopped when solved from the opposite room), `WallKeySocket.OnDisable()` (never loses a key mid-turn), `Book`/`Paper.OnDisable()` (releases hold-lock cleanly).
4. **On-Device Bugs Caught Only Through Hardware Testing:**
   - Preview plane shader incompatible on mobile (`fc6efb1`)
   - Vacuum impulse too strong (`fc103bd`) and needing local-space axes (`5485d8e`)
   - Camera near-clip plane tightened for accurate `ARCameraInsideLock` sphere overlap (`d923928`)
   - Resetting `WorldRoot` leaving `ARCameraInsideLock` locked at the old coordinates (`d820c8a`)
   - Morse tone volume too loud on phone speaker (`41ca2f2`)
   - Morse light restarting on `OnEnable()` after being stopped from the other room (fixed via `_isStopped` / `PausePlayback()`)

---

## 5. Covering the Four Learning Outcomes (Quick Prompt Card)

| LO | Weight | Show First | Explain Second |
|---|---|---|---|
| **LO1: AR Principles** | 20% | Plane scan → ground tap → 2-corner 3m×3m placement → walk around anchored cube → side-of-wall swap | 6DoF SLAM (`ARSession`/`XROrigin`), `ARPlaneManager`, `ARRaycastManager` vs mathematical `Plane`, scan + `WorldRoot` `ARAnchor`s, `InverseTransformPoint`. Compare against dropped `PaperMarkerCapture` & single-point `TapToPlace`. |
| **LO2: Opportunities & Challenges** | 20% | 1:1 room walk, peering through hatch, vacuum pass, elevator drop — then trigger wall-clip lock & Reset Play Area | How clipping, AR anchor vs scripted motion, touchscreen throwing, mobile shaders, and room-swap `OnDisable` shaped your code; trade-offs made; next steps (distance fade gradient, `ARSession.stateChanged` UI, Cloud Anchors). |
| **LO3: Implementation** | 35% | Full puzzle loop working reliably on `v0.5.1` build | Modular namespaces (`EscapeCube.*`), `Player` mode switch, `IInteractable`/`IButtonInteractable` decoupling, `PlayerHand` physics/inspect lock, `UnityEvent` puzzle wiring, `ProceduralSoundGenerator`, Editor preview tools. |
| **LO4: User-Centred Design** | 25% | Hand device to Adam cold for setup → first-table key tutorial → room colours → book pinch-zoom → pass-and-play hand-over | Scale/readability (0.25–0.7m book zoom), comfort/safety (3m×3m floor check, passthrough on clip, arm breaks on pass-and-play), and changes from `Assets/Notes/AdamNotes.md` (plus Note #10 deferred with reason). |

---

## 6. On-the-Day Flow & Fallback

1. **1-min intro** (use the pitch at the top + headline changes since Adam's playtest).
2. **Hand device to Adam immediately** — play pass-and-play together, say as little as possible.
3. **Walk through Feature List (Section 1)** — Show → Explain.
4. **Show limits** — clip into a wall (show arrow → ball → 2-stage guidance text), reset play area, hatch block.
5. **Fill gaps (Section 4)** — open scripts from Section 3 only where helpful; cover Phase 2 AI workflow.
6. **Questions & final check** — ask **"Is there anything you haven't seen?"**

**If hardware misbehaves:** Diagnose it aloud (earns LO2 marks!) → tap **Reset Play Area** or move to textured floor → switch to Unity **XR Simulation Environment** (`EscapCube.unity`) or your screen recording and continue.
