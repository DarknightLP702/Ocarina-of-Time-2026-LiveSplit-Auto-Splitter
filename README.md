![OoT26 Autosplitter: starts and splits your LiveSplit timer by watching the game](docs/images/banner.webp)

# Ocarina of Time 2026 LiveSplit Auto Splitter v3.2.0-rc.3

> **Test version.** The latest full version is [v3.1.0](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/releases/latest).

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
- **Explains itself**: the settings page shows the live picture, what every switch does and what is missing.
- **Updates itself** and gives LiveSplit a wood and brass [look](docs/setup.md#the-look) (can be switched off).

![A reference picture is compared with the live picture](docs/images/how-it-works.jpg)

## Quick start
1. Download the ZIP of the [latest release](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/releases/latest)
   and extract it into its own folder. Keep all files together.
2. Close LiveSplit and copy `LiveSplit.OoT26.dll` from the ZIP into the `Components` folder of LiveSplit. You only do
   this once.
3. Start LiveSplit, right-click it > **Edit Layout** > **+** > Control > **OoT26 Autosplitter**.
4. Double-click **OoT26 Autosplitter** in the list, click **Choose the folder...** and pick the `oot26_images` folder
   from the ZIP.
5. Load a split file from `splits/` (or your own) and check the **Run Category**. Save it into a folder of your own (right-click >
   **Save Splits As...**), so that no update replaces your times.
6. Look at the settings page again. The picture must show only the game, without borders or other windows. A green gem
   and **Ready** mean that everything is fine.
7. Click **OK**, save the layout (right-click > **Save Layout**) and play.

A capture card is found by itself. For another setup (OBS projector, one monitor, emulator) and for all settings see
[Setup](docs/setup.md).

Rather not copy a DLL into LiveSplit? There is also a [script version](docs/setup.md#script-or-component).

## Updating
1. Close LiveSplit and extract the new ZIP over the old folder. Your `region.txt` and your settings stay.
2. **Component:** start LiveSplit, wait about ten seconds, then close it and start it again. It installs the new DLL itself, you do not copy it
   into `Components` again.
   **Script:** start LiveSplit, that is all.

What happens to your own rules, pictures and splits, and how to change from the script to the component: see
[Updating](docs/setup.md#updating).

## Categories
Set the **Run Category** in LiveSplit (Edit Splits) to the name in the first column. Ready-made split files are in
`splits/`.

### Played in whole runs
Glitchless Any% was played with the component of 3.2.0-rc.1 through the OBS Virtual Camera (4:51:59, all 38 splits automatic), the other two with
the script of an earlier version. 3.1.0 and 3.2.0-rc.1 were checked on the video of a whole Any% run: all 21
splits came at the right moment, except one where the camera in the video covers the game.

| Run Category | Split file | Automatic splits |
|---|---|---|
| `Any%` | `any.lss` | 21 of 21 |
| `Glitchless Any%` | `glitchless-any.lss` | 38 of 38 |
| `Child Dungeons` | `child-dungeons.lss` | 8 of 9 |

### Experimental
Checked on recordings and pictures of runs, nobody has played a whole run with them yet. Keep a finger on the split key, and please send
your log.

| Run Category | Split file | Automatic splits |
|---|---|---|
| `Any%` or `Any% Forest Escape` (same route, more splits) | `any-forest-escape.lss` | 24 of 24 |
| `Any%` (Deku Tree first) | `any-bottle-oob.lss` | 25 of 25 |
| `Any% Banc Child Fire` (only on game version 1.0.0) | `any-banc-child-fire.lss` | 14 of 14 |
| `Any% Banc Tunicless` (only on 1.0.0) | `any-banc-tunicless.lss` | 16 of 16, Megaton Hammer not checked |
| `Any% Banc BotW Tunic` (only on 1.0.0) | `any-banc-botw-tunic.lss` | 17 of 17 |
| `Any% Banc Bracelet` (only on 1.0.0) | `any-banc-bracelet.lss` | 19 of 19 |
| `Any% Child Shadow` (older, long routes) | `any-child-shadow.lss` | 28 of 28 |
| `Glitchless 100%` | `glitchless-100.lss` | 45 of 47 |
| `Child Dungeons` (BOoB route) | `child-dungeons-boob.lss` | 9 of 12 |
| `All Dungeons` | `all-dungeons.lss` | 24 of 24 |
| `100%` (Din's Fire as adult, the route of the fast runs) | `100.lss` | 43 of 46 |
| `100%` (older route, Din's Fire as child) | `100-child-dins.lss` | 31 of 34 |
| One dungeon, for example `Fire Temple` ([how](docs/rules.md#single-dungeons)) | 12 files in `splits/dungeons/` | all, the timer starts by itself in 5 of 12 |

A category can have several routes; the autosplitter picks the one that fits your split names (see
[Routes](docs/rules.md#routes)). Splits that are new or changed since the last
whole run (for example Any% Fire Temple, Volvagia, Silver Gauntlets) were checked on recordings only.

Banc Child Fire was checked on the videos of five whole runs (1:22:34 to 1:51:50): in four of them all 17 splits came, in the fifth 12 of 15 (see
[Version history](VERSION_HISTORY.md)). Nobody has played it with the autosplitter yet.

Splits without a rule are split by hand: the Ocarina of Time at the end of Child Dungeons, and
Mask of Truth and Epona in 100%. Your own split lists work too: see
[Split names](docs/rules.md#split-names). Want to help? See the list of [missing pictures](docs/missing-pictures.md).

## Game languages
English and German are tested in runs. French, Spanish (Spain and Latin America), Italian, Japanese and Portuguese are
ready for Any%. The language is recognised by itself; see [Game language](docs/setup.md#game-language) to add your own.

## Help
- [Setup](docs/setup.md): picture, settings, updating, script version, files.
- [Troubleshooting](docs/troubleshooting.md): the timer does not start, a split is missed, reading the log.
- [Split rules and names](docs/rules.md) · [Version history](VERSION_HISTORY.md)
- Found a problem? Open an [issue](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/issues)
  with the log and `_current.png` (turn on **Save a test picture** for it).

## Privacy
- Only what `region.txt` names is read: a capture card (never a webcam), an area of the screen or one window.
- Nothing is sent over the network. The log contains no file paths.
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
