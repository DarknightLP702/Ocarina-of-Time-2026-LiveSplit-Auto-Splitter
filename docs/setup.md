# Setup

Installing for the first time? [Installation, step by step with pictures](install.md).

`oot26_images/region.txt` says where the game picture comes from. Lines starting with `#` are notes. There are three
ways. Use the first one: the autosplitter reads the capture card itself (or the OBS Virtual Camera) while OBS or your
capture program shows the same picture. Areas of the screen and windows are only a fallback. The file is made
at the first start, with the first way and the second one as fallback:

```
device: auto
125,56,1669,933
```

After every change, check the picture: it must show only the game (no borders, no other windows). The settings page of the
component shows it live; **Save a test picture** on the page **More** saves it in full size as `oot26_logs/_current.png`. For
the script, tick **Save preview image** and open the same file. Turn it off again afterwards.

The component is the `LiveSplit.OoT26.dll` you added to LiveSplit, the script is the `.asl` (see
[Script or component](#script-or-component)). `region.txt` is the same for both.

![Preview check: only the game picture](images/preview-check.jpg)

## 1. Capture card, read directly (recommended)
`device: auto` finds the card by itself. Nothing has to be visible on the screen and nothing has to be measured. It
is built into the component. The script needs `oot26_capture.dll` from the ZIP next to the `.asl` (that file is not a
LiveSplit component, do not put it into `Components`).

- Only devices whose name shows that they are capture cards are opened (Elgato, AVerMedia Live Gamer, Razer Ripsaw, EVGA,
  Genki ShadowCast, Blackmagic, Magewell, NZXT Signal, "USB Video" HDMI sticks, ...), **never webcams**. Cards that OBS uses on
  this PC come first.
- To pick a card, or if yours is not found: `device: part of its name`, for example `device: Game Capture 4K60`.
  Several `device:` lines are tried in order. The log lists all video devices when nothing fits.
- **With OBS:** while OBS has the card open, most cards cannot be read by a second program (see below). Start the
  **Virtual Camera** in OBS: next to **Start Virtual Camera** click the gear, **Output Type: Source**, and choose your
  game capture, so that no layout, webcam or alert is in the picture. `device: auto` then reads the virtual camera
  when the card cannot be read. OBS can start it by itself with the launch parameter `--startvirtualcam`.
- The OBS Virtual Camera is picked by itself only while it is started in OBS, and only when `region.txt` has no area
  or `window:` line of your own (none, or still the example `125,56,1669,933`). With your own area or window, name
  it: `device: OBS Virtual Camera`. While it is not started, the area or window is used.
- For the virtual camera keep the OBS defaults in **Settings > Advanced > Video**: Color Space **Rec. 709**, Color
  Range **Limited**. Other values change brightness and colours of the picture the autosplitter gets.
- A Cam Link with your face camera counts as a capture card too: then name your game card with `device:`.
- Not every card can be read by two programs at once. If your capture program stays black after LiveSplit loaded the
  autosplitter, remove the `device:` line and use an area of the screen.

Tested with an Elgato Game Capture 4K60 Pro MK.2 (read directly) and in a tester's whole Glitchless Any% run through
the OBS Virtual Camera. The source of the DLL is in `src/capture-helper`.

## 2. An area of the screen
`x,y,width,height` of the game picture on your screen, in pixels:

| Setup | Line |
|---|---|
| Elgato 4K Capture Utility, maximized, 1920x1080 primary monitor | `125,56,1669,933` |
| Lichii, maximized, 1920x1080 | `114,56,1691,951` |
| Game in fullscreen, 1920x1080 | `0,0,1920,1080` |
| OBS fullscreen projector on a second 1920x1080 monitor right of the primary | `1920,0,1920,1080` |

The game window must stay in front: other windows in that area are captured too. Windows scaling other than 100 % or
another window position change the numbers, so always check the preview.

**OBS:** right-click the game capture source > **Fullscreen Projector** on a monitor you can keep free, and use the
area of that monitor.

## 3. A window (one monitor)
With one monitor, the autosplitter can read one window itself. LiveSplit or other windows may then cover it; it only must
not be minimized.

1. In OBS, right-click the game capture source > **Windowed Projector**. About 960x540 is a good size.
2. Replace the line with the numbers by a part of the window title:
   ```
   window: Projector
   ```
   In the German OBS: `window: Projektor`. In any language the name of the source works too, for example
   `window: Game Capture` (OBS calls the window "Projector - Source: Game Capture"). Case does not matter;
   LiveSplit's own windows never count.
3. Check the preview.

The game picture is the largest 16:9 area in the middle of the window, as an OBS projector shows it, so the window may
be moved or resized. For another program, add a second line with the game picture inside the window, counted from the
top left corner of the window content: `20,60,1280,720`.

Not tested on Windows with OBS yet. If the preview stays black, use an area of the screen and please report it.

## Game language
Only a few pictures contain game text: `start.png` (Start button), `GameOver.png`, `GraveyardBanner.png` (area name before
the Shadow Temple, also `GraveyardBannerBig.png` for the big frame of the first visit), `FireTempleBannerBig.png` (area name of the Fire Temple; English and German, not needed in other languages) and `TitleConfirm.png` (back to the title screen). Item pictures have no text and work in every language.

English is the main language, in `oot26_images/en`. German is the folder `de`. Every language folder in `oot26_images` is compared
together with it and the best picture counts, so the language is recognised automatically (the log says which one). Folder names:
`en`, `de`, `fr`, `es`, `it`, `nl`, `pt`, `ru`, `ja`, `zh`, `ko`, `pl`, `th`; a second version of a language can get a dash or
underscore, e.g. `es-419` or `pt-br`. A picture missing in the English folder is not an error: the next language that has
it takes its place. Before 2.9.0 the German pictures lay next to the item pictures; that old place still works.

Included: English (`en`), German (`de`), French, Spanish (Latin America `es-419`), Italian, Japanese and Portuguese (`fr`, `es-419`, `it`, `ja`, `pt`). For another language, put your own pictures of the same moments with the same file names into
its folder.

## Own reference pictures
If a picture does not match your capture, replace the PNG with your own picture of the same moment (`_current.png`
is a good source) and keep the file name. The size does not matter.

For the Start button, `_start_area.png` is saved next to `_current.png` while the preview is on. With the save prompt
open and Start highlighted, it shows your button: copy it over `start.png` if your button looks different.

## My splits
<img src="images/my-splits.png" alt="Tab My splits with a held picture and a frame around the part that counts" align="right" width="330">

Component only. On the settings page, tab **My splits**, you make a split for any moment, without a rule file and without another program. It works for splits
the autosplitter does not know, and in place of a rule that does not fit your setup.

1. Load your splits in LiveSplit and choose one at **Split**. "(by hand)" means that there is no rule yet, "(mine)" that you made one.
2. Play to the moment and press **Hold**. The arrows go back up to 12 seconds, so you can open the settings after it.
3. Drag a frame around what has to be seen, for example only the item. Without a frame the whole picture counts.
4. **Save.** It counts at once, or after the run when the timer is running.
5. Play the scene again: the bar shows how well it fits right now, the best of the last 10 seconds, and the line it has to reach. It works for the splits that come with the autosplitter too.

- **Needs %**: how alike the picture must be. Too high and the split does not come, too low and it may come somewhere else. The bar should be well above the line at the right moment and well below it everywhere else.
- **Time of the loading screen before it**: for entrances. Your picture is the first view inside, the split gets the time when the screen went black.
- The name counts: the split must have the same name in LiveSplit, letters and numbers alone are compared.
- You are asked first when your picture looks like another one of the autosplitter or replaces a rule. Black, white and one colour are refused: that comes all the time.
- **Delete** brings the rule of the autosplitter back. Everything is in `oot26_own` (`my-splits.txt` and `my_*.png`), an update does not touch it.
- Take a moment that stands still for a moment: one picture a second is kept.

<br clear="right">

## Own folder
Component only, since 3.2; the script does not read it. Make a folder `oot26_own` next to `oot26_images`. It is never in the ZIP, so an update does not
replace it.

| In `oot26_own` | Effect |
|---|---|
| `Name.png`, `en/Name.png`, `de/Name.png`, ... | used instead of the picture with the same name **in the same folder** of `oot26_images`; a new name is added |
| `categories/any.txt` | replaces the whole file with the same name (a copy with your changes); a new name is one more category |
| `splits.txt` | replaces `splits.txt` |
| `my-splits.txt`, `my_*.png` | the splits you made on the settings page, see [My splits](#my-splits) |

Pictures with text belong in their language folder, for example `oot26_own/en/start.png`. A file you replace stays yours: changes of later
releases to it do not reach you. The log line `Own folder` lists what is used. LiveSplit reads the folder when it loads the autosplitter.

## Updating
**Before the first update:** do you play with a split file straight from the `splits/` folder? LiveSplit saves your times into that file, and the
new ZIP replaces it. Right-click LiveSplit > **Save Splits As...** and keep your splits in a folder of your own. You only do this once.

### Component (`LiveSplit.OoT26.dll`), from 3.3.0 on
When LiveSplit starts, and after a reset at most every 30 minutes, the component looks on GitHub for a newer version. If there is one, a small window says so: click **Update now**. It downloads the
release, checks it, installs it and starts LiveSplit again. LiveSplit asks about unsaved splits as always. After that a window says that the update worked.
**Later** holds until the next start of LiveSplit or the next version; until then the button is on the settings page.

- Never during a run: only while the timer stands at zero, and nothing is installed without your click. LiveSplit never waits for the answer.
- The download comes only from the release page of this project and must have the SHA-256 checksum GitHub gives. If anything goes wrong, all files stay as they were.
- `region.txt`, your split files, `oot26_own` and the logs are not touched. Every replaced file is kept in `oot26_backup/replaced-by-<version>`.
- Nothing about you or your PC is sent. The autosplitter needs no internet: without it, it asks again after 1 and 10 minutes and says so in the log, nothing else.
- Settings page > **More**: the switches **Look for updates** and **Test versions too**.
- The gem next to the version number on the settings page: green = newest version, gold = newest test version, orange = there is a newer one, clear = no answer or switched off.

**Test versions** (3.4.0-rc.1 and the like) are for people who want to help testing. Whoever uses one is also told about the next one, and can go back with **Back to ...** on the page
**More**: it installs the latest full version. As soon as the full version is out, the test version has ended: then the update is required and the window has no **Later**. A run is never
interrupted, and without internet the test version simply keeps working.

### Component, by hand (up to 3.2.0, or without internet)
1. Close LiveSplit.
2. Extract the new ZIP **over the old folder** (the one with `oot26_images` in it) and let Windows replace the files. You do not have to copy the
   DLL into `Components` again.
3. Start LiveSplit and do not start the timer. The component finds the newer DLL and installs it. From 3.3.0 on it offers **Restart LiveSplit now** at once: done.
4. Up to 3.2.0: wait about ten seconds until the settings page says **A new version is installed**, then close LiveSplit and start it once more.
   The settings page shows the version number at the top left.

You do not know where the old folder is? Settings page > **More** > **Open this folder** opens its `oot26_images`.

### Script (`oot26_autosplitter.asl`)
1. Close LiveSplit.
2. Extract the new ZIP **over the old folder** and let Windows replace the files.
3. Start LiveSplit. The first line of `oot26_logs/log.txt` shows the new version number.

### From the script to the component
1. Close LiveSplit and extract the new ZIP over the old folder.
2. Copy `LiveSplit.OoT26.dll` from it into the `Components` folder of LiveSplit. Only this once, later updates install themselves.
3. Start LiveSplit, right-click it > **Edit Layout**. Remove **Scriptable Auto Splitter**, then **+** > Control > **OoT26 Autosplitter**.
4. Double-click it, click **Choose the folder...** and pick the same `oot26_images` folder as before. Your `region.txt`, pictures and rules are used
   as they are. Set the switches once and save the layout.

### What happens to your own files
| Your file | When you extract a new ZIP |
|---|---|
| `region.txt` (capture card, area or window) | stays. Since 3.1.0 it is no longer in the ZIP; a new folder gets one at the first start |
| Settings and layout | stay, LiveSplit saves them itself |
| Your splits and times | stay if they are in a folder of your own. Files in `splits/` with the same name are **replaced** |
| Rule files and pictures you changed in `oot26_images` | are **replaced**. The old ones are in `oot26_backup/v<old version>`, copy yours back. Pictures and rule files with a name of your own stay |
| [`oot26_own`](#own-folder) (component) | stays, and is in the backup too |
| Logs and backups | stay |

The backup is made every time LiveSplit loads the autosplitter. `region.txt` is in it too, and since 3.1.0 the files in `splits/` with the times you saved
(also while LiveSplit is open and when it is closed): `oot26_backup/v<version>/splits`. The first update from 3.0.1 or older has no such copy yet.

### Back to an older version, or removing it
- **Older version:** close LiveSplit, extract the old ZIP over the folder and copy its `LiveSplit.OoT26.dll` into `Components` by hand (the component
  never goes back by itself).
- **Remove the component:** right-click LiveSplit > **Edit Layout**, select **OoT26 Autosplitter** and click **-**. Save the layout, close LiveSplit and delete
  `LiveSplit.OoT26.dll` from `Components`. Your splits and times stay. The folder of the ZIP can be deleted too, if your splits are not in it.

### The new version does not show up
- **Extracted into a new folder:** the component still looks at the old one. Click **Choose the folder...** and pick the new `oot26_images`, wait ten seconds and
  start LiveSplit again. Copy your `region.txt` over from the old folder.
- **The settings page does not say anything about a new version:** the timer must stand at zero. `LiveSplit.OoT26.dll` must lie next to `oot26_images`, not inside it.
- **The log says `The new DLL could not be installed`:** LiveSplit may not write into its own folder. Close it and copy `LiveSplit.OoT26.dll` into
  `Components` by hand.

## Settings
Most people never have to change anything here. The first column is the name in the component, the second one in the
[script](#script-or-component).

| Component | Script | Default | What it does |
|---|---|---|---|
| Start the timer | Start | on | Starts the timer when you press Start in the game. |
| Split | Split | on | Splits at every split that has a rule. |
| Start over | Reset | on | Pressing Start again during a run resets the timer and starts it again. |
| Reset after a finished run | Reset the timer 10 seconds after a finished run | off | Keeps new best times without asking. |
| Look harder for the Start button | Look for the Start button in a wider area | off | If the timer does not start: for captures that crop, shift or shrink the picture. |
| Write more into the log | Debug mode | off | Logs the start button, Game Over and brightness values every second. For problem reports. |
| Share my log (button on the first page) | - | - | Makes one ZIP with the log and your settings files and copies it, see [Sharing your log](troubleshooting.md#sharing-your-log). Perfect runs are welcome too. Nothing is sent by itself. |
| Ask me after a finished run (in the window of **Share my log**) | - | on | Asks once after a finished run of 10 minutes or more. Never during a run. |
| Save a test picture | Save preview image | off | Saves `_current.png` (what the autosplitter sees). Only for the setup. |
| All of LiveSplit in this look | - | on | Wood for the windows and menus of LiveSplit. |
| Timer in this look too | - | off | Wood behind the splits. A layout with an own background picture, video or strong colour (green screen) keeps it. |
| Folder with the pictures and rules | - | next to the DLL | Your `oot26_images` folder. |
| - | Check the pictures in an own thread | on | Leave it on: 20 checks a second instead of 10, and splits get the exact time. The component always does that. |

## The look
The component dresses LiveSplit in wood and brass. There are two switches for it on the page **More** of the settings:

- **All of LiveSplit in this look** (on): the windows and menus.
- **Timer in this look too** (off): wood behind the splits. Leave it off if your stream makes the background of the timer
  transparent.

The colours and backgrounds in your layout are not changed. Switch both off and LiveSplit looks like before.

![Menu in the new look, the timer as it is, the timer with wood](images/look.png)

## Script or component
The component above is the main version. The older **script** (`oot26_autosplitter.asl`) is still there. Both use the
same pictures and rules, and with a capture card both look at every picture (60 a second). The component is a little more exact and keeps the pictures
when the PC is busy ([numbers](../README.md#technical-details)). **Use only one of them**, two would split everything twice.

Take the script if you do not want to copy a DLL into the LiveSplit folder, or if you want the version that has already
been played in whole runs of more categories. The component is new in 3.0.0; one whole run was played with it so far (Glitchless Any%, 3.2.0-rc.1).

| | Component (`LiveSplit.OoT26.dll`) | Script (`oot26_autosplitter.asl`) |
|---|---|---|
| Added in LiveSplit as | Control > **OoT26 Autosplitter** | Control > **Scriptable Auto Splitter** |
| First setup | copy the DLL into `Components`, choose the `oot26_images` folder | pick the `.asl` file |
| Update ([how](#updating)) | one click (from 3.3.0 on) | extract the new ZIP |
| Settings | own page with the live game picture and what it is doing | list of check boxes |
| Checking the picture | live on the settings page | through a saved preview file |
| Pictures looked at | capture card: every one (60 a second); window or screen: up to 20 a second | the same, but 20 a second with a card too when the PC is too slow |
| Reads the capture card | built in | with `oot26_capture.dll` next to it (in the ZIP) |
| New look for LiveSplit | yes | no |
| Log | `oot26_logs/component-log.txt` | `oot26_logs/log.txt` |
| Whole runs played with it | yes (Glitchless Any%) | yes, see [Categories](../README.md#categories) |

**Setting up the script:** right-click LiveSplit > **Edit Layout** > **+** > Control > **Scriptable Auto Splitter**. Open
its settings, pick `oot26_autosplitter.asl` and keep **Start**, **Split** and **Reset** ticked. To check the picture,
tick **Save preview image**, open `oot26_logs/_current.png` and untick it again. It must show only the game.

You can change at any time: remove one from the layout and add the other. `region.txt`, your pictures and your rules stay
the same; only the settings are set again.

## Files in the folder
| File | What it is |
|---|---|
| `LiveSplit.OoT26.dll` | **the autosplitter**, for the `Components` folder of LiveSplit. Leave it here too, updates come from here |
| `oot26_autosplitter.asl` | the script, if you use it instead of the component |
| `oot26_capture.dll` | reads the capture card for the script |
| `oot26_logs/component-log.txt` | **the log**: which split got which rule, what was detected and why a split fired (`component-log_previous.txt` = the run before). The script writes `log.txt` |
| `oot26_logs/_current.png` | what the autosplitter sees, only while **Save a test picture** is on |
| `oot26_images/region.txt` | your capture card, screen area or window. Not in the ZIP, made at the first start |
| `oot26_images/categories/` | the split rules of each category |
| `oot26_images/en`, `de`, ... | pictures with text, one folder per language |
| `oot26_own/` | your own pictures and rules, if you make it (component) |
| `oot26_backup/` | copies of your pictures, settings and split files, one folder per version you loaded |
| `splits/` | ready-made LiveSplit split files. Save the one you play with in a folder of your own, updates replace them |
| `docs/` | help pages |

`oot26_logs` is new in 2.9.0. Before, the log and `_current.png` were in `oot26_images`; an old log there is moved
to `oot26_logs` by itself the first time 2.9.0 is loaded.
