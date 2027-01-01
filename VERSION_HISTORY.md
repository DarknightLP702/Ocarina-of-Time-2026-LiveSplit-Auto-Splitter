# Version history

Versioning: `MAJOR.MINOR.PATCH`. A new feature raises the minor number, a fix or small improvement the patch number,
a fundamental change of how the game is detected (for example memory reading) the major number.

## v3.3.0 – One-Click Update

State of 2027-01-01. Everything of the five test versions below (updates with one click, entrances on time, item-only pictures, bosses told apart from other white screens, "My splits", "Share my log" and more), and since rc.5:

- **A black border around the game is cut off by itself.** When the screen size of the console is below 100 %, or a source in OBS is a bit too small, all pictures were compared a bit shifted: in a run with a border of 2 % the Fairy Bow
  was missed (0.81 of 0.86), other items were only just enough. The border must be black on all four sides, as wide left as right and above as below, in 30 bright pictures. Checked on videos of five runs without a border (none found
  in 3,900 pictures) and two with one. The log names it. Script and component.
- **Fixed: "Trials Skip" split at a load before the skip.** Some runners save and load inside of the castle on the way up. Now the small picture of the save must show the purple sky outside of the castle. Checked on six skips of two runners: all
  split, and the load before one of them no longer does. Script and component.
