# Android permissions — Milestone 8

App: Paw Path (`com.ziv.pawpath`)

## Permissions in the tested Android build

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
