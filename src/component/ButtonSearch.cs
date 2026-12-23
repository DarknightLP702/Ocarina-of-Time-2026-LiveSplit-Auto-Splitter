// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace OoT26
{
    // Wider search for the Start button: a capture that crops, shifts or shrinks the picture shows the button at another
    // place or in another size than measured (4 % smaller or larger is enough to miss it). Its grey picture is looked
    // for up to 5 % of the picture width and 8 % of the picture height away from the measured place, in sizes from
    // 85 % to 115 % (ported from the .asl script)
    public sealed class ButtonSearch
    {
        public struct Place
        {
            public double X, Y, Width, Height;
            public double Fit;    // -1..1
        }

        // A picture in grey with running totals of its values and their squares: the sum over any area then takes
        // four look-ups
        private sealed class GreyPicture
        {
            public readonly int Width, Height;
            private readonly int stride;
            private readonly double[] values, total, squares;

            public GreyPicture(Image image, int width, int height)
            {
                Width = width;
                Height = height;
                stride = width + 1;
                values = Grey(image, width, height);
                total = new double[stride * (height + 1)];
                squares = new double[stride * (height + 1)];
                for (int y = 0; y < height; y++)
                {
                    double rowTotal = 0, rowSquares = 0;
                    for (int x = 0; x < width; x++)
                    {
                        double value = values[y * width + x];
                        rowTotal += value;
                        rowSquares += value * value;
                        total[(y + 1) * stride + x + 1] = total[y * stride + x + 1] + rowTotal;
                        squares[(y + 1) * stride + x + 1] = squares[y * stride + x + 1] + rowSquares;
                    }
                }
            }

            private double Sum(double[] of, int left, int top, int w, int h)
            {
                return of[(top + h) * stride + left + w] - of[top * stride + left + w]
                    - of[(top + h) * stride + left] + of[top * stride + left];
            }

            // How well a shape fits at a place, -1..1
            public double Fit(double[] shape, int w, int h, int left, int top)
            {
                if (left < 0 || top < 0 || left + w > Width || top + h > Height) return -1.0;
                double count = w * h;
                double sum = Sum(total, left, top, w, h);
                double spread = Sum(squares, left, top, w, h) - sum * sum / count;
                if (spread < count) return -1.0;   // an even area (black screen) fits nothing
                double product = 0;
                for (int y = 0; y < h; y++)
                {
                    int row = (top + y) * Width + left, shapeRow = y * w;
                    for (int x = 0; x < w; x++) product += shape[shapeRow + x] * values[row + x];
                }
                return product / Math.Sqrt(spread);
            }
        }

        // The best place of all scans
        private sealed class Best
        {
            public double Fit = -1.0;
            public int Left, Top, Width, Height;
        }

        private readonly Bitmap button;
        private readonly Dictionary<Size, double[]> shapes = new Dictionary<Size, double[]>();   // the button per size

        public ButtonSearch(string file)
        {
            using (var stream = new MemoryStream(File.ReadAllBytes(file)))
            using (var image = new Bitmap(stream))
                button = new Bitmap(image);
        }

        // The best place around the measured one, null = no place could be compared
        public Place? Find(Bitmap shot, Rectangle measured)
        {
            if (shapes.Count > 300) shapes.Clear();

            // Step 1: a small copy of the picture (button about 62 pixels wide), 7 sizes, every place
            double by = Math.Min(1.0, 62.0 / measured.Width);
            var picture = new GreyPicture(shot, Math.Max(1, (int)Math.Round(shot.Width * by)),
                Math.Max(1, (int)Math.Round(shot.Height * by)));
            double fx = (double)picture.Width / shot.Width, fy = (double)picture.Height / shot.Height;
            var best = new Best();
            for (int size = 85; size <= 115; size += 5)
                Scan(picture, best, Math.Max(4, (int)Math.Round(measured.Width * fx * size / 100.0)),
                    Math.Max(3, (int)Math.Round(measured.Height * fy * size / 100.0)),
                    (measured.X + measured.Width / 2.0) * fx, (measured.Y + measured.Height / 2.0) * fy,
                    (int)Math.Round(picture.Width * 0.05), (int)Math.Round(picture.Height * 0.08));
            if (best.Fit < 0) return null;
            var rough = new Place { X = best.Left / fx, Y = best.Top / fy, Width = best.Width / fx, Height = best.Height / fy, Fit = best.Fit };
            if (best.Fit < 0.50) return rough;   // nothing like the button here: no need to look closer

            // Step 2: the surroundings of that place in a larger copy (button about 155 pixels wide). The thin frame of
            // the button only fits when place and size are right to the pixel: every width within 6 % with the height
            // in proportion, then the height on its own (a region that is too high or too wide changes only one of them)
            Rectangle around = Rectangle.FromLTRB((int)Math.Floor(rough.X), (int)Math.Floor(rough.Y),
                (int)Math.Ceiling(rough.X + rough.Width), (int)Math.Ceiling(rough.Y + rough.Height));
            around.Inflate(around.Width / 8, around.Height / 3);
            around.Intersect(new Rectangle(0, 0, shot.Width, shot.Height));
            by = Math.Min(1.0, 155.0 / measured.Width);
            using (Bitmap cut = shot.Clone(around, PixelFormat.Format24bppRgb))
                picture = new GreyPicture(cut, Math.Max(1, (int)Math.Round(around.Width * by)),
                    Math.Max(1, (int)Math.Round(around.Height * by)));
            double gx = (double)picture.Width / around.Width, gy = (double)picture.Height / around.Height;
            double middleX = (rough.X + rough.Width / 2.0 - around.X) * gx, middleY = (rough.Y + rough.Height / 2.0 - around.Y) * gy;
            double roughW = rough.Width * gx, roughH = rough.Height * gy;
            best = new Best();
            for (int w = (int)Math.Floor(roughW * 0.94); w <= (int)Math.Ceiling(roughW * 1.06); w++)
                Scan(picture, best, Math.Max(4, w), Math.Max(3, (int)Math.Round(w * roughH / roughW)), middleX, middleY, 4, 3);
            if (best.Fit < 0) return rough;
            int fineW = best.Width, fineH = best.Height;
            double fineX = best.Left + best.Width / 2.0, fineY = best.Top + best.Height / 2.0;
            for (int h = Math.Max(3, fineH - 3); h <= fineH + 3; h++)
                if (h != fineH) Scan(picture, best, fineW, h, fineX, fineY, 1, 2);
            return new Place { X = around.X + best.Left / gx, Y = around.Y + best.Top / gy, Width = best.Width / gx, Height = best.Height / gy, Fit = best.Fit };
        }

        // Every place around a centre for one size
        private void Scan(GreyPicture picture, Best best, int w, int h, double centreX, double centreY, int rangeX, int rangeY)
        {
            double[] shape = ShapeFor(w, h);
            int left = (int)Math.Round(centreX - w / 2.0), top = (int)Math.Round(centreY - h / 2.0);
            for (int dy = -rangeY; dy <= rangeY; dy++)
                for (int dx = -rangeX; dx <= rangeX; dx++)
                {
                    double value = picture.Fit(shape, w, h, left + dx, top + dy);
                    if (value <= best.Fit) continue;
                    best.Fit = value;
                    best.Width = w;
                    best.Height = h;
                    best.Left = left + dx;
                    best.Top = top + dy;
                }
        }

        // The button in grey at a size: average 0 and length 1, so a product with the picture gives the fit
        private double[] ShapeFor(int w, int h)
        {
            var size = new Size(w, h);
            double[] shape;
            if (shapes.TryGetValue(size, out shape)) return shape;
            shape = Grey(button, w, h);
            double mean = 0, length = 0;
            for (int i = 0; i < shape.Length; i++) mean += shape[i];
            mean /= shape.Length;
            for (int i = 0; i < shape.Length; i++)
            {
                shape[i] -= mean;
                length += shape[i] * shape[i];
            }
            length = Math.Sqrt(length);
            for (int i = 0; i < shape.Length; i++) shape[i] = length > 0 ? shape[i] / length : 0;
            shapes[size] = shape;
            return shape;
        }

        // Grey values of a picture drawn at the given size
        private static double[] Grey(Image image, int width, int height)
        {
            var result = new double[width * height];
            using (var small = new Bitmap(width, height, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(small))
                using (var edges = new ImageAttributes())
                {
                    edges.SetWrapMode(WrapMode.TileFlipXY);   // no dark rim at the borders
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(image, new Rectangle(0, 0, width, height), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, edges);
                }
                BitmapData data = small.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                try
                {
                    var bytes = new byte[data.Stride * height];
                    Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
                    for (int y = 0; y < height; y++)
                        for (int x = 0; x < width; x++)
                        {
                            int i = y * data.Stride + x * 3;
                            result[y * width + x] = (bytes[i] + bytes[i + 1] + bytes[i + 2]) / 3.0;
                        }
                }
                finally { small.UnlockBits(data); }
            }
            return result;
        }
    }
}
