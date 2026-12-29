# Paw Path

**Team:** Ziv Croitoru  
**Course:** Mobile Game Development, Shenkar

## The game in one sentence
Launch a tumbling kitten through 35 connected rooms across five courses, catch fish and reach the food bowl.

## Playing the campaign

Tap the left or right half to jump that way, or swipe to aim. In midair, tap or swipe down to dive, or swipe sideways to dash. Each landing allows one launch and one air move, and springs and fans recharge the air move. Openings alternate sides, so every room ends on solid floor and needs its own jump. Hop the half walls, dive to smash brick floors and dash to smash brick walls. Three hard landings also break bricks. 

Every jump, dive and dash costs one move. Each course has a limited number of moves, shown under the wallet. The last move plays out in full, so it can still win. After that the run is lost, pays 10 coins and offers a retry or the shop. The **Extra moves** upgrade permanently adds moves to every course.

After coming to rest on a flat ledge with enough room to stand, the kitten turns toward the next opening or the bowl. Tap or swipe to launch again.

| Course | Rooms | Moves | Route | One-use booster |
| --- | ---: | ---: | --- | --- |
| Kitchen Counter | 5 | 26 | Hop the half walls and dive through two brick floors | None |
| Living Room Sofa | 6 | 30 | Dash through brick walls, dive through brick floors and clear a tall wall to the bowl | Fish magnet |
| Backyard Patio | 7 | 10 | Ride each fan up, dash ashore before falling back, pass a sliding gate and catch the moving bowl | Fish magnet |
| Neon Arcade | 8 | 55 | Get past four spinners and six brick floors, and squeeze between a low wall and a hanging one | Slow motion |
| Moonlit Loft | 9 | 52 | Combine every obstacle, then dash through the last brick wall to the bowl | Slow motion |

The first visit to the kitchen shows a swipe example. The first time the kitten is above a brick floor, the game briefly slows so you can tap to smash through. The lightning bolt marks a charged air move. Tap the question mark on Home or in the pause menu to review the controls. **Home → ? → Play tutorial** starts the kitchen and re-enables all four first-use prompts. It keeps coins, upgrades, best ratings and unlocked courses.

Fish magnet and Slow motion each get an introduction the first time they become available. Both are free. Tap either icon under **Free boosts** in the shop to preview it. During a run, tap the booster after launch to use its single charge. The countdown lasts five seconds and stops while paused. Fish magnet extends pickup distance from 0.98 to 2.5 world units. Slow motion runs the simulation at 48% speed. Retrying restores the charge.

Each course has three fish. Reaching the bowl earns at least one star, two fish earn two stars and all three earn three stars. Each awarded star adds five coins. Catching a fish within 1.75 seconds of launch after a bounce scores a bank shot worth another five coins. Levels shows the best rating per course.

The paw-print coins in the wallet and the shop use the same saved balance. The gear on Home opens Settings, with separate controls for effects and music plus credits. Both preferences persist. The kitchen and living room continue the home groove. The patio and loft share a quieter loop, and the arcade has its own beat. Retries keep the music playing.

The cutaway uses three lighting treatments in `RoomSurface.shader`. Furniture picks up the wall colour, interactive surfaces retain brighter edges and the cat has a warm rim. The camera absorbs short vertical movements before following longer drops. Room heights and opening widths vary along each route. A hard landing gives cushions more lift.

**Paw Path → Check Courses** in the editor plays every level with a bot and an in-memory save. It fails if any of 72 sampled opening swipes (with an optional air move) wins a course, if running out of moves does not lose, or if the bot cannot finish a course. It also reports how often each level of the Extra moves upgrade would have been enough. Run it after changing `CourseBook`, and use those win rates to set each course's `Moves`.

The Level scene keeps the old maze as an editor preview. At runtime, `LevelGoal` hides it and builds the selected course from `CourseBook`, `PawCourse`, `CourseScenery` and `CourseDecor`. The `PawKit` catalog links to the KayKit and Kenney models. The stage picker uses in-engine screenshots. See [CREDITS.md](CREDITS.md) for sources and licenses. The optional FPS overlay uses the `PAW_PATH_FPS` scripting define.

## Architecture (Milestone 3)
![Architecture Diagram](docs/architecture.png)

- **Scenes & Build Order:** `Bootstrap` (index 0) → `Home` ↔ `Level` (`ScreenFlow`).
- **Services & Init Order:** `Bootstrap` initializes `1. Services.Save` (`ISaveService` → `PlayerPrefsSaveService`), then `2. Services.Config` (`ConfigService` with `EconomyConfig`), then `3. Services.Settings` (`ISettingsService` → `SettingsService`), before loading `Home`.
- **Assemblies:** `Game` references `Services`, `Unity.TextMeshPro`, and `Unity.InputSystem`; `Services` has zero references and never touches `Game`.

