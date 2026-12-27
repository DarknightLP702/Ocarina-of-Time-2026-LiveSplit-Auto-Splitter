// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

namespace OoT26
{
    // Picture of a window, taken from the window itself and not from the screen: it does not matter what covers it.
    // PrintWindow with "render full content" (Windows 8.1 and newer) also works for windows drawn by the graphics
    // card, like an OBS projector. A minimized window has no picture
    public sealed class WindowCapture
    {
        private readonly ILog log;
        private readonly uint own = (uint)Process.GetCurrentProcess().Id;
        private IntPtr windowHandle = IntPtr.Zero;
        private DateTime nextWindowSearch = DateTime.MinValue;
        private string windowSeen = "";   // size of the window as last written to the log
        private DateTime nextWindowLog = DateTime.MinValue;
        private bool dpiCalls = true;     // false once Windows turned out to be too old for them

        public WindowCapture(ILog log)
        {
            this.log = log;
        }

        // region.txt has changed: search the window again
        public void Reset()
        {
            windowHandle = IntPtr.Zero;
            nextWindowSearch = DateTime.MinValue;
        }

        // title: part of the window title. area: the game picture inside the window, empty = found by itself.
        // null = no picture, then problem says why
        public Bitmap Grab(string title, Rectangle area, out string problem)
        {
            if (windowHandle != IntPtr.Zero && !IsWindow(windowHandle)) windowHandle = IntPtr.Zero;   // window closed
            if (windowHandle == IntPtr.Zero)
            {
                if (DateTime.UtcNow >= nextWindowSearch)
                {
                    nextWindowSearch = DateTime.UtcNow.AddSeconds(1);
                    windowHandle = Find(title);
                    windowSeen = "";
                }
                if (windowHandle == IntPtr.Zero)
                {
                    problem = "No window with \"" + title + "\" in its title: open it (see region.txt). Waiting for it";
                    return null;
                }
            }
            if (IsIconic(windowHandle))
            {
                problem = "The window \"" + title + "\" is minimized: nothing can be captured. Restore it; other windows may cover it";
                return null;
            }

            // Sizes in real pixels, also with Windows scaling above 100 % (Windows 10 1607 and newer; older: as before)
            IntPtr oldDpi = IntPtr.Zero;
            if (dpiCalls)
            {
                try
                {
                    oldDpi = SetThreadDpiAwarenessContext(new IntPtr(-4));
                    if (oldDpi == IntPtr.Zero) oldDpi = SetThreadDpiAwarenessContext(new IntPtr(-3));
                }
                catch (Exception) { dpiCalls = false; }
            }
            try
            {
                return Print(title, area, out problem);
            }
            finally
            {
                if (oldDpi != IntPtr.Zero)
                {
                    try { SetThreadDpiAwarenessContext(oldDpi); }
                    catch (Exception) { }
                }
            }
        }

        private Bitmap Print(string title, Rectangle area, out string problem)
        {
            int[] outer = new int[4];    // left, top, right, bottom on the screen, with title bar and borders
            int[] inner = new int[4];    // 0, 0, width, height of the content
            int[] origin = new int[2];   // where the content starts on the screen
            if (!GetWindowRect(windowHandle, outer) || !GetClientRect(windowHandle, inner)
                || !ClientToScreen(windowHandle, origin) || inner[2] <= 0 || inner[3] <= 0
                || outer[2] - outer[0] <= 0 || outer[3] - outer[1] <= 0)
            {
                problem = "The window \"" + title + "\" has no visible content";
                return null;
            }
            Rectangle content = new Rectangle(origin[0] - outer[0], origin[1] - outer[1], inner[2], inner[3]);

            // Game picture inside the content: as set in region.txt, or the largest 16:9 area in the middle
            // (an OBS projector shows its picture as large as it fits, centred)
            Rectangle picture = area;
            if (picture.IsEmpty)
            {
                int w = content.Width, h = (int)Math.Round(content.Width * 9.0 / 16.0);
                if (h > content.Height)
                {
                    h = content.Height;
                    w = (int)Math.Round(content.Height * 16.0 / 9.0);
                }
                picture = new Rectangle((content.Width - w) / 2, (content.Height - h) / 2, w, h);
            }
            else if (picture.Right > content.Width || picture.Bottom > content.Height)
            {
                problem = string.Format("The area in region.txt does not fit into the window \"{0}\" (its content is {1}x{2})",
                    title, content.Width, content.Height);
                return null;
            }
            picture.Offset(content.Location);

            using (Bitmap whole = new Bitmap(outer[2] - outer[0], outer[3] - outer[1], PixelFormat.Format32bppRgb))
            {
                bool printed;
                using (Graphics g = Graphics.FromImage(whole))
                {
                    IntPtr dc = g.GetHdc();
                    try { printed = PrintWindow(windowHandle, dc, 2); }   // 2 = PW_RENDERFULLCONTENT
                    finally { g.ReleaseHdc(dc); }
                }
                picture.Intersect(new Rectangle(0, 0, whole.Width, whole.Height));
                if (!printed || picture.Width <= 0 || picture.Height <= 0)
                {
                    problem = "The window \"" + title + "\" could not be captured";
                    return null;
                }
                string seen = string.Format("content {0}x{1}, game picture {2},{3},{4},{5}", content.Width, content.Height,
                    picture.X - content.X, picture.Y - content.Y, picture.Width, picture.Height);
                if (seen != windowSeen && DateTime.UtcNow >= nextWindowLog)   // not ten lines a second while it is resized
                {
                    windowSeen = seen;
                    nextWindowLog = DateTime.UtcNow.AddSeconds(2);
                    log.Write("Window \"" + title + "\" found: " + seen + " (check the preview)");
                }
                problem = null;
                return whole.Clone(picture, PixelFormat.Format24bppRgb);
            }
        }

        // The first visible window whose title contains the text (LiveSplit's own windows never count). A window that
        // is not minimized is preferred
        private IntPtr Find(string part)
        {
            IntPtr minimized = IntPtr.Zero;
            IntPtr handle = IntPtr.Zero;
            for (int n = 0; n < 5000; n++)
            {
                handle = FindWindowEx(IntPtr.Zero, handle, null, null);   // next top-level window
                if (handle == IntPtr.Zero) break;
                if (!IsWindowVisible(handle)) continue;
                StringBuilder title = new StringBuilder(512);
                GetWindowText(handle, title, title.Capacity);
                if (title.ToString().IndexOf(part, StringComparison.OrdinalIgnoreCase) < 0) continue;
                uint[] process = new uint[1];
                GetWindowThreadProcessId(handle, process);
                if (process[0] == own) continue;
                if (!IsIconic(handle)) return handle;
                if (minimized == IntPtr.Zero) minimized = handle;
            }
            return minimized;
        }

        [DllImport("user32.dll", EntryPoint = "FindWindowExW", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string title);

        [DllImport("user32.dll", EntryPoint = "GetWindowTextW", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr window, StringBuilder text, int capacity);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, uint[] process);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr window, int[] rect);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr window, int[] rect);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr window, int[] point);

        [DllImport("user32.dll")]
        private static extern bool PrintWindow(IntPtr window, IntPtr dc, uint flags);

        [DllImport("user32.dll")]
        private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    }
}
