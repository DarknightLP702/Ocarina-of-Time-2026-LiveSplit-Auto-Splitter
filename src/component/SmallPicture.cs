// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace OoT26
{
    // A picture shrunk to 64x36. All pictures are compared in this size (ported from the .asl script)
    public sealed class SmallPicture
    {
        public const int Width = 64, Height = 36, Pixels = Width * Height;

        private readonly byte[] data;   // 4 values per pixel: blue, green, red, alpha
        private int[] edges;            // how the brightness changes to the right and downwards, two values per pixel, see Edges

        private SmallPicture(byte[] data)
        {
            this.data = data;
        }

        public static SmallPicture From(Image image)
        {
            using (var small = new Bitmap(Width, Height, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(small))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(image, 0, 0, Width, Height);
                }
                var bytes = new byte[Pixels * 4];
                BitmapData bits = small.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.ReadOnly,
                    PixelFormat.Format32bppArgb);
                try { Marshal.Copy(bits.Scan0, bytes, 0, bytes.Length); }   // 32 bit rows have no gaps
                finally { small.UnlockBits(bits); }
                return new SmallPicture(bytes);
            }
        }

        // A part of a captured picture, more than twice as fast as From (see Shrink)
        public static unsafe SmallPicture FromPart(Bitmap shot, Rectangle part)
        {
            byte[] small;
            BitmapData data = shot.LockBits(new Rectangle(Point.Empty, shot.Size), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try { small = Shrink.Make((byte*)data.Scan0, shot.Width, shot.Height, RawFormat.Bgr24, part.X, part.Y, part.Width, part.Height); }
            finally { shot.UnlockBits(data); }
            if (small != null) return new SmallPicture(small);
            using (Bitmap cut = shot.Clone(part, PixelFormat.Format24bppRgb)) return From(cut);
        }

        // Made by Shrink from a raw picture of the capture card
        public static SmallPicture FromShrunk(byte[] bytes)
        {
            return bytes == null ? null : new SmallPicture(bytes);
        }

        // The file is read at once and not kept open
        public static SmallPicture FromFile(string file)
        {
            using (var stream = new MemoryStream(File.ReadAllBytes(file)))
            using (var image = new Bitmap(stream))
                return From(image);
        }

        public byte Red(int pixel) { return data[pixel * 4 + 2]; }
        public byte Green(int pixel) { return data[pixel * 4 + 1]; }
        public byte Blue(int pixel) { return data[pixel * 4]; }

        // How similar the live picture is to this reference picture, 0..1: the structure AND the brightness must fit.
        // Transparent pixels of the reference are ignored
        public double Compare(SmallPicture live)
        {
            byte[] a = data, b = live.data;
            var sumA = new long[3];
            var sumB = new long[3];
            long difference = 0;
            int count = 0;
            for (int i = 0; i < a.Length; i += 4)
            {
                if (a[i + 3] < 200) continue;
                count++;
                for (int c = 0; c < 3; c++)
                {
                    sumA[c] += a[i + c];
                    sumB[c] += b[i + c];
                    difference += Math.Abs(a[i + c] - b[i + c]);
                }
            }
            if (count == 0) return 0.0;

            var meanA = new double[3];
            var meanB = new double[3];
            for (int c = 0; c < 3; c++)
            {
                meanA[c] = (double)sumA[c] / count;
                meanB[c] = (double)sumB[c] / count;
            }
            double product = 0, spreadA = 0, spreadB = 0;
            for (int i = 0; i < a.Length; i += 4)
            {
                if (a[i + 3] < 200) continue;
                for (int c = 0; c < 3; c++)
                {
                    double fromA = a[i + c] - meanA[c], fromB = b[i + c] - meanB[c];
                    product += fromA * fromB;
                    spreadA += fromA * fromA;
                    spreadB += fromB * fromB;
                }
            }
            if (spreadA == 0 || spreadB == 0) return 0.0;
            double brightness = 1.0 - difference / (count * 3.0 * 255);
            return Math.Max(0.0, Math.Min(product / Math.Sqrt(spreadA * spreadB), brightness));
        }

        // How similar the edges are, 0..1: where something begins and in which direction, not how bright or colourful it is. For
        // pictures that something else comes close to, and for the time of day. Only pixels count that have no transparent one next to them
        public double CompareEdges(SmallPicture live)
        {
            int[] a = Edges(), b = live.Edges();
            double product = 0, sizeA = 0, sizeB = 0;
            int count = 0;
            for (int y = 2; y < Height - 2; y++)
                for (int x = 2; x < Width - 2; x++)
                {
                    int p = y * Width + x;
                    if (!Clear(p)) continue;
                    count++;
                    double ax = a[p * 2], ay = a[p * 2 + 1], bx = b[p * 2], by = b[p * 2 + 1];
                    product += ax * bx + ay * by;
                    sizeA += ax * ax + ay * ay;
                    sizeB += bx * bx + by * by;
                }
            // A plain picture (black, white) has only noise, which could fit by chance
            if (count == 0 || sizeA == 0 || sizeB < count * PlainEdges) return 0.0;
            return Math.Max(0.0, product / Math.Sqrt(sizeA * sizeB));
        }

        private const double PlainEdges = 4000000.0;   // 2 steps of brightness, in the thousandths of Edges

        // Whether this pixel counts, and whether nearly all do: pictures of only an item are transparent around it
        public bool IsSolid(int pixel) { return data[pixel * 4 + 3] >= 200; }

        public bool IsWhole
        {
            get
            {
                int solid = 0;
                for (int i = 0; i < Pixels; i++) if (IsSolid(i)) solid++;
                return solid >= Pixels * 9 / 10;
            }
        }

        // No transparent pixel here and around it
        private bool Clear(int pixel)
        {
            for (int y = -Width; y <= Width; y += Width)
                for (int x = -1; x <= 1; x++)
                    if (data[(pixel + y + x) * 4 + 3] < 200) return false;
            return true;
        }

        private int[] Edges()
        {
            if (edges != null) return edges;
            var light = new int[Pixels];
            for (int p = 0; p < Pixels; p++) light[p] = 114 * data[p * 4] + 587 * data[p * 4 + 1] + 299 * data[p * 4 + 2];
            var found = new int[Pixels * 2];
            for (int y = 1; y < Height - 1; y++)
                for (int x = 1; x < Width - 1; x++)
                {
                    int p = y * Width + x, up = p - Width, down = p + Width;
                    found[p * 2] = light[up + 1] + 2 * light[p + 1] + light[down + 1] - light[up - 1] - 2 * light[p - 1] - light[down - 1];
                    found[p * 2 + 1] = light[down - 1] + 2 * light[down] + light[down + 1] - light[up - 1] - 2 * light[up] - light[up + 1];
                }
            return edges = found;
        }
    }
}
