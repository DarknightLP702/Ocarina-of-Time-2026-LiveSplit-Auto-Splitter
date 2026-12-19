# Setup

`oot26_images/region.txt` says where the game picture comes from. Lines starting with `#` are notes. There are three
ways; the release uses the first one with the second as fallback:

```
device: auto
125,56,1669,933
```

After every change: tick **Save preview image** in the script settings, open `oot26_images/_current.png` and check
that it shows only the game (no borders, no other windows). Then untick it again.

![Preview check: only the game picture](images/preview-check.jpg)

## 1. Capture card, read directly (recommended)
`device: auto` finds the card by itself. Nothing has to be visible on the screen and nothing has to be measured. It
needs `oot26_capture.dll` next to the `.asl` (it is in the ZIP; it is not a LiveSplit component, do not put it into
`Components`).

- Only devices whose name shows that they are capture cards are opened (Game Capture, Cam Link, Live Gamer, Ripsaw,
  Magewell, "USB Video" HDMI sticks, ...), **never webcams**. Cards that OBS uses on this PC come first.
- To pick a card, or if yours is not found: `device: part of its name`, for example `device: Game Capture 4K60`.
  Several `device:` lines are tried in order. The log lists all video devices when nothing fits.
- **With OBS:** while OBS has the card open, most cards cannot be read by a second program (see below). Start the
  **Virtual Camera** in OBS: next to **Start Virtual Camera** click the gear, **Output Type: Source**, and choose your
  game capture, so that no layout, webcam or alert is in the picture. `device: auto` then reads the virtual camera
  when the card cannot be read. OBS can start it by itself with the launch parameter `--startvirtualcam`.
- The OBS Virtual Camera is picked by itself only while it is started in OBS, and only when `region.txt` has no area
  or `window:` line of your own (none, or still the example `125,56,1669,933`). With your own area or window, name
  it: `device: OBS Virtual Camera`. While it is not started, the area or window is used.
- For the virtual camera keep the OBS defaults in **Settings > Advanced > Video**: Color Space **Rec. 709**, Color
  Range **Limited**. Other values change brightness and colours of the picture the script gets.
- A Cam Link with your face camera counts as a capture card too: then name your game card with `device:`.
- Not every card can be read by two programs at once. If your capture program stays black after LiveSplit loaded the
  script, remove the `device:` line and use an area of the screen.

Tested with an Elgato Game Capture 4K60 Pro MK.2. The source of the DLL is in `src/capture-helper`.

## 2. An area of the screen
`x,y,width,height` of the game picture on your screen, in pixels:

| Setup | Line |
|---|---|
| Elgato 4K Capture Utility, maximized, 1920x1080 primary monitor | `125,56,1669,933` |
| Lichii, maximized, 1920x1080 | `114,56,1691,951` |
| Game in fullscreen, 1920x1080 | `0,0,1920,1080` |
| OBS fullscreen projector on a second 1920x1080 monitor right of the primary | `1920,0,1920,1080` |

The game window must stay in front: other windows in that area are captured too. Windows scaling other than 100 % or
another window position change the numbers, so always check the preview.

**OBS:** right-click the game capture source > **Fullscreen Projector** on a monitor you can keep free, and use the
area of that monitor.

## 3. A window (one monitor)
With one monitor, the script can read one window itself. LiveSplit or other windows may then cover it; it only must
not be minimized.

1. In OBS, right-click the game capture source > **Windowed Projector**. About 960x540 is a good size.
2. Replace the line with the numbers by a part of the window title:
   ```
   window: Projector
   ```
   In the German OBS: `window: Projektor`. In any language the name of the source works too, for example
   `window: Game Capture` (OBS calls the window "Projector - Source: Game Capture"). Case does not matter;
   LiveSplit's own windows never count.
3. Check the preview.

The game picture is the largest 16:9 area in the middle of the window, as an OBS projector shows it, so the window may
be moved or resized. For another program, add a second line with the game picture inside the window, counted from the
top left corner of the window content: `20,60,1280,720`.

Not tested on Windows with OBS yet. If the preview stays black, use an area of the screen and please report it.

## English game text
German and English are recognised automatically: pictures in `oot26_images/en` are compared together with the German
ones and the better one counts. Leave **English game text only** off normally.

## Own reference pictures
If a picture does not match your capture, replace the PNG with your own picture of the same moment (`_current.png`
is a good source) and keep the file name. The size does not matter.

For the Start button, `_start_area.png` is saved next to `_current.png` while the preview is on. With the save prompt
open and Start highlighted, it shows your button: copy it over `start.png` if your button looks different.

## Updating
Extracting a new release overwrites the files in `oot26_images` (pictures, rule files, `region.txt`). On every load
the script copies your pictures, rule files and `region.txt` to `oot26_backup/<version>` next to the script, so you can
copy your own files back from the older version folder. Your own `region.txt` line is the one you usually need back.
