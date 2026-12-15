# Paw Path

**Team:** Ziv Croitoru  
**Course:** Mobile Game Development, Shenkar

## The game in one sentence
Paw Path is a casual physics-based puzzle game where players swipe to launch hungry pets toward food bowls, earn treats, and return daily to unlock new pets and accessories.

## Milestone 7: Analytics and Game Overrides

- Seven custom events are defined in Event Manager in the `development` environment.
- Analytics consent is granted in Bootstrap after UGS initialization for development testing only.
- Gameplay records events through `IAnalyticsService` and `UgsAnalytics`, using a dedicated class for each event. Screens do not call the Analytics SDK directly.
- Six custom events were verified during gameplay: `home_viewed`, `level_started`, `cat_launched`, `level_completed`, `upgrade_purchased`, and `config_assigned`. The `level_failed` event is implemented but was not tested because the current gameplay has no reachable loss condition.
- The Level Completion Funnel tracks `home_viewed` → `level_started` → `cat_launched` → `level_completed`.
- The Win Reward Game Override changes `win_reward` from 100 to 150 coins for a 50% rollout using JEXL `true` in `development`, without a new build. The `config_assigned` event records the assignment ID and effective win reward.
- The override was tested successfully; no statistically significant outcome is claimed.

### Event Browser

![Event Browser](HW7/event-browser.png)

### Level Completion Funnel

![Level Completion Funnel](HW7/funnel.png)

See [EVENTS.md](EVENTS.md) for the event plan and [DECISIONS.md](DECISIONS.md) for the hypothesis, goal metric and guard metric.

## Milestone 6: Cloud services and offline progress

- Bootstrap initializes local services first, then Unity Gaming Services (UGS) in the `development` environment and anonymous Authentication when network access is available.
- Remote Config fetches `win_reward`, `lose_reward`, and `reward_bonus_per_level` after sign-in, using `EconomyConfig.asset` values as defaults (40, 10, 10).
- Gameplay saves coins, unlocked levels, upgrades and settings through `ISaveService`. `CloudSaveService` stores JSON in PlayerPrefs immediately and synchronizes the `progress` key in Cloud Save.
- Offline startup uses local data. Bootstrap checks network availability every five seconds and retries authentication/synchronization when available. Failed uploads remain dirty.
- Settings displays the Player ID and provides username/password Sign Up (linking the existing account) and Sign In (restoring account data). Local save ownership prevents uploads to a different account.

### Current data flow

```mermaid
flowchart TD
    B[Bootstrap] --> S[Local services]
    S --> E[EconomyConfig defaults]
    S --> P[PlayerPrefs local JSON]
    B --> A[UGS development / Authentication]
    A --> R[Remote Config]
    R --> E
    A --> C[Cloud Save: progress]
    B --> H[Home / Level]
    H --> I[ISaveService]
    I --> V[CloudSaveService]
    V --> P
    P --> V
    V -->|Dirty upload / retry| C
    C -->|Load / account restore| V
    B -->|Periodic sync| V
    H -->|Settings: Sign Up / Sign In| A
```

### Verification

- Cloud Save: online synchronization verified during development.
- Android airplane-mode startup, offline gameplay and automatic cloud synchronization after reconnecting: Passed.
- Account recovery after uninstall/reinstall using username/password: Passed.
### Video evidence

- [Account Recovery](HW6/AccountRecovery.mp4)
- [Offline Sync](HW6/OfflineSync.mp4)

See [DECISIONS.md](DECISIONS.md) for the conflict-resolution policy.

## Architecture (Milestone 3 — historical baseline)
![Architecture Diagram](docs/architecture.png)

- **Scenes & Build Order:** `Bootstrap` (index 0) → `Home` ↔ `Level` (`ScreenFlow`).
- **Services & Init Order:** `Bootstrap` initializes `1. Services.Save` (`ISaveService` → `PlayerPrefsSaveService`), then `2. Services.Config` (`ConfigService` with `EconomyConfig`), then `3. Services.Settings` (`ISettingsService` → `SettingsService`), before loading `Home`.
- **Assemblies:** `Game` references `Services`, `Unity.TextMeshPro`, and `Unity.InputSystem`; `Services` originally had zero references and never touched `Game`; Milestone 6 adds UGS dependencies while retaining the separation from `Game`.

## Milestone 4: UI and economy

- Enter Play Mode from `Assets/Scenes/Bootstrap.unity`. Home opens with Play, Upgrades, the saved coin balance and an audio toggle.
- The HUD shows the saved wallet and furthest horizontal progress toward the course goal. Pause offers Resume, Retry and Home.
- The reward boost adds coins to each win. Prices and default reward values come from `Assets/Settings/EconomyConfig.asset`; Milestone 6 can override the three reward values through Remote Config. Coin balances and purchases use the existing save service.
- Reaching the goal opens Level Complete and awards the run's coins once. Retry starts another attempt at the same level number. Next Level starts the next numbered run of the current course, which is the only course in the build. Home's Play starts the highest unlocked number.
- Home, the HUD and dialog controls use a 1080 × 1920 uGUI reference canvas and follow the device safe area. See [asset credits](CREDITS.md) for the imported artwork and adaptive launcher icon.

- [Paw Path Economy Sheet](https://docs.google.com/spreadsheets/d/1IdBvFvmOmEKmR6OERU41mmjjL7zqFvws/edit?usp=sharing&ouid=114859143678000248323&rtpof=true&sd=true)
- **Check 1:** First upgrade within the first session — Yes.
- **Check 2:** Upgrades 2–4 within 1–3 sessions each — Yes.
- **Balancing assumption:** 3 wins and 1 loss per session; 130 coins earned per session (no daily gift or consumable sinks implemented yet).

## Milestone 2: Greybox Screens & Android Build
* **Phone Screen Recording (Home to Level to Home):** [Watch Video](HW2/Video.mp4)
* **Device Simulator — Notched Phone (iPhone 13 Pro):** ![Notched Phone](HW2/iphone13pro.png)
* **Device Simulator — 16:9 Phone (Samsung Galaxy S7):** ![16:9 Phone](HW2/s7.png)

## How to open and build
1. Open the project in Unity 6 LTS (`6000.6.7f1`).
2. File -> Build Profiles -> Android -> Switch Platform.
3. Build and run on an Android phone (Min API 29, IL2CPP + ARM64, Portrait).

## Repo map

| File | What it is |
| --- | --- |
| `Assets/` | Unity scenes (`Bootstrap`, `Home`, `Level`), `Game` & `Services` assemblies, and prefabs |
| `docs/` | Architecture diagram (`architecture.png`) |
| `HW2/` | Milestone 2 phone recording and Device Simulator screenshots |
| `HW6/` | Milestone 6 account recovery and offline synchronization videos |
| `HW7/` | Milestone 7 Event Browser and Funnel screenshots |
| `EVENTS.md` | Analytics event schemas, questions and funnel plan |
| `pitch.md` | One-page pitch of the game |
| `DECISIONS.md` | Development decisions and their reasoning |
| `AGENTS.md` | Context for AI coding tools: architecture, rules, conventions |
