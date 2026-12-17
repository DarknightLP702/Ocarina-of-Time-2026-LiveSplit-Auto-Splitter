# Ocarina of Time 2026 LiveSplit Auto Splitter v2.7.0

Image-based LiveSplit autosplitter for The Legend of Zelda: Ocarina of Time (2026 remake).

## Features
- Automatic timer start when you press A on the highlighted Start button of the save prompt.
- Press A on the Start button during a run: the timer resets and starts again from 0.
- Optional automatic reset 10 seconds after a finished run (works since 1.4.1): switch on the script setting
  **Reset the timer 10 seconds after a finished run** (off by default). The automatic reset keeps new best times
  without asking: if a split in the run was wrong, reset by hand within the 10 seconds and do not take over the times.
- Since 2.0.0 the pictures are checked in an own thread, so a busy LiveSplit window does not delay the checks or the
  splits. The script setting **Check the pictures in an own thread** is on by default; switched off, the script
  checks in the LiveSplit window like 1.4.3 and older.
- Automatic splits for the Any% route, chosen by the split name in LiveSplit:
  Kokiri Sword, Escape, Wächter (Zelda's Letter), Chickens, Saria's Song, Bomb Bag, Din's Fire, Shadow Temple,
  Hover Boots, Bongo Bongo, Hookshot, Fire Temple, Megaton Hammer, Fairy Bow, Mirror Shield, Twinrova,
  Golden Gauntlets, Trials, Ganon, Collapse and the end. The Tower split stays manual for now.
- New (experimental, 2.3.0): Glitchless Any% with `categories/glitchless-any.txt` and `splits/glitchless-any.lss` (25
  splits, 22 with a rule since 2.6.0, the others are split by hand). The route follows the N64 Glitchless Any% route; no
  Glitchless run of the remake has been tried with it yet.
- New (experimental, 2.4.0): Child Dungeons with `categories/child-dungeons.txt` and `splits/child-dungeons.lss` (9
  splits since 2.6.0, following the Child Dungeons (1.0) route of the ZSR wiki). 7 of them split by themselves: the
  Kokiri Sword, Zelda's Letter, Saria's Song, the Bomb Bag and, since 2.6.0, Gohma, King Dodongo and Barinade (the
  white screen when you step into the blue warp after the boss). Since 2.7.0 the Boomerang and the Silver Scale split by
  themselves too, and the Slingshot, Kokiri Sword, Zelda's Letter, Saria's Song and Bomb Bag have a second picture. The
  Ocarina of Time (end of the run) is split by hand. Extra splits for the Slingshot and the Goron Bracelet get a rule too.
  Keep the Run Category "Child Dungeons". One Child Dungeons run was played (2.7.0 build): all 8 automatic splits fired.
  New in 2.7.0: `splits/child-dungeons-boob.lss` with the split names of the world record with BOoB (9 of 12 automatic,
  not tried in a run; the Cucco strat splits ("CMS", "CSM", "Storage" in a name) are untested in this category).
- New (experimental, 2.6.0): All Dungeons with `categories/all-dungeons.txt` and `splits/all-dungeons.lss` (24
  splits, 22 with a rule, the others are split by hand). The route follows the All Dungeons (1.0) route of the ZSR wiki.
  Every boss splits at the white screen of the blue warp after it; dungeon names like "Fire Temple" mean the end of
  the dungeon here. No All Dungeons run has been tried.
- New (experimental, 2.7.0): 100% with `categories/100.txt` and `splits/100.lss` (34 splits, 24 with a rule, the others
  are split by hand). The route follows the 100% (1.0, child Din's) route of the ZSR wiki. Set the Run Category to
  "100%". No 100% run has been tried.
- New (2.6.0): medallion splits ("Shadow Medallion", "Spirit Medallion", "Forest Medallion"; Fire and Water in
  Glitchless and All Dungeons) split at the white screen after the boss, and "Enter Ganondorf" splits at the black
  screen after the view of the boss door. Not tried in a run yet.
- New (2.5.0): better split name recognition. Rules are matched in route order, so "Escape", "Ganon" and similar
  names get the right rule; Iron Boots, Silver Gauntlets, Master Sword and the like no longer take the rule of a
  similar item. Extra splits and other routes stay manual. See "Split names" below.
- Death protection: the black screen after a Game Over does not count as a loading zone.
- Splits without a rule stay manual. Rules are defined per category in `oot26_images/categories` (`any.txt` = Any%),
  with `oot26_images/splits.txt` for everything else (since 2.0.3). A ready-made split file is `splits/any.lss`.
- One monitor: the script can read a window (for example an OBS windowed projector) instead of an area of the screen,
  so LiveSplit and other windows may cover the game picture (new, see "One monitor" below).

## Supported setups
Mainly tested with the **Elgato 4K Capture Utility** (Nintendo Switch 2) on a 1920x1080 primary monitor; OBS
projector only briefly (see below). Reading a window instead of the screen is new and not tested on Windows yet.
German and English game text (English is new and little tested, see below). Other capture software, emulators and languages are untested.

## English game text (experimental, new in 1.4.0)
German and English are recognised automatically: a picture in `oot26_images/en` is compared together with the German
one of the same name, and the better one counts. The log names the language once a picture clearly matches one of them.
Included are the "Graveyard" area name (`FriedhofBanner.png`) and the title screen dialog (`TitleConfirm.png`); the
other pictures work for both languages as far as tried. In play, the automatic start, the Kokiri Sword and the forest
escape worked with English text; the Shadow Temple split with the English area name too. The
script setting **English game text only** uses the English pictures instead of the German ones; leave it off normally.

## Using OBS (new in 1.3.0)
The script reads the screen, so OBS works through a projector window; the OBS Virtual Camera is not read directly.

1. In OBS, right-click the game capture source and open a **fullscreen projector** on a monitor you can keep free
   (or a windowed projector that you do not move).
2. Set `region.txt` to the area of the 16:9 game picture. Fullscreen projector on a second 1920x1080 monitor to the
   right of the primary one: `1920,0,1920,1080`.
3. Check it with **Save preview image**: only the game, without black bars or window borders.

The Start button and Game Over areas scale with the size of the region.
So far only the preview and the Kokiri Sword split were tested this way (capture card source, 1920x1080).

## Capture card without any window (since 2.1.0, experimental)
The script can read a capture card itself. Nothing has to be visible on the screen and nothing has to be measured.
Needs `oot26_capture.dll` next to the .asl (in the release ZIP). It is not a LiveSplit component: nothing goes into the
`Components` folder, the script loads the file itself.

Since 2.2.0 the card is found by itself: `region.txt` in the ZIP contains

```
device: auto
125,56,1669,933
```

A `region.txt` without any device, area or window line does the same. Only devices whose name shows that they are
capture cards are opened (for example Game Capture, Cam Link, Live Gamer, Ripsaw, Magewell, the generic "USB Video"
HDMI sticks), never webcams. Cards that OBS uses on this PC come first (read from the OBS scene files), and a card that
delivers no picture is skipped. The log names the card that was opened and the others that were found.

- To pick a card, or if yours is not recognised: `device: part of its name`, for example `device: Game Capture 4K60`.
  Several `device:` lines are tried in order. The log lists all video devices when nothing fits.
- The OBS Virtual Camera is picked by itself only when `region.txt` has no area or `window:` line. Otherwise name it:
  `device: OBS Virtual Camera`.
- A Cam Link or similar card with a camera on it counts as a capture card. If you use one for your face camera, name
  your game card with `device:`.
- An area or `window:` line is the fallback when no device works; without one, the script waits for the device.
- Not every card can be read by two programs at once. The script usually opens the card when LiveSplit loads it: if
  your capture program then stays black or fails, remove the `device:` line and use the screen area.

Check the picture with **Save preview image**. Tested only with an Elgato Game Capture 4K60 Pro MK.2 (the automatic
choice too), where a second program could read the card at the same time. In live runs the start, the Kokiri Sword and
the forest escape worked this way; the later splits have not been tried with it yet. The source is in
`src/capture-helper`.

## One monitor: read a window instead of the screen (new)
With one monitor a fullscreen projector covers LiveSplit, and an area of the screen only works while nothing is on
top of the game picture. The script can read a window itself instead: LiveSplit, Discord or any other window may then
cover it. It only must not be minimized.

1. In OBS, right-click the game capture source and open a **windowed projector**. Any size works; about 960x540 is
   a good choice (a very large window takes longer to read; the `Performance` line in the log shows how long a check
   takes). You can put LiveSplit on top of it.
2. In `region.txt`, replace the line with the numbers by a part of the window title:

   ```
   window: Projector
   ```

   Use a part of the title the window shows (in the German OBS: `window: Projektor`). Upper and lower case do not
   matter. The first visible window whose title contains the text is used; LiveSplit's own windows never count.
3. Check it with **Save preview image**: `_current.png` shows only the game.

The game picture is the largest 16:9 area in the middle of the window, which is how an OBS projector shows it, so
nothing has to be measured and the window can be moved or resized. For the window of another program, add a second
line with the game picture inside the window (`x,y,width,height`, counted from the top left corner of the window's
content, without its title bar):

```
window: Name of the program
20,60,1280,720
```

(The numbers are an example: measure them in a screenshot of that window and check the preview.)

The log shows what was found, for example `Window "Projector" found: content 1280x720, game picture 0,0,1280,720`.
If the window is closed or minimized, the log says so, and the checks go on as soon as it is back.

This uses the Windows function PrintWindow with "render full content" (Windows 8.1 or newer). It is new: the code was
run with a stand-in for the Windows functions, **not yet on Windows with OBS**. If the preview stays black or shows
something else, go back to an area of the screen and please report it.

## Requirements
Windows and LiveSplit with the "Scriptable Auto Splitter" component in your layout.

## Installation
1. Download the ZIP of the latest release (see [Releases](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/releases)) and extract it into its own folder.
   Keep the script and the `oot26_images` folder next to each other.
2. In LiveSplit: Edit Layout > Scriptable Auto Splitter > select `oot26_autosplitter.asl` > OK.
3. `oot26_images/region.txt` says where the game picture comes from. A capture card is found by itself
   (`device: auto`, see above). When no card can be read, the screen area (`x,y,width,height`) is used. It is
   preset for the maximized Elgato 4K Capture Utility on a 1920x1080 primary monitor
   (`125,56,1669,933`). For any other setup, change that line. With one monitor, a window can be read instead
   (`window: part of its title`, see "One monitor" above).
4. To check the area, enable **Save preview image** in the script settings and open
   `oot26_images/_current.png`: only the game should be visible. Then disable it again.

Your screen size, window position or scaling may differ from this example, so always check the preview.

## How the split rules work
### Which rule file is used (since 2.0.3)
1. The **Run Category** of your splits (LiveSplit: Edit Splits) fits a file name in `oot26_images/categories`:
   `Any%` uses `any.txt`, `Glitchless Any%` uses `glitchless-any.txt`, `Child Dungeons` uses `child-dungeons.txt`,
   `All Dungeons` uses `all-dungeons.txt`, `100%` uses `100.txt`.
2. Else the category file that fits your split names, if at least two thirds of them (and five or more) get a rule.
   All Dungeons and 100% contain the rules of the smaller categories too, so by names alone they are only taken when
   they fit three splits more than every other category file (All Dungeons since 2.6.1). Set the Run Category for them.
3. Else `oot26_images/splits.txt`.

The log line `Rules:` names the file and why. **If you changed `splits.txt` for your Any% run, move your changes to
`categories/any.txt`**: `splits.txt` is not read when a category file is used.

### Rule format
A rule file has one rule per line: `words from the split name = steps`.
A step is an image from the same folder (name without `.png`), `black` for a black screen, `fullblack` for a completely
black one (the end of the fade, used by the Shadow Temple since 1.4.0), `white` for a white screen or `blue` for a blue
picture (since 2.0.3, the view into the shaft at the forest escape).
The word `death` is the Game Over screen. Steps must happen in order, then the split fires. Example (Chickens,
since 2.0.1): the bottle image, then the next loading zone splits. Deaths pause all rules without a `death` step until
the loading screen after them is over.

```
chicken = PotionBottle, black>1.5
```

Since 2.2.0, a black step directly after a `blue` step starts over when a bright picture that is not blue comes in
between: the forest escape only fades from blue to black.

Every step must disappear once before it counts, so loading zones are counted one by one:

```
firetemple = black>1.5, black>1.5, black>1.5, black>1.5, black>1.5
```

`black>1.5` (since 2.0.1) means the black screen must last at least 1.5 seconds without a break. Loading zones are
black for about 3 seconds, short fades in cutscenes (for example the Death Mountain Crater intro) are not counted.

Alternatives for one step are written `image1 / image2`, an own threshold as `image:0.85` (default `0.80`).
A time limit is written `black<20`: the step must happen within 20 seconds after the step before it, otherwise the
rule starts over. The Shadow Temple uses `fullblack<70` after the "Friedhof" / "Graveyard" area name (`FriedhofBanner.png`).
Pictures after `!` also start a rule over: `... , fullblack<70 ! TitleConfirm` keeps going back to the title screen
from counting as the loading zone.
A step needs two matching checks in a row; `*1` (`image:0.85*1`) needs one, `*3` three (since 2.0.3). The Kokiri Sword uses this since
1.4.0.
`steps ; image` (since 2.0.3) is a second way for the same split: the image after `;` splits on its own, whichever step
the rule is at. The forest escape uses `blue*3, black*1<4 ; ForestEscapeExit:0.85*3`.
The split names in LiveSplit only need to contain one of the words. Case and umlauts do not matter and small typos
are tolerated. If your names do not fit at all, use `@3` as word: the rule then belongs to the third split in your
list, whatever it is called.
The log lists which split got which rule every time the splits are loaded.

### Split names (since 2.5.0)
- **Order:** the rules of a file are in the order of the route, and every rule is used once. A name that fits two
  rules gets the one that fits its place in your list: "Escape" early in the run is the forest escape, "Escape" after
  Ganondorf is the tower collapse. Splits in another order than the file still get a rule that is left over, as long
  as their name fits no rule that is already used.
- **Extra splits** (Bolero, Longshot, Iron Boots, Spirit Medallion, ...) and splits of older or easier routes simply
  stay manual; they do not move the rules of the other splits.
- **Words with `-`** keep a rule away from names with that word: `boots | hover | -iron` fits "Hover Boots", not
  "Iron Boots". The shipped files use this for Iron Boots, Silver Gauntlets, Master Sword, Bombchus, Shadow Medallion,
  "Enter Ganon's Castle", "Enter Ganondorf" and Phantom Ganon.
- **Short words** (up to 4 letters) must start a word of the name: `bow` fits "Fairy Bow" and "FairyBow", not "Elbow";
  `end` does not fit "Tower Ascend".
- Text in brackets like "(Minuet)" and the section name of subsplits like "{Fire Temple}Hammer" are not read.
- "Ganon" as the last split is the end of the run, "Ganondorf" or "Ganon 1" the fight before the collapse.

The names were checked against about 1,200 split lists posted by runners (community personal-best sheet).

## Roadmap and version history
See [VERSION_HISTORY.md](VERSION_HISTORY.md) for all changes and the planned versions.
Since 2.0.3 the forest escape splits at the black screen after the blue view into the shaft. If a camera angle shows no
blue there, it splits at the view out of the cave, when the loading screen is over (about 3 seconds later).
Next: tests with real runs, a better forest escape and tuning (2.0.x), more category profiles, a LiveSplit component (3.0.0). Full plan up to 5.0.0 in `VERSION_HISTORY.md`.

## Privacy
- Only what `region.txt` names is read: a capture card, an area of the screen or a window. `device: auto` (also the
  case when no line is set) looks for a capture card by its name, never a webcam. Check the picture before your first run.
- The screen (or that window) is read every 100 ms while the script is loaded (start button and the current split).
- `_current.png` and `_start_area.png` are only saved while the preview is enabled. They are deleted when you disable
  the preview or reload the script.
- With an area of the screen, keep the game window in front, otherwise other windows in that area are captured. A
  window named in `region.txt` is read on its own, whatever covers it. To find it, the script reads the titles of
  the open windows; only the part you wrote in `region.txt` appears in the log.
- `log.txt` contains no local file paths and starts fresh on every load.
- The script sends nothing over the network.
- Before sharing files from `oot26_images`, check that images show only the game.

## Your own reference images
If an included image does not match your setup, replace the PNG with your own image of the same
moment, taken from your capture area (`_current.png` is a good source). Keep the file name.

For the Start button, `_start_area.png` is saved next to `_current.png` while the preview is enabled: the place where
the script looks for the button. With the save prompt open and Start highlighted, it shows your Start button; copy it
over `start.png` if the button looks different on your capture (colours, sharpness). Its size does not matter.

## Updating
Extracting a new release overwrites the files in `oot26_images` (images, `splits.txt`, `categories`, `region.txt`).
Back up your own files first.

## Backup
On every load the script copies your images (also those in `en`), `splits.txt`, `categories` and `region.txt` to `oot26_backup/<version>` next to the
script. If you extract a newer release into the same folder, copy your own files back from the older version folder.

## Troubleshooting
Enable **Debug mode** in the script settings to log the start button, Game Over and brightness values every second.
`oot26_images/log.txt` shows the version, the script settings (since 2.0.0), loaded rules and images, the similarity of
the current step and errors.
Split lines include the run time.
Lines starting with `Black level` show how dark black screens get on your capture (since 2.0.0). A warning appears if
they stay too bright for the `black` or `fullblack` steps; check the colour range of your capture then.
`Warning: no check for ... s` or `far fewer checks than normal` (since 2.0.0) means that LiveSplit was not able to
look at the screen often enough, usually because the PC was busy (for example while recording). Pictures that are only
visible for a few seconds can be missed then. If these warnings appear with the own thread switched off, switch it on.
The log line `Checks run in their own thread` shows that the thread is used.
A missing image is logged as `Missing image: name.png`.

### The timer does not start by itself
Enable **Debug mode**, open the save prompt with Start highlighted and look at the log. Every second it shows a line
like this:

```
Debug: start button 0.17 (needs 0.90), word 0.41 (needs 0.65), wider area: 0.97, word 0.95 at +8,-3 px, size 95x95 %
```

- **`wider area` with values of 0.90 and 0.65 or more:** the button is there, but at another place or in another size
  than `region.txt` says (here 8 pixels to the right, 3 higher and 5 % smaller; pixels of a 1669x933 picture). The
  capture then shows the game picture with borders, with cut edges or stretched. In replays of made-up frames a
  difference of 4 % in size was already enough to miss the button.
  Best: correct `region.txt` until `_current.png` shows exactly the game picture, because the Game Over and the
  Shadow Temple checks use measured places too. Or switch on the script setting **Start button: also look for it a
  bit shifted, smaller or larger** (off by default): the script then uses the place it found and writes
  `Start button found at another place than measured` to the log. The search covers 85 % to 115 % of the size and
  up to 5 % of the picture width and 8 % of its height around the measured place.
- **`wider area: nothing`:** the button looks different on your capture. Make your own `start.png` from
  `_start_area.png` (see "Your own reference images").
- A limited colour range of the capture (black at 16 instead of 0) alone is not the reason: in a replay of made-up
  frames the values stayed at 0.97.
If you split manually although a rule exists, the log shows the lowest and highest value the current step reached.
After a reload, the last log with detection data is kept as `log_previous.txt`.

## Credits
Many reference images come from [AutoSplit-rs](https://github.com/TorjeAmundsen/AutoSplit-rs) by **Torje Amundsen**
and are used with permission. Thank you!

In `oot26_images`: `BombBag`, `DinsFire`, `FairyBow`, `ForestEscapeDummy1` to `ForestEscapeDummy4`, `Ganon`,
`GoldenGauntlets`, `GoronBracelet`, `Hookshot`, `HoverBoots`, `MegatonHammer`, `MirrorShieldAlmostNight`, `MirrorShieldDay`,
`MirrorShieldDusk`, `MirrorShieldNight`, `PotionBottle`, `SariasSong`, `Slingshot`, `TrialsDummy` and `ZeldasLetter` (`.png`).
`GanonDoor.png` is made from an AutoSplit-rs screenshot and mask.

The pictures show content of the game, which belongs to Nintendo.

## License
Copyright (c) 2026 Marc.

The code and text of this project are licensed under the
[GNU General Public License v3.0](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/blob/main/LICENSE)
(GPL-3.0-only). You may use, change and share it; if you share it or a changed version, it has to stay under the GPL
with its source code and the copyright notices. It comes without any warranty. Versions up to and including 1.4.2
were released under the MIT license.

The pictures in `oot26_images` are not covered by this license: they show content of the game, which belongs to
Nintendo, and those listed under Credits are used with Torje Amundsen's permission.
