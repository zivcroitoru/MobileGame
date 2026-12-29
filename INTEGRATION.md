# Third-Party SDK Integration — Milestone 9 (Google Mobile Ads)

App: Paw Path (`com.ziv.pawpath`)  
Engine: Unity 6 LTS (`6000.6.7f1`)  
Target: Android (Portrait, ARM64, Minimum API Level 29)

## SDK & Package Versions

- **Google Mobile Ads Unity Plugin:** `com.google.ads.mobile` **11.8.0**
- **Native Android Google Mobile Ads SDK:** `com.google.android.gms:play-services-ads` **25.6.0** (merged manifest reports `com.google.android.gms:play-services-ads-api:25.6.0`)
- **Google User Messaging Platform (UMP):** `com.google.android.ump:user-messaging-platform` **4.0.0**
- **Unity External Dependency Manager:** `com.unity.external-dependency-manager` **2.1.1** (resolved as a transitive dependency of `com.google.ads.mobile` 11.8.0)

## Installation (OpenUPM)

The plugin is installed through Unity Package Manager using the **OpenUPM** scoped registry configured in `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.google.ads.mobile": "11.8.0"
  },
  "scopedRegistries": [
    {
      "name": "OpenUPM",
      "url": "https://package.openupm.com",
      "scopes": [
        "com.google"
      ]
    }
  ]
}
```

`Packages/packages-lock.json` pins `com.google.ads.mobile` to `11.8.0` from `https://package.openupm.com` along with `com.unity.external-dependency-manager` `2.1.1`.

## Android Dependency Resolution & Gradle Templates

External Dependency Manager for Unity (EDM4U) resolves the native Android artifacts from `GoogleMobileAdsDependencies.xml` and `GoogleUmpDependencies.xml` into Unity's custom Gradle templates:

- `ProjectSettings/AndroidResolverDependencies.xml` records the resolved packages:
  - `com.google.android.gms:play-services-ads:25.6.0`
  - `com.google.android.ump:user-messaging-platform:4.0.0`
  - `androidx.constraintlayout:constraintlayout:2.1.4`
  - `androidx.fragment:fragment:1.7.1`
  - `androidx.lifecycle:lifecycle-process:2.6.2`
- `Assets/Plugins/Android/mainTemplate.gradle` injects those `implementation` dependencies into `:unityLibrary` and excludes non-ARM64 native ABIs (`armeabi`, `armeabi-v7a`, `mips`, `mips64`, `x86`, `x86_64`).
- `Assets/Plugins/Android/settingsTemplate.gradle` adds `https://maven.google.com/` and `mavenLocal()` to `dependencyResolutionManagement`.
- `Assets/Plugins/Android/gradleTemplate.properties` enables AndroidX and Jetifier (`android.useAndroidX=true`, `android.enableJetifier=true`).

## Test IDs Only (No Production AdMob IDs)

Only Google's official sample/test AdMob IDs are configured in the repository:

| Purpose | ID | File |
| --- | --- | --- |
| Android Sample App ID | `ca-app-pub-3940256099942544~3347511713` | `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset` |
| Android Rewarded Test Ad Unit ID | `ca-app-pub-3940256099942544/5224354917` | `Assets/Scripts/Services/AdMobAdsService.cs` |

A full scan of tracked project files (`git grep "ca-app-pub"` and `git grep "pub-"`) confirms that no real/production AdMob publisher or ad unit IDs exist anywhere in the repository.

## Manually Implemented Ads Services

Ads are isolated behind the `Services` assembly so gameplay and UI scripts in `Game` never depend directly on `GoogleMobileAds.Api`:

- **`IAdsService`** (`Assets/Scripts/Services/IAdsService.cs`): Defines `RewardedAdState` (`Unavailable`, `Loading`, `Ready`, `Showing`), `bool IsRewardedReady { get; }`, `RewardedAdState RewardedState { get; }`, `void Initialize()`, and `void ShowRewarded(Action onReward)`. Registered on `Services.Ads` (`Assets/Scripts/Services/Services.cs`).
- **`AdMobAdsService`** (`Assets/Scripts/Services/AdMobAdsService.cs`): Android device implementation (`#if UNITY_ANDROID && !UNITY_EDITOR`) attached as a component on the persistent `Bootstrap` object:
  - Guards `Initialize()` so `MobileAds.Initialize` runs once, tracks `initializing`/`loading`/`showing` accurately for `RewardedState`, and enqueues the initial `LoadRewarded()` call.
  - Loads rewarded ads with `RewardedAd.Load(UnitId, new AdRequest(), ...)`, destroying any prior `RewardedAd` instance before reloading.
  - Uses a `ConcurrentQueue<Action>` drained in `Update()` so all SDK callbacks (`Initialize`, `RewardedAd.Load`, `Show` reward callback, `OnAdFullScreenContentClosed`, and `OnAdFullScreenContentFailed`) execute safely on Unity's main thread.
  - Retries failed loads up to 3 times with a 30-second delay, and resets retries when returning from background (`OnApplicationPause(false)`) if no ad is loaded.
  - Prevents duplicate payouts with a per-show `rewardGranted` flag and automatically reloads the next rewarded ad after close or full-screen content failure.
  - Cleans up pending invokes and destroys any loaded `RewardedAd` in `OnDestroy()`.
