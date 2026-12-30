// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;

namespace OoT26
{
    public enum RawFormat { Yuy2, Nv12, Bgr24, Bgr24BottomUp }

    // Shrinks a part of a raw picture of the capture card to 64x36 in one step, without making a bitmap of it first, so
    // that every frame of the card can be looked at.
    // It weighs the pixels like GDI+ does with HighQualityBilinear (measured with tools/accuracy/kernel.ps1), because all
    // thresholds were measured with that: a small pixel counts most at the left upper corner of its area and falls to zero one small
    // pixel away from there, on both sides. So every pixel belongs to two neighbours, with the shares 1-t and t
    public static class Shrink
    {
        private const int Columns = 64, Rows = 36;   // as in SmallPicture; the capture helper of the script has this file too

        // x, y, width, height: the part. Result: blue, green, red, alpha, as SmallPicture has it. null = not inside of the picture
        public static unsafe byte[] Make(byte* raw, int fullWidth, int fullHeight, RawFormat format, int x, int y, int width, int height)
        {
            if (raw == null || x < 0 || y < 0 || width < 1 || height < 1 || x + width > fullWidth || y + height > fullHeight) return null;
            if (width < Columns || height < Rows) return null;   // nothing to shrink: the caller takes the way over a bitmap
            double scaleX = (double)width / Columns, scaleY = (double)height / Rows;

            // Between two small pixels: first and last pixel, and how far the first one is from the left small pixel.
            // The last part (behind the last small pixel) belongs to one neighbour only
            int* first = stackalloc int[Columns + 1];
            double* offset = stackalloc double[Columns];
            double* weight = stackalloc double[Columns + 1];
            for (int i = 0; i <= Columns; i++) first[i] = i == Columns ? width : (int)Math.Ceiling(i * scaleX - 1e-9);
            for (int i = 0; i <= Columns; i++) weight[i] = 0;
            for (int i = 0; i < Columns; i++)
            {
                offset[i] = first[i] - i * scaleX;
                for (int p = first[i]; p < first[i + 1]; p++)
                {
                    double t = (p - i * scaleX) / scaleX;
                    weight[i] += 1 - t;
                    weight[i + 1] += t;
                }
            }

            double* line = stackalloc double[(Columns + 1) * 3];
            double* lineFar = stackalloc double[(Columns + 1) * 3];
            double* sum = stackalloc double[(Rows + 1) * Columns * 3];
            double* weightRow = stackalloc double[Rows + 1];
            for (int i = 0; i < (Rows + 1) * Columns * 3; i++) sum[i] = 0;
            for (int i = 0; i <= Rows; i++) weightRow[i] = 0;
            // In small parts a pair of pixels is wide compared with a small pixel: there the colours are spread to single pixels first
            bool exact = scaleX < 16;

            // The bytes of a line that belong to the part, and for NV12 those of its colours. Pairs are always whole
            int pair = x / 2, pairs = (x + width - 1) / 2 + 1 - pair, begin, bytes, colourBytes = 0;
            long stride;
            byte* top = raw;
            if (format == RawFormat.Yuy2) { stride = (long)fullWidth * 2; begin = pair * 4; bytes = pairs * 4; }
            else if (format == RawFormat.Nv12) { stride = fullWidth; begin = x; bytes = width; colourBytes = pairs * 2; }
            else
            {
                stride = (fullWidth * 3 + 3) / 4 * 4;
                begin = x * 3;
                bytes = width * 3;
                if (format == RawFormat.Bgr24BottomUp) { top = raw + (fullHeight - 1) * stride; stride = -stride; }
            }
            int room = bytes + colourBytes;
            if (buffer == null || buffer.Length < room * 2 + width) buffer = new ushort[room * 2 + width];
            byte** lines = stackalloc byte*[MostLines];
            fixed (ushort* all = buffer)
            {
                ushort* far = all + room, spread = far + room;
                for (int row = 0; row < Rows; row++)
                {
                    int from = (int)Math.Ceiling(row * scaleY - 1e-9), end = row == Rows - 1 ? height : (int)Math.Ceiling((row + 1) * scaleY - 1e-9);
                    for (int at = from; at < end; at++)
                    {
                        double t = (at - row * scaleY) / scaleY;
                        weightRow[row] += 1 - t;
                        weightRow[row + 1] += t;
                    }
                    double* upper = sum + row * Columns * 3, lower = upper + Columns * 3;
                    for (int block = from; block < end; block += MostLines)
                    {
                        int count = Math.Min(MostLines, end - block);
                        for (int k = 0; k < count; k++) lines[k] = top + (y + block + k) * stride + begin;
                        AddLines(lines, count, bytes, all, far);
                        if (colourBytes > 0)
                        {
                            for (int k = 0; k < count; k++) lines[k] = raw + (long)(fullHeight + (y + block + k) / 2) * fullWidth + pair * 2;
                            AddLines(lines, count, colourBytes, all + bytes, far + bytes);
                        }
                        for (int i = 0; i < (Columns + 1) * 3; i++) line[i] = lineFar[i] = 0;
                        for (int which = 0; which < 2; which++)
                        {
                            ushort* values = which == 0 ? all : far;
                            double* to = which == 0 ? line : lineFar;
                            if (format == RawFormat.Yuy2)
                            {
                                Add(values + (x - pair * 2) * 2, 2, first, offset, scaleX, to);
                                AddColours(values + 1 - pair * 4, 4, 2, x, width, first, offset, scaleX, to + 1, exact ? spread : null);
                            }
                            else if (format == RawFormat.Nv12)
                            {
                                Add(values, 1, first, offset, scaleX, to);
                                AddColours(values + bytes - pair * 2, 2, 1, x, width, first, offset, scaleX, to + 1, exact ? spread : null);
                            }
                            else for (int c = 0; c < 3; c++) Add(values + c, 3, first, offset, scaleX, to + c);
                        }
                        double begins = block - row * scaleY;
                        for (int i = 0; i < Columns * 3; i++)
                        {
                            double t = (begins * line[i] + lineFar[i]) / scaleY;
                            upper[i] += line[i] - t;
                            lower[i] += t;
                        }
                    }
                }
            }

            var result = new byte[Columns * Rows * 4];
            bool hd = fullHeight >= 720, video = format == RawFormat.Yuy2 || format == RawFormat.Nv12;
            fixed (byte* start = result)
            {
                byte* to = start;
                for (int row = 0; row < Rows; row++)
                    for (int i = 0; i < Columns; i++, to += 4)
                    {
                        double share = 1 / (weight[i] * weightRow[row]);
                        double* of = sum + (row * Columns + i) * 3;
                        double a = of[0] * share, b = of[1] * share, c = of[2] * share;
                        if (video)
                        {
                            // The same colours as in CaptureDevice: BT.709 for HD, BT.601 for smaller pictures, black 16, white 235
                            double light = 298.0 / 256 * (a - 16), u = b - 128, v = c - 128;
                            a = light + (hd ? 541.0 : 516.0) / 256 * u;
                            b = light - (hd ? 55.0 : 100.0) / 256 * u - (hd ? 136.0 : 208.0) / 256 * v;
                            c = light + (hd ? 459.0 : 409.0) / 256 * v;
                        }
                        to[0] = Limit(a);
                        to[1] = Limit(b);
                        to[2] = Limit(c);
                        to[3] = 255;
                    }
            }
            return result;
        }

