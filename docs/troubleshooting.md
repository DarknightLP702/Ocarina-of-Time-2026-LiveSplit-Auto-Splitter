# Troubleshooting

Start with the settings page of the component: double-click **OoT26 Autosplitter** in **Edit Layout**. It shows the live game
picture and says what is wrong when the gem is not green.

Then look into the log: click **Open the log** on the page **More** and open `component-log.txt`. It starts fresh every time the
autosplitter is loaded; the last log with detection data is kept as `component-log_previous.txt`. The script writes the same
lines to `log.txt` and `log_previous.txt` in the folder `oot26_logs`.

## Reading the log
| Line | Meaning |
|---|---|
| `Version 3.3.0: script starting` / `component starting` | the script or the component was loaded |
| `Update: the DLL next to the data folder is newer and was installed` | start LiveSplit again to use the new version, see [Updating](setup.md#updating) |
| `The new DLL could not be installed (...)` | LiveSplit is in a folder it may not write to: close it and copy `LiveSplit.OoT26.dll` into `Components` by hand |
| `Update check not possible (...)` | no internet or GitHub did not answer. Harmless, it asks again at the next start |
| `Update: not installed (...), nothing was changed` | a file was in use or read-only. Close other programs that use the folder, or update by hand: [Updating](setup.md#updating) |
| `Updates are only installed from a drive of this PC` | your `oot26_images` folder is on a network drive: after an update copy the DLL into `Components` by hand |
| `region.txt could not be created` | the folder is write-protected (for example below `Program Files`). A capture card is found all the same; better move the folder, for example into Documents |
| `Warning: ... is in the layout too` | two autosplitters are in the layout: remove one of them |
| `Setup check: OK, game picture 1920x1080, 21 of 21 splits with a rule` | ready. Otherwise the lines below it say what to look at |
| `The picture has not changed for 60 s` (component) | the console is off or asleep, or the game is paused. If you were playing, the picture hangs: restart the capture program or plug the card in again, and please report it |
| `Rules: categories/any.txt (Run Category "Any%")` | which rule file is used and why |
| `Split 8: entered again, the last entry counts` | you went into the same place again before the next split: the split has the time of the last entry, see [Entered again](rules.md#entered-again) |
| `Split 3 "Letter": rule "letter"` | which split got which rule (`no rule, split manually` = by hand) |
| `Split 3, step 1/1: similarity 0.92 -> SPLIT at 0:27:19` | an automatic split, with the run time |
| `Split 3: the picture was seen for about 1.3 s (13 checks), highest 0.98, needs 0.85` | after an automatic split: how long the picture could be seen (with a capture card in frames). Below about 0.3 s, with a capture card below 0.1 s, it can be missed in another run: please report it |
| `Split 3 left without automatic split: ... lowest 0.10, highest 0.62` | you split by hand; the highest value the picture reached |
| `Run summary (finished at 1:02:33): 18 automatic, 2 by hand, 1 skipped, ...` | written when the run ends or is reset, with one line per split (see below) |
| `Missing image: name.png` | a rule names a picture that is not in `oot26_images` |
| `Black level ...` | how dark black screens get on your capture; `black` steps count from that level |
| `White level ...` | how bright white screens get on your capture; bosses split from about 90 % of that level, at most from 205 |
| `Warning: no check for 5.0 s` / `far fewer checks than normal` | LiveSplit or the PC was busy, splits can be missed |
| `LiveSplit window: 55 updates per second, longest standstill 0.05 s, ...` | how often the LiveSplit window answered in the last minute |
| `Warning: the LiveSplit window stood still for 0.7 s` (component) | the timer display lagged; the picture checks go on. A lower refresh rate in the LiveSplit settings or a simpler layout can help |
| `Warning: LiveSplit did not update the script for 0.7 s` (script) | LiveSplit was busy drawing the layout; the timer display can still be smooth, the picture checks and splits go on |
| `Capture device opened: ... (card set to 1920x1080 YUY2 30 fps)` | the card is read directly, in this picture |
| `Tried before it without success: "name of the card": ...` | another card (or the OBS Virtual Camera) is read, because this one could not be opened. If it works, you can leave it like that |
| `Capture card: 60.0 pictures per second, all looked at, longest gap 21 ms, ...` (component) | once a minute: how many pictures the card delivers. `except 5 (PC too busy)`: so many were left out. Far below 60 in a 60 fps game: look at the settings of the card or of OBS |
| `Split 4: time put back by 0.250 s, to the moment it happened on the screen` (component) | recognising it took so long, the split has the right time |
| `Capture card connection: USB, port type C, 5 Gbit/s (USB 3)` (component) | how the card is connected. A USB 3 card that only runs with USB 2 is slow: try another port or cable |
| `Slow check: 1121 ms` / `The disk needed 1.1 s to write this log` (component) | the PC was busy. With a capture card the pictures wait, so nothing is missed. Please report it when it comes often |
| `categories/any.txt line 12: ...` (component) | a mistake in a rule file and how to fix it, see [rules](rules.md#mistakes-in-a-rule-file) |
| `Capture device not available (...)` | the card could not be read, see [below](#the-capture-card-is-not-used-capture-device-not-available) |
| `Capture device stopped: 412 pictures in 10.3 s, ... Opened again in 10 s` | the card worked and then sent no more pictures, see [below](#the-capture-card-stops-capture-device-stopped) |
| `Warning: oot26_capture.dll is older than the script` | only the `.asl` was updated: copy `oot26_capture.dll` from the same ZIP |
| `Warning: 125,56,1669,933 is the example area of region.txt` | the card failed and the fallback area is still the Elgato example: set your own area |

## Reading the run summary
```
Run summary (finished at 1:02:33): 18 automatic, 2 by hand, 1 skipped, 21 splits in the list
  1 "Kokiri Sword (Start)" at 0:04:10: automatic, similarity 0.92, needs 0.85
  2 "Escape" at 0:09:51: by hand, step 1/1 similarity, highest 0.81, needs 0.85 (almost)
```
- **automatic:** the value at the moment of the split. It can be just above the needed one, because the split comes as
  soon as it is reached.
- **by hand ... (almost):** the picture came close. Your own picture of that moment or a slightly lower threshold helps.
- **by hand ... (reached, but too short: 1 check in a row, needs 2):** the picture was good enough, but gone too soon. Please
  report it with the log. In your own rules `*1` after the picture lets one check be enough.
- **by hand ... (reached, but already there when the step began):** the picture was good enough, but it has to be gone once
  before it counts, for example after a split by hand that came a moment too late.
- **Automatic splits that were undone:** you used Undo after them, so they probably came too early.

## The timer does not start
If the press on Start was not seen, the timer starts by itself 5 seconds later, in the intro, and has the right time then. The log says so. If that happens every time,
the Start button is not recognised:

Tick **Debug mode**, open the save prompt with Start highlighted and look at the log. Every second it shows a line like:

```
Debug: start button 0.17 (needs 0.90), word 0.41 (needs 0.65), wider area: 0.97, word 0.95 at +8,-3 px, size 95x95 %
```

- **`wider area` reaches 0.90 and 0.65:** the button is there, but shifted or in another size. Best: correct
  `region.txt` until `_current.png` shows exactly the game picture. Or tick **Look for the Start
  button in a wider area**.
- **`wider area: nothing`:** the button looks different on your capture. Make your own `start.png` from
  `_start_area.png` (see [Setup](setup.md#own-reference-pictures)).

## The capture card is not used (`Capture device not available`)
The log says why, for example `"Live Gamer ULTRA S GC553Pro": could not start the capture (error 0x800705AA)`.

- **`no video device with this name. Found: ...`:** write a part of one of the listed names into `device:`, for
  example `device: Live Gamer`.
- **Error `0x800705AA`** ("insufficient system resources") has two usual causes:
  1. **Another program has the card open** and does not share it, most often OBS. Then the card cannot be read
     directly while OBS runs; this is how Windows and the card work, not an error of the autosplitter. Start the
     **Virtual Camera** in OBS with **Output Type: Source** set to the game capture (so that no layout is in the
     picture). Since capture helper 2.4, `device: auto` reads it by itself when the card cannot be read and
     `region.txt` has no area or window of your own; the log then says `Capture device opened: OBS Virtual Camera`.
     Otherwise write `device: OBS Virtual Camera`. Or use a
     [projector window](setup.md#3-a-window-one-monitor) or an [area of the screen](setup.md#2-an-area-of-the-screen).
     Start OBS before LiveSplit: a card the autosplitter already reads may stay black in OBS.
  2. **The USB connection is too slow** for 1920x1080 at 60 fps (USB 2 port, hub, front panel). Connect the card to a
     USB 3 port directly on the PC. Since version 2.8.2 (capture helper 2.3) the helper also tries 30 fps, a
     compressed picture (MJPG) and 1280x720 by itself, and the log shows which one it started (`card set to ...`).
- **`the virtual camera is not started in OBS`:** click **Start Virtual Camera** in OBS. Until then the area or
  window of `region.txt` is used, and the autosplitter looks again every 10 seconds.
- **The splits still do not work with the fallback area:** a new `region.txt` has `device: auto` and below it
  `125,56,1669,933`, the area of the Elgato 4K Capture Utility. With another program or a projector, replace that
  line with the area of your game picture (see [Setup](setup.md#2-an-area-of-the-screen)) and check `_current.png`.
- Only with the script: it does not update `oot26_capture.dll` by itself. After an update, use the `oot26_capture.dll` of the new ZIP (or build it with
  `src/capture-helper/build.ps1`). The log warns when it is older than the script.

## The capture card stops (`Capture device stopped`)
The card was read and then sent no picture for three seconds. It is opened again: at once if it had worked for two minutes,
otherwise after 10, 20 and then 40 seconds. Until then an area or window of your own in `region.txt` is used. The example area
`125,56,1669,933` is not used in this case, because it would show whatever is on the screen.

If your capture program stutters at the same time, close LiveSplit, restart the capture program and look again. If it still
stutters without LiveSplit, restart the PC. Please report it with the log: the line shows how many pictures came and their time
stamps.

## A split is missed or comes too early
1. Check `_current.png`: only the game, no borders, no overlay on top of the game picture. An even black border around the whole game (screen size of the console below 100 %, or a source in OBS that
   is a bit too small) is found by itself after some bright pictures and cut off, the log says `Black border around the game found and cut off`. Setting it right is still better.
2. Look at the `left without automatic split` line of that split. A highest value a bit below the threshold (0.80 or
   the number in the rule) means your capture looks a little different: use your own picture of that moment or lower
   the threshold in the rule file a bit.
3. `Warning: no check for ...` lines while recording: the PC was too busy. Keep **Check the pictures in an own
   thread** on.
4. `Black level` warnings: black screens stay too bright on your capture. Check the colour range of the capture
   (full / limited).

## Sharing your log
**Logs of perfect runs are as welcome as problems:** they show what works with other captures, consoles and routes.

Component:
1. Click **Share my log** on the settings page, or in the small window after a finished run.
2. The ZIP is made and copied. Press **Ctrl+V** in a Discord message to **dark702** (DarknightLP702) and send it. That is private, only the two of you see it.

In the ZIP: the log of now and the one before, `region.txt`, the rule file of your category, and a picture of your game only if you say yes. Paths and your Windows
user name are taken out. Nothing is sent by itself. The ZIP lies in `oot26_logs`, look into it if you like. The window after a run comes once, for runs of 10 minutes or more; switch it off with the box in it.

Script: send `oot26_logs/log.txt`, or `log_previous.txt` if you loaded the script again after the run. Look at it first, the names of your splits and window are in it.

## Reporting a problem
Component: click **Share my log** as above and say what happened.

Open an [issue](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/issues) with that ZIP (script: `log.txt` or
`log_previous.txt`, and `_current.png`), your capture card, your Run Category and the run time of the moment. Everything in an issue is public: look at
the files first.
