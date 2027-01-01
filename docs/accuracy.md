# Accuracy, split by split

How far is the right picture above its limit, and how close does anything else come? Measured on 2026-12-30 with the rules and pictures of 3.3.0.

## How it was measured
- **Seven whole runs of four runners**, about 15 hours: Any%, Glitchless Any% and five times Any% Banc Child Fire, from 1:22 to 4:52 hours, English and German.
  The videos were only measured, nothing of them is in the project. In one run 9 minutes are missing in the video.
- **Every frame**, 60 a second, against every reference picture, with the comparison of the autosplitter itself.
- **100 % is the limit of the rule.** At 100 % or more it splits, below it does not. A rule can ask for likeness and edges; the weaker one of the two counts.
- **Right moment, lowest:** the value that four frames in a row reach when the split is due, in the run where it was worst.
- **Something else, highest:** the same for every other moment from the split before until this one. This is what could cause a wrong split.

116 moments of 41 splits. The lowest right value is 107 %, the highest wrong one 93 %.

### Items
| Split | Runs | Right moment, lowest | Something else, highest |
|---|---|---|---|
| Kokiri Sword | 7 | 110 % | 85 % |
| Zelda's Letter | 2 | 128 % | 80 % |
| Cucco | 1 | 123 % | 75 % |
| Bomb Bag | 2 | 117 % | 81 % |
| Boomerang | 1 | 110 % | 79 % |
| Ocarina of Time | 1 | 119 % | 82 % |
| Hookshot | 7 | 110 % | 81 % |
| Megaton Hammer | 7 | 110 % | 84 % |
| Din's Fire | 2 | 137 % | 82 % |
| Farore's Wind | 1 | 128 % | 71 % |
| Iron Boots | 1 | 125 % | 77 % |
| Longshot | 1 | 114 % | 81 % |
| Hover Boots | 1 | 125 % | 77 % |
| Gerudo Card | 1 | 113 % | 86 % |
| Fairy Bow | 7 | 111 % | 86 % |
| Silver Gauntlets | 1 | 156 % | 76 % |
| Mirror Shield | 7 | 113 % | 81 % |
| Shadow Key | 1 | 111 % | 83 % |
| Golden Gauntlets | 2 | 110 % | 79 % |
| Light Arrows | 1 | 107 % | 82 % |

### Songs and Master Sword
| Split | Runs | Right moment, lowest | Something else, highest |
|---|---|---|---|
| Saria's Song | 2 | 127 % | 88 % |
| Master Sword | 1 | 121 % | 86 % |
| Bolero of Fire | 1 | 115 % | 87 % |
| Minuet | 5 | 132 % | 63 % |
| Requiem | 1 | 118 % | 64 % |
| Nocturne | 1 | 126 % | 82 % |
| Prelude | 1 | 116 % | 51 % |

### Places
| Split | Runs | Right moment, lowest | Something else, highest |
|---|---|---|---|
| Forest Escape | 6 | 115 % | 78 % |
| Leave Castle Town | 5 | 124 % | the same place, see below |
| Enter Fire Temple | 1 | 123 % | 57 % |
| Enter Fire Temple 2 | 5 | 123 % | the same place, see below |
| Enter Shadow Temple | 1 | 139 % | 88 % |
| Enter Forest Temple | 1 | 118 % | 74 % |
| Enter Wasteland | 1 | 139 % | 78 % |
| Enter Twinrova | 4 | 118 % | 80 % |
| Enter Ganon's Castle | 5 | 112 % | 69 % |
| Enter Ganondorf | 4 | 119 % | 73 % |
| Trials Skip | 1 | 124 % | 70 % |

### The last fights
| Split | Runs | Right moment, lowest | Something else, highest |
|---|---|---|---|
| Trials | 2 | 129 % | 93 % |
| Collapse | 7 | 142 % | 84 % |
| Ganon (End) | 7 | 115 % | 87 % |

**The same place:** in Any% Banc Child Fire the runner leaves the town and enters the Fire Temple twice. The first time fits as well, of course. The last entry counts, so the
split has the right time.

## Start and end
| | Runs | Result |
|---|---|---|
| Start: the first frame with the light of the A press | 7 | the same frame in all seven |
| End: the second blurred frame after the last hit (rule of speedrun.com) | 7 | the last hit was recognised on its first frame in all seven, the end is 18 frames later |
| Second way to start (intro, when the press was not seen) | 6 | 0.05 s too early to 0.08 s too late |
| The last hit while another split is still open | 7 | the same time as the normal end in all seven, no false alarm in 15 hours |

## Bosses
The split of a boss is the white screen of its warp. The same white screen comes with warp songs, Farore's Wind, Sheik's Deku Nut and other scenes. All 152 white screens
of eight whole runs (four runners) were checked against the rules, as if a boss were due at that moment:

| Boss that is due | Real warps found | Other white screens that would split, 3.2.0 to 3.3.0-rc.2 | Since 3.3.0-rc.3 |
|---|---|---|---|
| Queen Gohma, Phantom Ganon, Volvagia, Bongo Bongo, Twinrova | 18 of 18 | 20 | 2 |
| Morpha | 1 of 1 | 20 | 4 |
| Barinade | 1 of 1 | 20 | 5 |
| King Dodongo | 1 of 1 | 54 | 32 |
| Ganondorf | 7 of 7 | 37 | 0 |