        private static byte Limit(double value)
        {
            return value <= 0 ? (byte)0 : value >= 255 ? (byte)255 : (byte)(value + 0.5);
        }

        // Lines that are added at once: more would not fit into 16 bits (255 * 21 * 22 / 2)
        private const int MostLines = 22;

        [ThreadStatic]
        private static ushort[] buffer;   // kept for the next picture of the thread

        // Adds the lines byte by byte: "all" is the sum, "far" the sum weighed with the number of the line. Eight bytes at once, every
        // second one in four numbers of 16 bits; no multiplication, counted from the last line every one is added as often as it is far away
        private static unsafe void AddLines(byte** lines, int count, int bytes, ushort* all, ushort* far)
        {
            const ulong half = 0x00FF00FF00FF00FF;
            int x = 0;
            for (; x + 8 <= bytes; x += 8)
            {
                ulong even = 0, evenFar = 0, odd = 0, oddFar = 0;
                for (int k = count - 1; k >= 0; k--)
                {
                    ulong eight = *(ulong*)(lines[k] + x);
                    evenFar += even;
                    oddFar += odd;
                    even += eight & half;
                    odd += eight >> 8 & half;
                }
                for (int i = x; i < x + 8; i += 2)
                {
                    all[i] = (ushort)even;
                    all[i + 1] = (ushort)odd;
                    far[i] = (ushort)evenFar;
                    far[i + 1] = (ushort)oddFar;
                    even >>= 16;
                    odd >>= 16;
                    evenFar >>= 16;
                    oddFar >>= 16;
                }
            }
            for (; x < bytes; x++)
            {
                int one = 0, oneFar = 0;
                for (int k = count - 1; k >= 0; k--)
                {
                    oneFar += one;
                    one += lines[k][x];
                }
                all[x] = (ushort)one;
                far[x] = (ushort)oneFar;
            }
        }

