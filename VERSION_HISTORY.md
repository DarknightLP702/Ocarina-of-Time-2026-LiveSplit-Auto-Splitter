# Version history

Versioning: `MAJOR.MINOR.PATCH`. A new feature raises the minor number, a fix or small improvement the patch number,
a fundamental change of how the game is detected (for example memory reading) the major number.

## v1.4.3 – License Update (2026-12-04)
- License changed from MIT to GPL-3.0-only for the code and text from this version on. Versions up to 1.4.2 stay
  under MIT. The pictures are not covered by the license.
- The download now contains the license text (`LICENSE`).
- No change to the detection. Checked: the script compiles and runs in the Scriptable Auto Splitter of LiveSplit
  1.8.26 with a made-up run. Not played in the game.
- Release plan: the planned 1.4.x steps move up by one number.

## v1.4.2 – Release Plan Update (2026-12-04)
- Fix: a Game Over seen before the timer started no longer pauses the splits at the beginning of the new run.
- Fix: the license link in the README also works in the downloaded ZIP (it points to GitHub).
- New: release plan for the coming versions (see "Planned" below).
- Checked in the Scriptable Auto Splitter of LiveSplit 1.8.26 with a made-up run and in a replay of a recording
  (Shadow Temple split). Not played in the game.

## v1.4.1 – Bug Fix Update (2026-12-04)
- New script setting **Reset the timer 10 seconds after a finished run**, **off by default**: the final time stays
  until you reset or press A on Start. Switch it on for the automatic reset.
- Fix: the automatic reset 10 seconds after a finished run never happened, because LiveSplit does not run the
  script's reset block once a run is finished. The script now resets the timer itself (not if "Reset" is switched off
  in the script settings).
- Fix: pressing A on Start after a finished run did not start a new run, and the next manually started run was reset
  and started again at once.
- Fix: with "Reset" switched off, pressing A on Start could later start the timer unasked after a manual reset.
- Fix: a failing screen capture (for example while the PC is locked) no longer piles up memory.
- Fix: a locked `log.txt` or `_current.png` no longer interrupts the detection.
- Fix: changing the splits during a run starts the current split's rule at step 1.
- The log no longer reports a missing English `start.png` on every load (none is needed).
- Tested in the Scriptable Auto Splitter of LiveSplit 1.8.26 with a made-up run (finished run, restart, reset
  switched off) and in replays of recordings (Shadow Temple split, automatic start: same result as 1.4.0).
  In LiveSplit the user confirmed the reset 10 seconds after a finished run; the new setting was added afterwards and
  tested only in the engine test. No real run was played with this version. The fixes for the screen capture, locked
  files and changed splits are not tested.

## v1.4.0 – English Update (2026-12-04)
- English game text: German and English are recognised automatically. A picture in `oot26_images/en` is compared
  together with the German one of the same name and the better one counts; the log names the recognised language.
  Included: the "Graveyard" area name and the title screen dialog.
- New script setting **English game text only** (off by default): the English pictures replace the German ones.
- Shadow Temple: 70 s instead of 20 s between the area name (or entrance view) and the black screen; on a run route
  with the rock at the entrance intact it took about 54 s. Any other black screen within those 70 s splits too.
- Shadow Temple: the split waits until the picture is completely black (new step `fullblack` in `splits.txt`) instead
  of almost black, about 0.6 s later.
- Kokiri Sword: one matching picture is enough (new `*1` in `splits.txt`), about 0.1 s earlier.
- The backup also covers `oot26_images/en`.
- Tested in play with English game text: automatic start, Kokiri Sword, forest escape and Shadow Temple.
- Checked only in replays of English recordings: title screen dialog and Game Over (0.78, needs 0.75).
- Not tried in play with German game text in this version. Other splits were not tested.

## v1.3.3 – Credits Update (2026-12-03)
- README: credit for Torje Amundsen (AutoSplit-rs) with the list of the 20 reference images that come from that
  project and are used with permission.
- No change to the detection. Checked: compile check and replay of recorded start dialog and Shadow Temple frames.
  Not played in the game; the script differs from v1.3.2 only in its version number.

## v1.3.2 – Kokiri and Log Update (2026-12-03)
- Kokiri Sword threshold lowered from 0.90 to 0.85 (a recording of another player's setup reached 0.92; other
  pictures reached at most 0.41 at this split in the logs of 2026-12-03).
- Log: split, next step and "left without automatic split" lines show the run time, to match them with a recording.
- Version number is set in one place in the script (log and backup folder).
- Checked: compile check, replay of recorded start dialog, Shadow Temple and Game Over frames.
- Tested live in a short run (German game text): automatic start, Kokiri Sword split (0.97) and run time in the log.
  Later splits were not reached with this version.

## v1.3.1 – Shadow Temple Update (2026-12-03)
- Fix: the highlighted "Titelbildschirm" button of the title screen dialog no longer counts as Start (the word on the
  button is checked), and moving the cursor from Start down to the next button no longer starts the timer.
