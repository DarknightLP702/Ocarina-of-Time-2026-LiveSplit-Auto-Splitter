// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;

namespace OoT26
{
    // region.txt: what is captured. An area of the screen (x,y,width,height), or "window: part of a window title" to
    // capture that window itself (an optional second line x,y,width,height is then the game picture inside it), and
    // "device:" lines for capture cards. The same file as for the script
    public sealed class RegionFile
    {
        // Not in the ZIP: extracting a new release must never replace the file of the user. Made when it is missing
        private static readonly string[] template =
        {
            "# Without a line without '#' a capture card is looked for by itself (webcams are never opened).",
            "# Area of the game picture on your screen: x,y,width,height",
            "# Examples for a 1920x1080 primary monitor, window maximized:",
            "#   Elgato 4K Capture Utility:  125,56,1669,933",
            "#   Lichii:                     114,56,1691,951",
            "#   Fullscreen game:            0,0,1920,1080",
            "#   OBS fullscreen projector on a second 1920x1080 monitor right of the primary: 1920,0,1920,1080",
            "# One monitor only: capture a window instead of an area of the screen. Other windows (LiveSplit too)",
            "# may then cover it; it only must not be minimized. Write a part of its title after \"window:\".",
            "#   OBS windowed projector:     window: Projector   (or the name of the source, in any OBS language)",
            "# The game picture is the largest 16:9 area in the middle of the window, as OBS shows it. For other",
            "# windows add a second line x,y,width,height: the game picture inside the window (without title bar).",
            "# Capture card without any window: write a part of its name after \"device:\". Several device lines are",
            "# tried in order, an area or window after them is used when no device works. While OBS has the card, no",
            "# other program can read it: start the Virtual Camera in OBS (Output Type: Source, your game capture).",
            "# \"auto\" then reads it, unless an own area or window is set here.",
            "#   device: auto",
            "#   device: Game Capture 4K60",
            "#   device: OBS Virtual Camera",
            "# The card is looked for by itself. The area below is only used when no card can be read (Elgato 4K",
            "# Capture Utility, maximized): change it if your game is shown elsewhere.",
            "device: auto",
            "125,56,1669,933"
        };

        private readonly string file;
        private readonly List<string> devices = new List<string>();
        private DateTime stamp = DateTime.MinValue;

        public RegionFile(string folder)
        {
            file = Path.Combine(folder, "region.txt");
        }

        public string Window { get; private set; }            // null = an area of the screen
        public Rectangle Area { get; private set; }           // empty = not set
        public List<string> Devices { get { return devices; } }   // "device:" lines, tried in this order
        public string Problem { get; private set; }           // why the file is invalid, null = it is fine

        public void CreateIfMissing()
        {
            if (File.Exists(file)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllLines(file, template);
        }

        // Read again only when the file changes (not ten times a second). A file that cannot be read throws: it is
        // read again on the next check. While it is missing (deleted, or an editor is replacing it), the last one counts
        public bool ReadIfChanged()
        {
            if (stamp != DateTime.MinValue && !File.Exists(file)) return false;
            DateTime now = File.GetLastWriteTimeUtc(file);
            if (now == stamp) return false;
            Read();
            stamp = now;
            return true;
        }

        public string Read()
        {
            devices.Clear();
            bool areaDone = false;
            string window = null;
            Rectangle rect = Rectangle.Empty;
            string problem = null;
            // Missing and it could not be made (folder without write access): the same as an empty file, a capture card is looked for
            foreach (string raw in File.Exists(file) ? File.ReadAllLines(file) : new string[0])
            {
                string line = raw.Trim();
                if (line == "" || line.StartsWith("#")) continue;
                Match device = Regex.Match(line, @"^device\s*[:=](.*)$", RegexOptions.IgnoreCase);
                if (device.Success)
                {
                    if (device.Groups[1].Value.Trim() != "") devices.Add(device.Groups[1].Value.Trim());
                    continue;
                }
                if (areaDone) continue;   // only the first area counts
                Match named = Regex.Match(line, @"^window\s*[:=](.*)$", RegexOptions.IgnoreCase);
                if (named.Success && window == null)
                {
                    window = named.Groups[1].Value.Trim();
                    if (window == "")
                    {
                        problem = "region.txt is invalid: write a part of the window title after \"window:\"";
                        break;
                    }
                    continue;   // the game picture inside the window may follow
                }
                string[] p = line.Split(',');
                int x = 0, y = 0, w = 0, h = 0;
                if (p.Length != 4 || !int.TryParse(p[0].Trim(), out x) || !int.TryParse(p[1].Trim(), out y)
                    || !int.TryParse(p[2].Trim(), out w) || !int.TryParse(p[3].Trim(), out h) || w <= 0 || h <= 0)
                    problem = "region.txt is invalid: expected x,y,width,height with whole numbers, width and height above 0";
                else if (window != null && (x < 0 || y < 0))
                    problem = "region.txt is invalid: x and y inside a window cannot be below 0";
                else rect = new Rectangle(x, y, w, h);
                areaDone = true;
                if (problem != null) break;
            }
            Window = problem == null ? window : null;
            Area = problem == null ? rect : Rectangle.Empty;
            // Nothing is set up: look for a capture card
            if (problem == null && devices.Count == 0 && window == null && rect.IsEmpty) devices.Add("auto");
            Problem = problem;
            return problem;
        }
    }
}