        // One line of one colour: "all" is the sum of a part, "far" the sum weighed with the distance, both without a multiplication
        // per pixel (counted from the end, every pixel is added as often as it is far away)
        private static unsafe void Add(ushort* from, int step, int* first, double* offset, double scale, double* line)
        {
            for (int i = 0; i < Columns; i++)
            {
                int all = 0, far = 0;
                ushort* begin = from + first[i] * step;
                for (ushort* p = from + (first[i + 1] - 1) * step; p >= begin; p -= step)
                {
                    far += all;
                    all += *p;
                }
                double t = (far + offset[i] * all) / scale;
                line[i * 3] += all - t;
                line[i * 3 + 3] += t;
            }
        }

        // U and V, which two pixels share
        private static unsafe void AddColours(ushort* from, int step, int second, int x, int width, int* first, double* offset, double scale,
            double* line, ushort* single)
        {
            if (single == null)
            {
                AddPairs(from, step, second, x, first, scale, line);
                return;
            }
            for (int c = 0; c < 2; c++, from += second)
            {
                for (int p = 0; p < width; p++) single[p] = from[(x + p) / 2 * step];
                Add(single, 1, first, offset, scale, line + c);
            }
        }

        // A pair counts at its middle
        private static unsafe void AddPairs(ushort* from, int step, int second, int x, int* first, double scale, double* line)
        {
            int pair = x / 2;
            for (int i = 0; i < Columns; i++)
            {
                int end = (x + first[i + 1]) / 2, begin = pair;
                int allU = 0, farU = 0, allV = 0, farV = 0;
                ushort* stop = from + begin * step;
                for (ushort* p = from + (end - 1) * step; p >= stop; p -= step)
                {
                    farU += allU;
                    allU += p[0];
                    farV += allV;
                    allV += p[second];
                }
                pair = end;
                // A part with an odd border has half a pair more or less: brought to the number of its pixels
                int pixels = first[i + 1] - first[i], pairs = end - begin;
                if (pairs == 0) continue;
                double correct = (double)pixels / pairs, middle = Math.Max(0, begin * 2 + 0.5 - x - i * scale);
                double tu = (farU * 2 + middle * allU) / scale, tv = (farV * 2 + middle * allV) / scale;
                line[i * 3] += (allU - tu) * correct;
                line[i * 3 + 3] += tu * correct;
                line[i * 3 + 1] += (allV - tv) * correct;
                line[i * 3 + 4] += tv * correct;
            }
        }
    }
}
