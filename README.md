# Ocarina of Time 2026 LiveSplit Auto Splitter v2.0.1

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
- Death protection: the black screen after a Game Over does not count as a loading zone.
- Splits without a rule stay manual. Rules are defined in `oot26_images/splits.txt`.

## Supported setups
Mainly tested with the **Elgato 4K Capture Utility** (Nintendo Switch 2) on a 1920x1080 primary monitor; OBS
projector only briefly (see below).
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

## Requirements
Windows and LiveSplit with the "Scriptable Auto Splitter" component in your layout.

## Installation
1. Download the ZIP of the latest release (see [Releases](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/releases)) and extract it into its own folder.
   Keep the script and the `oot26_images` folder next to each other.
2. In LiveSplit: Edit Layout > Scriptable Auto Splitter > select `oot26_autosplitter.asl` > OK.
3. `oot26_images/region.txt` sets the screen area of the game picture (`x,y,width,height`). It is
   preset for the maximized Elgato 4K Capture Utility on a 1920x1080 primary monitor
   (`125,56,1669,933`). For any other setup, change that line.
4. To check the area, enable **Save preview image** in the script settings and open
   `oot26_images/_current.png`: only the game should be visible. Then disable it again.

Your screen size, window position or scaling may differ from this example, so always check the preview.

## How the split rules work
`oot26_images/splits.txt` has one rule per line: `words from the split name = steps`.
A step is an image from the same folder (name without `.png`), `black` for a black screen, `fullblack` for a completely
black one (the end of the fade, used by the Shadow Temple since 1.4.0) or `white` for a white screen.
The word `death` is the Game Over screen. Steps must happen in order, then the split fires. Example (Chickens,
since 2.0.1): the bottle image, then the next loading zone splits. Deaths pause all rules without a `death` step until
the loading screen after them is over.

```
chicken = PotionBottle, black>1.5
```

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
A step needs two matching checks in a row; with `*1` (`image:0.85*1`) one is enough. The Kokiri Sword uses this since
1.4.0.
The split names in LiveSplit only need to contain one of the words. Case and umlauts do not matter and small typos
are tolerated. Every rule is used once, for the first split that fits, so a second split with a similar name
(for example another "Escape" later in the run) is not taken by mistake. If your names do not fit at all, use `@3`
as word: the rule then belongs to the third split in your list, whatever it is called.
The log lists which split got which rule every time the splits are loaded.

## Roadmap and version history
See [VERSION_HISTORY.md](VERSION_HISTORY.md) for all changes and the planned versions.
Known problem in 2.0.1: the forest escape split can be missed; split it by hand then.
Next: tests with real runs, an own Any% profile, a better forest escape and tuning (2.0.x), direct capture from capture cards (2.1.0 and 2.2.0), category profiles (from 2.3.0), a LiveSplit component (3.0.0). Full plan up to 5.0.0 in `VERSION_HISTORY.md`.

## Privacy
- Only the area in `region.txt` is read. Check it before your first run.
- The screen is read every 100 ms while the script is loaded (start button and the current split).
- `_current.png` is only saved while the preview is enabled. It is deleted when you disable the preview or reload the script.
- Keep the game window in front, otherwise other windows in that area are captured.
- `log.txt` contains no local file paths and starts fresh on every load.
- The script sends nothing over the network.
- Before sharing files from `oot26_images`, check that images show only the game.

## Your own reference images
If an included image does not match your setup, replace the PNG with your own image of the same
moment, taken from your capture area (`_current.png` is a good source). Keep the file name.

## Updating
Extracting a new release overwrites the files in `oot26_images` (images, `splits.txt`, `region.txt`).
Back up your own files first.

## Backup
On every load the script copies your images (also those in `en`), `splits.txt` and `region.txt` to `oot26_backup/<version>` next to the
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
If you split manually although a rule exists, the log shows the lowest and highest value the current step reached.
After a reload, the last log with detection data is kept as `log_previous.txt`.

## Credits
Many reference images come from [AutoSplit-rs](https://github.com/TorjeAmundsen/AutoSplit-rs) by **Torje Amundsen**
and are used with permission. Thank you!

In `oot26_images`: `BombBag`, `DinsFire`, `FairyBow`, `ForestEscapeDummy1` to `ForestEscapeDummy4`, `Ganon`,
`GoldenGauntlets`, `Hookshot`, `HoverBoots`, `MegatonHammer`, `MirrorShieldAlmostNight`, `MirrorShieldDay`,
`MirrorShieldDusk`, `MirrorShieldNight`, `PotionBottle`, `SariasSong`, `TrialsDummy` and `ZeldasLetter` (`.png`).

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
