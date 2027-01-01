![OoT26 Autosplitter: starts and splits your LiveSplit timer by watching the game](docs/images/banner.webp)

# Ocarina of Time 2026 LiveSplit Auto Splitter v3.3.0

Autosplitter for The Legend of Zelda: Ocarina of Time (2026 remake). It is a component for LiveSplit that watches the
picture of your capture card, recognises moments of the game in it and starts and splits the timer for you. OBS or your
capture program keeps running as usual. Splits without a rule stay manual.

It takes a few minutes to set up: see the [quick start](#quick-start).

<p align="center">
  <img src="docs/images/settings-page.png" alt="Settings page with the live game picture and a green gem for Ready">
</p>

## What it does
- **Starts the timer** when you press Start at the save prompt, and starts over when you press it again.
- **Splits by itself** at items, loading zones, blue warps and the end of Ganon. A death does not count.
- **Reads your capture card directly** or the OBS Virtual Camera. Nothing else has to be installed.
- **Finds the right rules** from your Run Category and split names, and the game language by itself.
- **Make your own splits** on the settings page: hold the picture, drag a frame, save, and see live how well it fits. See [My splits](docs/setup.md#my-splits).
- **Explains itself**: the settings page shows the live picture, what every switch does and what is missing.
- **Updates itself** and gives LiveSplit a wood and brass [look](docs/setup.md#the-look) (can be switched off).

![A reference picture is compared with the live picture](docs/images/how-it-works.jpg)

How exact it is, with numbers: see [Technical details](#technical-details).

## Quick start
**Step by step with pictures: [Installation guide](docs/install.md).** For Windows; LiveSplit does not exist for Mac or Linux.

1. Download the ZIP from the Assets of the [latest release](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/releases/latest) and extract it into a folder that stays.
2. Close LiveSplit and copy `LiveSplit.OoT26.dll` into its `Components` folder.
3. Start LiveSplit: right-click > **Edit Layout** > **+** > Control > **OoT26 Autosplitter**.
4. Double-click it, click **Choose the folder...** and pick `oot26_images`. Wait for **Ready**.
5. Load your splits, check the **Run Category** and press **Start** in the game.

<p align="center"><img src="docs/images/install-2-copy-dll.png" width="360" alt="Copy LiveSplit.OoT26.dll into the Components folder of LiveSplit"> <img src="docs/images/install-3-add-component.png" width="360" alt="Add the OoT26 Autosplitter in Edit Layout"></p>

A capture card is found by itself. For another setup (OBS projector, one monitor, emulator) and for all settings see
[Setup](docs/setup.md). Rather not copy a DLL into LiveSplit? There is also a [script version](docs/setup.md#script-or-component).

## Updating
- **Component, from 3.3.0 on:** LiveSplit tells you at its start when a new version is out. Click **Update now**, it does the rest and starts LiveSplit again.
- **Component up to 3.2.0:** close LiveSplit, extract the new ZIP over the old folder, start LiveSplit, wait about ten seconds, close it and start it again.
- **Script:** close LiveSplit, extract the new ZIP over the old folder, start LiveSplit.

Your `region.txt` and your settings stay.

What happens to your own rules, pictures and splits, and how to change from the script to the component: see
[Updating](docs/setup.md#updating).

## Categories
Set the **Run Category** in LiveSplit (Edit Splits) to the name in the first column. Ready-made split files are in
`splits/`.

### Played in whole runs
Glitchless Any% was played with the component of 3.2.0-rc.1 through the OBS Virtual Camera (4:51:59, all 38 splits automatic), Any% and Child Dungeons with
the script of an earlier version. 3.1.0 and 3.2.0-rc.1 were checked on the video of a whole Any% run: all 21
splits came at the right moment, except one where the camera in the video covers the game.

| Run Category | Split file | Automatic splits |
|---|---|---|
| `Any%` | `any.lss` | 21 of 21 |
| `Glitchless Any%` | `glitchless-any.lss` | 38 of 38 |
| `Child Dungeons` | `child-dungeons.lss` | 8 of 9 |
| `Any% Banc Child Fire` (only on game version 1.0.0) | `any-banc-child-fire.lss` | 14 of 14 |

Banc Child Fire was played with the script of 3.3.0-rc.4 (1:40:41, own split list with 17 splits): 12 automatic, 4 by hand, 1 skipped (its name had no rule). Two also came once
too early. What the log showed is fixed since, see [Version history](VERSION_HISTORY.md).

### Experimental
Checked on recordings and pictures of runs, nobody has played a whole run with them yet. Keep a finger on the split key, and please send
your log.

| Run Category | Split file | Automatic splits |
|---|---|---|
| `Any%` or `Any% Forest Escape` (same route, more splits) | `any-forest-escape.lss` | 24 of 24 |
| `Any%` (Deku Tree first) | `any-bottle-oob.lss` | 25 of 25 |
| `Any% Banc Tunicless` (only on 1.0.0) | `any-banc-tunicless.lss` | 16 of 16, Megaton Hammer not checked |
| `Any% Banc BotW Tunic` (only on 1.0.0) | `any-banc-botw-tunic.lss` | 17 of 17 |
| `Any% Banc Bracelet` (only on 1.0.0) | `any-banc-bracelet.lss` | 19 of 19 |
| `Any% Child Shadow` (older, long routes) | `any-child-shadow.lss` | 28 of 28 |
| `Glitchless 100%` | `glitchless-100.lss` | 47 of 47 |
| `Child Dungeons` (BOoB route) | `child-dungeons-boob.lss` | 11 of 12 |
| `All Dungeons` | `all-dungeons.lss` | 24 of 24 |
| `100%` (Din's Fire as adult, the route of the fast runs) | `100.lss` | 46 of 46 |
| `100%` (older route, Din's Fire as child) | `100-child-dins.lss` | 34 of 34 |
| One dungeon, for example `Fire Temple` ([how](docs/rules.md#single-dungeons)) | 12 files in `splits/dungeons/` | all, the timer starts by itself in 5 of 12 |

A category can have several routes; the autosplitter picks the one that fits your split names (see
[Routes](docs/rules.md#routes)). Splits that are new or changed since the last
whole run (for example Any% Fire Temple, Volvagia, Silver Gauntlets) were checked on recordings only.

Banc Child Fire was checked on the videos of five whole runs (1:22:34 to 1:51:50): in four of them all 17 splits came, in the fifth 12 of 15 (see
[Version history](VERSION_HISTORY.md)).

Splits without a rule are split by hand, for example the Ocarina of Time at the end of Child Dungeons, bottles, and
Epona in 100%. Your own split lists work too: see
[Split names](docs/rules.md#split-names). Want to help? See the list of [missing pictures](docs/missing-pictures.md).

## Technical details
**Seven whole runs of four runners, about 15 hours, every frame measured.** 100 % is the limit: from there on it splits, below it does not.

| | Splits | Moments | Right moment, lowest | Something else, highest |
|---|---|---|---|---|
| Items | 20 | 54 | 107 % | 86 % |
| Songs and Master Sword | 7 | 12 | 115 % | 88 % |
| Places | 11 | 34 | 112 % | 88 % |
| The last fights | 3 | 16 | 115 % | 93 % |

- **Start and end:** right in 7 of 7 runs, to the frame.
- Every split on its own, how it was measured and what it does not show: [Accuracy, split by split](docs/accuracy.md). These were videos, not live runs.

### Speed and time
| | Capture card or OBS Virtual Camera | Window or screen area |
|---|---|---|
| Pictures looked at | every one, up to 60 a second (component and script) | up to 20 a second |
| Shortest moment that is found | 4 frames at 60 fps (0.07 s); white and black screens 0.15 s | about 0.15 s |
| Time of start, splits and end | the first picture that fits: component 0 to 1 ms off, script 4 to 7 ms late | up to one check (0.05 s) late |
| Work for one picture (1920x1080) | component 2.2 to 2.5 ms with a real card; script 5 to 7 ms; there are 16.7 ms | script 3 ms, plus 15 to 20 ms for Windows to copy the screen |

- **How it was measured:** with a simulated 1920x1080 card at 60 fps, pictures of 4, 5 and 7 frames, all found (component 10 of 10 each, script 5 of 5
  each). 3 frames are not found. The delay of a real card and of the game comes on top; it is the same at the start and at the end.
- **Backdating:** a picture must be seen for a moment before it counts (0.045 s, white and black 0.145 s). That time is taken off again, so the split has the
  time of the first picture that fits. A rule for a long black screen (`black>1.5`) loses nothing either.
- **Start:** the first frame with the light of the A press. If the light is not seen, the moment is worked out from the frame going out, which came
  0.20 s later in every press we measured. **End:** the second blurred frame after the last hit, as speedrun.com wants it: 0.300 s after the picture that is recognised.
- **Why 64x36 pixels:** both pictures are made equally small only for the comparison; the card is read in full size. We tried 96x54, 128x72 and 160x90
  with 64 of our pictures. With the picture area 1.5 % off, the right picture drops to 0.89 at 64x36, but to 0.76 at 128x72 and 0.73 at 160x90, while wrong
  pictures stay at 0.85 to 0.86 in every size. More pixels would miss more splits. For small things (a banner, an item) only their area is compared,
  and that area gets the 64x36 pixels for itself; edges can be compared too.
- **Processor:** the script needs about half of one processor core with a card (measured on one PC), the component clearly less. Both work in threads of their
  own, LiveSplit does not wait for them: the longest update of its window took 3 ms in the test.
- **Slow PC:** the pictures of the card wait in a queue (component, up to 5 seconds), so none is lost and every one keeps its own time. The script goes back
  to 20 checks a second when one takes too long. The log says once a minute how many pictures came in.
- **Whole runs so far:** Glitchless Any% with 3.2.0-rc.1, 4:52 hours at 60 pictures a second, none left out, 38 of 38 splits. Any% Banc Child Fire with the script of 3.3.0-rc.4: 12 of 17. Another run up to Morpha with
  a screen area: 18 of 19, the missed one has a lower threshold since 3.2.0. That is too little to promise a rate for every split, so please send your logs.

## Game languages
English and German are tested in runs. French, Spanish (Spain and Latin America), Italian, Japanese and Portuguese are
ready for Any%. The language is recognised by itself; see [Game language](docs/setup.md#game-language) to add your own.

## Share your log
**You had a finished run? Please send the log, also when everything was perfect.** Most of what we know comes from few captures and runners, and a perfect log
proves what works with yours. Component: settings page > **Share my log**, then **Ctrl+V** in a Discord message to **dark702** (DarknightLP702). After a finished run it asks you too (you can switch
that off). Nothing is sent by itself, and paths and your Windows user name are taken out. [What is in it](docs/troubleshooting.md#sharing-your-log)

## Help
- [Installation](docs/install.md): step by step with pictures.
- [Setup](docs/setup.md): picture, settings, updating, script version, files.
- [Troubleshooting](docs/troubleshooting.md): the timer does not start, a split is missed, reading the log.
- [Accuracy](docs/accuracy.md): every split with its numbers.
- [Split rules and names](docs/rules.md) · [Version history](VERSION_HISTORY.md)
- Found a problem? Open an [issue](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/issues)
  with the log and `_current.png` (turn on **Save a test picture** for it).

## Privacy
- Only what `region.txt` names is read: a capture card (never a webcam), an area of the screen or one window.
- Nothing about you, your PC or your runs is sent by itself: **Share my log** only makes a file, you send it. The component asks GitHub whether there is a new version, at the start of LiveSplit and after a reset
  at most every 30 minutes (can be switched off); the script uses no network at all. The log contains no file paths.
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

Most other pictures (for example `Hookshot`, `MegatonHammer`, `MegatonHammerChild`, `FairyBow`, `HoverBoots`, `HoverBootsAdult`, `GoldenGauntlets`, the
`MirrorShield` and `SilverGauntletsChild` pictures, `Ganon`, `TrialsDummy`, the `Own` and `Own2` pictures and the language pictures) come from
the project owner's own recordings.

The pictures show content of the game, which belongs to Nintendo.

The look of the component and the banner are own work and use nothing from the game. The photographs of wood and forest
in them are from [Poly Haven](https://polyhaven.com) (CC0).

## License
Copyright (c) 2026 Marc. The code and text are licensed under the
[GNU General Public License v3.0](LICENSE) (GPL-3.0-only): you may use, change and share it; shared versions must stay
under the GPL with their source code. No warranty. Versions up to 1.4.2 were released under the MIT license.

The pictures in `oot26_images` are not covered by this license (see Credits).
