# EscapeCube

# MOD010308 Augmented Reality Development  

## Microgame Programming Portfolio

**Student ID:** 2413896  
**Module:** MOD010308 Augmented Reality Development  
**Engine / Version:** Unity 6.3 LTS (6000.3.17f1)  
**Stack:** Unity + AR Foundation `6.3.5` + ARCore `6.3.5` + URP + New Input System  
**Programming Language:** C#  
**Version:** `0.5.5`  

**Final Release / Tag:** [v0.5.5](https://github.com/ARUNineOverZero//MOD010308/releases/tag/v0.5.5)    
**Final Commit:** [ff26b1128ae8e684b93639072fb42a9c3d983a89](https://github.com/ARUNineOverZero//MOD010308/commit/ff26b1128ae8e684b93639072fb42a9c3d983a89)

> **Overview:** *EscapeCube* is a two-player pass-and-play asymmetric AR escape room. Two players anchor a virtual cube inside a real-world room: one player operates inside the initial chamber while the second player is placed in the opposite chamber across a virtual dividing wall. Through verbal communication, passing physical objects through a hatch, and sharing clues, both players solve interconnected puzzles to escape.

## 1. Feature Checklist

### Core Systems
- [x] **1. Two-point AR room creation** — 4-stage guided setup (`Scan` → `Ground Height` → `Corner A` → `Corner B`) calculating a 3m × 3m `SquareArea` with live red/green preview (`WallPlacerController.cs`, `SquareArea.cs`).
- [x] **2. Anchoring during AR plane scanning & placement** — spaced scan `ARAnchor`s attached via `ARAnchorManager.AttachAnchor` while scanning horizontal `ARPlane`s, then an `ARAnchor` locked onto `WorldRoot` on placement (`WallPlacerController.cs`).
- [x] **3. Back wall sealing when the player isn't looking (+ door close trigger)** — camera enters local zone and faces forward (`Vector3.Dot >= 0.65`), firing `OnPassLine` / `OnHide` to close the entry door and seal the back wall behind the player (`UnhideObjectAfterEntering.cs`, `SlidingDoor.cs`).
- [x] **4. Morse code blinking light & procedural sound generation** — `MorseLight` blinks emission/light in sync with `MorseToneSource` (800Hz spatial sine wave), and pauses/stops cleanly across room swaps (`MorseLight.cs`, `MorseToneSource.cs`, `MorseMachine.cs`).
- [x] **5. Modular interaction system** — multi-touch New Input System → `PlayerController` raycasts → `InteractionManager` dispatches `IInteractable` (touch/drag) and `IButtonInteractable` (contextual HUD button) (`PlayerInputHandler.cs`, `PlayerController.cs`, `InteractionManager.cs`, `IInteractable.cs`).
- [x] **6. Pickupable physics items** — physics-driven hover in front of the camera with velocity tracking, distance clamping, and haptics (`PhysicalItem.cs`, `Key.cs`, `PlayerHand.cs`).
- [x] **7. Draggable heavy items** — heavy props (e.g., bookshelf) pulled using a dynamic `SpringJoint` anchor with damping overrides and floor-slide tuning (`DraggablePhysicalItem.cs`).
- [x] **8. Readable books** — multi-page `Book` with `Read`/`Close` HUD button, animated cover opening, hold-lock facing camera, pinch-to-zoom/pan, and page navigation (`Book.cs`, `PlayerHand.cs`, `PlayerController.cs`).
- [x] **9. Editable paper** — `Paper` with `Write`/`Done` button, camera-facing hold-lock, mobile `TouchScreenKeyboard` + desktop typing, and `Clear` (`Paper.cs`, `PlayerHand.cs`).
- [x] **10. Vacuum hatch (cross-room item transfer)** — `VaccumTrigger` drops held items and pulls them cleanly through the hatch along a local axis; `CameraEnterTrigger` blocks closing while a phone/item is inside and re-parents items to the receiving room (`VaccumTrigger.cs`, `WallHatch.cs`, `CameraEnterTrigger.cs`).
- [x] **11. Usable objects (locks, sockets, handles/hatches, levers, buttons)** — colour-coded `Padlock` & `WallKeySocket`, hinged `WallHatch`, spring-return `PullLever`, and `PressableButton` (`Padlock.cs`, `WallKeySocket.cs`, `WallHatch.cs`, `PullLever.cs`, `PressableButton.cs`).
- [x] **12. Animated interactive items (padlocks, books, key holes, panels)** — keyframe `TransformAnimation` (with custom Inspector drawer & scene preview), two-pose `LocalTransformTweener`, and coroutine-driven book/door/lever animations (`TransformAnimation.cs`, `LocalTransformTweener.cs`).
- [x] **13. Event-driven triggering** — `UnityEvent`s and C# events connect buttons, sockets, tables, hatches, Morse machine, levers, doors, sounds, and the finale without hard-coded scene coupling.
- [x] **14. Single- and multi-action indicator lights** — red/amber/green `IndicatorLight`s (`MaterialPropertyBlock`) driven by `MorseMachine` (per-letter progress), `WeightedTable` (mass threshold), `WallKeySocket`, and `LeverPuzzleController` (cross-room `[Flags]` bitmask).
- [x] **15. Reset Play Area** — returns the player to `WallPlacerController` cleanly, removes the old `ARAnchor`, re-enables plane visuals, and resets `ARCameraInsideLock` so the player cannot get locked out (`Player.cs`, `WallPlacerController.cs`, `ARCameraInsideLock.cs`).

### Additional Systems
- [x] **16. Out-of-bounds / wall-clipping lock & 2-stage guidance UI** — detects the camera overlapping solid geometry, hides `WorldRoot` on `WorldHidden` (keeping real camera passthrough visible for safety), shows a 3D arrow + distance-scaled return ball, and switches HUD text from *"follow the arrow"* → *"walk the phone into the ball"* once on screen (`ARCameraInsideLock.cs`).
- [x] **17. Asymmetric room switching (pass-and-play)** — hides the opposite player's chamber based on which side of `WorldRoot` the camera is on (`TheWall.cs`, `GameManager.cs`).
- [x] **18. Weighted Table physics puzzle** — non-alloc mass detection (`OverlapBoxNonAlloc`) that lowers dynamically and pauses kinematic interpolation if the AR parent shifts (`WeightedTable.cs`).
- [x] **19. Multi-condition Sliding Door controller** — requires correct active wall side + closed hatches + key socket / weighted table conditions (`SlidingDoorController.cs`, `SlidingDoor.cs`).
- [x] **20. Out-of-bounds item rescue** — automatically returns dropped/escaped items to their start position and zeroes velocity (`ReturnItemToPlayerTrigger.cs`, `PhysicalItem.ReturnToStart()`).
- [x] **21. Runtime procedural spatial audio** — synthesises 10 3D SFX types (`Beep`, `Click`, `Swoosh`, `DoorSlide`, `HatchCreak`, `UnlockChime`, `ErrorBuzz`, `PageFlip`, `Hum`, `Pop`) at runtime with zero audio file bloat (`ProceduralSoundGenerator.cs`).
- [x] **22. Escape Elevator Finale** — smoothly raises assigned transforms (e.g. roof/ceiling) upward over a configurable distance and duration, reveals/hides objects at start and completion, plays optional loop + arrival sounds, and fires events `EscapeElevatorSequence.cs`). No longer moves the XR Origin or camera.
- [x] **23. Custom Unity Editor tooling** — `TransformAnimationDrawer`, `TransformAnimationPreview`, `SnapRectTransformAnchorsToBounds`, `PortableAndroidTools`.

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

## 3. Class Reference & Module Connections

### A. Core, Setup & AR Anchoring (Features 1, 2, 15, 17)
| Feature | Class(es) | Key Methods / Fields | How It Connects |
|---|---|---|---|
| **Core AR Hub** | `GameManager.cs` | `ArSession`, `XrOrigin`, `PlaneManager`, `RaycastManager`, `AnchorManager`, `GetSideOfTheWall()`, `SetPlaneVisibility()`, `QuitGame()` | Singleton referenced by almost every system. Initializes `Player` into placement mode in `Awake()` and computes which side of `WorldRoot` (`Front`/`Back`) the camera is on using `InverseTransformPoint`. |
| **Mode Switching & Reset** | `Player.cs` | `EnterWallPlacementControllerMode()`, `EnterPlayerControllerMode()`, `_resetWorldButton` | Switches cleanly between `WallPlacerController` and `PlayerController`, starts/stops `ARCameraInsideLock`, and toggles the `Reset Play Area` button. |
| **2-Point Room Creation & Anchors** | `WallPlacerController.cs`<br>`SquareArea.cs` | `PlacementStage` enum, `ScanAreaRoutine()`, `CollectAnchorsAndMeasureCoverage()`, `TryCollectVirtualAnchor()`, `TryGetHorizontalARPlaneHit()`, `TryRaycastGroundPlane()`, `FinalizePlacement()`, `AttachWorldRootAnchor()` | Listens to `PlayerInputHandler.OnFingerDown/Move`. Scans `ARPlaneManager` planes and attaches scan anchors (`ARAnchorManager.AttachAnchor`), samples `_groundHeight` via `ARRaycastManager`, uses mathematical `Plane.Raycast` + `SquareArea` (`SideLength = Diagonal / √2`) for red/green preview, then positions `WorldRoot`, adds `ARAnchor`, and calls `Player.EnterPlayerControllerMode()`. |
| **Asymmetric Rooms** | `TheWall.cs` | `ActivatePlayerOne/Two()`, `DeactivePlayerOne/Two()`, `DeactivateNonPlayerSide()`, `ActivePlayerSide` | Lives on `WorldRoot`. Reads `GameManager.CameraSideOfWall` and toggles Player 1 / Player 2 room hierarchies so neither player sees the opposite side. |

### B. Entry Trigger, Anti-Clipping & Safety (Features 3, 16, 20)
| Feature | Class(es) | Key Methods / Fields | How It Connects |
|---|---|---|---|
| **Back Wall Seal & Door Close** | `UnhideObjectAfterEntering.cs` | `Update()`, `_forwardDotThreshold`, `OnPassLine`, `OnHide` | Runs while `!_arCameraInsideLock.IsLocked`. Checks camera local bounds inside the room (`InverseTransformPoint`) and `Vector3.Dot(camera.forward, transform.forward) >= 0.65`. Fires `OnPassLine` / `OnHide` (wired to `SlidingDoor.Close()`), activates the sealing back wall `_object`, and destroys itself. |
| **Wall-Clip Lock & Guidance UI** | `ARCameraInsideLock.cs` | `Update()`, `IsSphereOverlapping()`, `HasLineOfSight()`, `UpdateIndicators()`, `UpdateGuidanceUI()`, `SetLock()`, `SetLockPosition()` | Checks `Physics.OverlapSphere` around `arCamera` (ignoring `ARCameraLockIgnore` tag). On overlap, swaps `WorldRoot` to `WorldHidden` layer, shows `_ball` at last valid local point, shows `_arrow` when off-screen, and swaps `_guidanceText` between `_followArrowMessage` and `_walkToBallMessage`. Unlocks once clear with line of sight. |
| **Item Rescue** | `ReturnItemToPlayerTrigger.cs` | `OnTriggerExit()` | Calls `PlayerHand.Drop(interactable)` and `interactable.ReturnToStart()`, then zeroes `linearVelocity` / `angularVelocity`. |

### C. Interaction System & Items (Features 5, 6, 7, 8, 9)
| Feature | Class(es) | Key Methods / Fields | How It Connects |
|---|---|---|---|
| **Input → Raycast → Dispatch** | `PlayerInputHandler.cs`<br>`PlayerController.cs`<br>`InteractionManager.cs`<br>`IInteractable.cs` | `OnFingerDown/Move/Up`, `OnInteractPressed`, `TryIteract()`, `GetButtonIteract()`, `HoverInteract()`, `BeginInteraction()`, `HandleLockedInspectGestures()` | `InputSystem` (New Input) → `PlayerInputHandler` events → `PlayerController` physics-raycasts from touch/screen centre → `InteractionManager` calls `IInteractable` (`BeginInteract`/`MoveInteract`/`EndInteraction`) and shows the HUD button for `IButtonInteractable`. |
| **Pickup & Inspect Hand** | `PlayerHand.cs`<br>`PhysicalItem.cs`<br>`Key.cs` | `SetInHand()`, `HandleHoveringPhysical()`, `SetHoldLocked()`, `PanLockedScreenPosition()`, `AdjustLockedDistance()`, `Drop()`, `ReturnToStart()` | `PhysicalItem` implements `IInteractable` and hands itself to `PlayerHand.SetInHand()`. `PlayerHand` drives `_rigidbody.linearVelocity` toward the touch ray (with `Handheld.Vibrate()`), and supports hold-locked camera-facing + pinch-zoom/pan driven by `PlayerController`. `Key` extends `PhysicalItem` with an `ID`. |
| **Draggable Heavy Items** | `DraggablePhysicalItem.cs` | `BeginInteract()`, `CreateAnchorAndJoint()`, `FixedUpdate()`, `_verticalPullMultiplier`, `_maxPullDistance` | Inherits `PhysicalItem`, overrides `BeginInteract` to spawn a kinematic anchor + `SpringJoint` at the exact raycast hit point instead of putting the item in `PlayerHand`. |
| **Readable Books** | `Book.cs` | `Interact()`, `Open()`, `Close()`, `NextPage()`, `PreviousPage()`, `Animate()`, `OnDisable()` | Inherits `PhysicalItem` + implements `IButtonInteractable` (`Read`/`Close`). Locks to `PlayerHand` facing camera (`0.25m–0.7m` zoom), animates `_pagesLeft`/`_pagesRight`, and safely closes/drops on `OnDisable()`. |
| **Editable Paper** | `Paper.cs` | `Interact()`, `BeginWriting()`, `EndWriting()`, `StartDirectTyping()`, `IsAnyPaperWriting` | Inherits `PhysicalItem` + implements `IButtonInteractable` (`Write`/`Done`). Locks to `PlayerHand`, opens mobile `TouchScreenKeyboard` (or desktop keyboard), and sets `IsAnyPaperWriting` so `PlayerInputHandler` ignores game taps while typing. |

### D. Hatch, Vacuum & Usable Objects (Features 10, 11, 12)
| Feature | Class(es) | Key Methods / Fields | How It Connects |
|---|---|---|---|
| **Vacuum Transfer & Hatch** | `VaccumTrigger.cs`<br>`WallHatch.cs`<br>`CameraEnterTrigger.cs` | `VaccumTrigger.OnTriggerEnter()`, `WallHatch.Unlock/Open/Close/PreventClose()`, `CameraEnterTrigger.Update/OnTriggerExit()` | `VaccumTrigger` drops a held item (`PlayerHand.Drop`), checks which side of its local axis the body is on, and applies a controlled `VelocityChange` impulse through the wall. `CameraEnterTrigger` calls `WallHatch.PreventClose()` while a phone/item is inside and re-parents items to `_player1Transform` or `_player2Transform` on exit. |
| **Locks & Key Sockets** | `Padlock.cs`<br>`WallKeySocket.cs` | `OnTriggerEnter()`, `UseKey()`, `PlayCorrectKey()`, `PlayIncorrectKey()`, `OnUnlocked` / `OnActivated`, `OnDisable()` | Trigger detects `Key`, drops it from `PlayerHand`, compares `key.ID == _keyId`, plays `_correctKey` or `_incorrectKey` `TransformAnimation`, and fires `OnUnlocked` (Padlock drops as `PhysicalItem`) or `OnActivated` (WallKeySocket latches and feeds `SlidingDoorController`). |
| **Buttons & Levers** | `PressableButton.cs`<br>`PullLever.cs` | `Press()` / `Release()`, `StartPull()` / `ReleasePull()`, `OnPressed`, `OnTriggered` | Both implement `IInteractable`, animate in local space, trigger haptics + audio (`MorseToneSource` / `ProceduralSoundGenerator`), and fire both C# `event Action` and Inspector `UnityEvent`s. |
| **Animations & Editor Preview** | `TransformAnimation.cs`<br>`LocalTransformTweener.cs`<br>`TransformAnimationDrawer.cs`<br>`TransformAnimationPreview.cs` | `Play(target, onComplete)`, `AnimateToA/B()`, `Toggle()` | `TransformAnimation` runs multi-keyframe local pos/rot sequences (used by `Padlock`, `WallKeySocket`). `LocalTransformTweener` eases between Pose A & B with sound + `OnReachedA/B` events (used by `MorseMachine` hatch/panel). |

### E. Puzzles, Indicators, Audio & Finale (Features 4, 13, 14, 18, 19, 21, 22)
| Feature | Class(es) | Key Methods / Fields | How It Connects |
|---|---|---|---|
| **Morse Light, Tone & Machine** | `MorseLight.cs`<br>`MorseToneSource.cs`<br>`MorseMachine.cs` | `PlayText()`, `BlinkMorseLoop()`, `Stop()` / `PausePlayback()`, `GenerateToneClip()`, `SubmitSymbol()`, `RefreshLights()` | `MorseLight` drives emission + `MorseToneSource.SetTone()` (synthesized 800Hz sine wave); `_isStopped` ensures solving from the other room keeps it permanently off on `OnEnable()`. `MorseMachine` subscribes to dot/dash `PressableButton`s, updates per-entry `IndicatorLight`s (Red → Amber → Green), and fires `OnSolved`. |
| **Indicators** | `IndicatorLight.cs` | `SetRed()`, `SetAmber()`, `SetGreen()`, `ApplyColor()` | Uses `MaterialPropertyBlock` + optional point light so shared materials aren't duplicated; driven via direct refs or `UnityEvent`s from `MorseMachine`, `LeverPuzzleController`, `WeightedTable`, `WallKeySocket`, and `SlidingDoorController`. |
| **Weighted Table & Sliding Door** | `WeightedTable.cs`<br>`SlidingDoorController.cs`<br>`SlidingDoor.cs` | `EvaluateMass()`, `UpdateParentMovementStateFixed()`, `AreConditionsMet`, `EvaluateDoorState()`, `Open()`/`Close()` | `WeightedTable` sums non-held `Rigidbody.mass` via `OverlapBoxNonAlloc`, lowers smoothly, and fires `OnWeightReached`. `SlidingDoorController` checks `ActiveSide == _requiredSide`, `IsHatchClosed`, `_keySocket.IsActivated`, and `_weightedTable.IsTriggered` before calling `SlidingDoor.Open()/Close()`. |
| **Cooperative Lever Puzzle** | `LeverPuzzleController.cs` | `LeverLightMask` `[Flags]`, `TriggerLever()`, `ToggleMask()`, `OnSolved` | Subscribes to 4 `PullLever`s (2 per room). Pulling a lever XOR-toggles its bitmask of lights across **both** rooms; all 4 green fires `OnSolved` → `EscapeElevatorSequence.StartEscapeSequence()`. |
| **Procedural Spatial Audio** | `ProceduralSoundGenerator.cs` | `SoundType` (10 presets), `GenerateClip()`, `Play()`, `PlayLooping()` | Synthesises 44.1kHz PCM `AudioClip`s at runtime (oscillators + noise + envelope + low-pass filter) attached to 3D `AudioSource`s across doors, levers, buttons, hatches, and elevator. |
| **Escape Finale** | `EscapeElevatorSequence.cs` | `StartEscapeSequence()`, `EscapeRoutine()`, `DetachWorldRootFromARAnchor()`, `ApplyDropOffset()` | Destroys `WorldRoot`'s `ARAnchor`, calls `ARCameraInsideLock.EndCapture()`, lowers `XROrigin.CameraFloorOffsetObject` + kinematic floors together over `_descentDuration`, plays loop/arrival procedural sounds, reveals underground & exit UI, and connects to `GameManager.QuitGame()`. |

---

## 4. Architecture Decisions, AR Engineering Notes & Development History

### 1. Phase 2 Collaborative Development Workflow
- **Phase 2** was developed using an AI-assisted workflow with **Gemini**: features, puzzle mechanics, and interaction flows were designed and specified by the project author, with Gemini assisting on technical structure, implementation patterns, and test strategies. All generated code was reviewed, integrated into the Unity project, and validated through on-device hardware testing.
- Key defensive guards introduced during integration and testing include `OnDisable()` state cleanups across room-swapped interactables, `MorseLight._isStopped` to prevent solved audio/visual loops from restarting on re-activation, and `WeightedTable._isParentMoving` to keep kinematic table movement synchronised during parent transforms.

### 2. Superseded Prototypes & Design Trade-offs
- **Runtime Image Marker (`PaperMarkerCapture.cs`)** — Evaluated `ARTrackedImageManager` with `MutableRuntimeReferenceImageLibrary` (`5e60573`), but tracking proved too unstable for room-scale play. Replaced with horizontal plane scanning and two-point `SquareArea` anchoring.
- **Single-Point Placement (`TapToPlace.cs`)** — Replaced by the 4-stage `WallPlacerController` so a minimum 3m × 3m safe floor footprint and predictable room orientation are enforced before gameplay starts.
- **Touchscreen Item Throwing** — Removed (`PlayerController.cs`, line 199) following playtest feedback (`Assets/Notes/AdamNotes.md`) because touchscreen velocity throws were unreliable across a virtual dividing wall; replaced with `VaccumTrigger` for deterministic cross-room transfers.

### 3. AR-Specific Challenges & Engineering Solutions
- **Absence of physical walls in AR** — `ARCameraInsideLock` detects camera-to-wall overlap via `Physics.OverlapSphere`, shifts `WorldRoot` to the `WorldHidden` layer (preserving the live camera feed for physical safety), and guides the player back to the last valid point using a 3D directional arrow, return sphere, and 2-stage HUD prompt. *(Planned enhancement from playtest note #10: smooth distance-gradient fade near walls.)*
- **AR anchoring conflicting with scripted motion & physics** — `EscapeElevatorSequence` destroys the `ARAnchor` on `WorldRoot` before lowering `XROrigin.CameraFloorOffsetObject` so AR Foundation does not drag the stationary outer world downward. `WeightedTable` tracks weight drop purely in local space and temporarily disables kinematic `Rigidbody` interpolation while its parent hierarchy moves. `WallPlacerController` transitions from `ARRaycastManager` to a mathematical `Plane.Raycast` once `_groundHeight` is sampled so gaps between detected plane polygons never interrupt corner placement.
- **Deactivating room hierarchies mid-interaction** — Because `TheWall` toggles `Player1` and `Player2` hierarchies during pass-and-play swaps, stateful components guard against mid-coroutine deactivation: `MorseLight._isStopped` keeps a solved signal permanently silenced across re-enables, `WallKeySocket.OnDisable()` preserves latched key state if deactivated mid-animation, and `Book`/`Paper.OnDisable()` releases `PlayerHand` hold-lock cleanly.

### 4. Hardware-Only Bugs Caught During On-Device Testing
- Preview plane shader incompatible on mobile GPU (`fc6efb1`)
- `VaccumTrigger` impulse overly strong (`fc103bd`) and requiring local-space direction axes (`5485d8e`)
- Camera near-clip plane tightened for accurate `ARCameraInsideLock` sphere overlap (`d923928`)
- Resetting `WorldRoot` leaving `ARCameraInsideLock` locked at previous world coordinates (`d820c8a`)
- `MorseToneSource` output too loud on mobile speakers (`41ca2f2`)
- `MorseLight` restarting in `OnEnable()` after being stopped from the opposite chamber (resolved via `_isStopped` / `PausePlayback()`)

---

## 5. Module Learning Outcome Coverage

| LO | Weight | Implemented Functionality | Technical Implementation & Rationale |
|---|---|---|---|
| **LO1: AR Principles** | 20% | Plane scan → ground tap → 2-corner 3m×3m placement → anchored room traversal → side-of-wall swap | 6DoF SLAM (`ARSession`/`XROrigin`), `ARPlaneManager`, `ARRaycastManager` vs mathematical `Plane`, scan + `WorldRoot` `ARAnchor`s, `InverseTransformPoint`. Contrasts with superseded `PaperMarkerCapture` and single-point `TapToPlace`. |
| **LO2: Opportunities & Challenges** | 20% | 1:1 room walk, peering through hatch, vacuum transfer, elevator descent, wall-clip safety lock & Reset Play Area | Addresses AR wall clipping, `ARAnchor` vs scripted motion, touchscreen throwing reliability, mobile shader compatibility, and room-swap `OnDisable` lifecycle guards; future work includes distance fade gradient, `ARSession.stateChanged` UI, and Cloud Anchors. |
| **LO3: Implementation** | 35% | Complete end-to-end puzzle loop in `v0.5.5` | Modular namespaces (`EscapeCube.*`), `Player` mode switching, `IInteractable`/`IButtonInteractable` decoupling, `PlayerHand` physics/inspect lock, `UnityEvent` puzzle wiring, `ProceduralSoundGenerator`, and custom Editor preview tooling. |
| **LO4: User-Centred Design** | 25% | Guided room setup, initial table key onboarding, room colour coding, pinch-zoom book reading, pass-and-play flow | Readability and ergonomics (0.25–0.7m book zoom), physical safety (3m×3m floor verification, passthrough on clip, natural arm breaks during pass-and-play), and iterative fixes logged in `Assets/Notes/AdamNotes.md` (with Note #10 tracked as next polish item). |

---

## 6. Running, Testing & Troubleshooting

- **On-device testing (Android / ARCore):** Launch in a well-lit area with a textured floor (~3m × 3m clear space). Follow the 4-stage placement prompt, then use **Reset Play Area** at any time to re-anchor `WorldRoot` without restarting the app.
- **In-Editor simulation:** Open `ARGameProject/Assets/Scenes/EscapCube.unity` (or `EscapeWall.unity`) with Unity's **XR Simulation Environment** enabled. Desktop input supports mouse drag/scroll for inspecting books and `E` to trigger contextual `IButtonInteractable` actions (guarded when typing on `Paper`).
- **Common tracking fallback:** If plane detection stalls on a uniform surface, point the device toward a textured floor area or tap **Reset Play Area** to clear scan anchors and restart `WallPlacerController`.

Add this as a new section at the bottom of the document:

---

## 7. AI Tool Usage

### Details
**Tool:**  
Gemini (Google)

**Purpose:**  
Assisted during Phase 2 collaborative development, including technical structure, implementation patterns, and generation of high-level flow diagrams (e.g., the system connection diagram in Section 2).

**What was suggested:**  
Feature breakdowns, puzzle interaction flows, defensive coding patterns (such as `OnDisable` guards and state preservation across room swaps), and Mermaid-style architecture diagrams.

**What I changed / rejected:**  
All generated code and diagrams were reviewed against the intended design and on-device behaviour. Diagrams were refined for accuracy against the actual class relationships. Code suggestions were integrated only after manual validation and hardware testing; several were adjusted or discarded where they conflicted with AR tracking or pass-and-play requirements.

**How I validated the result:**  
Compared diagrams and suggested patterns against the final class implementations, Unity Event wiring, and on-device test results recorded in development notes.

---

### Details
**Tool:**  
Grok (xAI)

**Purpose:**  
Used to summarise project information and help structure sections of this portfolio document from existing code, commits, and design notes.

**What was suggested:**  
Structured summaries of systems, feature checklists, class connection tables, and learning-outcome mappings.

**What I changed / rejected:**  
All output was cross-checked against the repository (including commit history and the `v0.5.5` tag). Wording was edited for accuracy and completeness; any claims that did not match the implemented code or tested behaviour were corrected or removed.

**How I validated the result:**  
Verified every referenced class, method, and feature against the source files in the final release commit and confirmed on-device behaviour where relevant.

---

**Note:** AI tools were used only for assistance with structure, summaries, diagrams, and drafting. No AI-generated code is presented as student-authored evidence for Learning Outcome 3. All implementation, integration, testing, and final technical decisions were performed and validated by the author.
