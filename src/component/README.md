# OoT26 Autosplitter component (3.0.0, in development)

A C# LiveSplit component that will later replace `oot26_autosplitter.asl`. Both will be shipped and share the
data folder `oot26_images`.

**Not usable for splitting yet.** It reads rules and pictures and logs which rule file it would use.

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
- `Log.cs`: log interface; the rule logic never writes files itself
- `Component.cs`, `Factory.cs`: the LiveSplit part (category Control, name "OoT26 Autosplitter")

`Detection` is not connected to the timer yet, because the component captures no picture.

Rules, pictures and detection are ported from the script and do not use LiveSplit or Windows Forms. Difference to the script:
the line "Loaded ..." counts all pictures, also those of the language folders.

The component never acts on the timer. Its log is `oot26_logs\component-log.txt` next to the data folder.
The data folder is `oot26_images` next to the DLL. Another folder can only be set in the layout file
(`DataFolder` in the component settings).

## What is still missing

- Screen, window and capture card reading
- Timer start, split and reset
- Run summary and setup check of the script
- Settings and user interface

## Build

Needs only Windows and a LiveSplit folder (the C# 5 compiler of Windows is used).

    powershell -ExecutionPolicy Bypass -File src\component\build.ps1 -LiveSplit <LiveSplit folder> [-Out <folder>]

Without `-LiveSplit` the environment variable `LIVESPLIT_DIR` is used. Without `-Out` the DLL
`LiveSplit.OoT26.dll` goes to `%TEMP%\oot26-component`.

To try it: close LiveSplit, copy the DLL into its `Components` folder, put `oot26_images` next to the DLL and add
"Control > OoT26 Autosplitter" to the layout.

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

When the rule files, the split files or the rule logic of the script change, make `reference.txt` again with
`categories.ps1` (without its first line and without the time before the "Route ... not found" line).
