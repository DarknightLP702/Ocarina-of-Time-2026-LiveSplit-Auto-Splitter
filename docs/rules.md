# Split rules and names

The rules are plain text files in `oot26_images`: one file per category in `categories/` and `splits.txt` for
everything else.

## Why one rule file per category
The same split name means different moments in different categories, so one file for all would split wrong:

| Split name | Any% | All Dungeons / 100% |
|---|---|---|
| Shadow Temple | entering the temple (area name, then the fade) | end of the temple (white screen after Bongo Bongo) |
| Fire Temple | Bolero of Fire learned (Fairy Ocarina or blue Ocarina of Time), then the loading screen with the small triforce; or the area name "Fire Temple" (English and German) | end of the temple (white screen after Volvagia) |

The files also differ in the order of the route, which decides names like "Escape" (forest escape early, tower
collapse late). Splits without a rule are split by hand; they do not move the other rules.

## Which file is used
1. The **Run Category** of your splits (LiveSplit: Edit Splits) fits a category in `categories/`. Case, symbols, the
   word order, the word "All" and one typo do not matter: `Any%`, `Glitchless Any%` = `Any% Glitchless`,
   `Child Dungeons` = `All Child Dungeons`, `All Dungeons`, `100%`.
2. If that category has several **routes** (see below), the best fitting route is used.
3. No Run Category fits: the best fitting file of all, if it fits at least two thirds of your split names and five or
   more. Setting the Run Category is still the safest way.
4. Else `splits.txt`.

"Best fitting" means: most of your split names get a rule. On a tie the file wins that uses the bigger share of its own
rules, so an All Dungeons list gets the All Dungeons file and not the bigger Glitchless file; then the standard route.

## Routes
A category can have more than one route, each in its own file: the standard route is `<category>.txt`, every other
route `<category>--<route>.txt`, for example `any.txt` and `any--forest-escape.txt`. A route is picked by:
- the Run Category with the route in it, for example `Any% Forest Escape` (the safest way), or
- by itself: the route whose rules fit your split names best.

The script also reads a variable `Route` in the split file (`forest-escape`, `standard`), but LiveSplit deletes
variables that speedrun.com does not know when it loads the splits, so do not rely on it.

The log line `Rules:` names the file and why. If you changed `splits.txt` for your Any% run, move your changes to
`categories/any.txt`: `splits.txt` is not read when a category file is used.

## Split names
- Your names only need to contain one of the words of a rule. Case and umlauts do not matter and small typos are
  tolerated (words with 5 or more letters: 1 typo, 8 or more: 2).
- Short words (up to 4 letters) must start a word of the name: `bow` fits "Fairy Bow" and "FairyBow", not "Elbow".
- Every rule is used once, in the order of the route. A name that fits two rules gets the one that fits its place
  in your list. Splits in another order still get a rule that is left over.
- Extra splits (Bolero, Longshot, Iron Boots, ...) simply stay manual.
- Text in brackets like "(Minuet)" and the section name of subsplits like "{Fire Temple}Hammer" are not read.
- "Ganon" as the last split is the end of the run; "Ganondorf" or "Ganon 1" is the fight before the collapse.
- The log lists which split got which rule every time the splits are loaded.

The names were checked against about 1,200 split lists posted by runners.

## Rule format
One rule per line: `words from the split name = steps`. Lines starting with `#` are notes.

```
chicken | cucco | cms = PotionBottle, black>1.5<60
```

**Words** (left of `=`, separated by `|`):
- `-iron`: the rule does not fit names with this word (`boots | hover | -iron` fits "Hover Boots", not "Iron Boots").
- `@3`: the rule belongs to the third split of your list, whatever it is called.

**Steps** (right of `=`, separated by `,`) must happen in order; after the last one the split fires. A step is:
- a picture from `oot26_images` (file name without `.png`),
- `black` (black screen), `fullblack` (completely black, the end of a fade), `white` (white screen, for example the
  blue warp after a boss), `blue` (blue picture, the view into the shaft at the forest escape),
- `warpblue` (the blue light beam of the warp after a boss; `warpblue, white<3` tells it from Farore's Wind, which has
  the same white screen), `warm` (red or orange picture, the explosion before Ganondorf's white screen),
- `death` (the Game Over screen).

**Options** of a step:

| Write | Meaning |
|---|---|
| `image1 / image2` | either picture |
| `image:0.85` | own threshold (default 0.80) |
| `warpblue:20` | own limit for the blue light (1 to 255, default 55), for boss rooms that dampen it |
| `image*1`, `image*3` | one or three matching checks in a row instead of two |
| `black>1.5` | must be seen for 1.5 seconds without a break (short fades in cutscenes do not count) |
| `black<20` | must happen within 20 seconds after the step before, else the rule starts over |
| `steps ! image` | the picture after `!` starts the rule over (for example the title screen dialog) |
| `steps ; image` | second way: the picture after `;` splits on its own, at any step |

Every step must be gone once before it counts, so `black, black, black` counts three separate loading zones. Deaths
pause all rules until the loading screen after them is over, except rules with a `death` step.

## Pictures with a limited area
Some pictures are only compared in a part of the game picture (for example the "Friedhof" / "Graveyard" area name in
the lower left corner). These areas are set in the script (`refAreas`), measured in a 1669x933 picture.