- **`DummyAdsService`** (`Assets/Scripts/Services/DummyAdsService.cs`): Editor and non-Android fallback attached by `Bootstrap`. Marks `IsRewardedReady = true` on `Initialize()`, reports `RewardedAdState.Showing` during the simulated 2-second real-time ad (`WaitForSecondsRealtime(2f)`), and invokes `onReward` on completion.
- **Wiring & UI Integration:**
  - `Bootstrap.Awake()` (`Assets/Scripts/Game/Bootstrap.cs`) selects `AdMobAdsService` on Android device builds and `DummyAdsService` in the Unity Editor, then calls `Services.Ads.Initialize()`.
  - `ResultScreen` (`Assets/Scripts/Game/ResultScreen.cs`) displays an optional rewarded ad button on the level-clear screen, polls `Services.Ads.RewardedState` to distinguish all five UI states (`Loading Ad...`, `Ad Unavailable`, `Watch Ad +50 Coins`, `Watching Ad...`, and `+50 Coins Claimed!`), allows at most one reward per victory screen (`_adRewarded`), grants no reward if an ad is closed without earning it, and awards `PlayerProgress.RewardedAdCoins` (`50`) via `PlayerProgress.AddCoins()` (`Services.Save`) while refreshing `CoinCounter`.

## Verification & Test Results

- **Unity Editor Reward Test (Passed):** Completed a level in Play Mode using `DummyAdsService`, tapped the optional `Watch Ad +50 Coins` button on the victory screen, waited through the simulated 2-second ad, and confirmed the reward callback granted `+50` coins and updated the persisted coin counter.
- **Android Device Test Ad (Passed):** Built and ran the Debug APK on Android with Google's test App ID and Rewarded test ad unit ID. The test rewarded ad loaded, displayed via `com.google.android.gms.ads.AdActivity`, and upon completion increased the player's persisted coin balance from **1580 to 1630 coins** (`+50` coins). Trimmed 26.4-second evidence recording: `docs/PawPath_Milestone9_RewardedAd.mp4`.
- **Post-fix UI State Verification on Android:** **Implemented (`b6fca95`), pending new build and device re-test** (commit `b6fca95` updated `ResultScreen.cs`, `AdMobAdsService.cs`, `DummyAdsService.cs`, and `IAdsService.cs` after `7feadb4` to fix the early-dismiss / offline `"Watching Ad..."` label state; those changes have not yet been rebuilt or re-tested on Android).
- **Second-Computer Clean Build (Passed on commit `7feadb4`):** Verified on a fresh clone of `milestone-9` at commit `7feadb4684e9a1b500b981ffbc56dd5f6701bf79` (does not cover the subsequent UI/state fix commit `b6fca95`):
  - **Environment:** ASUS TUF GAMING B550M-PLUS (WI-FI), Windows 10 Pro (Build 19045), Unity `6000.6.7f1`
  - **Resolved Packages:** Google Mobile Ads `11.8.0` via OpenUPM, EDM4U `2.1.1`
  - **Clean Import & Compilation:** **PASSED** — 0 errors (`4m 21s`)
  - **Android IL2CPP / ARM64 APK Build:** **PASSED** — 0 errors, 27 warnings (`2m 47s`), APK size `52,913,156` bytes
  - **TLS Troubleshooting (Windows Certificate Store):** All dependencies resolved successfully without disabling TLS verification by configuring:
    - **Git:** `http.sslBackend=schannel`
    - **Unity Package Manager:** Windows Root CA PEM bundle via `NODE_EXTRA_CA_CERTS`
    - **Gradle:** `Windows-ROOT` truststore with `trustStore=NONE`

## AI / Tutorial Discrepancies Checked Against Official Documentation

The following discrepancies were observed in live AI/web tutorial guidance while verifying this integration against the installed Google Mobile Ads Unity `11.8.0` package documentation (these were caught during API verification rather than shipped as broken code):

1. **AI/tutorial output still generating `AdRequest.Builder`:**
   - **Observed AI / tutorial mistake:** A live AI search summary for Google Mobile Ads Unity `AdRequest` usage returned `AdRequest request = new AdRequest.Builder().Build();`, which fails to compile on plugin `11.8.0`.
   - **Official documentation correction:** Google Mobile Ads Unity Plugin `CHANGELOG.md` (Version 9.0.0) explicitly states:
     > `Removed AdRequest.Builder. Use AdRequest directly.`
   - **Our implementation:** `AdMobAdsService.cs` passes `new AdRequest()` directly into `RewardedAd.Load(UnitId, new AdRequest(), ...)`.

2. **AI/tutorial output recommending `MobileAds.RaiseAdEventsOnUnityMainThread = true`:**
   - **Observed AI / tutorial mistake:** Current AI summaries and Unity AdMob guides still recommend setting `MobileAds.RaiseAdEventsOnUnityMainThread = true` to avoid background-thread Unity API crashes.
   - **Official documentation correction:** Google Mobile Ads Unity Plugin `CHANGELOG.md` (Version 10.7.0) explicitly states:
     > `RaiseAdEventsOnUnityMainThread is marked obsolete. Publishers are advised to use MobileAdsEventExecutor.ExecuteInUpdate (https://developers.google.com/admob/unity/global-settings#manually-synchronize-ad-events) instead.`
   - **Our implementation:** `AdMobAdsService.cs` avoids the obsolete flag and synchronizes all SDK callbacks explicitly onto Unity's main thread using a `ConcurrentQueue<Action>` drained in `Update()`.
