# Ocarina of Time 2026 LiveSplit Auto Splitter

Image-based LiveSplit autosplitter for The Legend of Zelda: Ocarina of Time (2026 remake).

## Features
- Automatic split at the Kokiri Sword (first split). All other splits are still manual.
- Works from the picture on your screen, currently with the Elgato 4K Capture Utility.

## Supported setups
Tested only with the **Elgato 4K Capture Utility** (Nintendo Switch 2) on a 1920x1080 primary monitor.
Other capture software and emulators are untested.

## Requirements
Windows and LiveSplit with the "Scriptable Auto Splitter" component in your layout.

## Installation
1. Download the ZIP of the latest release (see [Releases](https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/releases)) and extract it into its own folder.
   Keep the script and the `oot26_images` folder next to each other.
2. In LiveSplit: Edit Layout > Scriptable Auto Splitter > select `oot26_autosplitter.asl` > OK.
3. `oot26_images/region.txt` sets the screen area of the game picture (`x,y,width,height`). It is
   preset for the maximized Elgato 4K Capture Utility on a 1920x1080 primary monitor
   (`125,56,1669,933`). For any other setup, change that line.

4. To check the area, enable **Save preview image** in the script settings, start the timer
   and open `oot26_images/_current.png`: only the game should be visible. Then disable it again.

Your screen size, window position or scaling may differ from this example, so always check the preview.

## Privacy
- Only the area in `region.txt` is read. Check it before your first run.
- The screen is only read while the timer is running: during the first split, or while the preview is enabled.
  Without a reference image, your manual first split saves one.
- `_current.png` is only saved while the preview is enabled and the timer is running.
  It is deleted when you disable the preview or reload the script.
- Keep the game window in front while the timer runs, otherwise other windows in that area are captured.
- `log.txt` contains no local file paths and starts fresh on every load.
- The script sends nothing over the network.
- Before sharing files from `oot26_images`, check that images show only the game.

## Your own reference image
If the included image does not match your setup, delete `oot26_images/kokirisword.png`,
start the timer and split manually once when you get the Kokiri Sword.

## Updating
Extracting a new release overwrites `kokirisword.png` and `region.txt`. Back up your own files first.

## Troubleshooting
`oot26_images/log.txt` shows the version, similarity (required: 0.90) and errors.

## License
[MIT](LICENSE)