- **In these runs, with items and other splits in between, none of them came while a boss was due.** With a list of bosses only they could have.
- The two that are left for most bosses are trials in Ganon's Castle, where the bosses are already done.
- King Dodongo, Morpha and Barinade need looser limits, because their rooms are brown or bright. Nearly all that is left for King Dodongo comes later in the game than he does.
- Queen Gohma, King Dodongo, Barinade, Morpha, Volvagia and Phantom Ganon were seen in one run each.
- **Dark or pale captures:** nine warps of these runners were played again with a changed picture. The normal picture splits at the same tenth of a second as before.

| Picture | Bosses split, 3.3.0-rc.2 | 3.3.0-rc.3 |
|---|---|---|
| normal | 9 of 9 | 9 of 9 |
| 10 % darker | 2 of 9 | 9 of 9 |
| 20 % darker | 0 of 9 | 9 of 9 |
| pale black (wrong colour range) | 4 of 9 | 8 of 9, Ganondorf only after one black screen was seen, which every run has long before him |
| 35 % less colour | 2 of 9 | 6 of 9 |

On a darker picture the split comes up to 0.7 s later, because the white fades in.

## Single splits since 3.3.0-rc.3
These were not part of the seven runs. They were checked on runs of other players: likeness and edges at the right moment, and the best that anything else reached in
about three hours of the same runs (43,200 pictures) and more than 20,000 other pictures. The limits are in brackets.

| Split | Seen at the right moment | Lowest right value | Highest other value |
|---|---|---|---|
| Single trials (Forest, Water, Shadow, Fire, Light, Spirit) | 12, two runs | 0.90, edges 0.96 (0.80, 0.75) | 0.76, edges 0.60 |
| Double Defense | 2, two runs | 0.96, edges 0.97 (0.78, 0.75) | 0.59, edges 0.64 |
| Mask of Truth | 2, two runs | 0.93, edges 0.86 (0.84, 0.70) | 0.74, edges 0.52 |
| Zora Tunic | 3, three runs | 0.81, edges 0.77 (0.78, 0.70) | 0.76, edges 0.63 |
| Dampé's race | 1 | 0.96, edges 0.88 (0.88, 0.72) | 0.86, edges 0.61 |
| Enter Goron City | 1 | 0.97, edges 0.92 (0.80, 0.60) | 0.62, edges 0.46 |
| Deku Shield (`Sword + Shield`) | 1 | 0.99, edges 0.98 (0.80, 0.65) | 0.64, edges 0.53 |
| Bug in a bottle (`Silver Scale + Bug`) | 5, two players | 0.81, edges 0.77 (0.70, 0.55) | 0.57, edges 0.36 |
| Ocarina of Time (Glitchless, 100%) | 2, two runs | 0.98, edges 0.89 (0.82) | 0.70, edges 0.11 |

Likeness and edges must both fit. In our library of 800 other moments the likeness alone gets closer (Double Defense 0.80, Mask of Truth 0.79, Zora Tunic 0.77 when Link holds
the Fairy Bow up), but the edges stay at 0.34 there. Zora Tunic has the smallest reserve. All except the Ocarina of Time were also split by the real detection, on pieces of these videos.

## Entrances
Difference between the split and the runner's own press, in seconds. Pieces of five runs of two other players (streams at 720p, 60 pictures a second), measured with the real detection. The runners press by hand, so a few tenths are normal.

| Split | Number | Until 3.3.0-rc.3 | Now |
|---|---|---|---|
| Leave Castle Town | 4 | +3.9 to +5.0 | -0.3 to -0.1 |
| Enter Fire Temple 2 | 4 | +6.5 to +8.1 | -0.3 to +0.4 |
| Enter Wasteland | 1 | +2.2 | -0.3 |
| Enter Twinrova | 3 | +3.0 to +3.4 | -0.1 to +0.3 |
| Enter Ganon's Castle | 4 | +4.1 to +5.0 | -0.4 to +0.4 |

Not in the table, because the third runner does not press when the screen goes black: Enter Forest Temple (pressed 5.3 s before it) and one Enter Ganon's Castle (pressed 4.0 s after it, with the view inside).
In both the split has the time when the screen went black. The other entrances use the same rule but were not measured against a runner.

## What this does not show
- These are videos, not live runs. A capture card at home can have other colours, another picture area or a weaker signal.
- Splits with one run are less certain than those with seven. Some reference pictures come from one of the measured runs, so its own value is flattering; the lowest value of
  several runs is the honest one.
- Boss splits (the blue warp) and Ganondorf (light and white screen) work with colours, not with a picture, and are not in the table. See below.
- The other splits of the project were checked on recordings and single scenes only.

Found while measuring and fixed before the release: the limit of the Megaton Hammer was too low, another scene reached 103 % while the hammer was due. Now it is 84 %.
