// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

namespace OoT26
{
    // One captured game picture and what is measured on it. Every value is worked out once, when it is asked for.
    // The bitmap still belongs to the caller and must live as long as the frame is used
    public sealed class Frame
    {
        // Areas are measured in a picture of this size and scaled to the captured size
        public const double MeasuredWidth = 1669.0, MeasuredHeight = 933.0;

        private readonly Bitmap shot;
        private readonly Dictionary<Rectangle, SmallPicture> parts = new Dictionary<Rectangle, SmallPicture>();
        private ColourValues colours;

        public Frame(Bitmap shot)
        {
            this.shot = shot;
            Whole = SmallPicture.From(shot);
        }

        public SmallPicture Whole { get; private set; }

        public ColourValues Colours
        {
            get { return colours ?? (colours = new ColourValues(Whole)); }
        }

        // The part of the picture in a measured area, null = not inside the picture
        public SmallPicture Part(Rectangle measured)
        {
            SmallPicture small;
            if (parts.TryGetValue(measured, out small)) return small;
            Rectangle area = Scale(measured, shot.Width, shot.Height);
            if (area.Right <= shot.Width && area.Bottom <= shot.Height)
                using (Bitmap cut = shot.Clone(area, PixelFormat.Format24bppRgb))
                    small = SmallPicture.From(cut);
            parts[measured] = small;
            return small;
        }

        public static Rectangle Scale(Rectangle area, int width, int height)
        {
            return new Rectangle(
                (int)Math.Round(area.X * width / MeasuredWidth), (int)Math.Round(area.Y * height / MeasuredHeight),
                Math.Max(1, (int)Math.Round(area.Width * width / MeasuredWidth)),
                Math.Max(1, (int)Math.Round(area.Height * height / MeasuredHeight)));
        }
    }

    // Brightness and colours of a whole picture, for the rule words black, fullblack, white, blue, warpblue and warm.
    // The limits belong to the rules, here are only the values
    public sealed class ColourValues
    {
        // Upper right part of the picture: streams often show a camera at the left edge and at the bottom
        private const int PartLeft = 18, PartHeight = 30;

        public ColourValues(SmallPicture picture)
        {
            double sum = 0, red = 0, blue = 0;
            for (int p = 0; p < SmallPicture.Pixels; p++)
            {
                sum += picture.Red(p) + picture.Green(p) + picture.Blue(p);
                red += picture.Red(p);
                blue += picture.Blue(p);
            }
            Brightness = sum / (SmallPicture.Pixels * 3);
            Warm = (red - blue) / SmallPicture.Pixels;

            // Only an evenly dark picture is a black screen (98 % of the pixels alike), a night scene is not
            if (Brightness < 24.0)
            {
                int alike = 0;
                for (int p = 0; p < SmallPicture.Pixels; p++)
                    if (Math.Abs((picture.Red(p) + picture.Green(p) + picture.Blue(p)) / 3.0 - Brightness) <= 3.0) alike++;
                EvenlyDark = alike >= SmallPicture.Pixels * 98 / 100;
            }

            double partRed = 0, partGreen = 0, partBlue = 0;
            for (int y = 0; y < PartHeight; y++)
                for (int x = PartLeft; x < SmallPicture.Width; x++)
                {
                    int p = y * SmallPicture.Width + x;
                    partRed += picture.Red(p);
                    partGreen += picture.Green(p);
                    partBlue += picture.Blue(p);
                }
            const int count = PartHeight * (SmallPicture.Width - PartLeft);
            PartBlue = partBlue / count;
            BlueMinusRed = PartBlue - partRed / count;
            BlueMinusGreen = PartBlue - partGreen / count;
        }

        public double Brightness { get; private set; }      // average of the whole picture, 0..255
        public bool EvenlyDark { get; private set; }
        public double Warm { get; private set; }            // red minus blue of the whole picture (fire, orange light)
        public double PartBlue { get; private set; }        // the last three: upper right part
        public double BlueMinusRed { get; private set; }
        public double BlueMinusGreen { get; private set; }

        // Blue light beam of the boss warp: 0 in a picture with little blue
        public double WarpBlue { get { return PartBlue >= 25 ? BlueMinusRed : 0.0; } }
    }
}
