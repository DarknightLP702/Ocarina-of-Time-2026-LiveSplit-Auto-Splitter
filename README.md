# Ocarina of Time 2026 LiveSplit Auto Splitter v2.8.2

Image-based LiveSplit autosplitter for The Legend of Zelda: Ocarina of Time (2026 remake). It looks at the game
picture from your capture card and starts and splits the timer for you. Splits without a rule stay manual.

## What it does
- **Starts the timer** when you press A on the highlighted Start button of the save prompt. Pressing it again during
  a run restarts the timer from 0.
- **Splits by itself** at item pictures (Kokiri Sword, Bomb Bag, Hookshot, ...), loading zones, the white screen of
  the blue warp after a boss and the end of Ganon.
- **Finds the right rules** from the Run Category or the names of your splits. You do not have to rename anything.
- **Ignores deaths**: the black screen after a Game Over does not count as a loading zone.
- **Reads your capture card directly**, an area of the screen or a window (for example an OBS projector).
- German and English game text are recognised automatically.

![A reference picture is compared with the live picture](docs/images/how-it-works.jpg)

## Categories
Set the **Run Category** in LiveSplit (Edit Splits) to the name in the first column. Ready-made split files are in
`splits/`.

| Run Category | Split file | Automatic splits | Played with it |
|---|---|---|---|
| `Any%` | `any.lss` | 21 of 21 | yes |
| `Glitchless Any%` | `glitchless-any.lss` | 23 of 38 | not yet |
| `Child Dungeons` | `child-dungeons.lss` | 8 of 9 | yes (one run, all automatic splits fired) |
| `Child Dungeons` (BOoB route) | `child-dungeons-boob.lss` | 9 of 12 | not yet |
| `All Dungeons` | `all-dungeons.lss` | 23 of 24 | not yet |
| `100%` | `100.lss` | 25 of 34 | not yet |

Splits without a rule (for example Iron Boots, Longshot, the Ocarina of Time at the end of Child Dungeons) are split
by hand. Your own split lists work too: see [Split names](docs/rules.md#split-names).

## Quick start
1. Download the ZIP of the [latest release](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/releases/latest)
   and extract it into its own folder. Keep `oot26_autosplitter.asl`, `oot26_capture.dll` and the `oot26_images`
   folder next to each other.
2. In LiveSplit: right-click > **Edit Layout** > **+** > Control > **Scriptable Auto Splitter**. Open its settings,
   pick `oot26_autosplitter.asl` and keep **Start**, **Split** and **Reset** ticked.
3. Load a split file from `splits/` (or your own) and check the **Run Category**.
4. Tick **Save preview image** in the script settings and open `oot26_images/_current.png`. It must show only the
   game, without borders or other windows. Then untick it again.

   ![Preview check: only the game picture](docs/images/preview-check.jpg)

5. Play. `oot26_images/log.txt` shows which split got which rule and what was detected.

A capture card is found by itself (`device: auto` in `oot26_images/region.txt`). If yours is not found or you use
another setup (OBS projector, one monitor, emulator), see [Setup](docs/setup.md).

## Script settings
| Setting | Default | What it does |
|---|---|---|
| Save preview image | off | Saves `_current.png` (what the script sees). Only for the setup. |
| Debug mode | off | Logs the start button, Game Over and brightness values every second. |
| English game text only | off | Off: German and English are recognised automatically. |
| Reset the timer 10 seconds after a finished run | off | Keeps new best times without asking. |
| Check the pictures in an own thread | on | Recommended: no missed splits while LiveSplit is busy. |
| Start button: also look for it a bit shifted ... | off | For captures that crop or shrink the picture. |

## More help
- [Setup](docs/setup.md): capture card, screen area, OBS, one monitor, English text, own pictures, updating.
- [Split rules and names](docs/rules.md): how a rule file is chosen, the rule format, split names.
- [Troubleshooting](docs/troubleshooting.md): the timer does not start, a split is missed, reading the log.
- [Version history](VERSION_HISTORY.md) and plans.
- Found a problem? Open an [issue](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/issues)
  with `log.txt` and `_current.png`.

## Privacy
- Only what `region.txt` names is read: a capture card (never a webcam), an area of the screen or one window.
- Nothing is sent over the network. `log.txt` contains no file paths.
- `_current.png` is only saved while the preview is on and is deleted when you turn it off.
- Look at files from `oot26_images` before you share them.

## Credits
Many reference pictures come from [AutoSplit-rs](https://github.com/TorjeAmundsen/AutoSplit-rs) by **Torje Amundsen**
and are used with permission. Thank you!

From AutoSplit-rs: `BombBag`, `DinsFire`, `FairyBow`, `ForestEscapeDummy1` to `ForestEscapeDummy4`, `Ganon`,
`GoldenGauntlets`, `GoronBracelet`, `Hookshot`, `HoverBoots`, `MegatonHammer`, `MirrorShieldAlmostNight`,
`MirrorShieldDay`, `MirrorShieldDusk`, `MirrorShieldNight`, `PotionBottle`, `SariasSong`, `Slingshot`, `TrialsDummy`
and `ZeldasLetter` (`.png`). `GanonDoor.png` is made from an AutoSplit-rs screenshot and mask. The pictures ending in
`Own`, `Boomerang` and `SilverScale` come from the project owner's own runs.

The pictures show content of the game, which belongs to Nintendo.

## License
Copyright (c) 2026 Marc. The code and text are licensed under the
[GNU General Public License v3.0](LICENSE) (GPL-3.0-only): you may use, change and share it; shared versions must stay
under the GPL with their source code. No warranty. Versions up to 1.4.2 were released under the MIT license.

The pictures in `oot26_images` are not covered by this license (see Credits).
