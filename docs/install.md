# Installation

The OoT26 Autosplitter is an add-on ("component") for LiveSplit. It watches the game picture and starts and splits your
timer. You set it up once, in six steps.

## What you need
- A Windows PC.
- [LiveSplit](https://livesplit.org).
- The game picture on this PC: a capture card, or the OBS Virtual Camera (see [With OBS](#with-obs)). Other ways are in
  [Setup](setup.md).

**Not for Mac or Linux:** LiveSplit and the autosplitter are Windows programs.

In the pictures, LiveSplit is in `C:\LiveSplit` and the autosplitter in `C:\OoT26-Autosplitter`. Your folders can be
different. The pictures are drawings, so your windows look a bit different.

## 1. Download and extract
1. Open the [latest release](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/releases/latest).
2. Under **Assets**, download the ZIP named `oot26-autosplitter-v….zip`. Do not take "Source code".
3. Extract it (right-click > **Extract All**) into a folder that stays, for example `C:\OoT26-Autosplitter`.
4. Keep all files together. Do not delete this folder later.

<p align="center"><img src="images/install-1-download.png" width="500" alt="Download the ZIP from Assets and extract it into a folder that stays"></p>

## 2. Copy one file into LiveSplit
1. Close LiveSplit.
2. Copy `LiveSplit.OoT26.dll` into the `Components` folder of LiveSplit.
3. Copy it, do not move it. The file in your folder stays there.

<p align="center"><img src="images/install-2-copy-dll.png" width="500" alt="LiveSplit.OoT26.dll is copied into the Components folder of LiveSplit"></p>

## 3. Add it to your layout
1. Start LiveSplit and right-click it > **Edit Layout**.
2. Click **+** > **Control** > **OoT26 Autosplitter**.
3. Double-click **OoT26 Autosplitter** in the list. Its settings page opens.

Is the script (**Scriptable Auto Splitter**) for this game in the layout too? Remove it. Two would split everything
twice.

<p align="center"><img src="images/install-3-add-component.png" width="500" alt="Edit Layout, plus, Control, OoT26 Autosplitter"></p>

## 4. Choose the folder
1. Click **Choose the folder...**.
2. Pick the folder `oot26_images` in your folder from step 1.
3. Wait a moment. The page shows the live game picture and **Ready** with a green gem.
4. Look at the small picture. It must show only your game.
5. Click **OK**, then right-click LiveSplit > **Save Layout**.

<p align="center"><img src="images/install-4-settings.png" width="500" alt="Settings page: Choose the folder, then Ready with the live game picture"></p>

## 5. Load your splits
1. Open a ready-made split file from the folder `splits` (right-click LiveSplit > **Open Splits**), or use your own.
2. Right-click > **Edit Splits** and check the **Run Category**. The autosplitter finds its rules with it. The names are
   in the [list of categories](../README.md#categories).
3. Right-click > **Save Splits As...** and save into a folder of your own. Then an update does not replace your times.

<p align="center"><img src="images/install-5-splits.png" width="500" alt="Open a split file, check the Run Category, save your own copy"></p>

## 6. Play
Start a new file in the game. At the question **Start / Cancel**, press **Start**. The timer starts by itself. After that
it splits at every split it knows. Splits without a rule you do by hand.

<p align="center"><img src="images/install-6-start.png" width="500" alt="Press Start in the game and the timer runs"></p>

## Did it work?
- The settings page says **Ready** and the gem is green.
- The small picture shows only your game, without borders or other windows.
- The page says how many splits it knows, for example "Knows 21 of 21 splits".
- You press **Start** in the game and the timer starts.
- You open the settings page again after restarting LiveSplit, and it is still **Ready**.

Something is wrong? The settings page says what is missing. **Open the log** on the page **More** shows more. See
[Troubleshooting](troubleshooting.md). If only the start does not work, try **Look harder for the Start button** on the
page **More**.

## With OBS
While OBS uses your capture card, most cards cannot be read by a second program. Use the OBS Virtual Camera then:

1. In OBS, click the gear next to **Start Virtual Camera**.
2. Set **Output Type** to **Source** and choose your game capture. So no layout, webcam or alert is in the picture.
3. Click **Start Virtual Camera**.

The autosplitter finds it by itself, as long as you did not write your own screen area or window into `region.txt`. More
in [Setup](setup.md#1-capture-card-read-directly-recommended).

## Script version
There is also a script, if you do not want to copy a DLL into LiveSplit. Use the component **or** the script, never both.

1. Do step 1.
2. Right-click LiveSplit > **Edit Layout** > **+** > **Control** > **Scriptable Auto Splitter**.
3. Open its settings and pick `oot26_autosplitter.asl` from your folder.
4. Keep **Start**, **Split** and **Reset** ticked. Save the layout.
5. Do steps 5 and 6.

Leave `oot26_capture.dll` next to the `.asl` file. It does not go into `Components`. To check the picture, see
[Script or component](setup.md#script-or-component).

## Updating
**Component, from 3.3.0 on:** when LiveSplit starts and there is a new version, a small window says so. Click
**Update now**. It installs the version and starts LiveSplit again. **Later** asks again at the next start. Nothing is
installed without your click, and never during a run.

<p align="center"><img src="images/install-7-update.png" width="500" alt="Update window with the buttons Update now and Later"></p>

**Older component, or the script:** close LiveSplit and extract the new ZIP over your old folder. Details are in
[Updating](setup.md#updating).