- **Backups get the right time.** When the usual way of a split was not recognised and the picture after it splits instead, the split now gets the moment itself: Forest Escape (was about 4 s late), Fire Temple (about 8 s) and Gerudo Fortress the beginning of the black screen,
  the end of the run 0.83 s before the calm view. New in rules: `; black^, picture` and `; picture:0.80-0.83`, see [Split rules](docs/rules.md#rule-format). Script and component.
- **Enter Ganondorf (and Tower), Collapse and Shadow Temple have a backup:** the room behind the door, the tower in the fog and the door behind the entrance, also with the time of the black screen.
- **More names:** `Mido Skip` (the Minuet) in every Any% route, `Gerudo Skip`, `GF Skip` and `Enter Desert` (the Wasteland entered, like `Fortress Skip`), `Magic` (Din's Fire), `Bottle` (the bottle from the potion shop), `Smuggle` and `BOoB Setup` (Exit Market).

## v3.3.0-rc.5 – Banc routes and Trials Skip

State of 2027-01-01, a pre-release for testers. The latest full version is v3.2.0. Script and component.

- **Fixed: Banc routes, "Exit Market" came about 1:30 too early,** at the way out over the drawbridge that Banc Storage needs for the bug. It now waits for the shooting gallery first. Checked on videos of five runs of three players
  (Child Fire and Tunicless, not Bracelet and BotW Tunic). If your Banc route leaves the shooting gallery out, do this split by hand.
- **Fixed: "Trials Skip" and "Save and exit".** Saving and leaving to the title screen could pass for the load, because the two questions look alike. And when the skip failed and you load again, the split moves to the new try, now also after the title
  screen. That needs the question whether to load: "Continue" shows none, and on the title screen it is not always recognised.
- **Fixed: a split after the last hit.** When a list goes on after Ganon (for example "Credits") and an earlier split was still open, the last hit ended the whole run. Now it only does that when the list ends with it.
- **Fixed: the wood look could write into the layout (component).** While the layout settings were open, a colour that was never set (for example the outline of the separators) was saved as the colour of the window around it. In all versions
  since the look was added. Switched off, transparent labels and round buttons are transparent again and not grey.
- **Fixed: script with "Check the pictures in an own thread" switched off:** start and splits get the moment on the screen there too. Before, a start by the intro was 4.7 s late and entrances came with the first view inside.
- **Fixed: a file held by another program** (virus scanner, OBS) no longer stops the whole backup, only that file is missing and the log says how many. An update DLL that could not be read is looked at again.
- My splits: a line written by hand that changes the limit of a picture the other splits use as well is now named in the log.
- **Share my log** names the right Discord tag: dark702.

## v3.3.0-rc.4 – Entrances and your own splits

State of 2026-12-31, a pre-release for testers. The latest full version is v3.2.0. Script and component.

- **Entrances get the time of the loading screen.** The split of an entrance came with the first view inside, 2 to 8 seconds after the runner pressed. It is still recognised by that view, but now gets the time when the
  screen went black: at most 0.5 s from the runner in 16 entrances of five runs, two runners who press at that moment (Leave Castle Town, Wasteland, Fire Temple, Twinrova, Ganon's Castle). **Your old times for these splits are some seconds longer.** A slow
  console with a long loading screen no longer misses them. New mark in rules: `black^`, see [Entrances](docs/rules.md#entrances-the-time-of-the-loading-screen). Script and component.
- **New tab "My splits" on the settings page (component):** make a split from the picture of your game, with a frame around what counts, and see live how well any split fits. No rule file, no
  other program, an update does not touch it. See [My splits](docs/setup.md#my-splits).
- **New splits:** the six trials one by one (`Forest Trial`, `Water Trial` ... in any order; Any% with all its routes, Glitchless, All Dungeons, 100% and Ganondorf's Castle), `Enter Goron City`, and in 100% and Glitchless 100%
  `Mask of Truth`, `Zora Tunic`, `Dampé Race` and `Double Defense`. Every split of our own 100% files has a rule now. Checked on videos of other runs only, nobody has played with them yet, see
  [Accuracy](docs/accuracy.md#single-splits-since-330-rc3).
- **`Sword + Shield` and `Silver Scale + Bug` split** (Child Dungeons, BOoB route), at the shield and at the bug. The pictures come from a tester. Only the end of the run is left to split by hand there.
- **"Ocarina of Time" splits in Glitchless and 100% without another name.** Until now it had to be called "Ocarina of Time - Zelda". New in rules: a word with `?` in front does not count while the
  rule file is picked, see [Split rules](docs/rules.md#rule-format).
- **Share my log (component):** the button is on the first page now (before: **Report a problem** on the page **More**). One click makes the ZIP and copies it, **Ctrl+V** in Discord sends it. After a finished
  run of 10 minutes or more a small window asks once; it can be switched off there. **Perfect runs are welcome too.** Nothing is sent by itself. **Open the log** has moved to the page **More**.
- **More names:** `Zelda` (the letter), `Barrier` and `End Trials` (the trials) in every category that has these splits.
- **Fixed:** "Begin Trials" got the rule for the end of the trials, "Enter Forest Trial" and "Enter Fire Trial" the rules of the temples.

## v3.3.0-rc.3 – Bosses

State of 2026-12-31, a pre-release for testers. The latest full version is v3.2.0. Script and component.

- **Teleports no longer pass for a boss.** Warp songs, Sheik's Deku Nut, the ice cavern and some other scenes are blue and then white too, like the warp after a boss. In eight whole runs
  20 such white screens would have split most bosses if they had been due, now 2, both in Ganon's Castle. Ganondorf: 37, now none. King Dodongo, Morpha and Barinade got better too, but less, see [Bosses](docs/accuracy.md#bosses). The boss warp itself splits at the same time as before.
  Mostly lists with bosses only were at risk.
- **Bosses on darker captures:** the limit for "white" was fixed, one tester's card was only 2 % above it. Now the brightness of a white screen is measured, the first time in the intro of the
  game. A normal capture keeps the old limit. New line in the log: `White level`.
- **A boss splits too when its light is already there as the split becomes due,** for example when you did the split before it late by hand.
- **Less work for the PC:** one picture of the capture card takes less than half the time (1920x1080: 0.9 instead of 2.5 ms in the test), also in the script (capture helper 2.8). In a run
  the whole picture is copied every 5 seconds only, not every second.
- **Fixed:** when a capture card gave no picture in its very first second, the component stayed with 10 to 20 pictures a second until LiveSplit was restarted. Now it tries again
  while the timer stands still, and says so in the log.
- Rules: new word `dark`, and `warpblue:45:50` for "at most half as bright as a white screen", see [Split rules](docs/rules.md). Own rules work as before.

## v3.3.0-rc.2 – Updates you can see

State of 2026-12-30, a pre-release for testers. The latest full version is v3.2.0. Component only, the script and all pictures and rules are as in rc.1.

- **After an update LiveSplit says that it worked:** which version runs now and which one was there before, with a link to what is new. Once; it is in the log too.
- **New versions are also found while you play for hours:** after a reset the component looks again, at most every 30 minutes, in the background. Never during a run. A window
  comes only when there is something new, and **Later** holds until the next version or the next start.
- **A gem next to the version number** on the settings page: green = newest version, gold = newest test version, orange = there is a newer one, clear = no answer or switched off.
- **Two switches instead of one button** on the page **More**: **Look for updates** and **Test versions too**. The settings you have stay.

## v3.3.0-rc.1 – One-Click Update, first test version

State of 2026-12-30, a pre-release for testers. The latest full version is v3.2.0.

- **Shorter moments are found (capture card):** a picture must be seen for 4 frames at 60 fps, in 3.2.0 for 7. The time of the split is still that of the first
  frame. White and black screens need 0.15 s as before. Replays of 33 own recordings with 105 rules gave no split at a new place.
- **The script looks at every picture of a capture card**, up to 60 a second instead of 20, and counts by time like the component. In the test with a simulated card
  4, 5 and 7 frames were found 5 of 5 times each, the time 4 to 7 ms after the first frame. The LiveSplit window does not wait for the card. When a check takes too
  long it goes back to 20 a second. It needs about half of one processor core then; the component does the same with clearly less. Window and screen area stay at up to 20: Windows needs 15 to 20 ms for one copy of the screen.
- **Updates with one click (component):** when LiveSplit starts, it says if a newer version is out. **Update now** downloads it from this project's release page, checks it,
  installs it and starts LiveSplit again. No ZIP, no waiting, no second start. Never during a run, never without your click; it can be switched off. Test versions only if you want
  them (settings page), with a way back to the latest full version; when the full version is out, a test version has to be updated. The step to 3.3.0 itself
  is still by hand. See [Updating](docs/setup.md#updating).
- **Item pictures show only the item:** Link, chest, light and room no longer count. In seven whole runs of four runners the item pictures were hard to tell apart before (Mirror Shield: right 0.90,
  another item 0.91), now they are far apart. [Accuracy, split by split](docs/accuracy.md): the right moment reached at least 107 % of its limit, anything else at most 93 %. A slightly wrong picture area is forgiven. New picture `MirrorShieldOwn.png`; many limits are lower or also check the edges.
- **The last hit always counts:** when an earlier split is still open (missed, forgotten, not in your route), the hit on Ganon still ends the run with its exact time. The open splits
  are skipped. New word `@end` in the rules, see [The last hit always counts](docs/rules.md#the-last-hit-always-counts). Script and component.
- **Second way to start:** when the press on the Start button was not seen, the timer starts at the first picture of the intro 4.6 seconds later and gets the time of the
  press, 0.02 to 0.08 s off in six runs. Only while the timer stands at zero. Script and component. New picture `IntroOwn.png`.
- Script: after a reset or undo to the same split, the second way of its rule began with what it had seen before. Now it begins fresh, as in the component.
- **Capture helper 2.7** shrinks the pictures for the script, more than twice as fast as before. With an older `oot26_capture.dll` the script does it itself.
- README: [Technical details](README.md#technical-details) with measured numbers.

## v3.2.0 – Accuracy Update

State of 2026-12-30. Everything of the three test versions below (more automatic splits, more exact times, the last entry counts, "Report a problem" and more),
and since rc.3:

- **Iron Boots** are split from a similarity of 0.78 instead of 0.85. In a tester's run with a slightly shifted screen area the item reached 0.82 and was missed; other scenes reach 0.67 at most (23,400 stills).
- **More capture cards** are found by `device: auto`: every Elgato card, more AVerMedia cards ("LGP Stream Engine", names with a number like GC573),
  Genki ShadowCast, EVGA XL1, Blackmagic DeckLink and Intensity, Hauppauge, ezcap, MiraBox, Guermok, Acasis, Hagibis and AV.io. Most of these names come from
  the product, not from a real card. "Logitech Capture" and screen recorders, which are no capture cards, are skipped now. Script and component.
- **Log after choosing the data folder:** the component starts a new log next to the chosen folder. The old one ended with "Data folder not found" and looked like
  an error; now it says where the log goes on. Component only.

## v3.2.0-rc.3 – Accuracy Update, third test version

State of 2026-12-30, a pre-release for testers. The latest full version is v3.1.0. Everything of rc.2, and:

- **Lens of Truth** (100%, Glitchless 100%, Bottom of the Well) no longer splits at the compass of the well. Only the area around the item is compared now.
- **Hover Boots as adult** are now split in Any%, All Dungeons, Any% Child Shadow and Any% Forest Escape too (the picture was only in the other files).
- **Boss after boss:** if your split list has two bosses directly one after the other (for example "Shadow Medallion" then "Goron Ruby"), the second one could
  split 20 seconds after the first, in the medallion scene. It is now only looked for 40 seconds after the first; an undo ends that pause. Script and component.
- **Elgato 4K S** was not recognised as a capture card: `device: auto` skipped it and used the screen area. Found in a tester's log. Script and component.
- Five whole runs of other players (100% twice, All Dungeons, Glitchless Any%, Any% long route) were played from the video through the rules. Apart from
  the three split problems above no split came at a wrong place. Runners do not all split at the same moment: ours comes at its own, for example at the white screen
  of a boss warp and at Ganondorf's door.

## v3.2.0-rc.2 – Accuracy Update, second test version

State of 2026-12-29, a pre-release for testers. The latest full version is v3.1.0.

First whole run with rc.1 (a tester, Glitchless Any%, OBS Virtual Camera): 38 of 38 splits automatic, 60 pictures per second for all of the 4:52 hours, none
left out. Checked on the video of the run: no split at a wrong place, only Master Sword came late (see below).

Everything of rc.1, and:
- **Entrances: the last entry counts.** If a trick fails or an entrance split came too early and you go in again before the next split, the time of the split
  moves to the new entry. For the forest escape and the entrances of temples, Dodongo's Cavern, the Deku Tree, Ganon's Castle and Ganondorf's room. Items and
  bosses stay as they are. To switch it off delete `@entrance` in the rule, see `docs/rules.md`.
- **The script keeps up.** Up to 20 checks a second instead of 10 (a check took 21 ms instead of 30 ms in the test, on a slow PC it stays at 10). Start and
  splits get the moment something came on the screen, not the moment the script was sure: on average 0.03 s late in the test with the real timer (0.06 s at
  most), before 0.16 s (0.22 s at most). Both need the setting "Check the pictures in an own thread" (on by default). The last entry counts here too.
- The component looks up to 20 times a second too when it reads a window or the screen. With a capture card nothing changes (60).
- **Master Sword** splits at the same moment with every shield. With another shield on Link's back the close-up fitted too badly, and the split came with the
  next picture, up to 2.7 s later. **Ocarina of Time** has more room, its moment stays the same.

**24 more splits are automatic** (new pictures; camera and text are left out of the comparison):
- In every route that has them: Guards, Zelda's Lullaby, Fairy Ocarina, Enter Jabu-Jabu, Zora's Domain, Enter Water Temple, Enter Twinrova, Light Arrows, Boss Key in
  Ganon's Castle, Enter Bottom of the Well.
- Enter Ice Cavern (the split name needs the word "Enter") and the Boat in the Shadow Temple, at the moment it starts.
- Enter Gerudo Fortress, Enter Spirit Temple, Enter Tower and Tower (all trials and the fights in the tower done, the view of Ganondorf's door).
- Any%: also Enter Wasteland and the gate skip (the first view of the desert), and Gerudo Pass.
- **Trials Skip**: the question "Load / Cancel" and then the black loading screen. It does not matter in which room you come out.
- 100%: also Sun's Song, Lens of Truth, Ice Arrows, Enter Gerudo Proving Grounds, Epona's Song, Biggoron Sword.
- Any% Child Shadow: also Volvagia, Morpha and the Silver Gauntlets. Glitchless and 100%: also Enter Shadow Temple.
- Each one was found at the right moment in the video of at least one other run, and at no wrong place in about 65 hours of video (one picture every 10
  seconds). A whole Glitchless Any% run (33 of 33 splits from split 8 on) and a whole Any% run (20 of 20 from split 2 on) were played again from the video
  with these rules. Not played live yet.
- The old picture for "Ganon 1" could fit a wrong scene, now its edges must fit too.
- Of 3036 split names in 129 lists from the leaderboard 2738 have a rule now.
- **"Guards" splits earlier now**: at the first view of the castle courtyard. Before it waited for Zelda's Letter, more than a minute later.
- **Banc Child Fire** checked on the videos of five whole runs. Four runs (1:22:34, 1:24:41, 1:27:11, 1:29:11): 68 of 68 splits. Fifth run (1:51:50, German):
  12 of 15 splits with a rule; Exit Market and Enter Fire are fixed below, and that runner splits Bongo Bongo at the boss's death, we split at the warp.
- **Enter Fire Temple works in every language** (new picture without text, before only English and German) and comes up to 2 s earlier.
- **Exit Market: the last time you leave counts** in every Any% route. The Banc routes leave the town two times or more; before the first one was taken.
- More split names: "Haken", "Nova", "Licht", "Fire enter", "Schloß out", "Leave Town", "Ganondorf Castle".
- New single dungeons: Bottom of the Well and Gerudo Proving Grounds (`splits/dungeons/`). Start the timer by hand.

Component only:
- **Report a problem** (settings page, "More"): puts logs, `region.txt` and the rule file (also your own one from `oot26_own`) into one ZIP, a picture of the game only if you say yes. Paths and
  your Windows user name are taken out. Nothing is sent.
- The log and the settings page say how the capture card is connected (PCIe, or USB port and speed), with a hint when a USB 3 card only runs with USB 2.
- Own folder `oot26_own` next to `oot26_images` for your own pictures and rules. An update never replaces it, see `docs/setup.md`.
- The log says when the picture has not changed for 60 seconds (console off, game paused, or the picture hangs).
- Mistakes in rule files are named in the log, with the line and how to fix them.

## v3.2.0-rc.1 – Accuracy Update, test version

State of 2026-12-28, a pre-release for testers. The latest full version is v3.1.0. Tested on recordings, on the video of a whole Any% run, with a simulated
capture card and for eight minutes with a real one (Elgato 4K60 Pro MK.2: 60 pictures per second, start and Kokiri Sword right). Not tested yet: a whole
run and other capture cards.

"(card)" = only the OoT26 Autosplitter component with a capture card. The script, and window or screen capture, still look ten times a second.

**Timing**
- (card) Every picture of the capture card is looked at, 60 per second instead of 10. A picture that is only seen for 0.13 s was found 10 of 10 times,
  in 3.1.0 2 of 10.
- (card) Start, splits and the end count from the first picture that fits, also when it takes a moment to be sure or LiveSplit is busy. In the test with the
  simulated card the time was off by 2 ms at most, in 3.1.0 by about 0.16 s. Splits that wait for a long black screen (Cucco) came more than 1.5 s late before.
- (card) The start counts from the moment A is pressed. If the light of the press is not seen, the moment is worked out from what follows.
- The run ends as speedrun.com wants it, with the second blurred picture. 3.1.0 stopped 0.2 to 0.3 s too early.

**Safer against wrong splits**
- (card) A picture must be seen for about 0.1 s, a white or black screen for about 0.15 s. A short flash does not count any more.
- Rules can compare edges too (`image:0.85~0.6`), so scenes that look alike stay apart. Used for Cucco, Goron Tunic, Fairy Bow, Longshot and the Silver
  Gauntlets as a child. The Hover Boots no longer fit the Longshot.
- "Trials Skip" has no rule in Any% any more: it could only split at a wrong place.

**New splits**
- Minuet of Forest, Exit Market, Enter Dodongo's Cavern, Enter Deku Tree (new pictures `MinuetStump.png`, `MarketExitOwn.png`, `EnterDodongoOwn.png`,
  `EnterDekuOwn.png`). Of 715 split names on the leaderboard 593 have a rule now, 574 before.
- A run of Dodongo's Cavern starts by itself.
- Rules can split some time after the picture (`image+0.3`, last step only), see `docs/rules.md`.

**Log**
- (card) Once a minute: how many pictures per second the card delivers and whether all of them were looked at.
- (card) After a split: by how much the time was put back. At the end of a run: a picture that was seen too briefly is named, with how long it was seen.

- (component) The log is written in the background, so a check never waits for the disk. A check or a disk that takes long is named in the log. In the test
  with the real card one check took 1.1 s, most likely for this reason; no picture was lost.

**Still open**
- Whole runs with real capture cards, also of other makers, and with the OBS Virtual Camera.
- Leaving the graveyard again within 70 s can count as entering the Shadow Temple.
- Tricks that need several tries, and the pictures that are missing for the new routes (`docs/missing-pictures.md`).

## v3.1.0 – Routes and Dungeons Update

Tested on recordings and on the video of a whole Any% run (21 of 21 splits at the right moment, none wrong). The new routes and the single
dungeons have not been played with the autosplitter yet.

- The end (Ganon) is safer: the picture fitted for 0.13 s only, with a check every 0.1 s. A second picture of the same moment (`GanonEndOwn.png`) makes it 0.3 s and
  reaches 0.90 (0.76 needed) where the old one had 0.73 (0.72 needed). If the hit is missed all the same, the calm view after it splits about one second later
  (`GanonEndLate.png`). Both are from an own run; nothing else in the whole final fight comes closer than 0.66.

- New Any% routes from the community's route sheet (read 2026-12-24), each with a rule file and a split file: Banc Child Fire,
  Banc Tunicless, Banc BotW Tunic and Banc Bracelet (only possible on game version 1.0.0, no trials), Child Shadow (older routes
  with child dungeons) and a split file for the way with the Deku Tree first (`any-bottle-oob.lss`).
- Fix: `any--forest-escape.txt` held the wrong route. The sheet called a Banc Storage route "Forest Escape" when it was read on
  2026-12-21. Forest Escape is the standard route: both files have the same rules now, and the split file has 24 splits.
  The old file is `any--banc-tunicless.txt`; the old split file still works (15 of 15 splits with a rule).
- New Any% splits: Slingshot, Queen Gohma, Goron Tunic (new picture `GoronTunicOwn.png`, own recording), Bolero of Fire,
  Enter Forest and Enter Ganon's Castle. More names fit: Potion Shop, Enter Fire, Spirit Temple (= Twinrova), Bracelet, Golden Gloves and others.
  Of the 614 split names in the 30 Any% runs of the leaderboard with a split list, 497 have a rule now, 416 before.
- The 28 Any% runs of the YouTube channel Rick Schmidty 2 (4:18:59 to 1:38:57, read 2026-12-24) were compared as well: 566 of 680 splits have a rule.
  Added for them: "Climb" (= the door to Ganondorf), "RNG FLARE SKIP" and "RNG CRASH" (= Megaton Hammer).
- Checked on streams of the leaderboard with the comparison of the autosplitter, rebuilt for the test: Bongo Bongo with
  Banc Storage (blue light 67 to 77, 55 needed, white screen after it) and Fire Temple, Enter Ganon's Castle, Hookshot, Mirror Shield,
  Fairy Bow, Potion Shop, Goron Tunic, Bolero and Enter Forest in one to four runs each. The pictures of the Megaton Hammer do
  not fit child Link (0.46), so Banc Child Fire has an own one: `MegatonHammerChild.png` (own recording, checked on that recording only). No route was played with the autosplitter yet.
- Banc Child Fire enters the Fire Temple twice, about 90 s apart. New split name "Enter Fire 2" (or "Fire Temple 2") for the second time;
  "Enter Fire" still splits the first time. Checked with pictures of a run on Twitch.
- 100%: `100.txt` and `100.lss` follow the route of the fast runs now (Din's Fire as adult), with 46 splits, 41 of them automatic. New: Silver
  Scale, Ruto's Letter, Ocarina of Time, Goron Tunic, Bolero of Fire, Enter Fire Temple, Farore's Wind, Enter Forest Temple, Gerudo Card, Requiem of Spirit,
  Nocturne of Shadow, Silver Gauntlets and Enter Ganon's Castle (Enter Ganondorf is in the split file now). The old split file is `100-child-dins.lss` and works as before.
- 100%: checked with pictures of two runs (5:14:39 and 6:12:08) and the split names of three. 14 pictures fit, also with a mask or
  another tunic. The Hover Boots did not (0.65, 0.80 needed): the picture shows child Link, see below.
- Fix, 100%: "Child 2" got the rule of the Mirror Shield (one typo away from "Schild"), "Jabu Compass" the one of Barinade and
  "End Adult 1" could get the one of Ganon.
- New category file `glitchless-100.txt` with split file `glitchless-100.lss` (47 splits, 43 automatic), made with the split list of the first run (7:09:49).
- Glitchless Any%: names checked with the split lists of 10 runs. New: Slingshot, Goron Bracelet, Silver Scale, Goron Tunic and Enter Fire Temple. "Fire", "Water
  Temple", "Forest", "Adult Spirit", "Shadow" and the like are the end of the dungeon. Enter Forest Temple and Requiem of Spirit were too strict and
  would have been missed (0.80 of 0.85 and 0.85 of 0.88 in a run), now 0.72 with one hit and 0.82.
- Fix, Glitchless and 100%: Silver Gauntlets (0.47) and Hover Boots (0.65) never split, our pictures show Link with the wrong age. New for the Silver
  Gauntlets: `SilverGauntletsChild.png`, `SilverGauntletsChildDusk.png` and `SilverGauntletsChildNight.png` (own recordings), because the chest stands outside and one picture
  only fits at one time of day. New for the Hover Boots: `HoverBootsAdult.png` (own recording, 0.90 to 0.96 on pictures of other runs). Not played yet.
- All Dungeons: Enter Fire Temple, Enter Forest Temple and Enter Ganon's Castle have rules now.
- Fix, names that got a wrong rule: "Forest Temple" (Farore's Wind), "Shadow Temple" (1st Shadow Key), "DC Boss Door" and "Enter Ganondorf's Castle" (door to Ganondorf),
  "Enter Gerudo Fortress" (Gerudo Card) in Glitchless or All Dungeons; "Song of Storms" (Bongo Bongo) and single trials like "Forest Trial" (all trials) in every file.
- New: runs of a single dungeon (the levels on speedrun.com). 10 rule files and 10 split files in `splits/dungeons/`: Great Deku Tree, Dodongo Cavern, Lord Jabu-Jabu's Belly,
  Forest, Fire, Water, Shadow and Spirit Temple, Ganondorf's Castle and Ice Cavern. The last split comes at the white screen, about 5 to 7 seconds after the
  end of the time on speedrun.com. Not played yet.
- New: in the runs of the Forest, Fire and Shadow Temple and Ganondorf's Castle the timer starts by itself when you walk into the dungeon: loading screen, then the first view of
  the dungeon. Only while the timer stands at zero, never in other categories. It is a line of the rule file, `@start = steps`, in script and component. New pictures
  `EnterFireOwn.png` and `EnterShadowOwn.png` (own recordings). Checked with own recordings only; for the Forest Temple there was no recording. The other six dungeons are started by hand.
- Ruto's Letter needs 0.78 in 100% and Glitchless 100% as well, like in Glitchless Any% since 3.0.1.
- Silver Gauntlets of the run in issue #15 (missed with 3.0.0): fixed with the new pictures of child Link. The first version of the picture reached 0.93 on that video; the own recordings that replaced it are not checked on it.
- "Finish" is a name for the last split in every category now, next to "End" and "Ganon".
- Log: after a split by a picture it says how long the picture could be seen (`the picture was seen for about 1.3 s`), also after the last split. For a missed split the run
  summary says whether the picture was seen too short (and in how many checks) or was already there. Script and component.
- Log: when a capture card cannot be opened and the next one or the OBS Virtual Camera is read instead, it says why. Before, the reason was lost. Script and component.
- New list for everybody who wants to help: `docs/missing-pictures.md`.
- Updates keep your `region.txt`: it is not in the ZIP any more. The component or the script makes it at the first start when it is missing, with the same lines as
  before (`device: auto` and the area of the Elgato 4K Capture Utility). New guide for updates of the component and the script: `docs/setup.md`.
- Fix: when `region.txt` was deleted while LiveSplit was running, nothing was captured any more. Now the last setting counts until the file is back. Script and component.
- Fix: one damaged picture (or one held by another program) stopped everything, even the start of the timer. Now only its own splits are missing and the
  log names the file ("Image could not be read"). One rule file that could not
  be read took the rules of all others with it; not any more. Script and component.
- Fix, script: in the night when the clocks go back it would have stopped checking for an hour. In the component only the next try to open a capture card would have waited so long.
- Fix, component: with a "\" at the end of the data folder the log and the backup were written into the folder instead of next to it. When LiveSplit takes
  the component away, the capture card is given back even if the look cannot be removed.
- Fix: without write access to `oot26_images` and without a `region.txt` in it the script did not load and the component captured nothing. Now a capture card is
  looked for, as with `device: auto`. Script and component.
- Fix, component: when the check failed again and again, the settings page kept its last "Ready". Now it says that nothing is recognised.
- Fix, capture card (helper 2.6.0): a card that refused everything at the first try, for example because OBS had it, was only tried in 1080p afterwards. Now every new try
  takes 1080p and one more format, a different one each time. Tested without a real card. Script and component.
- The backup has the split files in `splits/` too, with the times LiveSplit saved into them, one folder per version. Script and component.
- The component installs updates only from a drive of this PC. A layout of somebody else could have named a folder on the network.
- `docs/setup.md` says how to go back to an older version and how to remove the component.
- Fix, look of LiveSplit: when a window has a control that does not take the look, the error could reach LiveSplit itself. Now only the look is switched off, everywhere
  and completely. Menus with a painter of their own get it back when the look is switched off. While another layout is loaded, two components cannot mix up their looks any more.

## v3.0.1 – Glitchless Fix Update

Only the rules of Glitchless Any% changed (`oot26_images/categories/glitchless-any.txt`), reported by BerryCowGamez in issue #15 with log and video.

- Fix: Bolero of Fire could be missed. The rule only knew the whole picture, and that depends on where Navi is and on the tunic: 0.73 at most in the
  reported run, 0.85 needed. Now the glowing ocarina in Link's hands counts as well (0.97 there).
- Fix: Enter Forest could be missed. The view fits only for about 0.2 seconds, but two matching checks in a row were needed. Now one is enough.
- Ruto's Letter needs 0.78 now, 0.85 before: two real runs reached only 0.86, other scenes 0.66 at most.
- Checked with pictures of the video: all three split at the right moment. Bolero of Fire does not split on 35 other recordings. No whole run with 3.0.1 yet.
- Known: Silver Gauntlets still have to be split by hand when child Link gets them. The picture shows adult Link.

## v3.0.0 – Component Update

- New: the autosplitter as a LiveSplit component, `LiveSplit.OoT26.dll`, the main version from now on. It uses the same pictures and rules as the script
  and splits at the same moments (compared picture by picture in made-up runs and own recordings). It reads the capture
  card without a second DLL and checks in its own thread. Its settings page looks like a wooden menu: the live
  game picture, a green gem when everything is fine or a simple sentence about what to do, and four switches; everything
  that is rarely needed is on a second page. The page fills the settings window and grows with it. All of LiveSplit gets
  the same look: windows and menus (on), background of the timer (off until you switch it on, because streams often make
  it transparent). The layout file stays as it is. The DLL is copied into LiveSplit by hand only once: when a newer one lies
  next to `oot26_images`, it installs it by itself for the next start of LiveSplit. The script stays; use only one of the two. Not yet played in a whole run.
- Fix, timer start: a quick press on Start right after the cursor reached it did not start the timer, and moving the cursor
  from Start to Cancel could start it by mistake. Until now the script waited until the highlighted button disappeared. Now
  it sees the press itself: the inside of the button lights up for about 0.12 s. If that moment is missed, it still starts
  when both buttons stay plain for 0.3 s. Leaving the prompt from Start does not start the timer any more. The timer starts
  about 0.1 to 0.2 s earlier than before: not before the press, but 0.05 to 0.07 s after it (it was too late until now).
  While the prompt is open, the button is checked every 0.05 s.
  Checked with a stream recording of 2026-12-22 (four presses, one of them missed and one counted twice before: now exactly
  four starts), the menus of six languages and a live test with the component (two presses, five moves from Start to
  Cancel: all right); leaving the prompt with B was only simulated.
- Fix, King Dodongo (issue #15, BerryCowGamez): the split never came. The rule waits for the blue light of the warp (blue
  minus red of at least 55), but over the brown floor of his room it only reaches 28. The rule now has its own limit,
  `warpblue:20`, in the four categories with this split. New in the rule files: a number after `warpblue`. Checked with
  the recording of the run in the report: King Dodongo now splits at the white screen; Gohma, Barinade and Volvagia as
  before. Not yet confirmed in a new run.
- Fix, Volvagia: the limit was close. The blue light only reaches 58 to 73 over his red room, 55 was needed; it is 48 now.
  Farore's Wind, which has the same white screen, reaches 46 in the Water Temple.
- Fix, Game Over: on a capture whose black is not 0 the loading screen after a death was not recognised, and the splits
  stayed paused for up to 15 seconds. It now counts from the measured black level, like the black steps of the rules.
- Fix, capture card: the picture could stop after some seconds and the card was opened again and again (seen with an Elgato
  4K60 Pro MK.2 whose driver gave wrong time stamps). In between, the example area of the screen was used, so other windows
  were compared. Now the time stamps do not matter any more (capture helper 2.5.0), a card that stops again and again is
  opened less often (after 10, 20, 40 s), and once a card has worked the example area is not used for it. An own area or
  window still is. The log says how many pictures came. Tested with a stand-in for the card; the real card ran without a
  stop, but its driver gave correct time stamps this time.
- Capture card: reading a picture costs about a fifth of the processor time (1920x1080: 5.6 instead of 28 ms, measured
  without a card; the pictures are the same to the byte). Script and component.
- Script settings: shorter texts in two groups, the explanation is in the tooltip. Saved settings stay as they are.
- Script setting "English game text only" removed: the game language has been recognised by itself since v1.4.0, in every
  language with pictures. If it was on, it is simply ignored.
- Fix: the LiveSplit window stuttered while the script was loaded (all versions with checks in their own thread). The
  window waited for every running picture check, about ten times a second for up to 50 ms. It no longer waits. Measured in
  the script engine: updates over 10 ms went from 115 to 1 in 12 seconds. The picture checks are unchanged. A layout
  that takes long to draw can still make the window lag; that is not caused by the script.
- Fix: the backup in `oot26_backup` left out the German pictures (`oot26_images/de`) since v2.9.0, so own pictures in that
  folder were not saved.
- Log: a run summary when the run ends or is reset: which splits were automatic, by hand or skipped, with time, value and
  the value needed (`almost` = up to 0.05 below it), and automatic splits that were undone.
- Log: a setup check after loading, `Setup check: OK` or a list of points to look at: no picture, only black, not 16:9,
  black border, missing images, no split name fits, "Start" or "Split" switched off. Written again when the result changes.
- Log: a second line per minute, `LiveSplit window: ... updates per second, longest standstill ... s, processor ... % of
  one core`, and a warning after half a second or more without an answer. The script only sees how often LiveSplit updates
  it: with a layout that takes long to draw this gets rare although the timer display is smooth.

## v2.10.0 – Category and Route Update (2026-12-22)

- Fix, Any% Fire Temple: the split never came in a real Any% run. The rule waited for the blue glow of the ocarina when
  the Bolero of Fire is learned, but only the Ocarina of Time glows and Any% still plays the brown Fairy Ocarina. New
  picture `BoleroFairy.png` (Link right after the song, area 600,60,500,560, threshold 0.80: own run 0.99, blue ocarina
  0.86, 37 other videos 0.57 at most). Second way if the Bolero was not seen: the area name "Fire Temple" /
  "Feuertempel", about 9 seconds later. Checked with a replay of the live run of 2026-12-21, in which the other 20
  splits came by themselves, and of the older recording with the blue ocarina. Not yet confirmed in a new run.
- Routes: a category can have several rule files, `<category>.txt` (standard route) and `<category>--<route>.txt` (for
  example `any--forest-escape.txt`). The route comes from the Run Category ("Any% Forest Escape") or by itself: the file
  that fits most split names, on a tie the one with the higher share of its own rules used, then the standard route. The
  `Rules:` log line names the route. A variable `Route` in the split file is read too, but LiveSplit deletes variables
  that speedrun.com does not know, so the shipped split file does not use it.
- First route: Any% "Forest Escape" (the current route of the Any% route sheet), `categories/any--forest-escape.txt`
  and `splits/any-forest-escape.lss` (15 splits). It has no Bolero of Fire, so its Fire Temple split uses the new
  area-name picture `FireTempleBannerBig.png` (big frame of the first visit, only `en/` and `de/`, area 609,734,461,95;
  threshold 0.75: own recordings 0.93 (English) and 0.94 (German), 34 other recordings 0.46 at most; replay splits at
  the area name in both languages). In other languages this split stays manual. In LiveSplit the route file, the timer
  start and the Kokiri Sword split worked (2026-12-22); a whole run is still to be done, also for Bongo Bongo (blue warp
  banc storage) and Twinrova (Minuet after the fight).
- Category choice by split names (no Run Category): the share of the own rules decides a tie, instead of the old rule
  that All Dungeons and 100% needed three names more. All Dungeons names without a Run Category now get
  `all-dungeons.txt` (before `glitchless-any.txt`), 100% names `100.txt` (29 of 34 instead of 28 with the Glitchless file).
- Every picture whose name ends in `Banner` or `BannerBig` counts as a picture with text (language folders). If a rule
  names one that is in no language folder, the log now says `Missing image`.
- Credits corrected (README): only `BombBag`, `DinsFire`, `ForestEscapeDummy1` to `4`, `GoronBracelet`, `PotionBottle`,
  `SariasSong`, `Slingshot` and `ZeldasLetter` come from AutoSplit-rs (checked against every version of its files);
  `GanonDoor` is made from its screenshot and mask. `FairyBow`, `Ganon`, `GoldenGauntlets`, `Hookshot`, `HoverBoots`,
  `MegatonHammer`, the four `MirrorShield` pictures and `TrialsDummy` were wrongly listed as AutoSplit-rs pictures
  since 1.3.3; they come from the project owner. Pictures unchanged. (This was version 2.9.1, withdrawn on 2026-12-21.)

## v2.9.0 – Glitchless and Language Update (2026-12-21)

- New own pictures from the project owner's clean feed (2026-12-20, English): `DinsFireOwn2.png`, `FaroresWindOwn2.png`
  (both are cuts of the held-up crystal, compared only in that area through `refAreas`, because the whole pictures look
  alike: 0.96 on each other; with the area 0.64 to 0.69 on each other against 0.88 to 0.94 on their own moment) and
  `MasterSwordOwn2.png`. Added as second pictures in the rules. Replay: all three split at their moment. The old
  `DinsFire.png` (the fairy fountain scene, 0.95, about 5 seconds before the item) is no longer used in the Din's Fire rules; the
  file stays in the folder. Din's Fire now splits at the item (replay 1:21.6).
- Ganondorf split: the white screen after the fight is now only counted after a warm picture (new rule word `warm`:
  red minus blue of the whole picture at least 25, then `white<3`); the `Ganon` picture stays as second way. Reason: the white
  after Farore's Wind in Ganon's Castle is the same white (226/228/226, 5 s) and split Ganondorf early in the replay. The
  explosion before the real white reaches 62, the cool castle before the Farore's Wind white stays below 0. Replay: the fight
  recording splits at the white, the Farore's Wind recording does not. Known: Farore's Wind in a warm (red) room would still
  pass (Fire Temple, 52). Trials Skip is not changed (it needs its picture first, 0.35 at most in the castle recording).
- Language pictures for the area name "Graveyard" (small text, lower left): `fr/`, `es/`, `ja/` and `it/GraveyardBanner.png`, made from the project owner's clean feed. Area `graveyardbanner` is now 500x116 (before 384x88): the old one cut off long words ("Cementerio") and the line with the ornament under the text. Each picture reaches 0.93 to 0.94 on its own recording and 0.58 or less on the other languages. `de` and `en` were padded with transparency to the new size (same content, not re-tested live). New: `GraveyardBannerBig.png` (the big framed area name of the first visit, own area `graveyardbannerbig`) in the same four languages, used as a further way in the Shadow Temple rule of `any.txt`/`splits.txt` (threshold 0.62; own recording 0.75 to 0.84 with a wide mask around the letters, other languages 0.47 or less). German and English pictures for the big banner are still missing.
- New picture layout: the pictures with text (`start`, `GameOver`, `GraveyardBanner`, `GraveyardBannerBig`, `TitleConfirm`) now sit in one folder per language. English (`en`) is the base and the main picture, the German ones moved to `de`. The old place (next to the item pictures) still works as German, so updating over an old install keeps working. The log names the language of the main picture. Checked: engine test (own thread and window), category test (same results as before), replays of Din's Fire and the Portuguese recording, and an old-layout copy (timer starts).
- The picture names are English now: `FriedhofBanner` and `FriedhofBannerBig` became `GraveyardBanner` and `GraveyardBannerBig` (every language folder). An own `splits.txt` that still uses the old names keeps working: the script reads them as the new names.
- Spanish (Spain, `es/`): `start.png`, `TitleConfirm.png` (0.97 on a second recording) added; the graveyard pictures scored 0.93 (small) and 0.81 (big frame) on that independent recording, French picture 0.43 at most.
- German (`de/`): `GraveyardBanner.png` rebuilt from a new recording (wide area, mask like the other languages: own 0.93) and `GraveyardBannerBig.png` added (0.77); other languages score 0.46 at most on them. Menu pictures of the Spanish and German recordings are kept in `local/research/menus` (local, not part of the release).
- Italian (`it/`): `start.png` ("Inizia") and `TitleConfirm.png` added from a new recording; the earlier graveyard pictures scored 0.94 (small) and 0.81 (big frame) on it, French 0.54 at most.
- French (`fr/`): `start.png` ("Commencer") and `TitleConfirm.png` added from a new recording; the earlier graveyard pictures scored 0.93 (small) and 0.79 (big frame) on it, other languages 0.57 at most (Italian small banner).
- Japanese (`ja/`): `start.png` and `TitleConfirm.png` added from a new recording.
- English (`en/`): `GraveyardBanner.png` rebuilt and `GraveyardBannerBig.png` added from a new recording (0.93 and 0.83 own, other languages 0.46 at most). The timer start works on that recording.
- Hookshot: new picture `HookshotOwn.png` (whole picture, 320x180, item held up) next to the small `Hookshot.png`, in the Any%, Glitchless, All Dungeons and 100% rules (`Hookshot:0.85 / HookshotOwn:0.85`). On a new recording 0.94 (old) and 0.99 (new); on 28 other recordings 0.62 and 0.59 at most.
- Removed the unused picture `BoomerangOwn.png` (no rule read it; the Boomerang split uses `Boomerang.png`).
- Any% Fire Temple: new rule "Bolero of Fire learned, then the next loading screen with the small triforce (lower right) within 90 seconds" (`BoleroGlow.png` = the blue glowing ocarina in Link's hands, `LoadingTriforce.png`, area 1570,840,80,60) instead of five black screens after the Hookshot. Replay of a new English recording splits at the loading screen (115 s); on 3 other recordings no split (most similar 0.78). The triforce lights up piece by piece, so it scores only 0.81 even on its own picture and the threshold is 0.65. Not tested in a real run; if the Bolero is not recognised this split stays manual.
- Megaton Hammer: new picture `MegatonHammerOwn.png` (whole picture, 320x180) next to the old `MegatonHammer.png` in the Any%, Glitchless, All Dungeons and 100% rules (`MegatonHammer:0.85 / MegatonHammerOwn:0.85`). On a new recording 0.95 (old) and 1.00 (new, its own source); on 27 other recordings 0.65 and 0.63 at most.
- Glitchless Any%: rules for the Requiem of Spirit (`RequiemGlow.png`: the blue glowing ocarina in Link's hands, threshold 0.88; own recording 0.98, Minuet 0.78, Bolero 0.67, others 0.67 at most) and the Silver Gauntlets (`SilverGauntletsOwn.png`, held up, 0.85; own 0.99, 5 other scenes 0.67 at most). Replay: both split at the right moment, no split on the Minuet recording or on another item scene. All 38 splits of the list now have a rule; not tested in a real run.
- Spanish (Latin America, `es-419/`): `start.png` ("Comenzar"), `TitleConfirm.png`, `GraveyardBanner.png` (0.85) and `GraveyardBannerBig.png` (0.67), from one recording. The graveyard texts read the same as in `es`.
- Portuguese (`pt/`; two recordings, with the Switch set to Portuguese, show the same text, which uses "tela inicial", so the game seems to have one Portuguese): `start.png` (button "Começar"), `TitleConfirm.png`, `GraveyardBanner.png` (0.83) and `GraveyardBannerBig.png` (0.66), all from one clean feed recording. The replay recognises "Game language recognised: Portuguese" at the save prompt. The recording did not confirm the new game, so the timer start itself is not tested in Portuguese. The German and English TitleConfirm pictures already reach 0.96 to 0.98 on the Portuguese dialog (blurred background), so that picture matters little.
- New picture `RutoLetterOwn.png` (Link holds up the bottle with the letter, from the project owner's clean feed, area cut like Din's Fire) and a rule for Glitchless Ruto's Letter. Replay: splits when the bottle is held up (7.8 s); below 0.6 on the other recordings. 36 of 38 splits automatic.
- Glitchless Any%: the Ocarina of Time split now splits by picture (`OcarinaOfTimeOwn`). In `splits/glitchless-any.lss` the split is renamed to "Ocarina of Time - Zelda" (no brackets, they are ignored) so it stays apart from the Child Dungeons split "Ocarina of Time". Own Glitchless lists must use that name for the rule to apply. Replay: splits at the scene; the picture stays below 0.7 on the other recordings. 35 of 38 splits automatic.
- 100% and All Dungeons: Master Sword, Iron Boots, Longshot and Prelude of Light (100%) and Iron Boots (All Dungeons) now split by picture, using the existing Own pictures from the Glitchless profile (not yet tested in a 100% run).
- New picture `EnterCastleOwn2.png` (the castle hall right after the loading screen, from the project owner's clean feed
  recording 2026-12-20) as second picture of the "Enter Castle" rule of the Glitchless Any% list. Replay: splits at the hall,
  best 0.41 and 0.52 on other recordings.
- Boss splits: the white screen of the warp is now only counted after the strong blue of its light beam (new rule word
  `warpblue`, blue minus red of at least 55, then `white<3`). Reason (issue #4, BerryCowGamez): the white screen after
  Farore's Wind (warping back) is as bright and as white as the boss warp and split Morpha and other bosses early.
  Measured with clean feed recordings: boss warp 100 to 120 for several seconds (55 to 73 in the red Fire Temple boss room), a blue room (Zora's Domain) 45 near the white,
  Farore's Wind in Jabu-Jabu at most 13. Replay test: the warp splits, both Farore's Wind recordings do not. Not tested
  on the tester's capture.
- Game languages: every language folder in `oot26_images` (`en`, `de`, `fr`, `es`, `it`, `nl`, `pt`, `ru`, `ja`, `zh`, `ko`,
  `pl`, `th`, also with a dash or underscore like `es-419` or `pt_br`) is compared together with the German pictures and the best one counts.
  Before only `en` was. The log names the languages found and the one recognised. The backup copies all these folders.
- Only `start.png`, `GameOver.png`, `GraveyardBanner.png` and `TitleConfirm.png` contain text; item pictures work in
  every language (except the new `SilverScale.png`, which shows the English subtitle at the bottom).
- New `SilverScale.png`: the moment the scale is held up (before: Link standing in the dark water). Whole-run scan of the Child
  Dungeons run: 0.99 at the real moment, highest value elsewhere 0.77 (threshold 0.85); replay splits at the hold-up.
- Checked: engine test (own thread on and off) and rule choice test identical to 2.8.0 apart from the new log line.
  Replay of the English graveyard recording: Shadow Temple split at the same moment with the pictures in `en` and with
  the same pictures moved to `fr` (log: "Game language recognised: French"). Same recording with the real `start.png`,
  `GameOver.png` and text pictures only in `fr` and wrong main pictures: timer start at 5:53 and Game Over 0.78 as
  with the normal pictures. "English game text only" with an extra `fr` folder: only the English pictures are used,
  same split.
- New pictures from a tester's Glitchless Any% setup (English game, 2026-12-20; the `DinsFireOwn` picture is a second
  picture of the Din's Fire rule in every category, next to the old `DinsFire.png`, either splits, threshold 0.85). In that
  run the old picture never matched (highest 0.45) and the split had to be pressed by hand. Also added without a rule
  yet (the splits stay manual): `ShadowKeyOwn`, `LongshotOwn`, `GerudoPassOwn`, `IronBootsOwn`, `FaroresWindOwn`,
  `BoleroOwn`, `MasterSwordOwn`, `OcarinaOfTimeOwn`, `BoomerangOwn`, `NocturneOwn`, `EnterForestOwn`, `PreludeOwn`,
  `EnterCastleOwn`. Checked only against the 14 stills: `DinsFireOwn` reaches 1.00 on its own still, 0.92 on the
  Farore's Wind still (same fairy fountain scene, so Farore's Wind must not come before Din's Fire while that split
  waits) and at most 0.73 on the other 12. Not tested in a whole run or in play.
- Glitchless Any%: rules for the pictures above in `categories/glitchless-any.txt`, in the order of the route: Master
  Sword, Bolero of Fire, Farore's Wind (threshold 0.90), Iron Boots, Longshot (0.88), Gerudo Card (0.90), Enter Forest
  Temple, Nocturne of Shadow, Prelude of Light, 1st Shadow Key (0.90), Enter Castle. 34 of the 38 splits are automatic
  now (before 23 incl. the Din's Fire picture that never matched); Ruto's Letter, Ocarina of Time, Requiem of Spirit
  and Silver Gauntlets stay manual. `OcarinaOfTimeOwn.png` has no rule on purpose: a Child Dungeons list has a split
  with the same name, and a list without Run Category then took the Glitchless file. Checked: rule file choice test
  (same results as before for every category and spelling, except that All Dungeons names without a Run Category fit
  24 of 24 instead of 23 of 24 here, as before the Glitchless file wins there). **Not tested** in a whole run or in
  play: the pictures are English game stills of one tester and show the English subtitle.
- Contains 2.8.2 (capture card fixes, white screen and black level fixes, new Glitchless Any% split list) and 2.8.1 (forest escape log values).
- README: new sections "Game languages" (English and German are the mainly tested languages; French, Spanish, Spanish
  (Latin America), Italian, Japanese and Portuguese are ready for Any% and get more pictures over time) and "Files in the
  folder" (where the log is), an "Updating" note, current split counts, Glitchless Any% marked as played, credits for
  the tester's pictures.
- New folder `oot26_logs` next to the script for `log.txt`, `log_previous.txt`, `_current.png` and `_start_area.png`
  (before in `oot26_images` between the pictures), so the log is easy to find. A log from the old place is moved there
  once on the first load (the last log with detection data becomes `log_previous.txt`); old preview pictures in
  `oot26_images` are deleted. If the folder cannot be created, the old place is used. Docs, issue template and the
  test tools use the new place. Checked: engine test (log in the new folder), a test with old files in `oot26_images`
  (moved, old place empty), category test unchanged.
- GitHub: the v2.8.2 release title no longer repeats the version (GitHub shows the tag next to it): now "Capture Card
  Fix Update", like 2.7.0 to 2.8.1.
- README and setup: the description no longer says "image-based" first; it explains that the script reads the video
  signal of the capture card itself (or the OBS Virtual Camera while OBS holds the card), at the same time as OBS shows
  it, and that an area of the screen or a window is only a fallback.
- Not tested in a whole run: the new rules of this version and the languages other than English and German.

## v2.8.2 – Capture Card Fix Update (2026-12-19)
Fixes issue #4: an AVerMedia Live Gamer ULTRA S GC553Pro was found but could not be started (error 0x800705AA), and the
screen area used instead did not split.
- Capture helper 2.3 (`oot26_capture.dll`): a card that refuses to start was given up after one try. The failing step
  was the start of the capture itself, which was never tried again. The helper now tries 1920x1080, then 30 fps, then a
  compressed picture (MJPG), then the same at 1280x720, then the card's own setting, each in a new graph. The log shows
  the picture it started (`card set to 1920x1080 YUY2 30 fps`).
- Capture helper: a compressed picture chosen by the helper is read through a decoder as RGB24.
- Capture helper: all tries only run on the first opening of a load. When none worked, the retries every 10 s make one
  quick try, so the screen area fallback is not slowed down. A card that worked starts at the step that worked.
- Capture helper: the log explains 0x800705AA (card used by another program such as OBS, or USB too slow).
- Script: logs the version of the capture helper and warns when `oot26_capture.dll` is older than the script (only the
  `.asl` replaced after an update).
- Script: when the card fails and the fallback is still the example area of `region.txt` (`125,56,1669,933`, Elgato 4K
  Capture Utility), the log says so. In issue #4 this area did not show the game picture (start button found 23 px
  off at 115 %, the Kokiri Sword reached 0.74 of 0.85).
- `docs/troubleshooting.md`: section for `Capture device not available`, new log lines in the table.
- Detection, rules and pictures are unchanged.
- Checked: the script compiles (every block in a stub class, Mono `mcs`, same warnings as 2.8.1); the helper compiles
  (C# 5); the version check gives the warning with the 2.2 DLL and none with 2.3; format names, card detection of the
  reported device and the step order tested. **Not tested** on Windows, in LiveSplit or with a capture card.

### v2.8.2 Fix 1 (2026-12-19)
Issue #4 again: the card worked alone, but not while OBS was open (0x800705AA on every try). A card that OBS has open
cannot be read by a second program; the picture has to come from OBS.
- Capture helper 2.4: knows whether the OBS Virtual Camera is started (OBS keeps its pictures in shared memory while
  it runs). `device: auto` reads it when no card can be read, also when `region.txt` still has the example area
  `125,56,1669,933`. An area or window of your own still wins.
- Capture helper: a virtual camera that is not started is no longer read (it shows the OBS logo). The area or window
  of `region.txt` is used until it is started, also with `device: OBS Virtual Camera`; when it is stopped while
  running, the script changes over within a second.
- Capture helper: P010 counted as a compressed picture, so the 1280x720 step chose it instead of MJPG and failed
  (0x80004005). Only MJPG, H264 and HEVC count as compressed now; formats the helper cannot read are skipped.
- Capture helper 2.4.1: the virtual camera was opened but delivered no picture (`The capture device delivers no
  picture`, first test of 2.4.0). OBS stamps its pictures with the time of the clock, and the end of the capture
  waited for that time. The virtual camera is now read without a clock.
- Script: warns when `oot26_capture.dll` is older than 2.4; with an older DLL the virtual camera is chosen as before.
- Docs and `region.txt`: OBS setup with the virtual camera, colour settings, projector window by source name.
- Checked: the helper is built with `build.ps1` on Windows (GitHub runner). Tested there: the virtual camera check
  and the card order with made-up shared memory; reading the installed OBS Virtual Camera with a stand-in for the
  picture OBS sends (2.4.0: no picture in 5 tries, 2.4.1: 5 of 5, right size and brightness; no picture and no
  opening once it is stopped). **Not tested** in LiveSplit, with a running OBS or with a capture card; the script
  change is not compiled.

### v2.8.2 Fix 2 (2026-12-19)
- White screen (`white`, the blue warp after a boss): counts from brightness 205 instead of 215. On a tester's capture
  (GC553Pro through the OBS Virtual Camera) the white of the warp after Queen Gohma stayed at 211 for five seconds, so
  the split only came at the brighter white of the cutscene after it (235), about 25 seconds late. In that log nothing
  else between the timer start and the split was brighter than 134 (the log has one value a second).
- Not tested in play. Other bright scenes of the game are not measured; a `white` split that comes too early would
  show in the log as `brightness 2xx -> SPLIT`.

### v2.8.2 Fix 3 (2026-12-19)
- Black screens on a capture whose black is not 0: the forest escape split came about 5 seconds late on a tester's
  capture (through the OBS Virtual Camera). The blue step was seen, but the black screen after it measured 7.0 and
  `black` needed below 6, so only the second way (the view out of the cave) split. The black level check already
  measures how dark the black screens of a capture get (5.8 to 7.2 there). `black` now also counts an evenly dark
  picture up to 6 above that level, `fullblack` up to 1.5 above it.
- Captures whose black screens go below 1 are checked exactly as before. The measured level needs one black screen
  of half a second after the script loaded (any loading screen while the timer runs).
- The `Black level` warning says that the steps count from the measured level.
- Not tested in play; the script change is not compiled.

### v2.8.2 Fix 4 (2026-12-19)
- `splits/glitchless-any.lss`: new split list from BerryCowGamez in the order of the route (worked out by Sora): 38
  splits instead of 25. Spellings tidied ("Ruto's Letter", "Master Sword", "Farore's Wind", "Iron Boots", "Gerudo
  Card"), no times in the file.
- `categories/glitchless-any.txt`: rules in the order of that route (Din's Fire and Morpha before the Fairy Bow) and
  a Boomerang rule with the picture of the All Dungeons route. 23 of the 38 splits are automatic; the 15 others are
  manual (songs, Ruto's Letter, Ocarina of Time, Master Sword, Farore's Wind, Iron Boots, Longshot, Gerudo Card,
  Silver Gauntlets, 1st Shadow Key, Enter Forest Temple, Enter Castle).
- Checked: the rule matching of the script rebuilt and run on the new list, on the old list of 25 (still 22
  automatic) and on the tester's own spelling (23): every automatic split gets its own rule, no new name takes the
  rule of another split. Not played.

## v2.8.1 – Forest Escape Log Update (2026-12-17)
- Log: the blue step of the forest escape now writes all three values it checks: blue minus red (needs 15), blue
  (needs 25) and blue minus green (needs 5). Before only the first was written. Reason: on a tester's setup only the
  second way (`ForestEscapeExit`) splits; replays of real escapes reached 20 to 117 for blue minus red, so a darker
  capture can stay below. With these values a log shows which part is missing. Detection and thresholds are unchanged.
- Checked: engine test (own thread on and off) and rule choice test as the 2.8.0 ZIP; replay of a made-up video
  (grey, blue, black): split at the black screen, log shows all three values. Not tested in play.

## v2.8.0 – Cleanup Update (2026-12-17)
- Run Category: the word order, brackets and the word "All" no longer matter. "Any% Glitchless" and "Any% (Glitchless)"
  use `glitchless-any.txt`, "All Child Dungeons" uses `child-dungeons.txt`. The exact name still wins over a name with
  a typo. A category that fits no file ("Any% No BOoB") still goes by the split names as before.
- All Dungeons and 100%: the Boomerang split now has a rule (`Boomerang.png` of 2.7.0); before it was manual although
  the split files contain it. All Dungeons 23 of 24 automatic, 100% 25 of 34.
- The own pictures of 2.7.0 (`KokiriSwordOwn`, `ZeldasLetterOwn`, `SariasSongOwn`, `BombBagOwn`, in 100% also
  `SlingshotOwn`) are second pictures in every category now, not only in Child Dungeons. Either picture splits.
- Documentation: the README is much shorter (features, categories table, quick start, settings). Details moved to
  `docs/setup.md`, `docs/rules.md` (with why there is one rule file per category) and `docs/troubleshooting.md`, with
  two pictures in `docs/images` from the project owner's own recording.
- Detection is unchanged.
- Tested: the engine test with and without the own thread (only the version and the rule counts differ from 2.7.0);
  rule file choice in the LiveSplit 1.8.26 engine with all six split files, the new category spellings and a Child
  Dungeons list with the project owner's names. **Not tested:** the own pictures in Any%, Glitchless, All Dungeons and
  100% runs (on the Child Dungeons recording they matched only at the right moments); the Boomerang in an All Dungeons
  or 100% run.

## v2.7.0 – 100% Profile Update (2026-12-17)
- New category profile 100%: `oot26_images/categories/100.txt` (26 rules) and `splits/100.lss` (34 splits, 24 with a
  rule). The order follows the 100% (1.0, child Din's) route of the ZSR wiki (zsr.gg/oot2026). The rules are those of
  the other profiles; no new pictures. Manual: Boomerang, Master Sword, Iron Boots, Longshot, Ice Arrows, Prelude,
  Lens of Truth, Mask of Truth, Biggoron Sword, Trials Skip.
- New split file `splits/child-dungeons-boob.lss`: 12 splits with the names of the world record with BOoB (Jabu-Jabu
  before Dodongo's Cavern). 7 with a rule; "Sword + Shield", "CMS + PSS", "Boomerang", "Silver Scale + Bug" and the
  Ocarina of Time are split by hand. Child Dungeons rules: a "Sword + Shield" split no longer takes the Kokiri Sword
  rule, "Goron Bracelet + Bomb Bag" splits at the Bomb Bag. Checked with the test model only, not in LiveSplit.
- The Chicken rule (bottle, then a black screen) also reacts to the names "CMS", "CSM" and "Storage" (Chest Minigame Storage is the same strat under another name) in `any.txt` and `splits.txt`, and the Child Dungeons rule file has it too, so "CMS + PSS" of the BOoB list is automatic. Tested with the test model only; not tested in a Child Dungeons run. No split name of the 829 lists of the route sheet contains these words.
- New pictures `Boomerang.png`, `SilverScale.png` (item held up) and second pictures `SlingshotOwn.png`, `KokiriSwordOwn.png`,
  `ZeldasLetterOwn.png`, `SariasSongOwn.png`, `BombBagOwn.png` (next to the ones of AutoSplit-rs, either splits), cut from a Child Dungeons run of the project owner (English game, 2026-12-17). Rules: Boomerang
  and Silver Scale ("Silver Scale + Bug" stays manual). With the replay tool on that recording they split within about
  0.3 s of the manual presses; not tested on other runs. The Ocarina of Time (end) stays manual: its first subtitle is thin
  text on a moving background and too weak for a picture.
- Includes the category choice fix of 2.6.1. 100% follows the same rule as All Dungeons: by split names alone it only
  counts when it fits three splits more than every smaller category file. 100% lists without their Run Category now
  get `glitchless-any.txt` (23 of 34 splits of the ready-made list).
- Detection and all other rules are unchanged.
- Tested: rule file choice in the LiveSplit 1.8.26 engine with all five split files; the engine test with and without
  the own thread; the 100% split lists of the community sheet (names only). **Not tested:** no 100% run has been
  recorded or played.

## v2.6.1 – Category Choice Fix (2026-12-16)
- Fixed: without a fitting Run Category, many Any% split lists got `all-dungeons.txt` since 2.6.0, where "Shadow Temple"
  means the end of the dungeon instead of the entrance. All Dungeons is now only chosen by split names when it fits at
  least three splits more than every other category file. Community sheet, Any% lists that would take a category file
  by names: `all-dungeons.txt` 0 (before 226), `any.txt` 302 (before 111). With the Run Category "Any%" nothing was wrong.
- Because of this, All Dungeons lists without their Run Category now get `glitchless-any.txt` (22 of 24 splits of the
  ready-made list). Set the Run Category to "All Dungeons".
- Detection and rules are unchanged.
- Tested: rule file choice in the LiveSplit 1.8.26 engine with all four split files; the engine test with and without
  the own thread. **Not tested:** a live run.

## v2.6.0 – All Dungeons Profile Update (2026-12-16)
- New category profile All Dungeons: `oot26_images/categories/all-dungeons.txt` (23 rules) and
  `splits/all-dungeons.lss` (24 splits, 22 with a rule). The order follows the All Dungeons (1.0) route of the ZSR wiki
  (zsr.gg/oot2026). Boomerang and Iron Boots are split by hand.
- Child bosses: Gohma, King Dodongo and Barinade split at the white screen when Link steps into the blue warp after the
  boss (`white`, the moment AutoSplit-rs by Torje Amundsen uses), in Child Dungeons and All Dungeons. Words: `gohma`,
  `deku tree`, `emerald`/`smaragd`; `king dodongo`, `dodongo`, `kd`, `ruby`/`rubin`; `barinade`, `jabu`,
  `sapphire`/`saphir`. "Enter ..." and "... Skip" names are left out.
- New pictures from AutoSplit-rs (Torje Amundsen, with permission): `GoronBracelet` (rule in `child-dungeons.txt`,
  `any.txt` and `splits.txt`; only the full name or "Armband", never "Goron Tunic") and `Slingshot` (rule in
  `child-dungeons.txt`, not for "Longshot"). On Torje's screenshots they reach 0.99 and 0.97; the closest other item
  picture reaches 0.79 (threshold 0.85).
- Medallions (from AutoSplit-rs, which splits them at the same white screen): "Shadow Medallion" uses the Bongo Bongo
  rule, "Spirit Medallion" the Twinrova rule, "Forest Medallion" / "Phantom Ganon" a new white-screen rule in Any%.
  Glitchless Any% and All Dungeons get all bosses: Gohma, King Dodongo, Barinade, Volvagia, Phantom Ganon, Morpha
  (with their medallions and spiritual stones). In All Dungeons "Fire / Forest / Water Temple" mean the end too.
- "Enter Ganondorf": new picture `GanonDoor` (made from Torje Amundsen's screenshot and mask of the boss door at the
  top of the tower, 1.00 on it, at most 0.36 on his other screenshots), then the black screen within 30 seconds.
- Word fixes found with the community sheet: `-megaton` in the end rule ("Megaton Hammer" fitted "ganon" with one
  typo and lost its rule in some lists), `-med` instead of `-meda` for the Shadow Temple entrance ("Shadow Med...").
- Community sheet, new right matches: Spirit Medallion 171, Shadow Medallion 76 (+7 that took the Shadow Temple
  entrance rule before), Forest Medallion / Phantom Ganon 30, Enter Ganondorf 43, Megaton Hammer 6. Glitchless file:
  22 of 25 splits with a rule (before 16), All Dungeons file 22 of 24 (before 16).
- Rule file choice without a fitting Run Category: on a tie the file with fewer rules wins (Child Dungeons names would
  otherwise take `all-dungeons.txt`).
- In this category a split named after a dungeon means its end: "Shadow Temple" uses the white screen after Bongo
  Bongo (fought as child), "Spirit Temple" the one after Twinrova, "Fire / Forest / Water Temple" the one after their boss.
- Child Dungeons: `splits/child-dungeons.lss` now follows the remake route of the ZSR wiki (Child Dungeons 1.0): Kokiri
  Sword, Queen Gohma, Zelda's Letter, Saria's Song, Bomb Bag, King Dodongo, Boomerang, Barinade, Ocarina of Time
  (9 splits, 7 with a rule since the boss rules). "Bombchus" and "Forest Escape" (N64 route) are gone from the split file; the forest escape
  rule stays in `child-dungeons.txt` for older split lists.
- Detection and all other rules are unchanged.
- Tested: rule file choice in the LiveSplit 1.8.26 engine with all four split files; the two All Dungeons split lists
  of the community sheet; the engine test with and without the own thread (same as before except rule and picture
  counts); all split lists of the community sheet against the rules before (new matches checked by name; the rest are
  lists with the same name twice, like "Trial, Trial", where the other one gets the rule now). **Not tested:** no Child Dungeons or All Dungeons run has
  been recorded or played; whether the blue warp turns the picture white enough (`white` = brightness 215 or more) and
  whether a white flash during a boss fight splits too early is unproven; the door picture is from one screenshot.

## v2.5.0 – Split Name Update (2026-12-15)
- Rules are matched to the splits in the order of the route instead of "first split that fits". A name that fits two
  rules gets the one that fits its place: "Escape" after Ganondorf is now the tower collapse (it got the forest escape
  rule before), "Ganon" as the last split the end of the run (it got the Ganondorf rule). Splits in another order
  than the rule file still get a rule that is left over, if their name fits no rule that is already used.
- New in the rule format: words with `-` keep a rule away from names that contain them (`boots | hover | -iron`).
  Used for Iron Boots, Silver Gauntlets, Master Sword, Kokiri Emerald, Bombchus, Ruto's Letter, Shadow Medallion and
  shadow keys, Deku/Hylian Shield, "Enter Castle", "Enter Ganon's Castle", "Enter Ganondorf", "Enter Trials",
  Phantom Ganon and King Dodongo (fitted "bongo" with one typo).
- Words with up to 4 letters must start a word of the split name ("end" no longer fits "Tower Ascend").
- Text in brackets and the "{Section}" of subsplits are not read for matching.
- New words: `ganondorf`, `ganon` (end), `escape` (collapse), `gauntlet` (Glitchless), `bombbag`, `grappin`,
  `marteau`, `arco`. Removed: `castle` from the collapse rule (it fitted "Enter Castle").
- Pictures, thresholds and steps of all rules are unchanged.
- Checked against about 1,200 split lists from the community personal-best sheet (names only, no recordings):
  known wrong matches like the ones above went from 587 to 0; Any% names with a rule from 3,219 to 3,328 of 5,647,
  Glitchless from 101 to 127 of 273.
- Tested: the LiveSplit 1.8.26 engine gives the same matches as the test model for 418 split names of 60 posted runs;
  rule file choice with the three split files as 2.4.0; engine test with and without the own thread as 2.4.0.
  **Not tested:** a live run with the new matching.

## v2.4.0 – Child Dungeons Profile Update (2026-12-15)
- New category profile Child Dungeons: `oot26_images/categories/child-dungeons.txt` and `splits/child-dungeons.lss`
  (8 splits). Only pictures that already exist are used: Kokiri Sword, forest escape, Zelda's Letter, Saria's Song and
  Bomb Bag. In the ready-made split file only the Kokiri Sword and the forest escape have a rule; Gohma, Bombchus,
  Boomerang, Barinade, King Dodongo and the Ocarina of Time (end of the run) are split by hand. The split list follows
  the N64 Child Dungeons route of ZeldaSpeedRuns (with glitches); no route or rules for the remake were found.
- Detection and all other rules are unchanged.
- **Not tested:** no Child Dungeons run has been recorded or played.

## v2.3.0 – Glitchless Profile Update (2026-12-15)
- New category profile Glitchless Any%: `oot26_images/categories/glitchless-any.txt` and `splits/glitchless-any.lss`
  (25 splits). 16 splits have a rule with the pictures of the Any% route, the others are split by hand. The route order
  follows the N64 Glitchless Any% route of ZeldaSpeedRuns.
- Cucco: the loading zone has to come within 60 seconds after the bottle. Without a limit a black screen 8.5 minutes
  later split (live run 2026-12-15, the trick was not hit).
- All other Any% rules are unchanged.
- Tested: rule file choice in the LiveSplit 1.8.26 engine with both split files, without a category, with a misspelled
  category and with other names; the Cucco limit with made-up videos (7 s splits, 75 s does not). **Not tested:** the
  Cucco limit in a live run; no Glitchless run has been recorded or played; pictures and
  thresholds are unproven for this route.

## v2.2.0 – Auto Capture Update (2026-12-15)
- Capture cards are found by themselves: `device: auto` (in the shipped `region.txt`, and used when the file has no
  device, area or window line). Only known capture card names are opened, never webcams; cards used in OBS come first;
  a card without a picture is skipped. The OBS Virtual Camera is chosen only without an area or window line.
- The helper DLL picks a fitting mode itself (1920x1080 before 1280x720; YUY2, NV12, then the rest) and reads NV12.
- Forest escape: after the blue view the picture has to fade to black. A bright picture that is not blue in between
  starts the rule over (live run 2026-12-14: the blue view passed several times before the real exit).
- Tested: engine test as 2.0.3; automatic choice with a 4K60 Pro MK.2 (a Cam Link 4K present); fallback without a card
  and with the old DLL; card name filter, OBS scene reading and NV12 conversion with made-up data; replays: two real
  escapes split as before, the false split clip not, a made-up "turned away" clip not, a made-up fade split.
  Live in LiveSplit: automatic card choice; forest escape after a manual start: the blue view passed many times
  without a split, the real exit split at the black screen.
  **Not tested:** later splits, other cards, a real NV12 device.

## v2.1.0 – Direct Capture Update (2026-12-14)
- Capture devices can be read directly (DirectShow, part of Windows): `device: part of the name` in `region.txt`.
  Several device lines are tried in order; an area or window line after them is the fallback. New file
  `oot26_capture.dll` next to the script (source and build script in `src/capture-helper`, no other libraries).
- Without a `device:` line everything works as in 2.0.3, and the DLL is not loaded.
- Tested: helper and script with an Elgato 4K60 Pro MK.2 (1080p, no game signal): open, read, reopen, wrong name,
  missing DLL, fallback; engine test as 2.0.3. Live in LiveSplit: timer start, restart by the Start button, Kokiri
  Sword and forest escape. **Not tested:** the later splits with direct capture, other cards, the OBS virtual camera.

## v2.0.3 – Any% Profile Update (2026-12-14)
- Rule files per category: `oot26_images/categories/any.txt` holds the Any% rules. The file is picked by the Run
  Category of the splits ("Any%"), else by the split names (at least two thirds and five or more get a rule), else
  `splits.txt` is used as before. The log line `Rules:` names the file and the reason; changing the category or the
  splits picks again. Note: with a category file, `splits.txt` is not read, so own Any% changes belong in `any.txt`.
- `splits/any.lss`: split file with the 21 Any% splits, no times.
- Problem report template for GitHub (`.github/ISSUE_TEMPLATE/problem-report.md`).
- The backup on every load also covers the category files.
- Forest escape: new rule. It splits right at the black screen after the picture has turned blue (view into the shaft;
  `blue` and `steps ; image` are new in the rule format). For camera angles without the blue view a second way splits at
  the view out of the cave after the loading screen (`ForestEscapeExit.png`, from the runner's own stream), about 3
  seconds later. `*3` (three matching checks) is new as well. Reason: the old pictures matched forest ground (0.57) and
  the dark frame of opening the menu then split (live run 2026-12-12). Real escapes had only 0.56 and 0.58.
- All other rules and thresholds are unchanged.
- Tested: LiveSplit 1.8.26 engine with a made-up run (own thread on and off, same results as 2.0.2), rule file choice
  with six made-up split lists. Replays for the forest escape: two recorded escapes of the runner (stream overlay
  painted over) and one public run split at the black screen, another public run through the second way, the recording
  of the false split does not split. Released without a live test in the game.

## v2.0.2 – Single Monitor Update (2026-12-11)
Contribution by David Krammer (pull request #3), released on the user's decision. For issue #2 (one monitor: OBS projector and LiveSplit cover
each other; automatic start not detected with a USB capture card).
- Window capture: `region.txt` can name a window (`window: Projector`, a part of its title) instead of an area of the
  screen. The window itself is read (Windows function PrintWindow with "render full content", Windows 8.1 or newer),
  so LiveSplit or any other window may cover it; it only must not be minimized. The game picture is the largest 16:9
  area in the middle of the window, as an OBS projector shows it, so nothing has to be measured and the window can be
  moved and resized. A second line `x,y,width,height` sets the game picture inside the window for other programs.
  Sizes are read in real pixels, also with Windows scaling above 100 %. LiveSplit's own windows never count.
  The log says when the window is found (with its size), missing or minimized.
- A script cannot declare Windows functions, so the nine functions of `user32.dll` that are needed are defined in
  memory when the script loads. Nothing is written to disk.
- Start button, word check: the word in the middle of the button is now cut out after the button was brought to the
  size of `start.png`. Before, the word area was rounded to whole pixels of the capture, which shifts and stretches the
  thin letters at some capture sizes. Made-up frames: word 0.62 at a 960 pixels wide capture (0.65 is needed), now
  0.95; capture widths from 640 to 1920 now give 0.88 to 1.00. A capture in which the button has the size of
  `start.png` (the 1669x933 region) is compared exactly as before.
- Start button, wider search: new script setting **Start button: also look for it a bit shifted, smaller or larger**,
  off by default. When the button is not seen at its measured place, the script looks for it up to 5 % of the picture
  width and 8 % of its height away, in sizes from 85 % to 115 % (grey picture of the button in two steps, then the
  normal comparison with the same limits 0.90 and 0.65). A place that passes is remembered until the script is
  reloaded and written to the log (`Start button found at another place than measured`). A search took about 20 ms
  when nothing is found (measured with Mono, not on Windows); it runs at most three times a second while the timer is
  not running and once a second while it runs.
- Debug mode writes the result of the wider search into the start button line every second, also with the setting
  off, so a log from a tester shows whether the button is shifted or has another size
  (`wider area: 0.97, word 0.95 at +8,-3 px, size 95x95 %`) or is not found at all (`wider area: nothing`).
- Preview: `_start_area.png` shows the place where the Start button is looked for. With Start highlighted it can
  replace `start.png` when the button looks different on a capture; its size does not matter.
- Capture problems are written to the log once with their reason (`region.txt` not set up or invalid, window missing
  or minimized), and `The game picture is captured again` afterwards. An invalid line in `region.txt` no longer gives
  `Error: FormatException`.
- Finding for the missed start in issue #2 (0.17, word 0.41), from replays of made-up frames with the unchanged
  2.0.1: a game picture that is 5 % smaller than the region gives 0.13 / 0.37, 5 % larger 0.22 / 0.36, 4 % smaller
  0.41 / 0.47; from 2 % smaller to 2 % larger the button is seen. A limited colour range gives 0.97 / 0.98 and still
  starts. So the tester's values fit a game picture of another size than the region (borders, cut edges), not other
  colours. Not confirmed on the tester's setup.
- Tested without Windows: the blocks of the script were wrapped like LiveSplit 1.8.x does it and compiled as C# 5
  with two compilers (Mono mcs and Roslyn), then run with Mono and stand-ins for LiveSplit's timer. Made-up frames (a
  save prompt with `start.png` at its measured place): with the setting on, the timer starts for game pictures from
  86 % to 114 % size, with the height alone changed by up to 8 %, and shifted by up to 80 pixels sideways and 70
  pixels up or down; also when A is pressed after half a second. No start when the cursor moves to the button below,
  on the title screen dialog and on every reference picture shown as a whole frame. A short run (start, Kokiri Sword,
  forest escape with black screen) gives the same start and splits as 2.0.1, with the own thread on and off. Window capture was
  run with a stand-in for `user32.dll`: finding the window (LiveSplit's own window and the OBS main window are
  skipped), window sizes that are not 16:9, an area inside the window, a missing and a minimized window.
- Not tested: nothing was run on Windows or in LiveSplit, and nothing with the game or a capture card. Open
  questions for the first test on Windows: does PrintWindow show the picture of an OBS projector that is covered,
  how long does it take for a large window, and does it work when OBS runs as administrator and LiveSplit does not.

## v2.0.1 – Live Run Fix Update (2026-12-10)
Fixes from the first whole live run with 2.0.0 (2026-12-10, the user's log and Twitch VOD):
- Fire Temple split 1:42 too early: the short fade (under 1 s) in the Death Mountain Crater intro was counted as the
  5th loading zone. New step option `>seconds`: `black>1.5` only counts a black screen that lasts 1.5 s without a break.
  The Fire Temple rule now uses it for all five loading zones (loading zones in the run: 3-5 s black).
- Shadow Temple not split: the "Graveyard" banner reached only 0.67 and the entrance view 0.82 (two checks in a row
  above 0.80 were needed). Thresholds now 0.62 for the banner and 0.72 for the entrance views; other area banners such
  as Kakariko scored 0.09. The time limit (`fullblack<70`) and the cancel on the title screen stay.
- Cucco not split: the rule waited for a death after the bottle (`PotionBottle, death<90, black`), but on the user's
  file there is no death after the Cucco. New rule (user's decision): `PotionBottle, black>1.5`, the first loading
  zone after the bottle (in the run 7 s after it, about 12 s before the user's own split). The bottle scored 0.93 at
  the real moment and never above 0.6 before it.
- Checked: engine test (all scenarios as before, own thread on and off), replay of a made-up video (4 long black
  screens, 1 short, 1 long: split at the 5th long one, 1.5 s in), replay of the world record run from Shadow Temple to
  Hookshot (all splits at the same moments as with 2.0.0). Released on the user's decision before a live test of these fixes.

## v2.0.0 – Own Thread Update (2026-12-09)
- Known problem: the forest escape (Escape) split can be missed; split it by hand then. A fix is planned.
- Released without a live test in the game; tested with the LiveSplit engine and replays of recorded runs.
- The log shows the script settings once and after every change, to make logs from testers easier to read.
- Black level check: while the timer runs, every black screen of at least half a second is logged with its darkness.
  If three black screens never reach 1, the log warns once that `fullblack` (and above 6 also `black`) cannot happen
  on this capture. Only evenly dark pictures count. Tested in replays: recordings measured 0.00 to 0.05 without a
  warning, copies with artificially raised black gave the warnings. Not tried live or on another capture setup.
- Pause warning: the log warns if no check happened for 1.5 s or more while the timer runs (at most every 10 s) and if
  a minute had fewer than 300 checks. The `Performance` line shows the longest pause. It does not prevent the pauses.
  Reason: in a recorded run on 2026-12-08 the Kokiri Sword split was missed during a pause of about 5 s. Tested with an
  artificially slowed copy of the script; not tried live.
- Own thread for the checks (new setting **Check the pictures in an own thread**, on by default): screen capture and
  comparison no longer run in LiveSplit's update timer, which got no turn for up to 14 s in live runs on 2026-12-08
  while the timer was running (pauses always began about 38 s after the start). Start, split and restart are handed to
  the LiveSplit window as a message, so they are not delayed either; a split only happens if LiveSplit is still on the
  split it was found for. Switched off, the script works like before. Tested: engine test scenarios 0 to 7 give the same
  results as before with the setting on and off, a new scenario checks start, split, repeated split, restart, split
  switched off and switching the setting from another thread; replay of the 2026-12-08 recording splits Kokiri Sword at
  the same frame as before. Not tried live yet.
- Split tuning from a whole recorded run (a public Switch 2 Any% run, about 1:44, English game text, game version 1.0.0 physical): every
  picture was compared with the whole video. Each one matches its real moment clearly (0.80 to 0.96), but the item
  pictures also match other item scenes up to 0.84, so the thresholds were raised: Fairy Bow 0.90, Mirror Shield 0.88,
  Hookshot, Megaton Hammer and Golden Gauntlets 0.85, Trials room 0.70, Collapse 0.70, end picture 0.72 with one check.
  Ganon 1 now also splits at the long white screen after Ganondorf (the old picture never matched in this version).
  Replay of the whole run in its own route order (Cucco and Fire Temple skipped): automatic start and all 19 other
  splits at the right moment, no wrong split. Before: Cucco, Bow, Mirror Shield and the end split at wrong moments,
  Ganon 1 never. Cucco: the death must now come within 90 seconds after the bottle (`death<90`; under a minute in the
  route). Replay of that run from the bottle (19:38) over a Game Over 1:18 h later: back to step 1 after 90 s, no split.
  The case with a death inside the 90 s was not in the recording. Only checked on this one recording: the user's own capture (German game text) may give lower values.
- Start button tolerates a capture a few pixels off: when the button looks close (0.50 or more), positions up to about
  4 pixels away are also compared and the best one counts. Reason: in a second public run (the Any% world record,
  about 1:41, English) the button reached only 0.75 at the measured place, 0.98 just 2 pixels higher, so the timer
  never started. Now it starts at the same frame as the runner's timer; gymnast's run still starts at the same frame.
- `region.txt` is read again only when the file changes, not ten times a second. The settings copies for the check
  thread are now written under the lock like everything else.
- Second whole-run replay (world record run, its route: Cucco and Fire Temple skipped, Escape moved on by hand): start
  and the 18 other automatic splits at the right moment, no wrong split; Hookshot, Hammer, Bow, Mirror Shield,
  Twinrova, Trials and the end split within 0.0 to 0.7 s of the runner's own splits. Escape was missed (0.56 once;
  the climb pictures also reach 0.51 to 0.55 at wrong places). A picture of the cave exit after the climb matched
  0.99 across both runs with no false hit above 0.63, but it comes from someone else's video and is not included.
- Test tools: the replay can skip splits a video's route does not have (`-Skip`); new `scan.ps1` lists where each
  reference picture matches over a whole video.
- German game text checked in replays of screenshot sequences from 2026-12-03 (about one picture per second): five
  walk-ins to the Shadow Temple split, going back to the title screen did not split, the Game Over screen paused the
  splits (0.84) and they became active again. The automatic start was not covered by these sequences.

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
| 2.0.0 | Released: checks in an own thread, Any% split tuning from recorded runs, black level check and pause warning in the log |
| 2.0.1 | Released: fixes from the first live run (Fire Temple counts only long black screens, Shadow Temple thresholds, Cucco without death) |
| 2.0.2 | Released: single monitor setups (window capture for an OBS projector, tolerant Start button, new debug lines). Not tested on Windows with a real OBS projector yet; issue #2 stays open until a tester confirms |
| 2.0.3 | Released: Any% profile (own rule file for Any%), new forest escape rule, ready-made split file, template for problem reports on GitHub |
| 2.0.4 and later 2.0.x | Forest escape at once for every camera angle. A complete comparison run evaluated (log and recording, with game version). Tune the remaining Any% splits, one section of the route at a time. Recognise the loading icon to tell loading zones from other black screens (may not work out) |
| 2.1.0 | Released: direct capture from capture cards and virtual cameras through a helper DLL (experimental), screen area or window as fallback |
| 2.2.0 | Released: capture cards are found automatically, safer forest escape rule |
| 2.3.0 | Released: Glitchless Any% profile (experimental, rule files per category exist since 2.0.3), Cucco time limit |
| 2.4.0 | Released: Child Dungeons profile (experimental). Load removal only if the category rules ask for it |
| 2.5.0 | Released: split name recognition in route order, words to leave names out (first planned as 2.4.1; All Dungeons moved to 2.6.0) |
| 2.6.0 | Released: All Dungeons profile (experimental), boss and medallion splits |
| 2.7.0 | Released: 100% profile (experimental), BOoB split file, own pictures for Child Dungeons |
| 2.8.0 | Released: category names in any word order, Boomerang in All Dungeons and 100%, own pictures in every category, shorter README with `docs/` |
| 2.8.1 | Released: forest escape log shows all blue values |
| 2.8.2 | Released: capture cards that refuse 1920x1080 are tried with less data (issue #4), warnings for an old DLL and the example area |
| 2.9.0 | Released: game languages (en, de, fr, es, es-419, it, ja, pt), all Glitchless Any% splits automatic, boss warp and Ganondorf checks, own log folder |
| 2.10.0 | Released: several routes per category, Any% Forest Escape route, category choice by split names reworked, Any% Fire Temple fix |
| 3.0.0 | The autosplitter as a C# LiveSplit component (DLL). Dual release: .asl and .dll, the user picks one |
| 3.1.0 | Released: routes and names for every full-game category, single dungeons, safer end of the run |
| 3.2.0 | Accuracy: look at every frame of the capture card and give start, splits and end the time of the first matching frame. Planned, not built yet |
| later 3.x | Missing pictures, automatic start and exact end for single dungeons |
| 3.7.0 | Detect the game version (console versions 1.0.0, 1.1.1, 1.1.2 and 1.1.3 exist) |
| 4.x | Further categories; All Gold Skulltulas from 4.6.0 |
| 5.0.0 | Everything for the game that is physically possible, with all capture cards |

Ideas without a version: an iPad (or other device) as display through a LiveSplit One server connection, memory
reading for the Lichii emulator (unverified), a rule for the Tower split, a Fire Temple detection that does not rely
on counting black screens, keeping your own images and settings when updating, a capture card diagnostic tool.

The plan can change. Versions can move or be merged. There are no fixed dates.
