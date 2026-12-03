# Decision log

Add an entry every time the team makes a real choice: a tool, a design, a trade-off.
About 1–2 entries a week. Newest at the top. Write the reasoning yourselves; AI may fix the wording.

## 2026-12-03 — Android performance and target frame rate

Options: 30 FPS / 60 FPS / Uncapped

Chose: 60 FPS

Why: Smooth physics-based gameplay and responsive touch controls, while avoiding unnecessary rendering workload.

Implementation: Set `Application.targetFrameRate = 60` and `QualitySettings.vSyncCount = 0` in Bootstrap.

Performance: Reduced URP Render Scale from 0.85 to 0.75 and configured ASTC 6x6 compression for the cat, blue platform, and green platform textures.

Results: Texture memory decreased from 44.7 MB to 39.2 MB (12.3% reduction), while maintaining approximately 60 FPS in the measured frames on Samsung Galaxy S23 Ultra.
## Android Texture Optimization

The following three textures were optimized for Android:

| Texture | Max Size | Android Format |
|---|---:|---|
| `T_CartoonAnimal_Cat.png` | 1024 | ASTC 6x6 |
| `blue/platformer_texture.png` | 512 | ASTC 6x6 |
| `green/platformer_texture.png` | 512 | ASTC 6x6 |

Android-specific texture overrides reduce GPU memory consumption while preserving acceptable visual quality.

Total texture memory decreased from **44.7 MB to 39.2 MB**, a reduction of **5.5 MB (12.3%)**.

AI: Assisted with profiler interpretation, optimization guidance, and documentation wording.

Who: Ziv Croitoru

## 2026-11-22 — Milestone 4 UI integration

- Home and Level use the same safe-area canvas code, button styles, and imported sprites.
- Next Level increments saved progression and reuses the existing Level scene. Retry keeps the current level number.
- The Unity 6.6 Android launcher icon uses separate adaptive foreground and background textures.

## 2026-11-19 — Persistence behind ISaveService instead of direct PlayerPrefs
Options: Direct PlayerPrefs calls in UI/gameplay scripts / Static Save helper class / ISaveService interface + PlayerPrefsSaveService
Chose: ISaveService interface + PlayerPrefsSaveService
Why: Keeps screens and gameplay scripts in the Game assembly completely decoupled from storage details in the Services assembly, so we can swap PlayerPrefs for JSON or cloud save later without editing UI code, while guaranteeing init order in Bootstrap.
AI: reviewed the service structure and refined the wording of this entry.
Who: Ziv Croitoru

## 2026-11-12 — Minimum Android API Level 29 (Android 10)
Options: API 25 (Android 7.1) / API 29 (Android 10) / API 33 (Android 13)
Chose: API 29 (Android 10)
Why: Around 31.8% of active devices run Android 12 or older, so picking API 33 would lock out a huge chunk of players. API 29 keeps broad backward compatibility on older phones while supporting modern Unity 6 features and our Galaxy S23 Ultra test device.
AI: listed the trade-offs and current Android version distribution stats — kept the course-recommended API 29 baseline.
Who: Ziv Croitoru

## 2026-11-04 — Physics-based swipe trajectory for pet feeding core loop
Options: Direct tap-to-jump / Swipe-to-launch trajectory arc / Endless runner
Chose: Swipe-to-launch trajectory arc
Why: Matches the requested casual puzzle feel, provides satisfying 1-thumb physics feedback within 1-3 minute session targets.
AI: suggested adding complex obstacle paths — simplified to direct arc with basic static/moving obstacles for a manageable 3-level scope.
Who: Ziv Croitoru