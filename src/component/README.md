# OoT26 Autosplitter component (3.0.0, in development)

A C# LiveSplit component that will later replace `oot26_autosplitter.asl`. Both will be shipped and share the
data folder `oot26_images`.

**Test build.** It captures the game picture and starts, splits and resets the timer. Tested with made-up pictures and own
recordings, not yet with a real run or a real capture card.

## What exists

- `Rules.cs`: rule files (parser and model)
- `SplitNames.cs`: split names, rule words, typos, category words
- `RuleChooser.cs`: category and route, rule of every split
- `SmallPicture.cs`: a picture in 64x36 and the comparison of two of them
- `Frame.cs`: one captured picture: its areas, brightness and colours
- `PictureStore.cs`: reference pictures of all languages, how well they fit a frame, recognised game language
- `RuleRunner.cs`: follows the rule of the current split step by step (time limits, repeats, second way ...)
- `BlackLevel.cs`: how dark a black screen gets on this capture
- `DeathGuard.cs`: Game Over protection
- `StartButton.cs`: sees when the highlighted Start button is pressed (all languages, shifted captures)
- `ButtonSearch.cs`: the wider search for a button that is shifted, smaller or larger
- `Detection.cs`: puts these together: gets a picture, the time and the timer state, says when to start, restart or split
- `RegionFile.cs`, `Capture.cs`: `region.txt` and the picture from what it names
- `WindowCapture.cs`, `DeviceCapture.cs`: picture of a window, of a capture card or of the OBS Virtual Camera
- `Checker.cs`: the check thread: follows the timer, captures, checks, asks for timer actions
- `RunSummary.cs`, `SetupCheck.cs`, `Performance.cs`: run summary, setup check, times and lags for the log
- `Backup.cs`: copies pictures, rules and `region.txt` to `oot26_backup` next to the data folder at every start
- `Log.cs`, `FileLog.cs`: log interface and log file; the rule logic never writes files itself
- `Options.cs`, `SettingsPage.cs`: settings and their page in the layout settings
- `Component.cs`, `Factory.cs`: the LiveSplit part (category Control, name "OoT26 Autosplitter"), the only place that
  changes the timer

Two threads: the LiveSplit window (component, settings, timer) and the check thread (everything else). The window side runs on
a timer of its own, because LiveSplit calls `Update` from different threads. `src\capture-helper\OoT26Capture.cs` is built in, so
`oot26_capture.dll` is not needed.

Rules, pictures and detection are ported from the script and do not use LiveSplit or Windows Forms. Differences to the script:

- The line "Loaded ..." counts all pictures, also those of the language folders.
- A reset and start between two checks always begins a new run (the script misses it in the first split).
- With another OoT26 autosplitter in the layout (this component or `oot26*.asl`) it does nothing and says so in the log.
- The backup also has the German pictures (`de`); the script leaves them out.
- Without the data folder it waits and creates nothing.

The log is `oot26_logs\component-log.txt` next to the data folder, the one before with a run `component-log_previous.txt`. The
data folder is `oot26_images` next to the DLL, or the one chosen in the settings of the component.

## What is still missing

- Test with a real run and a real capture card

## Build

Needs only Windows and a LiveSplit folder (the C# 5 compiler of Windows is used).

    powershell -ExecutionPolicy Bypass -File src\component\build.ps1 -LiveSplit <LiveSplit folder> [-Out <folder>]

Without `-LiveSplit` the environment variable `LIVESPLIT_DIR` is used. Without `-Out` the DLL
`LiveSplit.OoT26.dll` goes to `%TEMP%\oot26-component`.

To try it: close LiveSplit, copy the DLL into its `Components` folder, add "Control > OoT26 Autosplitter" to the layout, remove
the script (Scriptable Auto Splitter) from it and choose the data folder in the settings of the component.

## Test

    powershell -ExecutionPolicy Bypass -File tools\component-test\parity.ps1 -LiveSplit <LiveSplit folder> [-Work <folder>]

It builds the DLL, loads it in PowerShell and runs the cases of `tools\engine-test\categories.ps1` with the rule
files of `oot26_images` and the splits of `splits\`. The result must equal `tools\component-test\reference.txt`,
the output of the script. It also tests the parser, the order of the rule files and the component. Exit code 1
means a failure.

`tools\component-test\pictures.ps1` runs the script in the engine of LiveSplit and compares every picture and colour
value on frames of own recordings (needs ffmpeg and the local recordings).

`tools\component-test\steps.ps1 -All` gives the script and the component the same pictures at the same time and compares
their whole state after every picture: made-up courses of every rule file, made-up menus with the Start button and some own
recordings (2 to 3 minutes). `-Script <file>` takes the script from another place.
With `-Source <folder>` it tests a changed copy of the component, to check that the test finds a mistake.

`tools\component-test\timer.ps1` runs the whole component with a real LiveSplit timer. A second process shows made-up game
pictures in a window outside of the screen (about a minute). `capture.ps1` tests `region.txt`, window and screen capture (it
shows small windows for a few seconds), `summary.ps1` the run summary and the setup check, `backup.ps1` the backup. No test opens a capture card.

When the rule files, the split files or the rule logic of the script change, make `reference.txt` again with
`categories.ps1` (without its first line and without the time before the "Route ... not found" line).
