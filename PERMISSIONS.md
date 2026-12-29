# Android permissions — Milestone 8 & Milestone 9

App: Paw Path (`com.ziv.pawpath`)

## Milestone 9 — Google Mobile Ads SDK manifest update

Verified on 2026-12-29 against the **final Debug launcher merged manifest** using its Gradle manifest-merger blame report (`Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/intermediates/manifest_merge_blame_file/debug/processDebugMainManifest/manifest-merger-blame-debug-report.txt`; `Evidence/milestone-9-manifest-blame.txt` was not yet present in the repository copy at verification time).

> **Important note on data collection:** Manifest declarations (permissions, queries, services, receivers, metadata, and optional libraries) only describe what the app and its bundled SDKs declare to Android. Do not infer actual runtime data collection, transmission, or storage solely from manifest entries.

### Comparison against Milestone 8

- **Milestone 8:** 4 `uses-permission` entries (`VIBRATE`, `INTERNET`, `POST_NOTIFICATIONS`, and `com.ziv.pawpath.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` from `androidx.core:core:1.9.0`).
- **Milestone 9:** 11 `uses-permission` entries (the 4 existing Milestone 8 permissions + 7 newly introduced permissions), plus 1 `<permission>` definition, 6 `<queries>` entries, 5 new `<activity>` declarations, 2 new `<provider>` declarations (with 4 startup initializers), 5 new `<service>` declarations, 9 new `<receiver>` declarations, 5 new application-level `<meta-data>` entries, and 2 optional `<uses-library>` entries.
- `androidx.core:core` was upgraded transitively from `1.9.0` (Milestone 8) to `1.10.1` (Milestone 9).

### Permissions inventory (`<uses-permission>` and `<permission>`)

#### Existing permissions (carried over from Milestone 8)

| Android permission | Status | Source library / version | Purpose |
| --- | --- | --- | --- |
| `android.permission.VIBRATE` | Existing (M8) | Paw Path — `Assets/Plugins/Android/AndroidManifest.xml` (merged via `:unityLibrary`) | Native tap, launch, and victory haptics via `AndroidHaptics`; respects the Vibration setting. |
| `android.permission.INTERNET` | Existing (M8) | Unity — generated `:unityLibrary` manifest | Network access for Unity runtime services and required by Google Mobile Ads to request and load ads. |
| `android.permission.POST_NOTIFICATIONS` | Existing (M8) | Unity Mobile Notifications (`com.unity.mobile.notifications` `2.5.0`; `:unityLibrary:mobilenotifications.androidlib`) | Local opt-in return reminders on Android 13+; requested only after player opt-in. |
| `com.ziv.pawpath.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` (`<permission android:protectionLevel="signature" />` + `<uses-permission>`) | Existing (M8, library upgraded) | AndroidX Core (`androidx.core:core:1.10.1`, previously `1.9.0`) | App-specific signature permission used by AndroidX to protect non-exported dynamically registered broadcast receivers. |

#### Newly introduced permissions (added in Milestone 9)

| Android permission | Status | Source library / version | Purpose |
| --- | --- | --- | --- |
| `android.permission.ACCESS_NETWORK_STATE` | New (M9) | Merged via `:unityLibrary` (pulled in by the AdMob Android dependency chain) | Allows checking network availability before making ad requests or scheduling retries. |
| `com.google.android.gms.permission.AD_ID` | New (M9) | `com.google.android.gms:play-services-ads-api:25.6.0` | Declares access to the Android Advertising ID on Android 13+ (API 33+) when permitted by the OS and user settings. |
| `android.permission.ACCESS_ADSERVICES_AD_ID` | New (M9) | `com.google.android.gms:play-services-ads-api:25.6.0` | Declares access to the Android Privacy Sandbox AdServices Advertising ID API. |
| `android.permission.ACCESS_ADSERVICES_ATTRIBUTION` | New (M9) | `com.google.android.gms:play-services-ads-api:25.6.0` | Declares access to the Android Privacy Sandbox AdServices Attribution Reporting API. |
| `android.permission.ACCESS_ADSERVICES_TOPICS` | New (M9) | `com.google.android.gms:play-services-ads-api:25.6.0` | Declares access to the Android Privacy Sandbox AdServices Topics API. |
| `android.permission.WAKE_LOCK` | New (M9) | `com.google.android.gms:play-services-measurement-sdk-api:20.1.2` | Allows Google Play Services measurement/SDK background work to keep the CPU awake briefly while completing tasks. |
| `android.permission.FOREGROUND_SERVICE` | New (M9) | `androidx.work:work-runtime:2.7.0` | Declared by AndroidX WorkManager (transitive AdMob dependency) for foreground execution of expedited/long-running work if needed. |

