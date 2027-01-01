# OoT26 Autosplitter component

A C# LiveSplit component that does the same as `oot26_autosplitter.asl`. Both are shipped and share the
data folder `oot26_images`.

It captures the game picture and starts, splits and resets the timer. How to use it: see the [README](../../README.md) of the
project. Played in whole runs since 3.2.0-rc.1.

## Files

- `Rules.cs`: rule files (parser and model)
- `RuleCheck.cs`: messages about mistakes in rule files; `OwnFolder.cs`: the folder `oot26_own`
- `SplitNames.cs`: split names, rule words, typos, category words
- `OwnSplits.cs`, `Likenesses.cs`, `SettingsPageSplits.cs`: the tab "My splits": the own file, how well a split fits, the page
- `RuleChooser.cs`: category and route, rule of every split
- `SmallPicture.cs`: a picture in 64x36 and the comparison of two of them
- `Frame.cs`: one captured picture: its areas, brightness and colours
- `PictureStore.cs`: reference pictures of all languages, how well they fit a frame, recognised game language
- `RuleRunner.cs`: follows the rule of the current split step by step (time limits, repeats, second way ...)
- `BlackLevel.cs`: how dark a black screen gets on this capture
- `WhiteLevel.cs`: how bright a white screen gets, and the blue light of a boss warp compared with it
- `Reentry.cs`: entrances (`@entrance` in the rule): entered again before the next split, the last entry counts
- `DeathGuard.cs`: Game Over protection
- `FinalHit.cs`: the last hit of the run (`@end`) counts whatever split is due
- `IntroStart.cs`: second way to start: the intro after "New Game", when the button was not seen
- `StartButton.cs`: sees when A is pressed on the Start button: its inside lights up (all languages, shifted captures)
- `ButtonSearch.cs`: the wider search for a button that is shifted, smaller or larger
- `Detection.cs`: puts these together: gets a picture, the time and the timer state, says when to start, restart or split
- `RegionFile.cs`, `Capture.cs`: `region.txt` and the picture from what it names
- `WindowCapture.cs`, `DeviceCapture.cs`: picture of a window, of a capture card or of the OBS Virtual Camera
- `Connection.cs`: how the opened capture card is connected (PCIe link, or USB port type and speed), for one line in the log
  and a point on the settings page when a USB 3 card runs only with USB 2. Only asks Windows, in a thread of its own
- `LogShare.cs`: "Share my log": the window after a finished run and the one with the ready ZIP (copied, the user sends it)
- `Report.cs`: the ZIP of "Share my log" (logs, `region.txt`, rule file, test picture only when asked for). Paths and
  the Windows user name are taken out of the texts, nothing is sent
- `LiveFrames.cs`: every frame of a capture card, one after the other; `Shrink.cs`: a frame made small, fast; `SeenTime.cs`: how long something is seen
- `TimerMoment.cs`: start and split with the moment on the screen
- `Checker.cs`: the check thread: follows the timer, captures, checks, asks for timer actions
- `RunSummary.cs`, `SetupCheck.cs`, `Performance.cs`: run summary, setup check, times and lags for the log
- `Backup.cs`: copies pictures, rules, `region.txt` and the own folder to `oot26_backup` next to the data folder at every start
- `SelfUpdate.cs`: installs a newer DLL that lies next to the data folder. Only a higher version or a later build of the
  same version, only from that place, never during a run
- `Updater.cs`, `Update.cs`, `UpdatePackage.cs`, `UpdateInstall.cs`, `UpdateWindow.cs`: asks GitHub at the start of LiveSplit, and after a reset at most
  every 30 minutes, for the list of releases, shows a window, and after a click downloads the ZIP, checks its SHA-256 and exchanges the files (all or none, own files stay)
- `SemVer.cs`: compares versions (dev < alpha < beta < rc < full); `Restart.cs`: closes LiveSplit the normal way and starts it again
- `Log.cs`, `FileLog.cs`: log interface and log file; the rule logic never writes files itself
- `Options.cs`, `SettingsPage.cs`, `Status.cs`: settings and their page in the layout settings, with the live game picture
  and what the autosplitter does at the moment
- `Look.cs`: how the page looks: colours, fonts, plates, switches and buttons, cut out of one picture (rendered with `art/menu.html`,
  title, gems, vines and watch from Illustrator and Photoshop, see `art/adobe`)
- `Skin.cs`: the same look for LiveSplit itself (windows and menus, background of the timer with a switch of its own). Nothing is stored and everything
  is put back when it is switched off. Controls that show a colour of the layout are never touched. The timer window: the
  wood is painted before LiveSplit paints, and only for that moment the layout says "no background"
- `art/`: the pictures. `art/menu.html` renders them in a browser: brass, glass, light and mist are computed, wood and forest
  are photographs of Poly Haven (CC0, named in the file). Nothing is taken from the game or its cover
- `Component.cs`, `Factory.cs`: the LiveSplit part (category Control, name "OoT26 Autosplitter"), the only place that
  changes the timer

Two threads: the LiveSplit window (component, settings, timer) and the check thread (everything else). The window side runs on
a timer of its own, because LiveSplit calls `Update` from different threads. `src\capture-helper\OoT26Capture.cs` is built in, so
`oot26_capture.dll` is not needed.

Rules, pictures and detection are ported from the script and do not use LiveSplit or Windows Forms. Differences to the script:

- The line "Loaded ..." counts all pictures, also those of the language folders.
- A reset and start between two checks always begins a new run (the script misses it in the first split).
- With another OoT26 autosplitter in the layout (this component or `oot26*.asl`) it does nothing and says so in the log.
- Without the data folder it waits and creates nothing.

The log is `oot26_logs\component-log.txt` next to the data folder, the one before with a run `component-log_previous.txt`. The
data folder is `oot26_images` next to the DLL, or the one chosen in the settings of the component.

## Build

Needs only Windows and a LiveSplit folder (the C# 5 compiler of Windows is used).

    powershell -ExecutionPolicy Bypass -File src\component\build.ps1 -LiveSplit <LiveSplit folder> [-Out <folder>]

Without `-LiveSplit` the environment variable `LIVESPLIT_DIR` is used. Without `-Out` the DLL
`LiveSplit.OoT26.dll` goes to `%TEMP%\oot26-component`.

To try it: close LiveSplit, copy the DLL into its `Components` folder, add "Control > OoT26 Autosplitter" to the layout, remove
the script (Scriptable Auto Splitter) from it and choose the data folder in the settings of the component.

## Tests

The tests need own recordings and are not in the repository. They give the script and the component the same pictures and
compare every step, and they check timer, capture, backup and log. No test opens a real capture card.
