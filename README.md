# Spark 3 · 3.0.2.2 (development)

Android companion for Payback 3. The app starts the installed net.apex_designs.pb3 package via Android's ordinary launcher intent. No APK modifications, Google account access, game storage access or network permissions. Google Play Games sign-in and sync stay under the game's control. No game files are bundled.

Open app/src/main/assets/index.html in Chrome to test the UI and session playlist. Game launch is Android-only. The Material 3 themed activity hosts a bundled WebView. The release shortcut opens GitHub in the browser. Background audio during gameplay is not guaranteed. Offline tools are intentionally unavailable.

## Build
Install JDK 17, Android SDK 35 and Gradle 8.9. Run `gradle :app:assembleDebug` or use the Android debug workflow. Output: app/build/outputs/apk/debug/app-debug.apk. Use a separate signing key for distribution. Match game version x.y.z and append .n for companion revisions.

## Device checks before release
1. Establish baseline sign-in and synced progress in the original game on a test account. Confirm the launcher returns to the same player and progress after a normal restart. Do not clear data.
2. Test an absent game, user cancellation of file selection, rotation, an unsupported track and audio focus when switching apps.
3. Check all nine languages, accessibility and system insets. Confirm GitHub opens externally.
4. Test Google Play Games on PC separately. Android intents only operate within the same Android environment. No Windows launcher is included.

## Spark Input for Windows | BlueStacks 5, Android 13, 1920 x 1080

Extract the entire ZIP into a writable folder. Keep the APK alongside SparkInput.exe. Launch Payback 3, disable the BlueStacks control scheme, then open SparkInput.exe from Explorer. Requires ADB enabled, emulator-5554 and the standard BlueStacks installation folder. The included 3.0.2.2 APK supplies the touch bridge. Installation is optional.

F8 captures input while the panel or BlueStacks is focused. Esc or F8 releases it. Switching focus releases capture. The panel becomes nearly transparent during play. Read the Keys, Raw mouse, Clicks and Frames counters after Esc.
On foot: WASD, Shift, mouse look, left click to fire, M map, E calibrated action. Refresh and right-click the steering wheel on the preview to send an entry tap. The icon moves, so stand still for this. You can also enter with a normal click in BlueStacks while capture is off.
F6 switches modes manually. Select Drive before starting if already driving. W accelerates, S brakes/reverses, A/D steer, E exits, left click taps the vehicle action. After exiting press F6 for on-foot mode. Car input expects the on-screen arrows. Camera control is on foot only.
Left-click in the preview to calibrate the selected control. Coordinates are stored in Spark3-controls.txt. ADB sends touch events. Game touch buttons remain visible. Release capture before switching apps or opening menus.
