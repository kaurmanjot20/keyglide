# Manual tests

Hold key below means Right Ctrl unless you chose another. Close any running KeyGlide first (tray icon, Exit).

## 1. Install and first run
1. Run `dist\KeyGlide-1.0.0-setup.exe`. SmartScreen may warn: More info, Run anyway.
2. KeyGlide starts and shows setup (only if setup was never finished).
3. Choose the hold key, hold it: the pad appears and setup says "Pad is open". Finish.
4. A tray icon stays near the clock. Double-click opens settings.

## 2. Hold key
1. Hold it: pad appears. Release: pad goes.
2. While held, one finger moves: cursor frozen, taps and clicks do nothing.
3. Ctrl+C, Ctrl+V, Ctrl+A and Ctrl+click with the hold key still work.
4. Hold it, press Win+L, unlock, type: no stuck Ctrl. Repeat with sleep and wake.
5. With Left Windows as hold key: a tap opens Start, a long hold does not, Win+E, Win+D and Win+L work.

## 3. Sliders
1. Left edge: brightness, with the Windows popup.
2. Right edge: volume, with the Windows popup.
3. A finger that starts in the middle, or swipes inward from an edge, changes nothing.
4. Settings, General: set the bottom slider to Seek (try over a video), then Scroll. Set a side slider to Off.

## 4. Buttons and apps
1. In a browser: previous tab, new tab, next tab.
2. VS Code: go to file, save, commands. Word or Excel: undo, save, redo. Notepad: copy, paste, undo.
3. Desktop or a music app: previous, play/pause, next.
4. Settings, Buttons: change a button, exit, restart: it stays. Try "Give <app> its own buttons".
5. Try Lock, Sleep, Screenshot, Task view, Show desktop, Open, Shortcut and Type text.
6. Sliding from a top corner moves the slider and does not press the button.

## 5. Overlay
1. Typing continues in the app while the pad shows (it never takes focus).
2. Settings, General, Overlay: Full, Minimal, Off.
3. Second monitor with different scaling: click a window there, hold the key. The pad appears on that
   monitor, sharp and fully visible.

## 6. Mouse mode
Tick "Always use the on-screen mouse pad" (or use a PC with no precision touchpad).
1. Hold the key, click each button: the action happens in the app behind.
2. Scroll the wheel over each slider strip.
3. Hold the key and Ctrl+click outside the pad: works as normal.

## 7. Settings, tray, full screen
1. Tick "Start KeyGlide with Windows", restart the PC: KeyGlide is in the tray and settings are unchanged.
2. Full-screen video or game: the hold key behaves as a normal key. Leave full screen: pad works again.
3. Tray, Pause: hold key is normal. Unpause.
4. Start KeyGlide twice: the second start only opens settings.

## 7b. Settings app and switches
1. The switch at the top of the sidebar turns KeyGlide off and on. The tray menu item stays in step.
2. Apps: turn "KeyGlide in these apps" off for browsers. In a browser the hold key is a normal key.
3. Turn one button off: it vanishes from the pad and tapping there does nothing.
4. Add an app, then remove it.
5. Check the window in Windows light and dark mode (restart KeyGlide after switching).

## 7c. Media row
1. Play music, then click into a browser. Hold the key: tab buttons on top, media buttons at the bottom.
2. Tap bottom middle: music pauses, without leaving the browser.
3. Slide up from a bottom corner: brightness or volume moves, no button fires.
4. Settings, Controls, Bottom edge: Seek or Scroll replaces the row; Off removes it.

## 7d. Drawing shortcuts
0. On the desktop there is one row of media buttons, not two. A shape may start on a button; a tap still presses it.
1. Settings, Shapes, Add shape. Hold the key and draw a V three times. Choose an action, such as Open `notepad`.
2. In any app, hold the key, draw V in the middle, lift: the action runs and the pad names it.
3. Draw something else: "Not recognised", nothing happens.
4. Add a second, different shape. Draw each ten times and count the misses.
5. Limit a shape to web browsers: it works only there.
6. Buttons and sliders still work, and drawing through them from the middle presses nothing.

## 7e. Built-in letters and the bottom slider
1. Settings, Shapes, Add a letter, Letter C. Choose Open `notepad`. Draw C on the pad: Notepad opens.
2. Controls, Bottom edge, Seek. Play a YouTube video, click the player, hold the key, slide sideways along the bottom.
3. Bottom edge, Scroll. In Excel, hold the key and slide along the bottom: columns scroll.
4. Set the bottom edge back to Media.

## 7f. Loose letters
Draw each added letter wide, tall, slightly tilted and from the other end, 10 tries in all. Count misses.
Then draw a line and a scribble: both must say "Not recognised".

## 7g. Shapes that open apps
1. A shape with Open `Spotify` starts Spotify, although Windows does not find it by name alone.
2. A shape set to "Works in all apps" works in front of any app; "Only in ..." works only there.

## 7h. Selecting apps
1. A shape, Open app or link, Select app: search, choose Calculator. The pad shows its name and it opens.
2. Repeat with Spotify and Brave.
3. Clear the choice by typing a link; the link opens instead.

## 7i. Recording shortcuts
1. A shape, Keyboard shortcut, Record shortcut, press Ctrl+Shift+Esc: the button shows it, Task Manager does not open.
2. Record Win+D and Alt+Tab the same way; neither acts while recording.
3. Record again and press Esc: nothing changes. Record, then click elsewhere: the keyboard works normally.

## 7j. New look

1. Open settings. Check each page in dark mode, then switch Windows to light mode and look again.
2. Change the Windows accent colour. Switches and the sidebar mark should follow it.
3. Click every switch and list, and resize the window.
4. Hold the key. Check the pad in Minimal and Full, then press each button and use each slider.

## 7k. Rename from PadKey

1. With the old PadKey installed, run `dist\KeyGlide-1.0.0-setup.exe`.
2. KeyGlide opens with your hold key, buttons and shapes. Setup does not show.
3. The Start menu and Windows Settings, Apps, list KeyGlide and no PadKey.
4. Task Manager, Startup apps, lists KeyGlide with the same on or off state as before.

## 8. Install on a second PC
1. Run the installer on another PC, ideally another laptop brand, and Windows 10.
2. Repeat sections 2 to 4. On a desktop with a mouse, section 6.
3. Uninstall from Windows Settings, Apps: Start menu entry, folder and startup entry are gone.
   Settings remain in `%APPDATA%\KeyGlide`.
4. Run an antivirus scan on the installer before sharing it.
