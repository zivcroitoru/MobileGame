# PAW PATH — Game Design & Technical Architecture Bible

> **Version:** 1.0 (Build-Ready)  
> **Target Project:** `Paw Path` (`com.ziv.pawpath`) — Unity 6 LTS (URP 17.6.0), C#, Android Portrait, ARM64, Min API 29  
> **Primary Reference Analyzed:** *Love Match Flip & Jump 3D* (`http://www.youtube.com/watch?v=d0_cV7jS5Xg`, 43.35s, 1080×2212 @ 60fps, 130 frames sampled at 3fps + 10fps/6fps motion strips + 22.05kHz audio onset analysis)  
> **Repo Alignment:** Built directly onto the existing two-assembly architecture (`Assets/Scripts/Services` ← `Assets/Scripts/Game`), `Bootstrap → Home ↔ Level` flow (`ScreenFlow`), `ISaveService`, `ISettingsService`, and `IConfigService`.

---

## Table of Contents

1. [Executive Summary & Core Pillars](#1-executive-summary--core-pillars)
2. [Reference Video Frame & Audio Reverse-Engineering](#2-reference-video-frame--audio-reverse-engineering)
   - [2.1 Timeline Breakdown (0.00s – 43.35s)](#21-timeline-breakdown-000s--4335s)
   - [2.2 Core Physics & Control Feel](#22-core-physics--control-feel)
   - [2.3 Camera & Portrait Framing](#23-camera--portrait-framing)
   - [2.4 Cutout Diorama Art Style, Hex Palettes & Lighting](#24-cutout-diorama-art-style-hex-palettes--lighting)
   - [2.5 Level Geometry, Interactive Props & Pacing](#25-level-geometry-interactive-props--pacing)
   - [2.6 UI, HUD Anchors & Micro-Feedback](#26-ui-hud-anchors--micro-feedback)
   - [2.7 Audio Track & SFX Timing Analysis](#27-audio-track--sfx-timing-analysis)
3. [Paw Path Adaptation — Core Loop, Twist & Meta](#3-paw-path-adaptation--core-loop-twist--meta)
   - [3.1 Core Loop + Mid-Flight Tap Drop/Dash](#31-core-loop--mid-flight-tap-dropdash)
   - [3.2 Multi-Treat Ricochets & 3-Star Rating Rules](#32-multi-treat-ricochets--3-star-rating-rules)
   - [3.3 Meta Progression: Fish Treats, Shop & Daily Feeding Streak](#33-meta-progression-fish-treats-shop--daily-feeding-streak)
4. [3-Level Blockout Specifications (Full Dimensions & ASCII Diagrams)](#4-3-level-blockout-specifications-full-dimensions--ascii-diagrams)
   - [4.1 Shared World Metric & Grid Standards](#41-shared-world-metric--grid-standards)
   - [4.2 Level 1 — Kitchen Counter](#42-level-1--kitchen-counter)
   - [4.3 Level 2 — Living Room Sofa](#43-level-2--living-room-sofa)
   - [4.4 Level 3 — Backyard Patio](#44-level-3--backyard-patio)
5. [Unity 6 LTS Technical Architecture & Implementation Spec](#5-unity-6-lts-technical-architecture--implementation-spec)
   - [5.1 Scene Hierarchies (`Bootstrap`, `Home`, `Level`)](#51-scene-hierarchies-bootstrap-home-level)
   - [5.2 Physics, 2.5D Z-Constraints, Layers & Materials](#52-physics-25d-z-constraints-layers--materials)
   - [5.3 C# Script & Assembly Architecture (`Services` vs. `Game`)](#53-c-script--assembly-architecture-services-vs-game)
   - [5.4 ScriptableObject Data Schemas](#54-scriptableobject-data-schemas)
   - [5.5 Camera, HUD & Safe-Area Implementation](#55-camera-hud--safe-area-implementation)
   - [5.6 URP 17.6.0 Cutout Diorama Shader & Lighting Recipe](#56-urp-1760-cutout-diorama-shader--lighting-recipe)
   - [5.7 VFX, SFX & Android Haptics Matrix](#57-vfx-sfx--android-haptics-matrix)
6. [Step-by-Step Build Checklist & Acceptance Criteria](#6-step-by-step-build-checklist--acceptance-criteria)

---

## 1. Executive Summary & Core Pillars

**Paw Path** is a one-thumb, portrait-mode 2.5D physics puzzle-flinger for Android. Players swipe to launch an adorably floppy ragdoll cat (or unlockable dog) across monochromatic cutaway household diorama rooms toward a food bowl. While adopting the tactile physics juice, cutout diorama aesthetic, and frictionless 5–15 second level cadence of *Love Match Flip & Jump 3D*, **Paw Path** elevates the core loop with two distinct design hooks:

1. **Mid-Flight Tap Drop / Dash:** Once airborne, a single tap triggers a crisp downward **Pounce Drop** (or directional micro-dash when swiping) to cancel unwanted horizontal overshoot, thread vertical gaps, or stomp onto moving targets.
2. **Multi-Treat Ricochet Lines:** Three floating **Fish Treats** are placed along trick bank-shot trajectories off household props (bouncy ramps, cushions, pushable stools). Reaching the food bowl clears the stage; collecting 1/2/3 treats in the run awards 1/2/3 stars and bonus Fish Treats.

| Pillar | Concrete Target |
| :--- | :--- |
| **Session Cadence** | 1–3 min sessions; 4–18 sec per level attempt; `< 0.25s` instant restart |
| **Input Ergonomics** | 100% single-thumb portrait (`1080×1920` baseline, scales to `9:19.5` / `1080×2212` via `SafeAreaFitter`) |
| **Frame Rate Budget** | Locked `60 FPS` on mid-range Android (`Application.targetFrameRate = 60`, `vSyncCount = 0`), `< 45` draw calls, `< 40k` tris on screen |
| **Visual Clarity** | High-saturation foreground actors/props (`Z = 0.0`) strictly separated from desaturated patterned back walls (`Z = +1.8..+2.8`) |
| **Audio Feel** | Tactile ASMR-like pop/thud/sparkle SFX with pitch escalation; clean zero-clutter mix (optional subtle toggleable ambience) |

---

## 2. Reference Video Frame & Audio Reverse-Engineering

### 2.1 Timeline Breakdown (0.00s – 43.35s)

Measured from 3 fps extraction (130 frames) + 10 fps launch strip (`1.00s–2.00s`) + 6 fps spinner strip (`27.50s–29.00s`):

| Time Window | Level & Title | Palette | Mechanics Introduced / Observed | Attempts / Duration | Praise & Reward |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `0.00s – 3.99s` | **Level 1** *"First Meeting"* | Magenta Pink (`#D9327A`) | Single rectangular box room; rolling pink office chair in center; `SWIPE TO PLAY` gesture overlay. 1 swipe flips boy over/through chair into girl. | 1 fling (`0.40s` flight), clear overlay at `3.00s` | `"Wow!"` (cyan), `+50` cash (`0→50`), Unlock Ring `0%→19%` |
| `4.00s – 18.99s` | **Level 2** *"Meet at the Office"* | Mint Emerald (`#2BC378`) | 3-tier vertical office cutout: upper ledge → drop to mid-floor with pushable white copier + **hinged white door** → right shaft wall-slide → bottom floor with rolling chair + goal bottom-left. Off-screen goal indicator bubble activates at `6.33s`. | 6 flings (`6.67s–15.67s`), door pushed open at `11.00s`, wall-bounce win at `15.67s` | `"Perfect!"` (orange-gold), `+50` cash (`50→100`), Unlock Ring `23%→40%` |
| `19.00s – 27.32s` | **Level 3** *"Coffee Together"* | Royal Violet (`#551EF3`) | Diagonal 45° stepped chute with smooth rounded corners; tall wooden bar stool on mid-landing; low-friction tumble down sloped floor into bottom-right pocket. | 2 flings (`20.33s`, `22.33s`), gravity-assisted slide win at `23.33s` | `"Good!"` (magenta), `+50` cash (`100→150`), Unlock Ring `40%→60%` |
| `27.33s – 43.35s` | **Level 4** *"Break Time"* | Cobalt Sky Blue (`#246BF5`) | Elevated start shelf with pushable white cabinet → **rotating motorized spinner bar** (`~215°/s` free spin) → sweeping `1.4m` curved corner catch basin → lower chamber with goal bottom-left. Heavy cabinet jams/tilts spinner into a ramp (`31.0s–38.0s`). | 9 flings (`29.33s–41.33s`), comic wall-spark bursts at `36.00s` & `41.00s`, wall-bank win at `41.67s` | `"Wow!"` (cyan), `+50` cash (`150→200`), confetti + hug |

### 2.2 Core Physics & Control Feel

Empirical measurements from `strip_launch_10fps.jpg` (`1.00s–2.00s`) and multi-bounce sequences (`sheet_02.jpg`, `sheet_05.jpg`):

* **Swipe-to-Fling Vector & Speed:**
  * Launch occurs on finger **release** (or immediately after swipe threshold displacement). In Level 1 (`1.15s–1.50s`), the character crosses ~`4.2 m` (70% of the ~`6.0 m` room width) in `0.35 s` while rising ~`1.4 m` above launch height.
  * Derived launch velocity: `v_x ≈ 10.5 – 12.5 m/s`, `v_y ≈ 8.5 – 11.5 m/s` (scaled by swipe length within `[0.65×, 1.35×]`).
  * **Gravity Scale:** Clearly snappier than Earth `-9.81 m/s²` so arcs feel punchy rather than floaty. Apex-to-floor fall time over `~3.2 m` (Level 2 right shaft `11.33s–12.00s`) is `~0.52 s` → **`g ≈ -22.0 to -25.0 m/s²`** (`~2.4×` standard gravity).
* **Angular Spin:**
  * Measured frame-by-frame in `strip_launch_10fps.jpg`: `0.20s` (`30°`) → `0.30s` (`65°`) → `0.40s` (`115°`) → `0.50s` (`170°`) → `0.60s` (`210°`).
  * Average forward flip speed: **`480°/s – 550°/s` (`8.4 – 9.6 rad/s`)** about world `Z` (`-direction * Vector3.forward`), applied purely to the pelvis/root so limb joints follow cleanly without fighting.
* **Ragdoll Stiffness & Pose Recovery:**
  * The character behaves as a **compact semi-rigid active ragdoll** (central capsule/pelvis drives trajectory; limbs have tight angular limits `±35°–55°` and high joint damping so arms/legs flail comically without snagging inside thin colliders).
  * **Zero Wait-to-Stand Penalty:** After landing prone (`6.67s–8.33s`, `12.67s–14.33s`, `32.00s–35.00s`), the character does **not** force a slow stand-up animation before accepting the next swipe—the player can fling again immediately from any orientation (`tapCooldown ≈ 0.22–0.26s`).
  * **Win-State Snap Recovery:** Within `0.25 s` of touching the target (`2.33s → 2.67s`, `16.67s → 17.00s`, `42.33s → 42.67s`), physics simulation freezes (`isKinematic = true`), ragdoll blends/snaps cleanly to an upright victory animation, and camera zooms in.
* **Bounce, Friction & Wall-Slide:**
  * **Restitution (Bounciness):** Moderate-snappy (`0.32–0.42` on walls/floors; `0.55–0.70` on bouncy props/cushions). Notice at `35.67s → 36.00s` and `41.00s → 41.33s`, wall impacts rebound cleanly at ~`45%` incoming horizontal speed without wild pinball jitter.
  * **Wall-Slide & Curved Corners:** Vertical walls use low dynamic friction (`0.15–0.20`) so characters slide smoothly downward instead of sticking (`11.33s–12.00s`). Large quarter-circle inner fillets (`R = 1.2–1.5 m`, `lvl4_wallspark.jpg`) convert downward velocity smoothly into horizontal momentum.

### 2.3 Camera & Portrait Framing

Verified directly from `lvl1_pre.jpg`, `lvl2_door.jpg`, `lvl4_wallspark.jpg`, and `lvl1_clear.jpg`:

* **Projection:** **Low-FOV Perspective (`FOV = 30°`)**, **NOT Orthographic**.
  * *Proof:* In `lvl1_pre.jpg`, both left and right inner bevel walls visibly recede toward the back wall vanishing point; in `lvl2_door.jpg`, floor thickness undersides and the inward-swinging hinged door exhibit true depth foreshortening.
  * *Camera Distance:* Positioned at `Z = -16.5 m` (yielding a visible world vertical span of `2 * 16.5 * tan(15°) ≈ 8.84 m` and horizontal span of `~4.97 m` at `9:16` or `~4.32 m` at `9:18.4`, expanded slightly to `Z = -18.5 m` for wider rooms so `~6.0 m` fits comfortably with foreground cutout margins).
* **Follow Damping & Look-Ahead:**
  * Tracks character pelvis smoothly in `LateUpdate` via `Vector2.SmoothDamp` (`smoothTimeX = 0.14s`, `smoothTimeY = 0.16s`).
  * Subtle velocity/launch-direction look-ahead (`±0.8 m` X, `-0.4 m` Y when falling so the player sees upcoming ledges below).
* **Room Bounds Clamping:**
  * Clamped to `Bounds2D` per level with `~0.6–0.9 m` of solid foreground cutout border always visible on outer edges, ensuring the player never sees outside the cutout slab into void.
* **Win Zoom-In:**
  * Upon goal trigger (`strip_launch_10fps.jpg` `0.80s → 0.90s` and `lvl1_clear.jpg`), camera smoothly eases over `0.55 s` (`EaseOutCubic`) toward `(goalPos.x, goalPos.y + 0.35, -11.5)` (`~1.4×` zoom), framing the celebratory animation neatly above the Level Clear unlock ring and `CONTINUE` button.

### 2.4 Cutout Diorama Art Style, Hex Palettes & Lighting

Exact RGB/Hex values sampled via Pillow from full-resolution `1080×2212` reference frames:

| Room Theme | Foreground Cutout Slab | Cutout Bevel / Rim | Floor Top Surface | Recessed Back Wall | Wallpaper Motif (`-10%` lum) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Ref Lvl 1 — Pink** | `#CC347D` → `#E13C88` | `#DC468E` / `#F570B2` | `#E952A1` | `#90295E` | `#7A1F4E` |
| **Ref Lvl 2 — Mint** | `#2BC378` | `#52E09A` | `#39D98B` | `#248E5D` | `#1A7A4C` |
| **Ref Lvl 3 — Violet** | `#551EF3` | `#7A4BFF` | `#4515C9` | `#3C10AF` | `#2E0B8A` |
| **Ref Lvl 4 — Blue** | `#246BF5` | `#5CA0FF` | `#3489FF` | `#1C49B0` | `#14388C` |

**5-Layer Depth Stack (Front to Back along `+Z`):**

| Z-Plane | Layer Role | Visual Treatment |
| :--- | :--- | :--- |
| `Z = -0.80` to `-0.45` | **Foreground Cutout Frame** | Unlit/half-Lambert solid monochromatic cross-section face with `0.12 m` rounded outer bevel & `0.25–0.35 m` inner corner fillets. Subtle vertical gradient (slightly brighter toward lower edge). |
| `Z = -0.45` to `+0.55` | **Playable Cavity Corridor** | Inner side walls, ceilings, floors, ramps, and curved chutes (`1.0 m` active collider thickness). Top floor faces catch crisp cool-white directional bounce. |
| `Z = 0.00` | **Hero & Interactive Props** | High-saturation characters, food bowl, Fish Treats, pushable furniture, hinges, sliders. Crisp silhouette readability, subtle warm rim light. |
| `Z = +0.55` to `+1.60` | **Hanging Cone Spotlights** | Matte conical lamp shades suspended on thin vertical rods from ceilings; each carries a soft additive/alpha-blended light-cone mesh (`alpha 0.24 → 0.0` over `1.6 m`). |
| `Z = +1.60` to `+2.60` | **Recessed Decor & Back Wall** | Desaturated, room-tinted static props (desks, cabinets, framed wall art, houseplants, clocks) mounted in front of the patterned back wall (4-point rounded diamond tile repeated every `1.35 m × 1.35 m`). Never casts distracting harsh shadows onto `Z = 0`. |

### 2.5 Level Geometry, Interactive Props & Pacing

* **Multi-Tier Cutaway Rooms:** Vertical shafts and staggered shelves force directional changes (right → drop → left → bounce), keeping levels compact (`6–11 m` wide × `8–16 m` tall) so the portrait viewport always shows meaningful spatial context.
* **Curved Corners & 45° Chutes:** Rounded fillets (`R = 0.30 m` standard; `R = 1.20–1.50 m` sweeping slides) eliminate dead-corner soft-locks where ragdolls get stuck at 90° wall intersections.
* **Pushable 3D Furniture:** Office chairs (mass `~1.8 kg`, rolling/tipping), printers/cabinets (`~4.5 kg`, heavy enough to block or jam spinners), bar stools (`~1.2 kg`, topples on brush). All constrained to `Z = 0` (`FreezePositionZ | FreezeRotationX | FreezeRotationY`) so props tumble cinematically in 2.5D without ever falling out of the room toward the camera.
* **Hinged Doors (`lvl2_door.jpg`):** Vertical hinge axis (`Y` axis!), swings inward into `+Z` (away from the camera) so the player flips cleanly *through* the doorway while the door visually swings open behind the play plane without blocking the view!
* **Motorized / Torque-Limited Spinners (`strip_spinner_6fps.jpg`):** Capsule bar pivoted on `Z` axis with `HingeJoint` motor (`targetVelocity = 215 deg/s`, `force = 25–40 N·m`). Spins continuously in open air, knocks light actors cleanly, yet stalls realistically into an angled ramp if a heavy prop wedges beneath it.
* **Difficulty Pacing:**
  * *Level 1:* Zero-failure 1-shot sandbox (teaches swipe direction & physics bounce in 3 seconds).
  * *Level 2:* Multi-tier navigation + first dynamic obstacle (door/platform) + introduces off-screen goal pointer.
  * *Level 3:* Sloped geometry + momentum management + moving/timed elements.

### 2.6 UI, HUD Anchors & Micro-Feedback

Measured directly from `1080×2212` reference screens (`lvl1_pre.jpg`, `lvl1_clear.jpg`, `lvl2_door.jpg`, `lvl4_wallspark.jpg`):

| Element | Anchor (Normalized Safe Area) | Size (% of `1080×1920` Ref) | State Rules & Behavior |
| :--- | :--- | :--- | :--- |
| **Settings / Restart Button** | Top-Left `(0.08, 0.94)` | `96×96 px` (`8.9% W`) | Shows white **Gear** icon pre-first-swipe → swaps immediately on first swipe to white **Counter-Clockwise Restart Arrow**. |
| **Level Pill** | Top-Center `(0.50, 0.94)` | `260×76 px` | Translucent dark pill (`rgba(0,0,0,0.28)`), bold white uppercase TMP (`LEVEL 1`) with `3px` dark outline. Always visible. |
| **Currency Counter** | Top-Right `(0.86, 0.94)` | `230×72 px` | White pill, `#1D2452` `4px` outline, overlapping currency icon on left, bold navy tabular numerals. Punches `1.0 → 1.18 → 1.0` per flying treat arrival. |
| **Level Subtitle Ribbon** | Top-Left `(0.30, 0.84)` | `540×86 px`, Rot `-5°` | Cyan/white slanted brushstroke pill (`First Meeting` → `Kitchen Counter`). Slides out left & fades (`0.22s`) on first swipe. |
| **Pre-Swipe Shop Tab** | Mid-Right Edge `(1.00, 0.44)` | `210×130 px` | Cyan half-pill anchored flush right with storefront awning icon + `SHOP`. Slides off-screen right (`0.20s`) on first swipe. |
| **Swipe Tutorial Box (Lvl 1)** | Lower-Center `(0.50, 0.14)` | `640×310 px` | Dark translucent rounded card (`rgba(0,0,0,0.22)`), animated hand dragging up-right with tapering white swipe trail + starburst + `SWIPE TO PLAY`. Fades permanently on first swipe. |
| **Off-Screen Goal Bubble** | Dynamic viewport edge clamp (margin `68 px` inside safe area) | `116×116 px` | Appears whenever target bowl is outside camera frustum. White teardrop pin with `#1D2452` border, tail rotated toward bowl world-to-screen angle, inner **Bowl / Finish Flag icon** kept upright (`rotation = 0`). |
| **Comic Impact VFX** | World-space at collision contact | `0.7–1.2 m` | Wall hit (`v_rel > 5.5 m/s`): crisp white tangent bar + 4 outward radial tick strokes (`0.18s`). Floor/prop hit: 5 radial spark lines + soft white dust puff (`0.25s`). |
| **Floating Praise Text** | World-space above impact (`+1.2 m Y`) | `~180 px` height | Tiered pop: `"Good!"` (`#FF4FA8`), `"Perfect!"` (`#FF9F1C`), `"Wow!"` (`#24D2FF`). Elastic pop (`0 → 1.25 → 1.0` in `0.18s`), float `+0.8 m` & fade out over `0.85s`. |
| **Confetti + Currency Fly-Up** | Goal world pos → Top-Right UI pill | 40 confetti + 8 treats | Confetti erupts at `t+0.00s`; 8 Treat icons burst radially (`t+0.45s`), pause `0.15s`, then Quadratic-Bezier fly into top-right pill (`t+0.60s–1.25s`) while counter ticks up smoothly. |
| **Level Clear Overlay** | Banner `(0.26, 0.78)`, Unlock Ring `(0.50, 0.27)`, Continue `(0.50, 0.10)` | Banner `480×150`, Ring `240×240`, Btn `560×175` | Enters at `t+1.25s`. Slanted cyan/violet `Level Clear` badge; circular **Unlock Progress Ring** fills silhouette (`+20%` per clear, e.g., `0%→20%→40%→60%`); glossy lime-green `CONTINUE` button (`#78F000 → #47C900` bevel). |

### 2.7 Audio Track & SFX Timing Analysis

Verified by direct audition of `audio.mp3` + programmatic RMS/Zero-Crossing-Rate transient detection (`27` detected peaks across `43.35s`):

| Event | Observed Timestamps (s) | Acoustic Signature | Design Rule for Paw Path |
| :--- | :--- | :--- | :--- |
| **Launch Pop / Whoosh** | `1.55`, `6.97`, `11.17`, `13.82`, `20.72`, `29.69`, `34.81`, `38.33`, `42.11` | Short hollow rubbery `"bloop-pop"` (`~65 ms`, mid-band `ZCR 0.11–0.20`, `-16 to -24 dB`) with pitch shift proportional to swipe power. | Layer crisp bubble-pop (`55 ms`) + airy upward cloth/paw whoosh (`140 ms`); randomize pitch `0.94–1.08` and add `+0.08` pitch on full-power swipe. |
| **Body / Wall Thud** | `19.34`, `27.71`, `32.69`, `33.71`, `35.66`, `37.83`, `40.18`, `41.43` | Warm muted low-end thump (`~45 ms`, `ZCR 0.025–0.079`, `-13 to -24 dB`) — sounds padded/rubbery, never harsh metallic bang. | Velocity-mapped volume (`InverseLerp(2.5, 14.0, relVel)`), cooldown `0.07s` per ragdoll to prevent machine-gunning on multi-bone contacts; distinct soft-cushion vs. hard-counter clips. |
| **Prop Clatter / Door** | `1.90`, `11.17`, `14.97`, `21.33`, `30.00` | Light hollow plastic/wood knock layered subtly under body thud. | Trigger from `InteractiveProp.OnCollisionEnter` (`relVel > 2.0 m/s`), `-4 dB` under hero thud. |
| **Goal Hit + Win Fanfare** | `1.90` (L1), `16.29` (L2), `23.84` (L3), `42.11` (L4) | Instant crisp confetti `"pop!"` (`ZCR 0.22`) → immediate cheerful ascending 4-note **marimba/glockenspiel major arpeggio** (`C5–E5–G5–C6`, `~0.75 s`). | Sync confetti pop + happy cat `"meow-purr!"` chirp (`0.00s`) → bright marimba arpeggio (`+0.08s`) → crisp treat-collect ticks (`+0.60s`, ascending semitone per treat hitting top-right pill). |
| **BGM Policy** | Silent throughout reference | Zero background music; hyper-clean ASMR tactile feedback loop. | Default to clean SFX-only focus (matches reference feel); optional ultra-light toggleable lo-fi marimba loop at `-22 dB` ducked `-8 dB` on win fanfare. |

---

## 3. Paw Path Adaptation — Core Loop, Twist & Meta

### 3.1 Core Loop + Mid-Flight Tap Drop/Dash

Every level runs as a snappy 4-state finite state machine (`LevelState: PreLaunch → Airborne / Active → WinSequence → ClearOverlay`):

1. **Aim & Swipe Launch (One-Thumb):**
   * Player touches anywhere outside interactive UI and drags (`minSwipe = 3.5%` screen height, `fullPower = 24%` screen height).
   * **Optional Subtle Preview:** While dragging from rest (`PreLaunch` or grounded speed `< 0.8 m/s`), render 6 fading dotted arc beads (`0.35 s` lookahead) pointing along the launch vector; disappears immediately on release so the screen stays spotless like the reference.
   * On release, `CatRagdoll.Launch(...)` applies a uniform XY velocity change across all ragdoll bones + controlled pelvis Z-spin (`~500°/s`), swaps Settings → Restart, and hides Shop & Subtitle.
2. **The Paw Path Twist — Mid-Flight Tap Drop / Dash (`MidFlightAction`):**
   * **Rule:** Each launch grants **1 Mid-Flight Charge** (visually shown as a soft glowing paw-halo ring around the cat's collar or 1 pulsing paw-pip under the Level pill; recharges automatically whenever the cat touches any floor/platform for `≥ 0.12 s` or launches again).
   * **Trigger:** While airborne (`!IsGrounded` and `timeSinceLaunch >= 0.14s`), a **quick tap** (`drag < 3.5%` screen height, duration `< 0.22s`) triggers **Pounce Drop**:
     * Kills `75%` of current horizontal velocity (`v_x *= 0.25f`).
     * Applies instant crisp downward impulse (`v_y = Mathf.Min(v_y, -13.5f)` m/s) + tightens ragdoll curl briefly (`0.18s`).
     * Fires a radial cyan/white downward shock-ring VFX + crisp `"zip-drop!"` SFX + light Android haptic click (`15 ms`).
   * **Directional Micro-Dash Variant (Swipe Mid-Air):** If the player performs a short horizontal swipe mid-air while the Mid-Flight Charge is ready, instead of pure drop, the cat executes a **Pounce Dash** (`Δv_x = sign(drag.x) * 7.5 m/s`, `v_y = Mathf.Max(v_y, 2.5f)` m/s) to clear narrow gaps or reach elevated ledges (critical in Level 2).
   * **Zero-Punishment Recovery:** If the cat misses the bowl and lands elsewhere on the floor/cushion, the player simply swipes again immediately — no fail screen unless hitting a dedicated out-of-bounds hazard (none in Levels 1–3; failure is purely self-selected via Restart or par-bonus loss).

### 3.2 Multi-Treat Ricochets & 3-Star Rating Rules

* Every level places **3 Floating Fish Treats** (`TreatCollectible`, trigger sphere radius `0.55 m`) along rewarding ricochet lines off props, ramps, or cushions.
* **Ricochet Bonus Multiplier:**
  * Collecting a treat directly awards `+10` Fish Treats + `"Yum!"` pop.
  * Collecting a treat **after at least 1 bounce** off a counter/cushion/wall within the same launch triggers a **Ricochet Spark** (`"Bank Shot!"` / `"Nice!"`, `+15` Fish Treats, ascending harmonic chime `C5 → E5 → G5`).
  * Collecting all 3 treats in a single launch triggers `"Purrfect!"` gold praise text on bowl contact.
* **3-Star Rating Matrix (Saved per Level via `ISaveService`):**

| Stars Earned | Condition | Praise Text on Bowl Hit | Bonus Fish Treats |
| :--- | :--- | :--- | :--- |
| **★☆☆ (1 Star)** | Reach Food Bowl (`0–1` treats collected) | `"Good!"` (`#FF4FA8`) | Base `winReward` (`50`) |
| **★★☆ (2 Stars)** | Reach Food Bowl + `2` treats collected | `"Perfect!"` (`#FF9F1C`) | Base `50` + `20` treat bonus |
| **★★★ (3 Stars)** | Reach Food Bowl + all `3` treats collected (any launch count, or single-shot flair) | `"Wow!"` / `"Purrfect!"` (`#24D2FF`) | Base `50` + `45` treat bonus + `3-Star Chest +25` (first time only) |

### 3.3 Meta Progression: Fish Treats, Shop & Daily Feeding Streak

Integrates seamlessly with the existing `CoinCounter` (`coins` key → displayed with Fish Treat icon), `UpgradeShop`, and `EconomyConfig`:

1. **Currency (`Fish Treats`):**
   * Backed by existing `CoinCounter.CoinsKey` (`"coins"`) in `ISaveService` so existing saves stay backward-compatible.
   * **Sources:** In-level Fish Treats (`10–15` each), Level Clear Base (`50` + `rewardUpgradeLevel * 15`), First-Time 3-Star Bonus (`+25`), Daily Feeding Streak (`+50` to `+300`).
2. **Cosmetic Shop (`Home` & Pre-Swipe `SHOP` Tab):**
   * Three clean tabs inside a bottom-sheet modal (plus existing **Treat Magnet / Reward Bonus** upgrade from `UpgradeShop`):
     * **Pet Skins / Breeds (5 items):** Tabby Cat (Free), Tuxedo Cat (`150`), Calico Cat (`300`), Shiba Pup (`500`), Corgi Pup (`750`).
     * **Hats & Accessories (4 items):** None (Free), Chef Toque (`120` — *also unlocked at 100% via Level Clear Unlock Ring!*), Red Bowtie (`200`), Crown (`450`), Sun Hat (`350`).
     * **Custom Food Bowls (4 items):** Classic Ceramic (Free), Gold Fish Bowl (`180`), Sushi Boat (`320`), Garden Planter (`480`).
   * **Level Clear Unlock Ring:** Mirrors the reference's `0% → 20% → 40% → 60% → 80% → 100%` circular silhouette meter! Every level clear advances the active featured cosmetic (`Chef Toque` → `Tuxedo Cat` → `Gold Fish Bowl`) by `+34%` across the 3-level vertical slice (or `+20%` in full 5-level chapters) so players feel immediate unlock momentum on Level 1 clear!
3. **Daily Feeding Streak (7-Day Retention Loop):**
   * Stored strictly through `ISaveService` using integer keys (zero schema break on `ISaveService.GetInt/SetInt`):
     * `"streak_last_ymd"` (UTC integer `YYYYMMDD`, e.g., `20261129`)
     * `"streak_day"` (`1..7`)
     * `"streak_claimed_ymd"` (UTC integer `YYYYMMDD`)
   * **Streak Logic on `Home` entry:**
     * If `todayYmd == lastYmd`: already checked in today.
     * If `todayYmd == yesterdayYmd`: increment `streak_day` (wraps `7 → 1` after full week).
     * Otherwise: reset `streak_day = 1`.
     * If `streak_claimed_ymd != todayYmd`, pop a compact 1-tap **"Feed Daily Streak!"** banner on `Home`:
       * Day 1: `+50 Treats` | Day 2: `+75 Treats` | Day 3: `+100 Treats` | Day 4: `+125 Treats` | Day 5: `+150 Treats` | Day 6: `+200 Treats` | Day 7: **`+300 Treats` + Rare "Chef Hat" / "Golden Collar" cosmetic**.

---

## 4. 3-Level Blockout Specifications (Full Dimensions & ASCII Diagrams)

### 4.1 Shared World Metric & Grid Standards

* **1 Unity Unit = 1 Meter.** Play plane is **`Z = 0.0`**.
* **Cat Ragdoll Envelope:** Standing height `0.95 m`, prone length `1.10 m`, pelvis sphere/capsule radius `0.26 m`, total mass **`3.0 kg`**.
* **Food Bowl Goal:** Base diameter `0.95 m`, height `0.40 m`; Trigger Box Collider `1.35 m (W) × 0.90 m (H) × 1.50 m (D)` centered `+0.30 m` above bowl rim (generous catch feel so glancing paw/head touches still celebrate cleanly).
* **Cutout Cavity Depth:** Front face `Z = -0.55`, Play corridor `Z ∈ [-0.45, +0.55]`, Back wall `Z = +2.20`.
* **Standard Corner Fillet:** `R = 0.30 m` on rectangular cutouts; `R = 1.25 m` on curved flow chutes.

---

### 4.2 Level 1 — Kitchen Counter

* **Subtitle:** `"Kitchen Counter"` | **Palette:** Warm Berry-Coral Cutout (Wall `#E04A6B`, Bevel `#F67D98`, Floor `#EE6383`, Back Wall `#9C2F49`, Diamond Tile `#84243B`)
* **Design Goal:** Zero-friction 1-shot tutorial teaching swipe-to-fling, curved ceiling/ramp ricochet, and 3-treat single-shot collection.
* **Room Bounds:** `X ∈ [-4.2, +4.2]` (`8.4 m` wide), `Y ∈ [0.0, +6.2]` (`6.2 m` tall).
* **Camera Setup:** Static-centered with tiny damped follow (`camBoundsX: [-0.8, +0.8]`, `camBoundsY: [2.8, 3.4]`, `Z = -18.5`, `FOV = 30°`) so the entire room + bowl is visible from Frame 1 (no off-screen indicator needed yet).

#### ASCII Blockout Diagram (`1 char ≈ 0.35 m W × 0.50 m H`)

```text
Y=+6.2  +======================================================+
        |  [Lamp1]           [Lamp2]           [Lamp3]         |  <- 3 Hanging Cone Spotlights (Z=+0.7)
Y=+5.0  |    \   /             \   /             \   /         |     Volumetric additive light cones
        |                                                      |
Y=+4.0  |                   (T2)                               |  <- Treat 2: apex of ramp bounce (X=+0.2, Y=3.9)
        |             (T1)        \                            |  <- Treat 1: rising arc (X=-1.1, Y=3.0)
Y=+3.0  |            /             (T3)                        |  <- Treat 3: descent into bowl (X=+1.7, Y=2.7)
        |           /                \                         |
Y=+2.0  |          /      ____        \                        |  <- Back Wall Decor (Z=+1.8):
        |         /      /####\        v                       |     Upper kitchen cabinets, tiled backsplash,
Y=+1.0  |   [CAT]  ----> /#####\    [=====]                    |     toaster & spice rack (non-colliding)
        |  (-2.8,0.5)   /#######\   [BOWL ] (+2.7, 0.25)       |
Y= 0.0  +==============/=========\=============================+
        X=-4.2        X=-0.8   X=+0.8                         X=+4.2
```

#### Exact Element & Coordinate Table

| Object | Position `(X, Y, Z)` | Dimensions / Rotation | Physics & Gameplay Spec |
| :--- | :--- | :--- | :--- |
| **Cat Spawn** | `(-2.80, 0.55, 0.0)` | Facing `+X` | Starts grounded; Level 1 `SWIPE TO PLAY` gesture card points `+42°` up-right. |
| **Bouncy Cutting-Board Ramp** | `(0.00, 0.45, 0.0)` | Wedge `1.80 m (W) × 0.85 m (H) × 1.10 m (D)`, left slope `28°` | Layer `BouncyProp`; `PhysMat_Bouncy` (`bounciness = 0.72`, `friction = 0.12`). Adds `+1.8 m/s` upward pop boost via `BouncePad.cs` + squash-and-stretch scale animation (`1.18, 0.80, 1.0 → 1,1,1` in `0.22s`). |
| **Pushable Flour Tin** *(optional flair)* | `(+1.35, 0.35, 0.0)` | Cylinder `R=0.22, H=0.65` | Layer `DynamicProp`, `mass = 0.9 kg`, Z-locked; scatters comically when cat arcs past or clips it. |
| **Fish Treat 1 (`T1`)** | `(-1.10, 2.85, 0.0)` | Sphere Trigger `R=0.55` | Direct arc entry (`+10` treats). |
| **Fish Treat 2 (`T2`)** | `(+0.20, 3.85, 0.0)` | Sphere Trigger `R=0.55` | Apex reward (`+15` if post-ramp bounce). |
| **Fish Treat 3 (`T3`)** | `(+1.75, 2.55, 0.0)` | Sphere Trigger `R=0.55` | Descent lead-in directly over Food Bowl (`+15`). |
| **Stationary Food Bowl** | `(+2.75, 0.22, 0.0)` | `0.95 × 0.40 m`, Trigger `1.35 × 0.90 m` | Layer `GoalTrigger`; emits subtle rising steam wisps & golden rim shimmer. |

* **Intended 1-Shot Solution:** Swipe up-right (`~35–48°`, medium-high power) → cat clips the bouncy ramp or clears straight through `T1 → T2 → T3` → lands cleanly in the bowl (`~1.2 s` flight). Even a weak swipe bounces off the ramp straight into the bowl (`~95%` first-attempt clear rate).

---

### 4.3 Level 2 — Living Room Sofa

* **Subtitle:** `"Living Room Sofa"` | **Palette:** Sage-Mint Cutout (Wall `#2BC378`, Bevel `#56E69E`, Floor `#3CD98D`, Back Wall `#218758`, Diamond Tile `#186F47`)
* **Design Goal:** Vertical multi-tier room introducing elevated bouncy sofa cushions, a narrow upper divider gap, and the **Mid-Flight Tap Drop / Dash** mechanic to drop cleanly onto lower platforms or dash across ledges.
* **Room Bounds:** `X ∈ [-4.5, +4.5]` (`9.0 m` wide), `Y ∈ [0.0, +11.5]` (`11.5 m` tall).
* **Camera Setup:** Vertical & horizontal smooth follow (`camBoundsX: [-1.4, +1.4]`, `camBoundsY: [3.6, 8.2]`, `Z = -18.0`, `FOV = 30°`). Off-screen **Target Bowl Bubble** activates at bottom-right/bottom-left until the bowl enters view!

#### ASCII Blockout Diagram (`1 char ≈ 0.35 m W × 0.55 m H`)

```text
Y=+11.5 +============================================================+
        |  [Lamp1]                        [Lamp2]                    |
Y=+10.0 |    \ /            (T1)            \ /                      |  <- Treat 1: high arc above gap (-0.8, 9.8)
        |                  /    \                                    |
Y=+8.5  |   [CAT]        /       v  <-- [TAP TO DROP!]               |  <- Contextual 1-time prompt pill when
        |  (-3.0,7.9)   /        |                                   |     cat crosses X=+0.5 while airborne!
Y=+7.2  +==============+         |       +===========================+  <- Upper Bookshelf Divider (gap X∈[-0.3,+1.8])
        |  [Shelf L]   |         |       |       [Upper Ledge R]     |
Y=+6.0  |              |       (T2)      |  [Ottoman]                |  <- Treat 2: center drop shaft (+0.75, 5.9)
        |              |         |       |  (pushable)               |
Y=+4.6  |              |    [==SOFA==]   |                           |  <- Elevated Bouncy Sofa Cushion (+0.75, 4.4)
        |              |    (Bouncy!)    \                           |     tilted +10° right to ricochet toward T3
Y=+3.2  |   [Back Wall |                  \    (T3)                  |  <- Treat 3: bank off right curved wall (+2.8, 3.2)
        |    TV & Art] |                   \  /                      |
Y=+1.8  |              |                    \/  (curved wall R=1.3m) |
        |   [=====]    |   [Armchair]      /                         |
Y=+0.5  |   [BOWL ] <--+-- (Pushable) <---/                          |  <- Bowl bottom-left (-2.9, 0.25)
Y= 0.0  +============================================================+
        X=-4.5        X=-1.4           X=+1.8                       X=+4.5
```

#### Exact Element & Coordinate Table

| Object | Position `(X, Y, Z)` | Dimensions / Rotation | Physics & Gameplay Spec |
| :--- | :--- | :--- | :--- |
| **Cat Spawn** | `(-3.00, 7.90, 0.0)` | Upper-left shelf (`Y = 7.20` top) | Starts grounded on upper-left bookshelf tier. |
| **Upper Gap & Right Ledge** | Left floor `X∈[-4.5, -0.3]`; Right floor `X∈[+1.8, +4.5]` | Slab thickness `0.75 m`, rounded fillet ends `R=0.35 m` | `2.10 m` vertical drop gap. Swiping too hard overshoots onto Right Ledge unless player taps mid-air to **Pounce Drop** through the gap! |
| **Mid-Flight Tutorial Trigger** | Box `X∈[-0.2, +1.8]`, `Y∈[8.0, 10.8]` | Trigger volume (first run only) | Slows time gently (`Time.timeScale = 0.35f` for max `1.2 s` or until tap) and shows crisp `"TAP TO DROP!"` badge above cat; immediately restores `1.0f` on tap. |
| **Elevated Sofa Cushion** | `(+0.75, 4.40, 0.0)` | `2.60 m (W) × 0.55 m (H) × 1.10 m (D)`, Rot `Z = -8°` | Layer `BouncyProp`; `PhysMat_Cushion` (`bounciness = 0.78`). Bouncing off it launches cat right toward `T3` and the curved right wall! |
| **Curved Right Wall Fillet** | Center `(+3.20, 1.30, 0.0)` | Quarter-circle inner curve `R = 1.30 m` | `PhysMat_Chute` (`friction = 0.12`, `bounciness = 0.35`). Converts downward drop smoothly into leftward slide across the living-room floor. |
| **Pushable Accent Armchair** | `(-0.30, 0.55, 0.0)` | `1.05 × 1.00 × 1.00 m` | Layer `DynamicProp`, `mass = 1.6 kg`, Z-locked; flips aside when cat skids across floor toward the bowl. |
| **Pushable Ottoman (Upper R)** | `(+2.70, 7.65, 0.0)` | `0.85 × 0.55 × 0.85 m` | Layer `DynamicProp`, `mass = 1.4 kg`. Rewards exploration if player overshoots right ledge. |
| **Fish Treats (`T1, T2, T3`)** | `T1(-0.80, 9.80)`, `T2(+0.75, 5.90)`, `T3(+2.80, 3.20)` | Sphere Trigger `R=0.55` | `T1 → Tap Drop → T2 → Sofa Bounce → T3 → Curved Wall → Bowl` chains all 3 treats! |
| **Stationary Food Bowl** | `(-2.90, 0.22, 0.0)` | `0.95 × 0.40 m` | Bottom-left pocket; off-screen indicator bubble tracks it from start. |

* **Intended Master Solution (1 Launch + 1 Tap):** Swipe up-right through `T1` → tap mid-air over gap to **Pounce Drop** through `T2` straight onto the tilted Sofa Cushion → cushion rockets cat into `T3` & curved right wall → cat banks left, bowls over the accent chair, and slides straight into the Food Bowl (`~3.4 s` flow).

---

### 4.4 Level 3 — Backyard Patio

* **Subtitle:** `"Backyard Patio"` | **Palette:** Twilight-Cobalt Garden Cutout (Wall `#246BF5`, Bevel `#5CA0FF`, Floor `#3588FF`, Back Wall `#1B49B2`, Diamond Tile `#14388E`, warm lantern accents `#FFD166`)
* **Design Goal:** Timing puzzle combining a **sliding wooden garden gate** (horizontal/vertical oscillating blocker) and a **moving food bowl** riding along a motorized patio track, rewarding timed launch + mid-flight Pounce Drop to stick the landing on the moving target.
* **Room Bounds:** `X ∈ [-4.8, +4.8]` (`9.6 m` wide), `Y ∈ [0.0, +11.8]` (`11.8 m` tall).
* **Camera Setup:** Smooth follow (`camBoundsX: [-1.7, +1.7]`, `camBoundsY: [3.6, 8.4]`, `Z = -18.5`, `FOV = 30°`).

#### ASCII Blockout Diagram (`1 char ≈ 0.35 m W × 0.55 m H`)

```text
Y=+11.8 +==============================================================+
        |  [Lantern1]                 [Lantern2]           [Lantern3]  |  <- Warm garden string/cone lights
Y=+10.2 |               (T1)                                           |  <- Treat 1: high arc over gate (-0.4, 9.9)
        |              /    \                                          |
Y=+8.6  |   [CAT]    /       \         [==SLIDING GATE==] <==>         |  <- Kinematic Sliding Garden Gate
        |  (-3.2,8.1)         \         (moves X: -0.5 <-> +2.4)       |     Period 3.2s, SmoothStep sine
Y=+7.4  +=============+        \                                       |
        | [Patio Deck]|         \               (T2)                   |  <- Treat 2: mid-air after gate (+1.5, 6.3)
Y=+6.0  |             |          \               |                     |
        |  [Planter]  |   (45° Trellis Ramp)     v  <-- [TAP TO DROP!] |
Y=+4.6  |  (Pushable) |      \                  /                      |  <- Optional angled awning bounce left
        |             |       \___             /                       |     or straight drop to moving bowl
Y=+3.2  |             |           \        (T3)                        |  <- Treat 3: above bowl track (+0.4, 2.9)
        |  [Back Wall |            \        |                          |
Y=+1.8  |   Fence &   |             \       v                          |
        |   Shrubs]   |        <======[===BOWL===]======>              |  <- Moving Food Bowl on Patio Cart
Y=+0.5  |             |        (moves X: -2.4 <-> +2.8, 1.8 m/s)       |     Period 5.8s, gentle ease at ends
Y= 0.0  +==============================================================+
        X=-4.8       X=-2.4                    X=+2.8                 X=+4.8
```

#### Exact Element & Coordinate Table

| Object | Position / Range `(X, Y, Z)` | Dimensions / Kinematics | Physics & Gameplay Spec |
| :--- | :--- | :--- | :--- |
| **Cat Spawn** | `(-3.20, 8.10, 0.0)` | Upper-left patio deck (`X∈[-4.8, -1.6]`, `Y=7.40`) | Grounded on elevated stone veranda deck. |
| **Sliding Garden Gate** | `Y = 7.40`, slides `X ∈ [-0.50, +2.40]` | `2.60 m (W) × 0.55 m (H) × 1.05 m (D)` | Layer `MovingObstacle`, `Rigidbody (isKinematic = true)`, moved via `rb.MovePosition()` in `FixedUpdate` using `Mathf.SmoothStep(0,1, Mathf.PingPong(t / 1.6f, 1f))` (`3.2 s` full cycle). Visual wooden picket rail + green indicator LED strip when opening. |
| **Angled Trellis Awning** | `(-1.30, 4.70, 0.0)` | `2.40 m (W) × 0.35 m (H)`, Rot `Z = -28°` | Layer `BouncyProp`, `PhysMat_Bouncy` (`bounciness = 0.62`). Safety ricochet chute that funnels left-side falls back over the center track. |
| **Pushable Flower Pot** | `(-2.10, 7.75, 0.0)` | Cylinder `R=0.25, H=0.55` | Layer `DynamicProp`, `mass = 1.0 kg`; satisfying break/topple prop on deck edge. |
| **Moving Food Bowl (Garden Cart)** | `Y = 0.45`, travels `X ∈ [-2.40, +2.80]` (`5.2 m` rail) | Bowl + wheeled wooden trolley `1.20 × 0.50 m`, Trigger `1.45 × 1.00 m` | Layer `GoalTrigger` (trigger child on kinematic `Rigidbody` cart). Moves via `rb.MovePosition()` with smooth sinusoidal reversal (`cycle = 5.8 s`, peak speed `~1.8 m/s`). Rail track visible along floor (`Y = 0.08`) so path is 100% readable! |
| **Fish Treats (`T1, T2, T3`)** | `T1(-0.40, 9.90)`, `T2(+1.50, 6.30)`, `T3(+0.40, 2.90)` | Sphere Trigger `R=0.55` | `T1` aligns with the open-gate launch window; `T2` sits right in the drop lane when gate retracts left; `T3` floats directly above track midpoint. |

* **Intended Master Solution:** Wait for Sliding Gate to retract left (`X < 0`) → swipe high right through `T1` → glide past gate through `T2` → watch Moving Bowl glide underneath center rail (`X ≈ +0.4`) → **Tap to Pounce Drop** straight through `T3` into the moving Food Bowl! If the player misses the moving bowl on first drop, the bowl glides back across the floor every `2.9 s` so a quick low hop catches it effortlessly.

---

## 5. Unity 6 LTS Technical Architecture & Implementation Spec

> **Strict Rule Compliance (`AGENTS.md`):**
> * Keep dependencies strictly **one-way**: `Game` (`Assets/Scripts/Game/Game.asmdef`) → `Services` (`Assets/Scripts/Services/Services.asmdef`). `Services` **never** references `Game` or `Unity.TextMeshPro` or `Unity.InputSystem`.
> * **Never** call `PlayerPrefs` directly in `Game` scripts — always use `Services.Save` and `Services.Settings`.
> * Keep existing top-level folders (`Assets/Scripts/Services/`, `Assets/Scripts/Game/`, `Assets/Prefabs/`, `Assets/Scenes/`, `Assets/Settings/`, `Assets/Resources/`). Do **not** change Package ID (`com.ziv.pawpath`), Android API Level (`29`), or ARM64 settings.

### 5.1 Scene Hierarchies (`Bootstrap`, `Home`, `Level`)

Existing build order preserved: `0: Bootstrap` → `1: Home` ↔ `2: Level`.

```text
Bootstrap.unity (Index 0)
└── Bootstrap                   [Bootstrap.cs — DontDestroyOnLoad; wires Services.Save, Config, Settings, Streak, Audio]

Home.unity (Index 1)
├── Main Camera                 [FOV 30°, solid room backdrop matching current unlocked room theme]
├── Directional Light           [Key light matching diorama setup]
├── HomeDioramaStage            [Live 3D preview of active pet skin + hat + equipped food bowl!]
├── ScreenFlow                  [ScreenFlow.cs]
└── Canvas                      [Screen Space - Overlay, Reference 1080×1920, Match 0.5]
    └── SafeAreaRoot            [SafeAreaFitter.cs]
        ├── TopBar              [SettingsButton (SoundToggleButton.cs), FishTreatCounter (CoinCounter.cs)]
        ├── TitleHeader         [PAW PATH logo + "Level X" badge]
        ├── PlayButton          [Large glossy green CTA -> ScreenFlow.Play()]
        ├── LevelSelectStrip    [3 compact room pills showing earned ★☆☆ / ★★☆ / ★★★]
        ├── ShopButton          [Opens CosmeticShopModal (Skins / Hats / Bowls / Upgrades)]
        ├── DailyStreakButton   [Badge dot when unclaimed -> Opens DailyStreakModal]
        ├── CosmeticShopModal   [ShopPresenter.cs + existing UpgradeShop.cs]
        └── DailyStreakModal    [DailyStreakModal.cs]

Level.unity (Index 2)           <-- Single reusable Level scene, populated dynamically from LevelDefinitionSO!
├── Main Camera                 [FOV 30°, SideScrollCamera.cs (perspective + bounds + win zoom)]
├── Directional Light           [Soft key light: Rot (32, -25, 0), Intensity 1.15, Soft Shadows]
├── Global Volume               [URP Volume: subtle Bloom (threshold 1.05, intensity 0.18), ACES Tonemapping]
├── LevelRuntime                [LevelLoader.cs, LevelResultController.cs, ComboTracker.cs, AudioHapticsBridge.cs]
├── ScreenFlow                  [ScreenFlow.cs]
├── ActiveRoomRoot              [Instantiated at runtime from LevelDefinitionSO.roomPrefab]
│   ├── CutoutGeometry          [Monochromatic beveled cutout mesh + colliders]
│   ├── BackWallAndDecor        [Z=+1.6..+2.6 patterned back wall + desaturated decor]
│   ├── HangingSpotlights       [Cone shades + additive light-cone meshes]
│   ├── InteractiveProps        [Bouncy ramps, cushions, pushable furniture, sliding gate]
│   ├── FishTreats              [3x TreatCollectible.cs]
│   └── FoodBowlGoal            [LevelGoal.cs + optional KinematicPatrolMover.cs]
├── ActiveCatRoot               [Instantiated at runtime from equipped PetSkin prefab + Hat socket]
│   └── CatRagdoll              [CatRagdoll.cs, TapToPush3D.cs, MidFlightDashController.cs, ImpactVfxEmitter.cs]
├── VFXPoolRoot                 [Pooled wall sparks, dust puffs, confetti burst, floating praise texts]
└── Canvas                      [Screen Space - Overlay, Reference 1080×1920, Match 0.5]
    └── SafeAreaRoot            [SafeAreaFitter.cs]
        ├── HUD_TopBar          [Settings/Restart toggle, LevelPill, MidFlightChargePip, FishTreatCounter]
        ├── HUD_SubtitleRibbon  [Slanted room title, hides on first swipe]
        ├── HUD_PreSwipeShopTab [Right-edge Shop tab, hides on first swipe]
        ├── HUD_SwipeTutorial   [Level 1 only, hides on first swipe]
        ├── HUD_TapDropHint     [Level 2 contextual slow-mo prompt]
        ├── HUD_GoalIndicator   [GoalIndicatorUI.cs — off-screen teardrop arrow]
        ├── FX_CurrencyFlyLayer [UI Fish Treat Bezier fly-up pool]
        └── Overlay_LevelClear  [LevelClearPresenter.cs: Banner, 3 Stars, Unlock Ring, CONTINUE + RETRY]
```

### 5.2 Physics, 2.5D Z-Constraints, Layers & Materials

#### Project-Wide Physics Settings (`ProjectSettings/DynamicsManager.asset` & `TimeManager.asset`)

| Setting | Current Value | Recommended Build Value | Reason |
| :--- | :--- | :--- | :--- |
| **Gravity** | `(0, -9.81, 0)` | **`(0, -24.0, 0)`** | Eliminates floaty arcs; matches reference `0.35s` room crossing & `0.52s` shaft drop. |
| **Fixed Timestep** | `0.02s` (50 Hz) | **`0.0166667s` (60 Hz)** | Matches 60 FPS Android target cleanly; eliminates micro-stutter with `RigidbodyInterpolation.Interpolate`. |
| **Max Allowed Timestep** | `0.333s` | **`0.066s`** | Prevents tunneling explosions on Android GC hiccups. |
| **Bounce Threshold** | `2.0` | **`1.2`** | Ensures light cushion/wall rebounds still trigger cleanly. |
| **Default Solver Iterations** | `6` | **`8`** *(CatRagdoll keeps `20`)* | Keeps hinges and stacked props rock-solid. |

#### 2.5D Z-Axis Locking Standard (Mandatory on ALL Dynamic Rigidbodies)

Every simulated body (`CatRagdoll` bones, pushable furniture, hinges) enforces:

```csharp
body.constraints = RigidbodyConstraints.FreezePositionZ
                 | RigidbodyConstraints.FreezeRotationX
                 | RigidbodyConstraints.FreezeRotationY;
body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // Pelvis + fast props
body.interpolation = RigidbodyInterpolation.Interpolate;
```

*Note:* The only exception is a **hinged door** (if added in future levels) which freezes `PositionX | PositionY | PositionZ | RotationX | RotationZ` so it swings purely around the vertical `Y` axis into `+Z`.

#### Physics Layer Table (`ProjectSettings/TagManager.asset`) & Collision Matrix

| Layer Index | Layer Name | Collides With | Purpose |
| :--- | :--- | :--- | :--- |
| `6` | `CatBody` | `StaticRoom`, `BouncyProp`, `DynamicProp`, `MovingObstacle`, `GoalTrigger`, `TreatTrigger` | All `CatRagdoll` colliders (self-collision disabled via `Physics.IgnoreCollision` in `CatRagdoll.Awake()`). |
| `7` | `StaticRoom` | `CatBody`, `DynamicProp` | Cutout walls, floors, ceilings, curved chutes. |
| `8` | `BouncyProp` | `CatBody`, `DynamicProp` | Kitchen ramp, sofa cushions, trellis awning. |
| `9` | `DynamicProp` | `CatBody`, `StaticRoom`, `BouncyProp`, `DynamicProp`, `MovingObstacle` | Pushable flour tin, armchair, ottoman, flower pot. |
| `10` | `MovingObstacle` | `CatBody`, `DynamicProp` | Kinematic sliding garden gate, torque-limited spinners. |
| `11` | `GoalTrigger` | `CatBody` *(trigger only)* | Food bowl catch zone — ignores props so falling chairs never accidentally trigger Win! |
| `12` | `TreatTrigger` | `CatBody` *(trigger only)* | Floating Fish Treats — only the cat collects treats. |
| `13` | `BackDecor` | *(None)* | Purely visual background furniture at `Z = +1.6..+2.6` (no colliders needed). |

#### PhysicsMaterial Library (`Assets/Settings/PhysicsMaterials/`)

| Asset Name | Dynamic Friction | Static Friction | Bounciness | Friction Combine | Bounce Combine | Assigned To |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| `PhysMat_Cat` | `0.35` | `0.40` | `0.32` | Minimum | Maximum | All `CatRagdoll` limb & pelvis colliders |
| `PhysMat_RoomWall` | `0.18` | `0.22` | `0.38` | Minimum | Average | Vertical walls & ceilings (clean wall-slides) |
| `PhysMat_RoomFloor` | `0.45` | `0.55` | `0.22` | Average | Average | Horizontal floors so cat settles cleanly |
| `PhysMat_CurvedChute` | `0.10` | `0.12` | `0.30` | Minimum | Average | Sweeping `R=1.3m` corner fillets & 45° slides |
| `PhysMat_Bouncy` | `0.12` | `0.15` | `0.75` | Minimum | Maximum | Kitchen ramp, sofa cushions, trellis awning |
| `PhysMat_PushProp` | `0.38` | `0.45` | `0.28` | Average | Average | Armchair, ottoman, flour tin, flower pot |

#### Tuned `CatRagdoll` & `TapToPush3D` Constants (for `g = -24.0 m/s²`, total mass `3.0 kg`)

| Parameter | Old Value (for `g = -9.81`) | New Build Value (for `g = -24.0`) | Effect |
| :--- | :---: | :---: | :--- |
| `_horizontalImpulse` | `15f` | **`33f` N·s** | `~11.0 m/s` base horizontal speed (`33 / 3.0`) |
| `_upwardImpulse` | `40f` | **`39f` N·s** | `~13.0 m/s` base lift → `~3.5 m` peak apex |
| `_maxSpeed` | `8f` | **`14.5f` m/s** | Allows energetic full-power swipes across `9 m` rooms |
| `_maxUpwardSpeed` | `10f` | **`16.5f` m/s** | Clears upper shelves cleanly without ceiling clipping |
| `_launchSpin` | `1.6f` | **`8.8f` rad/s** (`~504°/s`) | Matches reference forward flip angular rate |
| `_maxSpinSpeed` | `6f` | **`10.5f` rad/s** | Caps chaotic multi-bounce spinning |
| `_tapCooldown` | `0.26s` | **`0.22s`** | Snappy re-fling cadence right on impact |
| `DropDownSpeed` *(new)* | — | **`-14.5f` m/s** (`v_x *= 0.25f`) | Crisp vertical Pounce Drop on mid-air tap |
| `DashImpulseX` *(new)* | — | **`7.5f` m/s** (`v_y = max(v_y, 3.0f)`) | Controlled mid-air horizontal dash on short swipe |

### 5.3 C# Script & Assembly Architecture (`Services` vs. `Game`)

#### Assembly 1: `Services` (`Assets/Scripts/Services/`) — Zero external assembly refs

| Script | Status | Responsibility |
| :--- | :--- | :--- |
| `Services.cs` | Existing (extend) | Add `public static IStreakService Streak { get; set; }` and `public static IProgressionService Progression { get; set; }`. |
| `ISaveService.cs` / `PlayerPrefsSaveService.cs` | Existing (keep!) | `GetInt`, `SetInt`, `SetInts` handle **all** persistence (coins, unlocked level, per-level stars `"lvl_{id}_stars"`, cosmetic unlock bitmasks `"unlocked_skins_mask"`, equipped IDs `"equip_skin"`, `"equip_hat"`, `"equip_bowl"`, unlock ring `"unlock_ring_pct"`, streak `"streak_last_ymd"`, `"streak_day"`, `"streak_claimed_ymd"`). Zero breaking changes! |
| `ISettingsService.cs` / `SettingsService.cs` | Existing (extend) | Add `bool HapticsOn { get; set; }` persisted via `Services.Save` (`"haptics_on"`, default `1`). |
| `IConfigService.cs` / `ConfigService.cs` / `EconomyConfig.cs` | Existing (extend) | Add `treatValue = 10`, `ricochetTreatBonus = 5`, `threeStarFirstBonus = 25`, `unlockRingStepPct = 34`, `int[] dailyStreakRewards = {50,75,100,125,150,200,300}` to `EconomyConfig`. |
| `IProgressionService.cs` / `ProgressionService.cs` | **New** | Pure C# service wrapping `ISaveService`: tracks best stars per level (`1..3`), cosmetic ownership via bitmasks, equipped Skin/Hat/Bowl IDs, and Level Clear Unlock Ring percentage (`0..100` → auto-grants next locked cosmetic). |
| `IStreakService.cs` / `DailyStreakService.cs` | **New** | Pure C# UTC `YYYYMMDD` date calculation (`DateTime.UtcNow`), `CanClaimToday`, `CurrentStreakDay`, `ClaimToday(out int rewardTreats, out int bonusCosmeticId)`. |

#### Assembly 2: `Game` (`Assets/Scripts/Game/`) — References `Services`, `Unity.TextMeshPro`, `Unity.InputSystem`

| Script | Status | Responsibility |
| :--- | :--- | :--- |
| `Bootstrap.cs` | Existing (extend) | Initializes `Save` → `Config` → `Settings` → `Progression` → `Streak` in strict order, then loads `Home`. |
| `ScreenFlow.cs` | Existing (extend) | Add `PlayLevel(int levelIndex)` for Home level-select pills; cap `NextLevel()` to `LevelCatalog.Count` (looping gracefully after Level 3). |
| `CatRagdoll.cs` | Existing (extend) | Enforce 2.5D Z-constraints in `Awake()`; add `ApplyPounceDrop(float downSpeed, float horizDamp)`, `ApplyPounceDash(float dir, float dashX, float minUpY)`, `IsGrounded` spherecast check from pelvis, `FreezeAndSnapToVictory(Vector3 bowlPos)`, and `BounceCountSinceLaunch` counter. |
| `TapToPush3D.cs` | Existing (extend) | Add **full directional swipe vector** (uses actual swipe angle clamped to `[15°, 80°]` instead of fixed impulse ratio), live 6-dot trajectory preview during drag, `FirstSwipePerformed` event (swaps Settings→Restart & hides Shop/Subtitle), and routes airborne taps/short-swipes to `MidFlightDashController`. |
| `MidFlightDashController.cs` | **New** | Manages 1-charge mid-flight state (`HasCharge`, resets on `IsGrounded` for `0.12s` or new launch), triggers `CatRagdoll.ApplyPounceDrop/Dash`, plays radial drop shockwave VFX + SFX + haptic, and handles Level 2's optional first-run `Time.timeScale = 0.35f` slow-mo prompt. |
| `SideScrollCamera.cs` | Existing (upgrade) | Upgrade from orthographic to **Perspective `FOV = 30°`** (`viewHeight = 2 * Mathf.Abs(zDist) * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad)`), add per-level `Rect _roomCameraBounds` clamping, falling Y look-ahead, and `TriggerWinZoom(Vector3 focusWorldPos)` smooth ease to `Z = -11.5`. |
| `LevelLoader.cs` | **New** | Reads `ScreenFlow.CurrentLevel`, loads matching `LevelDefinitionSO`, instantiates room prefab + equipped pet/hat/bowl cosmetics, binds `SideScrollCamera` bounds, `LevelGoal`, `GoalIndicatorUI`, and `HUD_SubtitleRibbon`. |
| `TreatCollectible.cs` | **New** | Floating bobbing Fish Treat trigger (`Layer 12`); on `CatBody` enter, checks `CatRagdoll.BounceCountSinceLaunch > 0` for ricochet bonus, fires sparkle burst + pitch-stepped chime, notifies `LevelResultController`. |
| `BouncePad.cs` | **New** | Attached to Kitchen ramp & Sofa cushions; on `CatBody` impact, adds tunable extra normal impulse (`+1.8–3.0 m/s`), drives squash-and-stretch punch coroutine, plays boing SFX + light haptic. |
| `KinematicPatrolMover.cs` | **New** | Drives Level 3's Sliding Garden Gate and Moving Food Bowl via `Rigidbody.MovePosition()` in `FixedUpdate` using smooth ping-pong easing (`Vector3 localOffset`, `float cycleSeconds`, `float phaseOffset`). |
| `LevelGoal.cs` | Existing (extend) | Accepts any collider on `Layer 6 (CatBody)` belonging to `CatRagdoll`, locks win state, triggers `CatRagdoll.FreezeAndSnapToVictory`, `SideScrollCamera.TriggerWinZoom`, confetti burst, and `LevelResultController.Win(treatsCollected, ricochetCount)`. |
| `LevelResultController.cs` | Existing (extend) | Computes star rating (`1..3`), total Fish Treats, saves stars + coins + unlocked level + unlock ring delta via `Services.Progression` & `Services.Save`, and invokes `Finished(LevelClearReport)`. |
| `GoalIndicatorUI.cs` | **New** | Projects Food Bowl world position to viewport; when outside `[0.06, 0.94]`, clamps teardrop bubble to safe-area margin and rotates pointer tail toward bowl while keeping inner bowl icon upright. |
| `ImpactVfxEmitter.cs` | **New** | Listens to `CatRagdoll` collision contacts; spawns pooled comic wall-bounce vertical bar + radial sparks (`relVel > 5.5 m/s`) or floor dust puff (`relVel > 3.5 m/s`), plus velocity-mapped thud SFX with `0.07s` anti-spam debounce. |
| `LevelClearPresenter.cs` | **New** | Orchestrates the exact reference win beat timeline: `t+0.00s` praise text (`Good!/Perfect!/Wow!`) + confetti → `t+0.45s` Bezier Fish Treats fly to top-right counter → `t+1.25s` Level Clear ribbon + animated stars + circular Unlock Ring fill + glossy `CONTINUE` button. |
| `AudioHapticsManager.cs` | **New** | `DontDestroyOnLoad` SFX pool (8 `AudioSource` voices) + Android `VibrationEffect.createOneShot` JNI wrapper; strictly respects `Services.Settings.SoundOn` and `Services.Settings.HapticsOn`. |

### 5.4 ScriptableObject Data Schemas

```csharp
// Assets/Scripts/Game/Data/LevelDefinitionSO.cs
[CreateAssetMenu(fileName = "Level_01", menuName = "Paw Path/Level Definition")]
public class LevelDefinitionSO : ScriptableObject
{
    public int levelNumber;
    public string subtitle;                 // e.g. "Kitchen Counter"
    public GameObject roomPrefab;
    public Vector2 catSpawnPosition;
    public Rect cameraClampBounds;          // World XY min/max for camera center
    public float cameraDistanceZ = -18.5f;  // Base Z offset (FOV 30°)
    public float winZoomDistanceZ = -11.5f;

    [Header("Room Cutout Palette")]
    public Color cutoutFaceColor;
    public Color cutoutBevelColor;
    public Color backWallColor;
    public Color wallpaperTileColor;
    public Color spotlightTint = Color.white;

    [Header("Tutorial Flags")]
    public bool showSwipeTutorial;          // True for Level 1 only
    public bool enableMidFlightPrompt;      // True for Level 2 only
}

// Assets/Scripts/Game/Data/PetCosmeticCatalogSO.cs
[CreateAssetMenu(fileName = "PetCosmeticCatalog", menuName = "Paw Path/Cosmetic Catalog")]
public class PetCosmeticCatalogSO : ScriptableObject
{
    public enum Category { PetSkin, Hat, FoodBowl }

    [System.Serializable]
    public struct Item
    {
        public int id;                      // 0..31 bit index per category
        public Category category;
        public string displayName;
        public int priceTreats;
        public bool unlockableViaRing;
        public Sprite icon;
        public Sprite silhouette;           // Used inside Level Clear Unlock Ring
        public GameObject prefab;
    }

    public Item[] items;
}
```

### 5.5 Camera, HUD & Safe-Area Implementation

* **Canvas Scaler Settings (Both `Home` & `Level`):**
  * `UI Scale Mode`: `Scale With Screen Size`
  * `Reference Resolution`: `1080 × 1920`
  * `Screen Match Mode`: `Match Width Or Height`, `Match = 0.5`
* **Safe Area:** Every HUD group lives inside `SafeAreaRoot` (`SafeAreaFitter.cs`) so camera punch-holes, Dynamic Islands, and Android gesture navigation bars never clip the Top Bar (`Settings/Restart`, `LEVEL X`, `Fish Treats`) or bottom `CONTINUE` button.
* **Perspective Camera Framing Math (`SideScrollCamera.cs`):**
  * Compute half-height dynamically from `FOV`: `halfH = Mathf.Abs(transform.position.z) * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad)`.
  * Compute half-width: `halfW = halfH * _camera.aspect`.
  * On narrow tall Android displays (`9:20` / `1080×2400`, aspect `0.45`), adjust `cameraDistanceZ` by `referenceAspect / currentAspect` (clamped `[1.0, 1.18]`) so horizontal room margins never crop the left/right cutout walls!

### 5.6 URP 17.6.0 Cutout Diorama Shader & Lighting Recipe

Designed specifically for **Unity 6 URP Mobile Forward Renderer** (`Assets/Settings/UniversalRP.asset`) at locked 60 FPS:

1. **Shader 1 — `SG_CutoutRoomWall` (URP Shader Graph, Lit / SimpleLit Base):**
   * **Cross-Section Front Face Mask:** Use `dot(NormalWS, float3(0, 0, -1))` thresholded via `smoothstep(0.85, 0.96, mask)` to detect the flat foreground cutout face facing the camera (`-Z`).
   * **Flat Stylized Cutout Face:** Blend front-facing pixels toward an **unlit vertical gradient** (`lerp(_FaceColorBottom, _FaceColorTop, saturate((PosWS.y - _MinY)/_Height))`) so the outer border stays ultra-clean and graphic like the reference!
   * **Bevel Rim Highlight:** Use `FresnelEffect(Power = 2.6)` masked to curved bevel edges (`0.15 < dot(N, -Z) < 0.85`) and add `_BevelRimColor * 0.35` so every inner rounded corner gleams cleanly.
   * **Inner Cavity Surfaces:** Standard URP Half-Lambert (`dot(N, L) * 0.5 + 0.5`) with soft shadows so floors and side walls show crisp depth separation without muddy black shadows.
2. **Shader 2 — `SG_WallpaperPattern` (Recessed Back Wall at `Z = +2.2`):**
   * Sample world-space `PosWS.xy * _TileScale` (`0.74` tiles/m → `1.35 m` repeat), compute 4-point rounded star/diamond SDF (`length(abs(uv - 0.5))` with concave pinch), and `lerp(_BackWallColor, _TileColor, mask)`. Zero texture memory overhead, razor-sharp at any resolution!
3. **Shader 3 — `SG_SpotlightCone` (Unlit Transparent Additive/Alpha Blend):**
   * Cone mesh (`12` radial segments, open base, `1.6 m` tall) beneath each hanging lamp shade.
   * Alpha = `pow(1.0 - UV.y, 1.8) * pow(saturate(dot(NormalWS, ViewDirWS)), 1.4) * 0.28` — soft edge fade with zero hard cone seams, `ZWrite Off`, `Cull Back`.
4. **Scene Lighting & URP Quality Settings:**
   * **1 Real-Time Directional Light:** Rotation `(32°, -25°, 0°)`, Color `#FFF8EE`, Intensity `1.15`, `Soft Shadows`, Shadow Resolution `1024`, Shadow Distance `28 m`, Cascade Count `1` (mobile optimal).
   * **Environment Ambient:** `Trilight` (Sky = room tint lightened `+20%`, Equator = room tint, Ground = room tint darkened `-15%`) — completely eliminates pitch-black shadows inside cavities!
   * **Background Decor Separation:** Apply a single shared `Mat_BackDecor` (or vertex-color tint) with `Saturation = 0.60` and `25%` blend toward `_BackWallColor` so foreground props (`Saturation = 1.0`) pop instantly.
   * **URP Asset:** `MSAA = 2x` (or `4x` on high tier), `HDR = Off` (unless bloom required; if bloom kept, `HDR = On`, `Depth Texture = Off`, `Opaque Texture = Off`), `SRP Batcher = On`.

### 5.7 VFX, SFX & Android Haptics Matrix

| Trigger Event | VFX (Pooled) | SFX Clip & Modulation | Android Haptic (`VibrationEffect`) | Timing / Cooldown |
| :--- | :--- | :--- | :--- | :--- |
| **Swipe Launch** | Small white paw-puff at feet (`6` soft circles) + brief tapered white motion ribbon (`0.22s`) | `sfx_launch_pop` (`55ms` hollow bloop) + `sfx_whoosh` (`130ms`), pitch `0.94–1.12` by power | Light tick: `12 ms`, amp `80/255` | Immediate on release |
| **Mid-Flight Tap Drop / Dash** | Crisp expanding cyan-white ring (`R = 0.9m`, `0.18s`) + downward speed lines | `sfx_pounce_drop` (snappy downward pitch-sweep chirp, `110ms`) | Medium crisp click: `18 ms`, amp `140/255` | Max 1 per jump |
| **Wall Bounce (`v_rel > 5.5`)** | White comic tangent bar + 4 radial tick strokes aligned to contact normal (`0.18s`) | `sfx_thud_soft` (warm rubbery thump), vol scaled `0.35–1.0`, pitch `0.92–1.08` | Light thud: `14 ms`, amp `95/255` | `0.07s` debounce |
| **Bouncy Ramp / Cushion** | Squash-stretch prop (`1.18×0.80`) + 6 star sparkles | `sfx_boing_cushion` (bouncy spring-pop, `160ms`) | Elastic pulse: `20 ms`, amp `160/255` | `0.12s` debounce |
| **Fish Treat Collected** | Golden crumb burst (`12` particles) + floating `+10` / `Bank Shot!` text | `sfx_treat_chime` (pitched `C5 → E5 → G5` for Treat 1/2/3!) | Crisp tick: `10 ms`, amp `110/255` | Per treat |
| **Food Bowl Goal Hit** | 40 tumbling multi-color confetti + floating `"Good!"/"Perfect!"/"Wow!"` + rising hearts/crumbs | `t+0.00s`: `sfx_confetti_pop` + `sfx_cat_meow_happy`; `t+0.08s`: `sfx_win_arpeggio` (`C5-E5-G5-C6` marimba) | Double celebration pulse: `[0, 20, 45, 35] ms`, amp `200/255` | Once per clear |
| **Treat Fly-Up Arrival** | Top-right currency pill punches `1.18×` + glint | `sfx_counter_tick` (rapid pitch-escalating blips `1.00 → 1.35`) | Micro-tick: `6 ms`, amp `50/255` (every 2nd arrival) | `t+0.60s` to `t+1.25s` |
| **Unlock Ring Tick / Complete** | Radial shimmer on silhouette circle; burst when `100%` | `sfx_ring_fill_loop` (rising pitch hum) → `sfx_unlock_fanfare` at `100%` | Heavy triumph pulse on `100%`: `40 ms`, amp `220/255` | `t+1.35s` |

---

## 6. Step-by-Step Build Checklist & Acceptance Criteria

### Phase 1 — Core Physics & 2.5D Feel Upgrade
- [ ] Set `DynamicsManager.asset` gravity to `(0, -24.0, 0)` and `TimeManager.asset` Fixed Timestep to `0.0166667`.
- [ ] Add Layers `6..13` (`CatBody`, `StaticRoom`, `BouncyProp`, `DynamicProp`, `MovingObstacle`, `GoalTrigger`, `TreatTrigger`, `BackDecor`) in `TagManager.asset` and configure the Layer Collision Matrix per Section 5.2.
- [ ] Create the 6 `PhysicsMaterial` assets (`PhysMat_Cat`, `PhysMat_RoomWall`, `PhysMat_RoomFloor`, `PhysMat_CurvedChute`, `PhysMat_Bouncy`, `PhysMat_PushProp`).
- [ ] Upgrade `CatRagdoll.cs`: enforce 2.5D Z-constraints on all bones, add `IsGrounded`, `BounceCountSinceLaunch`, `ApplyPounceDrop`, `ApplyPounceDash`, and `FreezeAndSnapToVictory`.
- [ ] Upgrade `TapToPush3D.cs` with calibrated impulses (`33f / 39f`, spin `8.8f`), directional swipe angle clamping, 6-dot drag preview, and `FirstSwipePerformed` event.
- [ ] Implement `MidFlightDashController.cs` (1 charge per jump, tap = vertical Pounce Drop, short swipe = horizontal Pounce Dash).
- [ ] **Acceptance Check:** Cat crosses an `8 m` test room in `~0.45–0.65 s` with clean `~500°/s` flip, zero Z-drift, and stops horizontal overshoot on mid-air tap.

### Phase 2 — Perspective Cutout Camera & URP Diorama Shaders
- [ ] Upgrade `SideScrollCamera.cs` from orthographic to **Perspective (`FOV = 30°`)**, add room `Rect` bounds clamping, aspect-ratio Z compensation (`9:16` to `9:20`), and `TriggerWinZoom`.
- [ ] Build `SG_CutoutRoomWall`, `SG_WallpaperPattern`, and `SG_SpotlightCone` in URP Shader Graph (Section 5.6).
- [ ] Create modular cutout diorama prefabs: straight wall slabs with `0.30 m` rounded inner corners, `R = 1.30 m` sweeping corner fillet, hanging cone spotlight prefab, and `BouncePad` cushion/ramp prefab.
- [ ] **Acceptance Check:** Room displays crisp flat monochromatic cutout border, visible perspective depth on inner bevels, tiled diamond back wall, soft spotlight cones, and `60 FPS` on Android.

### Phase 3 — Data Layer & Services (`Services` Assembly)
- [ ] Extend `EconomyConfig.cs` with treat rewards, 3-star bonus, unlock ring step, and 7-day streak reward table.
- [ ] Extend `ISettingsService` / `SettingsService` with `HapticsOn`.
- [ ] Implement `IProgressionService` / `ProgressionService` (per-level stars, cosmetic unlock bitmasks, equipped IDs, unlock ring `%`) using **only** `ISaveService`.
- [ ] Implement `IStreakService` / `DailyStreakService` (`YYYYMMDD` UTC streak tracking) using **only** `ISaveService`.
- [ ] Wire new services in `Bootstrap.Awake()` without altering `Services` → `Game` one-way isolation.
- [ ] **Acceptance Check:** Zero `PlayerPrefs` references anywhere in `Assets/Scripts/Game/`; `Services.asmdef` compiles with zero external references.

### Phase 4 — Build All 3 Playable Level Prefabs & Configs
- [ ] Create `LevelDefinitionSO` assets for Levels 1, 2, and 3 with exact coordinates and hex palettes from Section 4.
- [ ] Assemble **Level 1 — Kitchen Counter** prefab (bouncy cutting-board ramp, flour tin, 3 ricochet treats, stationary bowl, kitchen background decor).
- [ ] Assemble **Level 2 — Living Room Sofa** prefab (upper shelf gap, Level 2 slow-mo tap-drop trigger, tilted bouncy sofa cushion, `R=1.3m` curved right wall, pushable armchair + ottoman, 3 treats, bottom-left bowl).
- [ ] Assemble **Level 3 — Backyard Patio** prefab (upper deck, `KinematicPatrolMover` sliding garden gate, angled trellis awning, pushable flower pot, `KinematicPatrolMover` moving bowl on visible track, 3 treats).
- [ ] Implement `LevelLoader.cs` so `Level.unity` dynamically spawns the active `LevelDefinitionSO`, pet skin, hat, and custom bowl.
- [ ] **Acceptance Check:** All 3 levels completable with 1, 2, and 3 stars; zero dead-corner soft-locks; moving gate & bowl never push the cat out of `Z = 0`.

### Phase 5 — Reference-Faithful HUD, Juice, VFX & Audio/Haptics
- [ ] Build `SafeAreaRoot` HUD matching Section 2.6 anchors: Settings→Restart swap, Level pill, Mid-Flight paw-pip, Fish Treat counter, slanted Subtitle ribbon, right-edge pre-swipe Shop tab, Level 1 Swipe tutorial.
- [ ] Implement `GoalIndicatorUI.cs` (off-screen teardrop pointer clamped inside safe area).
- [ ] Implement `ImpactVfxEmitter.cs` (pooled comic wall-bounce bar + sparks + dust puffs) and `TreatCollectible.cs` (bank-shot chime & pop text).
- [ ] Implement `LevelClearPresenter.cs` (Praise text → Confetti → Bezier Fish Treat fly-up + counter tick → Slanted `Level Clear` banner + 3 Stars + animated Unlock Ring + glossy `CONTINUE` button).
- [ ] Implement `AudioHapticsManager.cs` with pooled SFX + Android `VibrationEffect` haptics matching Section 5.7.
- [ ] **Acceptance Check:** Full win sequence runs smoothly in `~1.8 s` before `CONTINUE` tap; sound & haptics toggles mute instantly and persist across restarts.

### Phase 6 — Meta Hub (`Home`), Cosmetic Shop, Daily Streak & Android QA
- [ ] Upgrade `Home.unity` with live 3D pet+bowl stage, 3-level star selector strip, `CosmeticShopModal` (Skins/Hats/Bowls + existing `UpgradeShop`), and `DailyStreakModal`.
- [ ] Run full Android ARM64 build (`API 29+`) on target device (e.g., Galaxy S23 Ultra + mid-range fallback): verify `60 FPS` via `PawPathFPSCounter`, zero notch overlap across `9:16` / `9:19.5` / `9:20` aspect ratios, and clean save persistence across force-close.
