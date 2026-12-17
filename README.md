# Spark 3 · 3.0.2.1 (development)

Android companion for Payback 3. The app starts the installed net.apex_designs.pb3 package via Android's ordinary launcher intent. No APK modifications, Google account access, game storage access or network permissions. Google Play Games sign-in and sync stay under the game's control. No game files are bundled.

Open app/src/main/assets/index.html in Chrome to test the UI and session playlist. Game launch is Android-only. The Material 3 themed activity hosts a bundled WebView. The release shortcut opens GitHub in the browser. Background audio during gameplay is not guaranteed. Offline tools are intentionally unavailable.

## Build
Install JDK 17, Android SDK 35 and Gradle 8.9. Run `gradle :app:assembleDebug` or use the Android debug workflow. Output: app/build/outputs/apk/debug/app-debug.apk. Use a separate signing key for distribution. Match game version x.y.z and append .n for companion revisions.

## Device checks before release
1. Establish baseline sign-in and synced progress in the original game on a test account. Confirm the launcher returns to the same player and progress after a normal restart. Do not clear data.
2. Test an absent game, user cancellation of file selection, rotation, an unsupported track and audio focus when switching apps.
3. Check all nine languages, accessibility and system insets. Confirm GitHub opens externally.
4. Test Google Play Games on PC separately. Android intents only operate within the same Android environment. No Windows launcher is included.

## BlueStacks 16:9
Expand Keyboard & mouse to export Spark3.cfg. Transfer the saved file to Windows and import it in the BlueStacks controls editor with Payback 3 open. Select the scheme there to activate it. The Spark switch expands the configuration and does not change the active emulator scheme. Alt toggles aiming, F1 suspends capture, WASD moves and left click taps the firing position. The experimental coordinates assume the default touch layout. Adjust them in the editor as needed. This profile hides emulator hints only.
