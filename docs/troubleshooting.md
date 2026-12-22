# Troubleshooting

Start with the log: `oot26_logs/log.txt`. It starts fresh on every load of the script; the last log with
detection data is kept as `log_previous.txt`.

## Reading the log
| Line | Meaning |
|---|---|
| `Version 2.10.0: script starting` | the script was loaded |
| `Setup check: OK, game picture 1920x1080, 21 of 21 splits with a rule` | ready. Otherwise the lines below it say what to look at |
| `Rules: categories/any.txt (Run Category "Any%")` | which rule file is used and why |
| `Split 3 "Letter": rule "wachter"` | which split got which rule (`no rule, split manually` = by hand) |
| `Split 3, step 1/1: similarity 0.92 -> SPLIT at 0:27:19` | an automatic split, with the run time |
| `Split 3 left without automatic split: ... lowest 0.10, highest 0.62` | you split by hand; the highest value the picture reached |
| `Run summary (finished at 1:02:33): 18 automatic, 2 by hand, 1 skipped, ...` | written when the run ends or is reset, with one line per split (see below) |
| `Missing image: name.png` | a rule names a picture that is not in `oot26_images` |
| `Black level ...` | how dark black screens get on your capture; `black` steps count from that level |
| `Warning: no check for 5.0 s` / `far fewer checks than normal` | LiveSplit or the PC was busy, splits can be missed |
| `LiveSplit window: 55 updates per second, longest standstill 0.05 s, ...` | how smooth the LiveSplit window itself ran in the last minute |
| `Warning: the LiveSplit window stood still for 0.7 s` | the timer display lagged; the picture checks go on. A lower refresh rate in the LiveSplit settings or a simpler layout can help |
| `Capture device opened: ... (card set to 1920x1080 YUY2 30 fps)` | the card is read directly, in this picture |
| `Capture device not available (...)` | the card could not be read, see [below](#the-capture-card-is-not-used-capture-device-not-available) |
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
- **by hand ... (reached, but too short or already there when the step began):** the picture was good enough, but the
  rule did not count it.
- **Automatic splits that were undone:** you used Undo after them, so they probably came too early.

## The timer does not start
Tick **Debug mode**, open the save prompt with Start highlighted and look at the log. Every second it shows a line like:

```
Debug: start button 0.17 (needs 0.90), word 0.41 (needs 0.65), wider area: 0.97, word 0.95 at +8,-3 px, size 95x95 %
```

- **`wider area` reaches 0.90 and 0.65:** the button is there, but shifted or in another size. Best: correct
  `region.txt` until `_current.png` shows exactly the game picture. Or tick **Start button: also look for it a bit
  shifted, smaller or larger**.
- **`wider area: nothing`:** the button looks different on your capture. Make your own `start.png` from
  `_start_area.png` (see [Setup](setup.md#own-reference-pictures)).

## The capture card is not used (`Capture device not available`)
The log says why, for example `"Live Gamer ULTRA S GC553Pro": could not start the capture (error 0x800705AA)`.

- **`no video device with this name. Found: ...`:** write a part of one of the listed names into `device:`, for
  example `device: Live Gamer`.
- **Error `0x800705AA`** ("insufficient system resources") has two usual causes:
  1. **Another program has the card open** and does not share it, most often OBS. Then the card cannot be read
     directly while OBS runs; this is how Windows and the card work, not an error of the script. Start the
     **Virtual Camera** in OBS with **Output Type: Source** set to the game capture (so that no layout is in the
     picture). Since capture helper 2.4, `device: auto` reads it by itself when the card cannot be read and
     `region.txt` has no area or window of your own; the log then says `Capture device opened: OBS Virtual Camera`.
     Otherwise write `device: OBS Virtual Camera`. Or use a
     [projector window](setup.md#3-a-window-one-monitor) or an [area of the screen](setup.md#2-an-area-of-the-screen).
     Start OBS before LiveSplit: a card the script already reads may stay black in OBS.
  2. **The USB connection is too slow** for 1920x1080 at 60 fps (USB 2 port, hub, front panel). Connect the card to a
     USB 3 port directly on the PC. Since version 2.8.2 (capture helper 2.3) the helper also tries 30 fps, a
     compressed picture (MJPG) and 1280x720 by itself, and the log shows which one it started (`card set to ...`).
- **`the virtual camera is not started in OBS`:** click **Start Virtual Camera** in OBS. Until then the area or
  window of `region.txt` is used, and the script looks again every 10 seconds.
- **The splits still do not work with the fallback area:** `region.txt` of the ZIP has `device: auto` and below it
  `125,56,1669,933`, the area of the Elgato 4K Capture Utility. With another program or a projector, replace that
  line with the area of your game picture (see [Setup](setup.md#2-an-area-of-the-screen)) and check `_current.png`.
- The DLL is not updated by the script: after an update, use the `oot26_capture.dll` of the new ZIP (or build it with
  `src/capture-helper/build.ps1`). The log warns when it is older than the script.

## A split is missed or comes too early
1. Check `_current.png`: only the game, no borders, no overlay on top of the game picture.
2. Look at the `left without automatic split` line of that split. A highest value a bit below the threshold (0.80 or
   the number in the rule) means your capture looks a little different: use your own picture of that moment or lower
   the threshold in the rule file a bit.
3. `Warning: no check for ...` lines while recording: the PC was too busy. Keep **Check the pictures in an own
   thread** on.
4. `Black level` warnings: black screens stay too bright on your capture. Check the colour range of the capture
   (full / limited).

## Reporting a problem
Open an [issue](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/issues) with
`log.txt` (or `log_previous.txt`), `_current.png` and the run time of the moment. Everything in an issue is public:
look at the files first.