### New `<queries>` (package visibility)

| Query entry | Source library / version | Purpose |
| --- | --- | --- |
| `<intent>` `android.intent.action.VIEW` + `android.intent.category.BROWSABLE` + `<data android:scheme="https" />` | `com.google.android.gms:play-services-ads-api:25.6.0` | Queries browsers capable of opening HTTPS ad landing pages. |
| `<intent>` `android.support.customtabs.action.CustomTabsService` | `com.google.android.gms:play-services-ads-api:25.6.0` | Detects browsers supporting Chrome Custom Tabs for in-app ad click-throughs. |
| `<intent>` `android.intent.action.INSERT` + `<data android:mimeType="vnd.android.cursor.dir/event" />` | `com.google.android.gms:play-services-ads-api:25.6.0` | Supports MRAID calendar-event capability detection. |
| `<intent>` `android.intent.action.VIEW` + `<data android:scheme="sms" />` | `com.google.android.gms:play-services-ads-api:25.6.0` | Supports MRAID SMS capability detection. |
| `<intent>` `android.intent.action.DIAL` + `<data android:path="tel:" />` | `com.google.android.gms:play-services-ads-api:25.6.0` | Supports MRAID phone-dialer capability detection. |
| `<package android:name="com.android.vending" />` | `com.google.android.play:hsdp:2.2.0` | Declares package visibility for Google Play Store for Play HSDP service interactions. |

### New `<activity>` declarations

Existing Unity launcher activities (`com.unity3d.player.UnityPlayerActivity` and `com.unity3d.player.UnityPlayerGameActivity`) are unchanged.

| Activity | Attributes | Source library / version | Purpose |
| --- | --- | --- | --- |
| `com.google.android.gms.ads.AdActivity` | `exported="false"`, `enableOnBackInvokedCallback="false"`, `theme="@android:style/Theme.Translucent"` | `com.google.android.gms:play-services-ads-api:25.6.0` | Displays full-screen ads (including rewarded ads) and ad overlays. |
| `com.google.android.gms.ads.OutOfContextTestingActivity` | `exported="false"` | `com.google.android.gms:play-services-ads-api:25.6.0` | Supports AdMob Ad Inspector out-of-context testing. |
| `com.google.android.gms.ads.NotificationHandlerActivity` | `exported="false"`, `excludeFromRecents="true"`, `launchMode="singleTask"`, `taskAffinity=""`, `theme="@android:style/Theme.Translucent.NoTitleBar"` | `com.google.android.gms:play-services-ads-api:25.6.0` | Handles taps on SDK-managed ad notifications if used. |
| `com.google.android.play.core.hsdp.service.HsdpShimActivity` | `exported="false"`, `excludeFromRecents="true"`, `launchMode="singleTop"`, `theme="@style/Theme.HsdpServiceTransparent"` | `com.google.android.play:hsdp:2.2.0` | Transparent shim activity for Google Play HSDP service flows. |
| `com.google.android.gms.common.api.GoogleApiActivity` | `exported="false"`, `theme="@android:style/Theme.Translucent.NoTitleBar"` | `com.google.android.gms:play-services-base:18.0.0` | Resolves Google Play Services availability or connection errors. |

### New `<provider>` declarations

| Provider | Authorities / attributes | Source library / version | Purpose |
| --- | --- | --- | --- |
| `com.google.android.gms.ads.MobileAdsInitProvider` | `authorities="com.ziv.pawpath.mobileadsinitprovider"`, `exported="false"`, `initOrder="100"` | `com.google.android.gms:play-services-ads-api:25.6.0` | Performs early Google Mobile Ads SDK initialization during app process startup. |
| `androidx.startup.InitializationProvider` | `authorities="com.ziv.pawpath.androidx-startup"`, `exported="false"` | `androidx.work:work-runtime:2.7.0` (with merged initializers below) | AndroidX App Startup provider that runs registered library initializers at startup. |

Nested `<meta-data>` entries inside `androidx.startup.InitializationProvider` (all with `android:value="androidx.startup"`):

| Initializer metadata name | Source library / version | Purpose |
| --- | --- | --- |
| `androidx.work.WorkManagerInitializer` | `androidx.work:work-runtime:2.7.0` | Initializes AndroidX WorkManager. |
| `androidx.emoji2.text.EmojiCompatInitializer` | `androidx.emoji2:emoji2:1.2.0` | Initializes AndroidX EmojiCompat support. |
| `androidx.lifecycle.ProcessLifecycleInitializer` | `androidx.lifecycle:lifecycle-process:2.6.2` | Initializes process-level AndroidX Lifecycle tracking. |
| `androidx.profileinstaller.ProfileInstallerInitializer` | `androidx.profileinstaller:profileinstaller:1.3.1` | Initializes ART baseline profile installation. |