## UI and economy

- Enter Play Mode from `Assets/Scenes/Bootstrap.unity`. On Home, tap the map to pick a level, the green play button to resume the campaign or the storefront to open the shop.
- The HUD shows the wallet, moves left, stars, furthest progress and the direction of the bowl. The pre-launch shop shows the same permanent upgrades and free booster previews as the storefront on Home. After launch the gear becomes Pause, with a separate restart shortcut.
- The permanent reward boost adds 10 coins per win. The first purchase costs 100 coins and raises the base win reward from 40 to 50. The next costs 150. Stars and bank shots pay extra. Tap the paw coin total on the results screen to see each source of earnings. Prices and reward values come from `Assets/Settings/EconomyConfig.asset`. Coin balances and purchases use the existing save service.
- Extra moves adds 3 moves per level of the upgrade, up to +15. The first costs 60 coins and each one after costs 1.5 times more.
- Reaching the goal awards the run’s coins once. Tap the circular arrow to retry, the house to go home or the green button to play the next level. After the loft, the green button opens the map.
- Home, the HUD and dialog controls use a 1080 × 1920 uGUI reference canvas and follow the device safe area. See [asset credits](CREDITS.md) for the imported artwork and adaptive launcher icon.

- [Paw Path Economy Sheet](https://docs.google.com/spreadsheets/d/1IdBvFvmOmEKmR6OERU41mmjjL7zqFvws/edit?usp=sharing&ouid=114859143678000248323&rtpof=true&sd=true)
- **Check 1:** First upgrade within the first session — Yes.
- **Check 2:** Upgrades 2–4 within 1–3 sessions each — Yes.
- **Original Milestone 4 balancing assumption before stars:** 3 wins and 1 loss per session; 130 coins earned per session (no daily gift or consumable sinks implemented yet).

## Milestone 2: Greybox Screens & Android Build
* **Phone Screen Recording (Home to Level to Home):** [Watch Video](HW2/Video.mp4)
* **Device Simulator — Notched Phone (iPhone 13 Pro):** ![Notched Phone](HW2/iphone13pro.png)
* **Device Simulator — 16:9 Phone (Samsung Galaxy S7):** ![16:9 Phone](HW2/s7.png)

## Milestone 8 – When the phone interrupts

### Survives a kill

[Watch the 29-second phone demonstration](HW8/milestone-8-save-proof.mp4)

The video shows gameplay, purchasing an Extra moves upgrade, swiping the app away in Android Recent Apps, reopening it, and verifying the saved coin balance (2,215) and upgrade level.

### Return reminder

![Paw Path notification on Android](HW8/milestone-8-notification.png)

The notification image is a cropped frame from the original phone screen recording.

## Milestone 9 – Rewarded Ads (Google Mobile Ads)

### Optional rewarded ad on Android

[Watch the 26.4-second rewarded ad demonstration](docs/PawPath_Milestone9_RewardedAd.mp4)

After clearing a level, the victory screen offers an optional **Watch Ad +50 Coins** button backed by Google Mobile Ads Unity `11.8.0` (native Android SDK `25.6.0`) using Google's official test IDs. The recording shows a test rewarded ad completing on a physical Android phone and increasing the player's persisted balance from **1,580 to 1,630 coins** (+50 coins). See [INTEGRATION.md](INTEGRATION.md) for SDK setup details and [PERMISSIONS.md](PERMISSIONS.md) for the merged Android manifest audit.

## How to open and build
1. Open the project in Unity 6 LTS (`6000.6.7f1`).
2. File -> Build Profiles -> Android -> Switch Platform.
3. Build and run on an Android phone (Min API 29, IL2CPP + ARM64, Portrait).

## Repo map

| File | What it is |
| --- | --- |
| `Assets/` | Unity scenes (`Bootstrap`, `Home`, `Level`), `Game` & `Services` assemblies, and prefabs |
| `docs/` | Architecture diagram (`architecture.png`), performance captures, and Milestone 9 video (`PawPath_Milestone9_RewardedAd.mp4`) |
| `HW2/` | Milestone 2 phone recording and Device Simulator screenshots |
| `HW8/` | Milestone 8 phone video and notification screenshot |
| `INTEGRATION.md` | Milestone 9 Google Mobile Ads integration, dependency setup, and test record |
| `PERMISSIONS.md` | Android merged-manifest permissions and SDK component inventory (Milestones 8 & 9) |
| `pitch.md` | One-page pitch of the game |
| `DECISIONS.md` | Development decisions and their reasoning |
| `AGENTS.md` | Context for AI coding tools: architecture, rules, conventions |
