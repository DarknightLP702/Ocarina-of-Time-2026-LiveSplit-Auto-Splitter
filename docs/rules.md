# Split rules and names

The rules are plain text files in `oot26_images`: one file per category in `categories/` and `splits.txt` for
everything else.

## Why one rule file per category
The same split name means different moments in different categories, so one file for all would split wrong:

| Split name | Any% | All Dungeons / 100% / Glitchless |
|---|---|---|
| Shadow Temple | entering the temple (area name, then the fade) | end of the temple (white screen after Bongo Bongo) |
| Fire Temple | Bolero of Fire learned (Fairy Ocarina or blue Ocarina of Time), then the loading screen with the small triforce; or the first still view of the temple (every language) | end of the temple (white screen after Volvagia) |

The files also differ in the order of the route, which decides names like "Escape" (forest escape early, tower
collapse late). Splits without a rule are split by hand; they do not move the other rules.

## Which file is used
1. The **Run Category** of your splits (LiveSplit: Edit Splits) fits a category in `categories/`. Case, symbols, the
   word order, the word "All" and one typo do not matter: `Any%`, `Glitchless Any%` = `Any% Glitchless`,
   `Child Dungeons` = `All Child Dungeons`, `All Dungeons`, `100%`, `Glitchless 100%`.
2. If that category has several **routes** (see below), the best fitting route is used.
3. No Run Category fits: the best fitting file of all, if it fits at least two thirds of your split names and five or
   more. Setting the Run Category is still the safest way.
4. Else `splits.txt`.

"Best fitting" means: most of your split names get a rule. On a tie the file wins that uses the bigger share of its own
rules, so an All Dungeons list gets the All Dungeons file and not the bigger Glitchless file; then the standard route.

## Single dungeons
For runs of one dungeon (the levels on speedrun.com) load the split file from `splits/dungeons/`. The **Run Category** must be the
name of the dungeon as on speedrun.com, without "Any%" or "100%": `Great Deku Tree`, `Dodongo Cavern`, `Lord Jabu-Jabu's Belly`, `Forest Temple`,
`Fire Temple`, `Water Temple`, `Shadow Temple`, `Spirit Temple`, `Ganondorf's Castle`, `Ice Cavern`,
`Bottom of the Well`, `Gerudo Proving Grounds`. The same file is for Any%, 100% and
Glitchless; delete the splits your route does not have (they block the ones after them) and add your own (keys, skulltulas), split by hand.

- **The timer starts by itself** in the Forest Temple, Fire Temple, Shadow Temple, Dodongo's Cavern and Ganondorf's Castle: walk in from outside, it starts when the first
  view of the dungeon is there. Only while the timer stands at zero; it never restarts a run. For the next try reset the timer, go out and walk
  in again. The start can be a moment before you can move, most of all when the opening scene plays on the first visit: take the time for your
  submission from the video.
- **Start by hand** in the other dungeons, when you can move Link.
- To start by hand everywhere, delete the line `@start = ...` in the rule file of the dungeon. The setting **Start the timer** switches it off too, together with the
  Start button of the game.
- The items and the end are split by themselves. "End", "Finish" or "Blue Warp" as last name works too.
- **The last split is late in dungeons with a blue warp:** speedrun.com stops the time when you touch the warp, the autosplitter splits at the
  white screen, about 5 to 7 seconds later. Take the time for your submission from the video.
- Ice Cavern, Bottom of the Well and Gerudo Proving Grounds end when Link holds the Iron Boots, the Lens of Truth or the Ice Arrows up.

## Routes
A category can have more than one route, each in its own file: the standard route is `<category>.txt`, every other
route `<category>--<route>.txt`, for example `any.txt` and `any--banc-child-fire.txt`. A route is picked by:
- the Run Category with the route in it, for example `Any% Banc Child Fire` (the safest way), or
- by itself: the route whose rules fit your split names best.