### New `<service>` declarations

| Service | Attributes | Source library / version | Purpose |
| --- | --- | --- | --- |
| `com.google.android.gms.ads.AdService` | `enabled="true"`, `exported="false"` | `com.google.android.gms:play-services-ads-api:25.6.0` | Background service used by the Google Mobile Ads SDK. |
| `androidx.work.impl.background.systemalarm.SystemAlarmService` | `directBootAware="false"`, `enabled="@bool/enable_system_alarm_service_default"`, `exported="false"` | `androidx.work:work-runtime:2.7.0` | WorkManager AlarmManager-backed execution service. |
| `androidx.work.impl.background.systemjob.SystemJobService` | `directBootAware="false"`, `enabled="@bool/enable_system_job_service_default"`, `exported="true"`, `permission="android.permission.BIND_JOB_SERVICE"` | `androidx.work:work-runtime:2.7.0` | WorkManager JobScheduler service for running scheduled background jobs. |
| `androidx.work.impl.foreground.SystemForegroundService` | `directBootAware="false"`, `enabled="@bool/enable_system_foreground_service_default"`, `exported="false"` | `androidx.work:work-runtime:2.7.0` | WorkManager foreground service for expedited or long-running work. |
| `androidx.room.MultiInstanceInvalidationService` | `directBootAware="true"`, `exported="false"` | `androidx.room:room-runtime:2.2.5` | Coordinates Room database invalidation (used by WorkManager's internal SQLite store). |

### New `<receiver>` declarations

Existing notification receiver (`com.unity.androidnotifications.UnityNotificationManager` from `:unityLibrary:mobilenotifications.androidlib`) is unchanged.

| Receiver | Attributes / intent actions | Source library / version | Purpose |
| --- | --- | --- | --- |
| `androidx.work.impl.utils.ForceStopRunnable$BroadcastReceiver` | `enabled="true"`, `exported="false"` | `androidx.work:work-runtime:2.7.0` | Detects force-stop recovery so WorkManager can reschedule pending work. |
| `androidx.work.impl.background.systemalarm.ConstraintProxy$BatteryChargingProxy` | `enabled="false"`, `exported="false"`; `ACTION_POWER_CONNECTED`, `ACTION_POWER_DISCONNECTED` | `androidx.work:work-runtime:2.7.0` | Tracks charging constraints for AlarmManager-backed WorkManager jobs. |
| `androidx.work.impl.background.systemalarm.ConstraintProxy$BatteryNotLowProxy` | `enabled="false"`, `exported="false"`; `BATTERY_OKAY`, `BATTERY_LOW` | `androidx.work:work-runtime:2.7.0` | Tracks battery-low constraints for WorkManager. |
| `androidx.work.impl.background.systemalarm.ConstraintProxy$StorageNotLowProxy` | `enabled="false"`, `exported="false"`; `DEVICE_STORAGE_LOW`, `DEVICE_STORAGE_OK` | `androidx.work:work-runtime:2.7.0` | Tracks storage constraints for WorkManager. |
| `androidx.work.impl.background.systemalarm.ConstraintProxy$NetworkStateProxy` | `enabled="false"`, `exported="false"`; `CONNECTIVITY_CHANGE` | `androidx.work:work-runtime:2.7.0` | Tracks network connectivity constraints for WorkManager. |
| `androidx.work.impl.background.systemalarm.RescheduleReceiver` | `enabled="false"`, `exported="false"`; `BOOT_COMPLETED`, `TIME_SET`, `TIMEZONE_CHANGED` | `androidx.work:work-runtime:2.7.0` | Reschedules WorkManager jobs after reboot or clock/timezone changes. |
| `androidx.work.impl.background.systemalarm.ConstraintProxyUpdateReceiver` | `enabled="@bool/enable_system_alarm_service_default"`, `exported="false"`; `androidx.work.impl.background.systemalarm.UpdateProxies` | `androidx.work:work-runtime:2.7.0` | Dynamically enables/disables WorkManager constraint proxy receivers. |
| `androidx.work.impl.diagnostics.DiagnosticsReceiver` | `enabled="true"`, `exported="true"`, `permission="android.permission.DUMP"`; `androidx.work.diagnostics.REQUEST_DIAGNOSTICS` | `androidx.work:work-runtime:2.7.0` | Dumps WorkManager diagnostics when requested by tools with `DUMP` permission. |
| `androidx.profileinstaller.ProfileInstallReceiver` | `enabled="true"`, `exported="true"`, `permission="android.permission.DUMP"`; `INSTALL_PROFILE`, `SKIP_FILE`, `SAVE_PROFILE`, `BENCHMARK_OPERATION` | `androidx.profileinstaller:profileinstaller:1.3.1` | Receives baseline profile installation and benchmark intents protected by `DUMP` permission. |

### New application-level `<meta-data>` entries

Existing Unity runtime `unity.*` metadata entries and `com.unity.androidnotifications.exact_scheduling` (`0`) are unchanged.

| Metadata name | Value | Source library / version | Purpose |
| --- | --- | --- | --- |
| `com.google.android.gms.ads.flag.OPTIMIZE_AD_LOADING` | `true` | `com.google.android.gms:play-services-ads-api:25.6.0` | Offloads ad loading work from the main thread to reduce ANRs. |
| `com.google.android.gms.ads.flag.OPTIMIZE_INITIALIZATION` | `true` | `com.google.android.gms:play-services-ads-api:25.6.0` | Offloads SDK initialization work from the main thread. |
| `com.google.android.gms.version` | `@integer/google_play_services_version` | `com.google.android.gms:play-services-basement:18.9.0` | Records the compiled Google Play Services version for runtime checks. |
| `com.google.android.gms.ads.APPLICATION_ID` | `ca-app-pub-3940256099942544~3347511713` | `:unityLibrary:GoogleMobileAdsPlugin.androidlib` (from `com.google.ads.mobile` `11.8.0` / `GoogleMobileAdsSettings.asset`) | Supplies the AdMob App ID to the native SDK (configured to Google's official sample Android App ID). |
| `com.google.unity.ads.UNITY_VERSION` | `6000.6.7f1` | `:unityLibrary:GoogleMobileAdsPlugin.androidlib` (`com.google.ads.mobile` `11.8.0`) | Identifies the Unity Editor version for the Google Mobile Ads Unity plugin. |

### New optional `<uses-library>` entries

| Library name | Attributes | Source library / version | Purpose |
| --- | --- | --- | --- |
| `android.ext.adservices` | `android:required="false"` | `androidx.privacysandbox.ads:ads-adservices:1.0.0-beta05` | Optional platform extension for Android Privacy Sandbox AdServices APIs on supported OS versions. |
| `org.apache.http.legacy` | `android:required="false"` | `:googlemobileads-unity:` (`googlemobileads-unity.aar`, `com.google.ads.mobile` `11.8.0`) | Optional legacy Apache HTTP client compatibility library for Android 9+ (API 28+). |

---

## Milestone 8 — Baseline Android permissions (preserved)

### Permissions in the tested Android build

Verified on 2026-12-28 against the **Debug launcher merged manifest** using its Gradle manifest-merger blame report. The final merged manifest of that build contains four distinct `uses-permission` entries.

| Android permission | Added by | Why it is present |
| --- | --- | --- |
| `android.permission.VIBRATE` | Paw Path — `Assets/Plugins/Android/AndroidManifest.xml` (merged through `unityLibrary`) | Native tap, launch and victory haptics. `AndroidHaptics` uses Android `VibrationEffect` via the Java bridge and respects the Vibration setting. |
| `android.permission.INTERNET` | Unity — generated `unityLibrary` manifest | Allows network access for Unity runtime services that need it (for example, diagnostics). The launcher report identifies `unityLibrary` as the contributor; it does not identify a more specific originating module. Local saves, haptics and local reminders do not require Internet access. |
| `android.permission.POST_NOTIFICATIONS` | Unity Mobile Notifications package (`com.unity.mobile.notifications` 2.5.0; `mobilenotifications.androidlib`) | Allows the game to post local return reminders on Android versions that require notification permission. Only requested after player opt-in, not at application launch. |
| `com.ziv.pawpath.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` | AndroidX Core (`androidx.core:core:1.9.0`) | A library-defined, app-specific permission used to protect non-exported dynamically registered broadcast receivers. It is not a user-facing notification or vibration permission. |

## Verification source

The manifest-merger blame report for the current Debug Android build was read from:

```text
Library/Bee/Android/Prj/IL2CPP/Gradle/launcher/build/intermediates/
manifest_merge_blame_file/debug/processDebugMainManifest/
manifest-merger-blame-debug-report.txt
```

The report attributes `VIBRATE` and `INTERNET` to `unityLibrary`, `POST_NOTIFICATIONS` to `mobilenotifications.androidlib`, and the receiver permission to AndroidX Core 1.9.0. No other `uses-permission` entries were present in this report. The older Release report from a different project copy was not used for this inventory.

The player can disable vibration and reminders independently in Settings. No permission dialog for notifications is shown at launch.
