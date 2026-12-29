# Decision log

Add an entry every time the team makes a real choice: a tool, a design, a trade-off.
About 1–2 entries a week. Newest at the top. Write the reasoning yourselves; AI may fix the wording.

## 2026-12-29 — Milestone 9: optional rewarded ad on level completion (+50 coins)

**Options:** Forced interstitial ads between levels / persistent banner ads during gameplay / optional rewarded video ad on the level completion screen.

**Chose:** Add a single optional **"Watch Ad +50 Coins"** button on the level completion (`ResultScreen`) overlay, awarding **50 coins** (`PlayerProgress.RewardedAdCoins`) once per victory screen after the ad completes.

**Why:** Paw Path is a portrait, one-thumb physics game where banners clutter the playfield and forced interstitials interrupt flow. Placing an opt-in rewarded ad on the victory screen lets players choose when to watch an ad for a meaningful bonus (50 coins—roughly matching a base level win, helping toward the 60-coin Extra Moves and 100-coin Reward Boost upgrades) without gating level progression or interrupting active runs. Isolating AdMob behind `IAdsService` (`AdMobAdsService` on Android, `DummyAdsService` in Editor) keeps gameplay scripts decoupled from the SDK and allows offline/no-fill play with the button simply disabled.

**Testing:** Verified with `DummyAdsService` in the Unity Editor and with Google's official test rewarded ad unit on Android, increasing the saved coin balance from 1580 to 1630 coins.

AI: Helped document the SDK integration, manifest diff, and decision wording.

Who: Ziv Croitoru

## 2026-12-28 — Milestone 8: opt-in return reminder

**Options:** Ask for notification permission at launch / ask after a player has experienced the game.

**Chose:** Show our own "WANT A REMINDER?" question on the first victory screen, after the reward reveal. Only request Android notification permission when the player taps "Yes, please!". "Not now" does not request permission. Reminders default to OFF and can also be enabled or disabled in Settings.

**Reminder rule:** If the player leaves with reminders enabled and Android permission granted, schedule one local notification for 24 hours after leaving. Deliver only during local awake hours (09:00–21:59); times outside this window move to the next 09:00. Cancel the previous pending notification before scheduling and cancel all reminders whenever the player returns or disables reminders. There are no repeating notifications.

- Title: Your cat is waiting!
- Body: Ready for another Paw Path adventure?
- Channel: Reminders (`reminders`).

**Why:** The player should understand the game's value before being asked for permission. One optional reminder after a day away is less intrusive than repeated or late-night notifications.

**Testing:** The phone screenshot in `HW8/` was captured using a temporary 10-second reminder delay. The production code restores the 24-hour delay and awake-hours rule.

AI: Helped document the existing behavior and restore the original production timing after the screenshot test.

Who: Ziv Croitoru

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