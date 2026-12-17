# Troubleshooting

Start with the log: `oot26_images/log.txt`. It starts fresh on every load of the script; the last log with
detection data is kept as `log_previous.txt`.

## Reading the log
| Line | Meaning |
|---|---|
| `Version 2.8.1: script starting` | the script was loaded |
| `Rules: categories/any.txt (Run Category "Any%")` | which rule file is used and why |
| `Split 3 "Letter": rule "wachter"` | which split got which rule (`no rule, split manually` = by hand) |
| `Split 3, step 1/1: similarity 0.92 -> SPLIT at 0:27:19` | an automatic split, with the run time |
| `Split 3 left without automatic split: ... lowest 0.10, highest 0.62` | you split by hand; the highest value the picture reached |
| `Missing image: name.png` | a rule names a picture that is not in `oot26_images` |
| `Black level ...` | how dark black screens get on your capture |
| `Warning: no check for 5.0 s` / `far fewer checks than normal` | LiveSplit or the PC was busy, splits can be missed |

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
