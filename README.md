\# Ocarina of Time 2026 LiveSplit Auto Splitter v1.1.0



An image-based LiveSplit auto splitter for \*The Legend of Zelda: Ocarina of Time (2026 Remake)\*.



\## Features



\- \*\*Automatic timer start:\*\* Automatically starts the LiveSplit timer when pressing A on the highlighted Start button in the save prompt. The timer starts once the highlight disappears.

\- \*\*Automatic first split:\*\* Automatically splits when obtaining the Kokiri Sword.

\- \*\*Manual splits:\*\* All remaining splits must currently be triggered manually.



\## Supported setups



\- Tested with the Elgato 4K Capture Utility on Nintendo Switch 2.

\- Tested at 1920×1080 resolution on a primary monitor.

\- Start button detection has only been tested with the German in-game text.

\- Other languages, capture software and emulators are currently untested.



\## Requirements



\- Windows

\- LiveSplit

\- The \*\*Scriptable Auto Splitter\*\* component in your LiveSplit layout.



\## Installation



1\. Download the ZIP archive from the latest \[GitHub release](../../releases).

2\. Extract it into its own folder.

3\. Keep `oot26\_autosplitter.asl` and the `oot26\_images` folder next to each other.

4\. Open LiveSplit and navigate to \*\*Edit Layout → Scriptable Auto Splitter\*\*.

5\. Select `oot26\_autosplitter.asl` and click \*\*OK\*\*.



\### Screen region configuration



The file `oot26\_images/region.txt` defines the screen area used for image detection in the format:



`x,y,width,height`



The included configuration is preset for a maximized Elgato 4K Capture Utility window on a 1920×1080 primary monitor:



`125,56,1669,933`



If your setup differs, adjust these values accordingly.



To verify your capture region:



1\. Enable \*\*Save preview image\*\* in the script settings.

2\. Start the timer.

3\. Open `oot26\_images/\_current.png`.

4\. Check that only the game image is visible.

5\. Disable the preview option when finished.



Screen resolution, window position and display scaling may affect the capture region. Always verify the preview before using the auto splitter.



\## Privacy



\- Only the screen area specified in `region.txt` is captured.

\- Screen capture is performed while the timer is running (for the first split), while the timer is stopped (to detect the Start button), and when preview mode is enabled.

\- `\_current.png` is only saved while preview mode is enabled.

\- The preview image is deleted when preview mode is disabled or the script is reloaded.

\- Keep the game window in the foreground. Otherwise, other windows within the configured capture area may be captured.

\- `log.txt` contains no local file paths and is cleared on every script load.

\- The script does not send any data over the network.



Before sharing files from `oot26\_images`, make sure they only contain game footage.



\## Start button detection



`start.png` is a reference image of the highlighted Start button, captured using the included Elgato preset.



If you change your capture region or use a different capture setup, the button position may change and automatic start detection may no longer work.



\## Custom reference images



If the included reference images do not match your setup, you can replace:



\- `oot26\_images/kokirisword.png`

\- `oot26\_images/start.png`



To create your own Kokiri Sword reference image:



1\. Delete the existing `kokirisword.png`.

2\. Start the timer.

3\. Manually trigger the first split when obtaining the Kokiri Sword.



The script will generate a new reference image for future detection.



\## Updating



Extracting a new release may overwrite your customized reference images and screen region configuration:



\- `kokirisword.png`

\- `start.png`

\- `region.txt`



Back up your customized files before updating.



\## Troubleshooting



The file `oot26\_images/log.txt` contains:



\- Script version information.

\- Image similarity values (required threshold: `0.90`).

\- Errors and diagnostic information.



\## License



This project is licensed under the \[MIT License](LICENSE).

