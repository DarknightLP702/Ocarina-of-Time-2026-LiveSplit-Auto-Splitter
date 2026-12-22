# OoT26 Autosplitter component (3.0.0, in development)

A C# LiveSplit component that will later replace `oot26_autosplitter.asl`. Both will be shipped and share the
data folder `oot26_images`.

**Not usable for splitting yet.** It only reads the rule files and logs which one it would use.

## What exists

- `Rules.cs`: rule files (parser and model)
- `SplitNames.cs`: split names, rule words, typos, category words
- `RuleChooser.cs`: category and route, rule of every split
- `Log.cs`: log interface; the rule logic never writes files itself
- `Component.cs`, `Factory.cs`: the LiveSplit part (category Control, name "OoT26 Autosplitter")

The rule logic is ported from the script and does not use LiveSplit or Windows Forms. Differences to the script:

- The rule files are read when the run changes (names, Run Category, Route), not at startup.
- The line "Loaded ..." names no images, and there is no "Missing image" warning.

The component never acts on the timer. Its log is `oot26_logs\component-log.txt` next to the data folder.
The data folder is `oot26_images` next to the DLL. Another folder can only be set in the layout file
(`DataFolder` in the component settings).

## What is still missing

- Screen, window and capture card reading
- Loading and comparing the pictures, languages
- Timer start, split and reset, death protection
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

When the rule files, the split files or the rule logic of the script change, make `reference.txt` again with
`categories.ps1` (without its first line and without the time before the "Route ... not found" line).
