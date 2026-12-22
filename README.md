# Ocarina of Time 2026 LiveSplit Auto Splitter v2.10.0

LiveSplit autosplitter for The Legend of Zelda: Ocarina of Time (2026 remake). It reads the video signal of your
capture card by itself, at the same time as OBS or your capture program shows it, recognises moments of the game in it
and starts and splits the timer for you. Splits without a rule stay manual.

**How the game picture gets to the script (best first):**
1. **Capture card, read directly** (`device: auto`): nothing has to be visible on the screen.
2. **OBS Virtual Camera**: if OBS holds the card, OBS passes the picture on and the script reads it from there.
3. Fallback: an area of the screen or a window (for example an OBS projector), only if 1 and 2 do not work.

Details: [Setup](docs/setup.md).

## What it does
- **Starts the timer** when you press A on the highlighted Start button of the save prompt. Pressing it again during
  a run restarts the timer from 0.
- **Splits by itself** at item pictures (Kokiri Sword, Bomb Bag, Hookshot, ...), loading zones, the white screen of
  the blue warp after a boss and the end of Ganon.
- **Finds the right rules** from the Run Category or the names of your splits. You do not have to rename anything.
- **Ignores deaths**: the black screen after a Game Over does not count as a loading zone.
- **Reads your capture card directly** or the OBS Virtual Camera, while OBS keeps running as usual.
- **Recognises the game language** by itself (see [Game languages](#game-languages)).

![A reference picture is compared with the live picture](docs/images/how-it-works.jpg)

## Categories
Set the **Run Category** in LiveSplit (Edit Splits) to the name in the first column. Ready-made split files are in
`splits/`.

| Run Category | Split file | Automatic splits | Played with it |
|---|---|---|---|
| `Any%` | `any.lss` | 21 of 21 | yes |
| `Any%` or `Any% Forest Escape` (Forest Escape route) | `any-forest-escape.lss` | 15 of 15 in English and German, else 14 (Fire Temple by hand) | not yet |
| `Glitchless Any%` | `glitchless-any.lss` | 38 of 38 | yes (full runs by BerryCowGamez) |
| `Child Dungeons` | `child-dungeons.lss` | 8 of 9 | yes (one run, all automatic splits fired) |
| `Child Dungeons` (BOoB route) | `child-dungeons-boob.lss` | 9 of 12 | not yet |
| `All Dungeons` | `all-dungeons.lss` | 24 of 24 | not yet |
| `100%` | `100.lss` | 29 of 34 | not yet |

A category can have several routes; the script picks the one that fits your split names (see
[Routes](docs/rules.md#routes)). "Played with it" means a whole run was played with the autosplitter. Splits that are
new or changed in this version (Any% Fire Temple) were checked on recordings, not yet in a whole run.

Splits without a rule are split by hand: the Ocarina of Time at the end of Child Dungeons, and Ice Arrows, Lens of
Truth, Mask of Truth, Biggoron Sword and Trials Skip in 100%. Your own split lists work too: see
[Split names](docs/rules.md#split-names).

## Game languages
Item pictures have no text, so they work in every language. Only a few pictures contain text (the Start button, the
"Game Over" lettering, the area names "Graveyard" and "Fire Temple" and the "back to the title screen" dialog). These
come in one folder per language in `oot26_images`, and the script picks the right language by itself.

| Language | Folder | Status |
|---|---|---|
| English | `en` | main language, tested in runs |
| German | `de` | main language, tested in runs |
| French, Spanish (Spain), Spanish (Latin America), Italian, Japanese, Portuguese | `fr`, `es`, `es-419`, `it`, `ja`, `pt` | ready for Any%: timer start and all Any% splits checked on recordings |

English and German are the languages that are mainly tested. The other languages get more pictures over time. The
"Game Over" picture (it stops a death from counting as a loading zone) only exists in English and German so far; in the
other languages it is compared with those two. The area name "Fire Temple" also only exists in English and German; the
standard Any% route splits there without it.

Your language is missing or a text picture does not fit? See [Game language](docs/setup.md#game-language) to add your
own pictures, or open an issue.

## Quick start
1. Download the ZIP of the [latest release](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/releases/latest)
   and extract it into its own folder. Keep `oot26_autosplitter.asl`, `oot26_capture.dll` and the `oot26_images`
   folder next to each other.
2. In LiveSplit: right-click > **Edit Layout** > **+** > Control > **Scriptable Auto Splitter**. Open its settings,
   pick `oot26_autosplitter.asl` and keep **Start**, **Split** and **Reset** ticked.
3. Load a split file from `splits/` (or your own) and check the **Run Category**.
4. Tick **Save preview image** in the script settings and open `oot26_logs/_current.png`. It must show only the
   game, without borders or other windows. Then untick it again.

   ![Preview check: only the game picture](docs/images/preview-check.jpg)

5. Play. `oot26_logs/log.txt` shows which split got which rule and what was detected.

**Updating:** extract the new ZIP over the old folder. Before that, the script has already copied your pictures and
settings to `oot26_backup/<version>` the last time it was loaded.

A capture card is found by itself (`device: auto` in `oot26_images/region.txt`). If yours is not found or you use
another setup (OBS projector, one monitor, emulator), see [Setup](docs/setup.md).

## Script settings
| Setting | Default | What it does |
|---|---|---|
| Save preview image | off | Saves `_current.png` (what the script sees). Only for the setup. |
| Debug mode | off | Logs the start button, Game Over and brightness values every second. |
| English game text only | off | Off: all languages with pictures are recognised automatically. |
| Reset the timer 10 seconds after a finished run | off | Keeps new best times without asking. |
| Check the pictures in an own thread | on | Recommended: no missed splits while LiveSplit is busy. |
| Start button: also look for it a bit shifted ... | off | For captures that crop or shrink the picture. |

## Files in the folder
| File | What it is |
|---|---|
| `oot26_autosplitter.asl` | the script you pick in LiveSplit |
| `oot26_capture.dll` | reads the capture card |
| `oot26_logs/log.txt` | **the log**: what was detected and why a split fired (`log_previous.txt` = the run before) |
| `oot26_logs/_current.png` | what the script sees, only while "Save preview image" is on |
| `oot26_images/region.txt` | your capture card, screen area or window |
| `oot26_images/categories/` | the split rules of each category |
| `oot26_images/en`, `de`, ... | pictures with text, one folder per language |
| `oot26_backup/` | copies of your pictures and settings, one folder per version you loaded |
| `splits/` | ready-made LiveSplit split files |
| `docs/` | help pages |

`oot26_logs` is new in 2.9.0. Before, the log and `_current.png` were in `oot26_images`; an old log there is moved
to `oot26_logs` by itself the first time 2.9.0 is loaded.

## More help
- [Setup](docs/setup.md): capture card, screen area, OBS, one monitor, game language, own pictures, updating.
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
Some reference pictures come from [AutoSplit-rs](https://github.com/TorjeAmundsen/AutoSplit-rs) by **Torje Amundsen**
and are used with permission. Thank you!

From AutoSplit-rs: `BombBag`, `DinsFire`, `ForestEscapeDummy1` to `ForestEscapeDummy4`, `GoronBracelet`,
`PotionBottle`, `SariasSong`, `Slingshot` and `ZeldasLetter` (`.png`). `GanonDoor.png` is made from an AutoSplit-rs
screenshot and mask.

Thirteen `Own` pictures of the Glitchless Any% profile (`BoleroOwn`, `DinsFireOwn`, `EnterCastleOwn`,
`EnterForestOwn`, `FaroresWindOwn`, `GerudoPassOwn`, `IronBootsOwn`, `LongshotOwn`, `MasterSwordOwn`, `NocturneOwn`,
`OcarinaOfTimeOwn`, `PreludeOwn`, `ShadowKeyOwn`) come from a tester's run.

All other pictures (for example `Hookshot`, `MegatonHammer`, `FairyBow`, `HoverBoots`, `GoldenGauntlets`, the
`MirrorShield` pictures, `Ganon`, `TrialsDummy`, the `Own` and `Own2` pictures and the language pictures) come from
the project owner's own recordings.

The pictures show content of the game, which belongs to Nintendo.

## License
Copyright (c) 2026 Marc. The code and text are licensed under the
[GNU General Public License v3.0](LICENSE) (GPL-3.0-only): you may use, change and share it; shared versions must stay
under the GPL with their source code. No warranty. Versions up to 1.4.2 were released under the MIT license.

The pictures in `oot26_images` are not covered by this license (see Credits).
