// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace OoT26
{
    // The picture of the game, as region.txt says: from a capture device, a window or an area of the screen.
    // Used by one background thread
    public sealed class Capture : IDisposable
    {
        // A new region.txt has this area (Elgato 4K Capture Utility) below "device: auto"
        private static readonly Rectangle exampleArea = new Rectangle(125, 56, 1669, 933);

        private readonly ILog log;
        private readonly RegionFile region;
        private readonly WindowCapture window;
        private readonly DeviceCapture device;
        private readonly Borders borders;
        private string deviceNoteLogged;   // fallback message as last written to the log
        private bool disposed;

        public Capture(string dataFolder, ILog log)
        {
            this.log = log;
            region = new RegionFile(dataFolder);
            window = new WindowCapture(log);
            device = new DeviceCapture(log);
            borders = new Borders(log);
            try { region.CreateIfMissing(); }
            catch (Exception e) { log.Write("region.txt could not be created: " + e.GetType().Name); }
            CheckRegion();
        }

        // Why the last Grab gave no picture, null = it was fine
        public string Problem { get; private set; }

        // For the settings page: where the last picture comes from
        public string Source { get; private set; }

        // The device the last picture came from, null = it came from the screen or a window, or there was none
        public CaptureDevice Live { get; private set; }

        // A device is wanted but does not work, and the area is still the example: it rarely shows the game
        public bool ExampleUsed { get; private set; }

        // What to do about the connection of the capture card, null = nothing
        public string ConnectionPoint { get { return device.Point; } }

        // Check region.txt once and explain problems in the log
        private void CheckRegion()
        {
            try
            {
                string problem = region.Read();
                string areaWindow = region.Window;
                Rectangle area = region.Area;
                int devices = region.Devices.Count;
                if (problem != null)
                {
                    log.Write(problem);
                    Problem = problem;
                }
                else if (devices > 0 && areaWindow == null && area.IsEmpty) { }   // only devices: see below
                else if (areaWindow != null)
                {
                    log.Write("Capture window: title contains \"" + areaWindow + "\", game picture: " + (area.IsEmpty
                        ? "largest 16:9 area in the middle of the window"
                        : string.Format("{0},{1},{2},{3} inside the window", area.X, area.Y, area.Width, area.Height)));
                }
                else if (!area.IsEmpty)
                {
                    log.Write(string.Format("Capture region: {0},{1},{2},{3}", area.X, area.Y, area.Width, area.Height));
                    if (!SystemInformation.VirtualScreen.Contains(area))
                        log.Write("Warning: region.txt reaches outside the screens (or Windows scaling is not 100%): check the preview");
                }
                if (problem == null && devices > 0)
                    log.Write("Capture device from region.txt (\"auto\" = found by itself): "
                        + string.Join(", then ", region.Devices.ToArray())
                        + (areaWindow != null || !area.IsEmpty ? " (the area or window is used when no device works)" : ""));
                if (problem == null && !area.IsEmpty && Math.Abs((double)area.Width / area.Height - 16.0 / 9.0) > 0.09)
                    log.Write("Warning: the region is not 16:9, it may include borders: check the preview");
            }
            catch (Exception e) { log.Write("region.txt could not be checked: " + e.GetType().Name); }
        }

        // The game inside of a black border that was found, empty = the whole picture is the game
        public Rectangle Inner { get { return borders.Inner; } }

        // The caller disposes the picture. null = no picture, then Problem says why. A screen copy that fails (locked
        // PC) throws, and so does a region.txt that cannot be read
        public Bitmap Grab()
        {
            return borders.Cut(GrabWhole(), Clock.Now);
        }

        private Bitmap GrabWhole()
        {
            Live = null;
            if (disposed)
            {
                Problem = "The capture is closed";
                return null;
            }
            if (region.ReadIfChanged())
            {
                window.Reset();
                device.Reset();
            }
            if (region.Problem != null)
            {
                Problem = region.Problem;
                return null;
            }
            string areaWindow = region.Window;
            Rectangle area = region.Area;
            ExampleUsed = false;
            if (region.Devices.Count > 0)
            {
                bool ownFallback = areaWindow != null || !(area.IsEmpty || area == exampleArea);
                Bitmap picture = device.Grab(region.Devices, ownFallback);
                if (picture != null)
                {
                    Problem = null;
                    deviceNoteLogged = null;
                    Source = device.Name;
                    Live = device.Device;
                    return picture;
                }
                // A device that has worked and stops: the example area would only show other windows
                bool example = areaWindow == null && area == exampleArea;
                if (areaWindow == null && area.IsEmpty || example && device.Worked)
                {
                    Problem = device.Note;
                    return null;
                }
                ExampleUsed = example;
                LogFallback(areaWindow, area);
            }
            if (areaWindow != null)
            {
                string why;
                Bitmap picture = window.Grab(areaWindow, area, out why);
                Problem = why;
                Source = "window";
                return picture;
            }
            if (area.IsEmpty)
            {
                // not configured: capture nothing
                Problem = "region.txt is not set up: add a line x,y,width,height (or window: part of a window title)";
                return null;
            }
            Problem = null;
            Source = "area of the screen";
            return CopyScreen(area);
        }

        // A fallback is configured: say once that it is used (without it, the reason goes to Problem)
        private void LogFallback(string areaWindow, Rectangle area)
        {
            string note = device.Note;
            if (note == null || note == deviceNoteLogged) return;
            deviceNoteLogged = note;
            log.Write(note + ": using the " + (areaWindow != null ? "window" : "screen area") + " from region.txt");
            // A new region.txt has this area for the Elgato 4K Capture Utility below "device: auto". With another
            // program (or an OBS projector) it does not show the game picture, and nothing splits
            if (areaWindow == null && area == exampleArea)
                log.Write("Warning: 125,56,1669,933 is the example area of region.txt (Elgato 4K Capture Utility, maximized,"
                    + " 1920x1080). If the game picture is shown elsewhere, write its area into region.txt and check"
                    + " _current.png (setting \"Save preview image\"). With OBS: start its Virtual Camera (Output Type:"
                    + " Source, the game capture), it is then read instead of the card");
        }

        private static Bitmap CopyScreen(Rectangle r)
        {
            Bitmap shot = new Bitmap(r.Width, r.Height, PixelFormat.Format24bppRgb);
            try
            {
                using (Graphics g = Graphics.FromImage(shot))
                {
                    g.CopyFromScreen(r.Location, Point.Empty, r.Size);
                }
            }
            catch (Exception)
            {
                shot.Dispose();   // capture fails ten times a second while the PC is locked: free the memory
                throw;
            }
            return shot;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            device.Dispose();
        }
    }
}
