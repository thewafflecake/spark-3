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

## Spark Input for Windows (experimental)

BlueStacks 5, Android 13, emulator-5554, 1920 x 1080, local ADB enabled. Requires the standard BlueStacks installation path. Use only one instance. The helper uses Windows Raw Input and translates controls to Android touch events through an ADB shell process. No game files are modified. The game's own touch buttons stay visible.

1. Extract SparkInput.exe and Spark-3-3.0.2.2.apk into the same folder. The APK contains the bridge and does not need to be installed. Use the existing Spark Play button or open Payback 3 directly.
2. Disable the BlueStacks control scheme. Open an on-foot session with the HUD visible. Run SparkInput.exe on Windows. Refresh captures a single frame from the emulator.
3. Choose WASD and click the stick centre. Repeat for Fire, Use and Map. Set Camera on a clear part of the screen. Coordinates persist in %LOCALAPPDATA%/Spark3-controls.txt.
4. Keep BlueStacks visible. Press F8 in Spark Input. Its window becomes transparent and takes keyboard and mouse focus. WASD moves, Shift extends the stick, mouse deltas move the camera, left click fires, E uses and M taps the map. Press Esc to release the cursor before opening menus. Switching Windows focus also stops capture. Android foreground checks are periodic. Stop before changing apps.
5. The APK copy at /data/local/tmp/spark3-input-3022.apk is replaced on each start. The profile export in the Android UI is optional and separate. No vehicle bindings yet.
