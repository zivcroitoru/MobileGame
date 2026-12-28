# Android permissions — Milestone 8

App: Paw Path (`com.ziv.pawpath`)

## Source review (pending final merged-manifest verification)

The following permissions are identified from the project's source and Android notification flow. This is not yet an exhaustive inventory of the final merged manifest: Unity and Gradle may introduce additional permissions during the Android build. The generated launcher manifest and its merger report must be checked before this document is final.

| Android permission | Added by | Why it is needed |
| --- | --- | --- |
| `android.permission.VIBRATE` | Paw Path — `Assets/Plugins/Android/AndroidManifest.xml` | Native tap, launch and victory haptics. `AndroidHaptics` calls Android `VibrationEffect` through Unity's Android Java bridge, and checks the Vibration setting before vibrating. |
| `android.permission.POST_NOTIFICATIONS` | Unity Mobile Notifications (`com.unity.mobile.notifications` 2.5.0); verify origin in merger report | Allows return reminders on Android versions requiring notification permission. The game asks only after the player opts in; reminders are off by default. |

## Final build verification

Pending: inspect the Android Gradle launcher's generated merged `AndroidManifest.xml` and `manifest-merger-*-report.txt`, list every final `uses-permission` entry, and attribute each to the game, Unity or the package that contributed it. A source manifest alone does not establish the final permission list.