- Shadow Temple: the "Friedhof" area name (`FriedhofBanner`, German game text, compared only in the lower left corner)
  or a view of the entrance (`ShadowEntranceWarp`/`ShadowEntranceWalk`), then the black screen within 20 seconds,
  instead of counting four black screens. Black screens without one of these before them no longer count.
- `splits.txt`: a step can have a time limit, for example `black<20`, and a rule can name pictures that start it over
  (`! image`). The Shadow Temple starts over when the "back to the title screen" dialog (`TitleConfirm`) is seen.
- Detection cooldown: no rule is checked for 3 seconds after an automatic split.
- Log: timer started, reset and run finished; check duration once per minute.
- New script setting **Debug mode**: start button, Game Over and brightness values every second.
- Problems in `region.txt` and `splits.txt` are explained in the log.
- Images, `splits.txt` and `region.txt` are backed up to `oot26_backup/v1.3.1`.
- Tested live (German game text): title screen fix, automatic start, Kokiri Sword, Shadow Temple walking in, and
  returning to the title screen without a split. Splits after the Kokiri Sword other than the Shadow Temple were not
  played through with this version.
- Still open: split tuning from longer runs. The Tower split is dropped for now.

## v1.3.0 - OBS Projector Update (2026-12-03)
- Start button and Game Over detection scale with the size of the captured area (before: fixed to 1669x933 pixels).
- Setup instructions and example region for an OBS projector.
- Tested with an OBS fullscreen source projector (capture card, 1920x1080): preview and Kokiri Sword split.

## v1.2.3 – Death Protection Update (2026-12-03)
- Death protection: from the Game Over screen until the following loading screen is over, no split step counts
  (`GameOver.png`).
- New step `death` (Game Over screen). Rules containing it are not paused: Chickens is now bottle, death, black.
- When a split is left without an automatic split, the log shows the lowest and highest value of the current step.
- The last log with detection data is kept as `log_previous.txt` when the script is reloaded.
- Tested in a short run: automatic start, Kokiri Sword, Escape and Zelda's Letter. Death protection and the new
  Chickens rule were only checked with recorded frames.

## v1.2.2 – All Any% Splits Update (2026-12-02)
- Splits for the whole Any% route: Shadow Temple, Hover Boots, Bongo Bongo, Hookshot, Fire Temple, Megaton Hammer,
  Fairy Bow, Mirror Shield, Twinrova, Golden Gauntlets, Trials, Ganon, Collapse and the end.
- New step `white` (white screen), used for Bongo Bongo, Twinrova and the Trials.
- Loading zones: `black, black, black, black` counts four separate black screens (Shadow Temple: 4th after Din's Fire,
  Fire Temple: 5th after the Hookshot). Every step now has to disappear once before it counts.
- Mirror Shield: four lighting variants (day, dusk, almost night, night) as alternatives.
- The Forest Temple split is no longer part of the route. "Turm" (Tower) has no rule yet and stays manual.
- Collapse: image, then the next black screen.

## v1.2.1 – Split Name Matching Update (2026-12-02)
- Split names are matched with typo tolerance (1 typo for words of 5+ letters, 2 typos for 8+ letters).
- Each rule is used once per run, for the first split that fits (a later "Escape" does not take the forest escape rule).
- Rules are matched to the splits when LiveSplit loads them. The log lists which split got which rule.
- New: `@3` in `splits.txt` binds a rule to the third split of your list, whatever it is called.
- More English and German name variants in `splits.txt`.
- New: this version history.

## v1.2.0 – Split Rules Update (2026-12-02)
- Split rules in `oot26_images/splits.txt`, chosen by the split name in LiveSplit.
- Automatic splits: Kokiri Sword, Escape, Wächter (Zelda's Letter), Chickens, Saria's Song, Bomb Bag, Din's Fire.
- Chickens: bottle image, then the next black screen.
- Press A on the Start button during a run: the timer resets and starts again from 0.
- Automatic reset 10 seconds after a finished run.

## v1.1.0 – Auto Start Update (2026-12-01)
- Automatic timer start when A is pressed on the highlighted Start button of the save prompt.
- The preview image can be saved before the timer starts.

## v1.0.0 – Initial Release (2026-12-01)
- Automatic split at the Kokiri Sword.
- Data folder `oot26_images` next to the script, capture area in `region.txt`, optional preview image.
- Privacy: no local file paths in the log, nothing is sent over the network.

## Planned
| Version | Plan |
|---|---|
| 1.4.4 | Test with real runs: automatic reset, restart and German game text in play; fix what shows up |
| 1.4.5 | Tuning of the splits up to the Shadow Temple (more margin for the forest escape and the English Game Over) |
| 1.4.6 and later 1.4.x | Test and tune the splits after the Shadow Temple, one section of the route at a time |
| 1.5.0 | Detect the game capture used in OBS automatically |
| 1.6.0 | Further game languages |
| 2.0.0 | Memory reading for emulators (Lichii) |

Ideas without a version: a rule for the Tower split, a Fire Temple detection that does not rely on counting black
screens, keeping your own images and settings when updating.

The plan can change. Versions can move or be merged. There are no fixed dates.