The Any% routes come from the community's Any% route sheet:

| Route | Game version | What is different |
|---|---|---|
| `any.txt` = `any--forest-escape.txt` | all | the standard route, with or without the Deku Tree |
| `any--banc-child-fire.txt` | 1.0.0 | Megaton Hammer as child, before Bongo Bongo. This route enters the Fire Temple twice: "Enter Fire" splits the first time and moves its time to the second one, "Enter Fire 2" waits for the second time (use one of the two) |
| `any--banc-tunicless.txt` | 1.0.0 | Bongo Bongo first, Fire Temple without the Goron Tunic |
| `any--banc-botw-tunic.txt` | 1.0.0 | Bomb Bag from the bottom of the well |
| `any--banc-bracelet.txt` | 1.0.0 | Saria's Song, Goron Bracelet and Bomb Bag as in the standard route |
| `any--child-shadow.txt` | all | older routes with the child dungeons |

The same split has the same rule in every Any% file. If you change a rule, change it in all of them.

100% has one file, `100.txt`, for both routes (Din's Fire as adult or as child). There "Fire Temple" and "Forest Temple" mean the end
of the temple, "Enter Fire Temple" and "Enter Forest Temple" the entrance.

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
- `?ocarinaoftime`: a normal word, but it does not count while the rule file is picked by the split names, because another category has a split with this name
  too (in Child Dungeons "Ocarina of Time" is the end of the run).
- `@3`: the rule belongs to the third split of your list, whatever it is called.
- `@start`: no split, this rule starts the timer. It is followed only while the timer stands at zero (see [Single dungeons](#single-dungeons)).
- `@entrance`: the last entry counts, see [Entered again](#entered-again).
- `@end`: this rule ends the run whatever split is due, see [The last hit always counts](#the-last-hit-always-counts).

**Steps** (right of `=`, separated by `,`) must happen in order; after the last one the split fires. A step is:
- a picture from `oot26_images` (file name without `.png`),
- `black` (black screen), `fullblack` (completely black, the end of a fade), `white` (white screen, for example the
  blue warp after a boss), `blue` (blue picture, the view into the shaft at the forest escape),
- `warpblue` (the blue light beam of the warp after a boss; `warpblue:45:50>0.5, white<3` tells it from Farore's Wind,
  warp songs and Sheik, which have the same white screen; when a boss split is followed by another boss split, that one is only looked for 40 seconds
  later, because the medallion scene behind the warp looks alike), `warm` (red or orange picture, the explosion before Ganondorf's white screen),
- `dark` (almost black, something may still be seen: the moment before Ganondorf's white screen),
- `death` (the Game Over screen).

**Options** of a step:

| Write | Meaning |
|---|---|
| `image1 / image2` | either picture |
| `image:0.85` | own threshold (default 0.80) |
| `image:0.85~0.6` | the edges in the picture must fit too, here 0.6 or better. Edges do not care about brightness and colours: scenes that look alike stay apart, and one picture can fit day and night |
| `warpblue:20` | own limit for the blue light (1 to 255, default 55), for boss rooms that dampen it |
| `warpblue:45:50` | the same, and the picture is at most 50 % as bright as a white screen: a boss room is dark, the flight of a warp song, the ice cavern and the sky are not |
| `image*1`, `image*3` | one or three matching checks in a row instead of two. With a capture card: two frames, or 0.145 s, instead of 0.045 s |
| `black>1.5` | must be seen for 1.5 seconds without a break (short fades in cutscenes do not count) |
| `image+0.3` | last step only: the split comes 0.3 seconds after the picture was seen for the first time, even when it is gone by then. For the end of the run: the time ends with the second blurred frame, 0.300 s after the picture we know |
| `black^` | the split gets the time when this black screen began; the steps after it only make sure that it was the right one. For entrances: `black^, view<10 ; view`. While the screen stays black the time limit of the next step waits |
| `black<20` | must happen within 20 seconds after the step before, else the rule starts over |
| `steps ! image` | the picture after `!` starts the rule over (for example the title screen dialog) |
| `steps ; image` | second way: the picture after `;` splits on its own, at any step |
| `steps ; black^, image` | the same, but the split gets the time when the black screen before the picture began (the loading screen, over for at most 10 seconds). Without such a black screen: the time of the picture |
| `steps ; image:0.80-0.83` | the same, but the split is put back by 0.83 seconds: for a picture that always comes the same time after the moment. Needs a number (limit or `*`) before the `-` |

Every step must be gone once before it counts, so `black, black, black` counts three separate loading zones. Deaths
pause all rules until the loading screen after them is over, except rules with a `death` step.

## Entrances: the time of the loading screen
Runners press at an entrance when the screen goes black, but only the first view inside tells which place it is, and that comes 4 to 7 seconds later. So the split shows up when
the view is seen, with the time of the beginning of the loading screen. If no loading screen was seen, the view itself counts, as before. Until 3.3.0-rc.3 the time of the view
counted: your old times for these splits are some seconds longer than the new ones.

## Entered again
A trick fails, or an entrance split came too early: you go in again. The **last entry counts** then. The split stays where it is, only
its time moves to the new entry, until the next split is made. The log says `Split 8: entered again, the last entry counts: 0:49:10.20 instead of
0:48:29.35`, and the run summary says how often you went in.

- It works for the forest escape and for entering the Deku Tree, Dodongo's Cavern, Shadow Temple, Fire Temple, Forest Temple, Ganon's Castle and
  Ganondorf's room: the rules with the word `@entrance`. Items and bosses are not touched, there only the result counts.
- Only splits the autosplitter made itself are moved, not those made by hand, skipped or undone.
- Not counted as a new entry: the game going on at the entrance after Game Over (20 seconds) or after the title screen (90 seconds; "Trials Skip" does count there, because it
  sees the question "Load / Cancel" itself: save, exit and load is the next try), a fall into a hole
  behind the entrance, and everything in the first 10 seconds.
- "Trials Skip" only counts a load whose small picture of the save shows the purple sky outside of the castle. Loading a save inside of the castle before it, for the way up, is not the skip.
- If the next split waits for the same place ("Enter Fire", then "Enter Fire 2"), the second entry belongs to that split.
- You want the first entry to stay: delete ` | @entrance` in the rule, best in your [own rule files](#own-rule-files).
- Script (`.asl`) and component do the same.

## The last hit always counts
The last hit on Ganon ends the run, whichever split is due. If an earlier split was missed or forgotten, the open splits are skipped (they get no time)
and the last one gets the time of the hit. The log says `The last hit was seen while split 20 was still open -> RUN FINISHED`.

- The rule of the last split has the word `@end` for this. It needs a second look: the hit, then the calm view of Ganon within 3 seconds after it.
  So the timer stops up to a second later on the screen, but with the time of the hit.
- Only in categories that end with Ganon, and only when that split is the last one in your list.
- Not wanted: delete ` | @end` in the rule, best in your [own rule files](#own-rule-files).

## Own rule files
With the component, put changed or new rule files into `oot26_own/categories/` (or `oot26_own/splits.txt`) so an update does not replace them, see
[Own folder](setup.md#own-folder).

## Mistakes in a rule file
The component writes one line per mistake into the log, with the file, the line number and how to fix it, for example:

```
categories/any.txt line 12: "0,9" has a decimal comma, write 0.9
categories/any.txt line 20: no picture or word "blak", did you mean "black"?
```

The other lines still work. The settings page shows how many mistakes there are.

## Pictures with a limited area
Some pictures are only compared in a part of the game picture (for example the "Friedhof" / "Graveyard" area name in
the lower left corner). These areas are set in the script (`refAreas`), measured in a 1669x933 picture.
