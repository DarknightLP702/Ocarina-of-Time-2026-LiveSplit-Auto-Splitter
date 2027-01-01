// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace OoT26
{
    // A black border around the whole game picture (screen size of the console below 100 %, a source in OBS that is a bit too
    // small): all pictures would be compared a bit shifted. It is found by itself and cut off.
    // Careful on purpose: black on all four sides, as wide left as right and above as below, the rest 16:9, in 30 bright pictures that
    // differ, and with a sharp edge. Used by the check thread
    public sealed class Borders
    {
        private const int Dark = 24, Lit = 60;      // brightest colour of a pixel: border, and game picture right next to it
        private const int Pictures = 30, Sharp = 3, GiveUp = 90;
        private const double Least = 0.005, Most = 0.10;   // width of one side, in parts of the picture

        private readonly ILog log;
        private Size size;
        private DateTime next;
        private int count, wrong;
        private readonly int[] least = new int[4], sharp = new int[4];   // left, right, top, bottom
        private byte[] last;

        public Borders(ILog log) { this.log = log; }

        // The game picture inside of the border, empty = no border
        public Rectangle Inner { get; private set; }

        // The picture without its border. A new picture replaces "shot", which is disposed then
        public Bitmap Cut(Bitmap shot, DateTime now)
        {
            if (shot == null) return null;
            if (shot.Size != size)
            {
                size = shot.Size;
                Inner = Rectangle.Empty;
                Restart();
            }
            if (now >= next || next > now.AddSeconds(2))
            {
                next = now.AddSeconds(1);
                Look(shot);
            }
            if (Inner.IsEmpty) return shot;
            using (shot) return Copy(shot, Inner);
        }

        private void Restart()
        {
            count = wrong = 0;
            last = null;
            for (int side = 0; side < 4; side++)
            {
                least[side] = int.MaxValue;
                sharp[side] = 0;
            }
        }

        private void Look(Bitmap shot)
        {
            int width = shot.Width, height = shot.Height;
            if (width < 320 || height < 180) return;
            BitmapData data = shot.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                var depth = new int[4];
                var edge = new bool[4];
                for (int side = 0; side < 4; side++)
                {
                    int most = (int)((side < 2 ? width : height) * Most);
                    while (depth[side] < most && !Above(data, width, height, side, depth[side], Dark)) depth[side]++;
                    for (int more = 0; more < 3 && !edge[side]; more++) edge[side] = Above(data, width, height, side, depth[side] + more, Lit);
                }
                if (!Inner.IsEmpty)
                {
                    // The border is gone or smaller: the whole picture counts again
                    int[] now = { Inner.Left, width - Inner.Right, Inner.Top, height - Inner.Bottom };
                    bool gone = false;
                    for (int side = 0; side < 4; side++) if (depth[side] < now[side] - 2) gone = true;
                    wrong = gone ? wrong + 1 : 0;
                    if (wrong < 2) return;
                    log.Write("The black border around the game is gone, the whole picture counts again");
                    Inner = Rectangle.Empty;
                    Restart();
                    return;
                }
                // Only bright pictures that differ from the one before say something: a menu that stands still is one picture
                var points = new byte[32 * 18 * 3];
                var three = new byte[3];
                long sum = 0;
                for (int y = 0; y < 18; y++)
                    for (int x = 0; x < 32; x++)
                    {
                        Marshal.Copy(new IntPtr(data.Scan0.ToInt64() + (long)((2 * y + 1) * height / 36) * data.Stride + (2 * x + 1) * width / 64 * 3), three, 0, 3);
                        for (int c = 0; c < 3; c++)
                        {
                            points[(y * 32 + x) * 3 + c] = three[c];
                            sum += three[c];
                        }
                    }
                if (sum < 30L * points.Length) return;
                long differ = 0;
                if (last != null) for (int p = 0; p < points.Length; p++) differ += Math.Abs(points[p] - last[p]);
                if (last != null && differ < 8L * points.Length) return;
                last = points;
                count++;
                for (int side = 0; side < 4; side++)
                {
                    if (depth[side] < least[side])
                    {
                        if (depth[side] < least[side] - 2) sharp[side] = 0;
                        least[side] = depth[side];
                    }
                    if (edge[side] && depth[side] <= least[side] + 2) sharp[side]++;
                }
            }
            finally { shot.UnlockBits(data); }
            if (count < Pictures) return;
            bool some = true, clear = true;
            for (int side = 0; side < 4; side++)
            {
                if (least[side] < (side < 2 ? width : height) * Least) some = false;
                if (sharp[side] < Sharp) clear = false;
            }
            var inner = new Rectangle(least[0], least[2], width - least[0] - least[1], height - least[2] - least[3]);
            if (some && clear && Math.Abs(least[0] - least[1]) <= width * Least && Math.Abs(least[2] - least[3]) <= height * Least
                && Math.Abs(inner.Width * 9.0 / (inner.Height * 16.0) - 1) <= 0.01)
            {
                Inner = inner;
                wrong = 0;
                log.Write(string.Format("Black border around the game found and cut off: left {0}, right {1}, top {2}, bottom {3} of {4}x{5}. Better: screen size 100 % in the settings of the console, or the source as big as the picture in OBS",
                    least[0], least[1], least[2], least[3], width, height));
            }
            else if (!some || count >= GiveUp) Restart();   // a border can come later
        }

        // Whether more than one point of a line is brighter. "line": counted from the edge of the picture
        private static bool Above(BitmapData data, int width, int height, int side, int line, int limit)
        {
            int found = 0, points = side < 2 ? height : width;
            var three = new byte[3];
            for (int p = 0; p < points; p += 4)
            {
                int x = side == 0 ? line : side == 1 ? width - 1 - line : p, y = side == 2 ? line : side == 3 ? height - 1 - line : p;
                Marshal.Copy(new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride + x * 3), three, 0, 3);
                if (Math.Max(three[0], Math.Max(three[1], three[2])) > limit && ++found > 1) return true;
            }
            return false;
        }

        private static Bitmap Copy(Bitmap shot, Rectangle part)
        {
            var made = new Bitmap(part.Width, part.Height, PixelFormat.Format24bppRgb);
            BitmapData from = shot.LockBits(part, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                BitmapData to = made.LockBits(new Rectangle(0, 0, part.Width, part.Height), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                try
                {
                    var row = new byte[part.Width * 3];
                    for (int y = 0; y < part.Height; y++)
                    {
                        Marshal.Copy(new IntPtr(from.Scan0.ToInt64() + (long)y * from.Stride), row, 0, row.Length);
                        Marshal.Copy(row, 0, new IntPtr(to.Scan0.ToInt64() + (long)y * to.Stride), row.Length);
                    }
                }
                finally { made.UnlockBits(to); }
            }
            finally { shot.UnlockBits(from); }
            return made;
        }
    }
}
