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
    // Start button of the menu "Previous autosave data will be overwritten": tells when A is pressed on Start.
    // Measured at 60 pictures per second: the highlight is a white frame that moves between Start and Cancel in about
    // 0.08 s. A press fills the button inside with lilac light for about 0.12 s, then the frame goes out and both
    // buttons stay plain for about a second (after Cancel the menu is gone within 0.2 s)
    public sealed class StartButton
    {
        private const double ButtonNeeds = 0.90, WordNeeds = 0.65;
        private const double WordKeeps = 0.55;        // enough while the menu is open
        private const double FrameNeeds = 170.0;      // brightness of the frame: highlighted 250, plain 90
        private const double MovedNeeds = 105.0;      // the frame of Cancel begins to light up
        private const double FlashNeeds = 0.12;       // more blue inside of Start than of Cancel: plain 0.00, pressed up to 0.60
        private const double PlainSeconds = 0.30;     // both buttons plain for so long: Start was pressed
        private const double LightSeconds = 0.20;     // from the first light of a press until the frame is out too (12 frames in four presses)
        private const double GapSeconds = 0.50;       // no check for so long after the highlight, and the menu is gone

        private static readonly Rectangle measured = new Rectangle(680, 525, 310, 82);   // in a 1669x933 picture

        // The button of one language and the word in its middle: other highlighted buttons look the same
        private sealed class Sample
        {
            public string Language;
            public SmallPicture Button, Word;
        }

        // How well the button fits at a place
        private sealed class Reading
        {
            public double Button, Word;
            public Sample Sample;      // the language that fits best
            public double AnyWord;     // the best word of all languages, also without the highlight

            public bool Seen { get { return Button >= ButtonNeeds && Word >= WordNeeds; } }
        }

        private readonly PictureStore pictures;
        private readonly ILog log;
        private readonly List<Sample> samples = new List<Sample>();   // the main language first
        private readonly Size sampleSize;      // of the main picture
        private readonly ButtonSearch search;
        private Rectangle menuAt;              // where the Start button was seen last
        private DateTime menuSeen = DateTime.MinValue;   // when, MinValue = the menu is not open
        private DateTime litAt = DateTime.MinValue;      // last check with the highlight on Start, MinValue = it is not there
        private DateTime plainSince = DateTime.MinValue; // no highlight on Start any more
        private bool pressed;                  // counted already; nothing more until the menu is gone
        private Rectangle learned = Rectangle.Empty;   // place found by the wider search, in a 1669x933 picture
        private DateTime nextSearch = DateTime.MinValue;

        public StartButton(PictureStore pictures, ILog log)
        {
            this.pictures = pictures;
            this.log = log;
            foreach (KeyValuePair<string, string> file in pictures.Files(PictureStore.StartButton))
                using (var stream = new MemoryStream(File.ReadAllBytes(file.Value)))
                using (var image = new Bitmap(stream))
                {
                    if (samples.Count == 0)
                    {
                        sampleSize = image.Size;
                        search = new ButtonSearch(file.Value);
                    }
                    samples.Add(new Sample { Language = file.Key, Button = SmallPicture.From(image),
                        Word = Cut(image, WordArea(new Rectangle(Point.Empty, image.Size))) });
                }
        }

        // Setting: also look for the button a bit shifted, smaller or larger
        public bool WideSearch { get; set; }

        // Setting: write the values to the log once per second
        public bool Debug { get; set; }

        // Where the button was looked for in the last check, for the preview; empty = outside of the picture
        public Rectangle Place { get; private set; }

        // The menu is open: the light of a press is short, so the button is checked more often
        public bool Waiting { get { return menuSeen != DateTime.MinValue && !pressed; } }

        // When A was really pressed: the first frame with the light, or worked out from what came after it
        public DateTime PressedAt { get; private set; }

        // For the tests
        public string State
        {
            get
            {
                return (menuSeen == DateTime.MinValue ? "" : menuAt.ToString()) + " " + menuSeen.Ticks + " " + litAt.Ticks + " "
                    + plainSince.Ticks + " " + pressed + " " + learned;
            }
        }

        // The part of a picture of this size the next checks look at, for frames that are not kept as a whole. The wider search
        // needs all of it
        public Rectangle Reach(int width, int height)
        {
            var all = new Rectangle(0, 0, width, height);
            if ((WideSearch || Debug) && learned.IsEmpty && !Waiting) return all;
            Rectangle place = Frame.Scale(measured, width, height);
            if (!learned.IsEmpty) place = Rectangle.Union(place, Frame.Scale(learned, width, height));
            if (menuSeen != DateTime.MinValue) place = Rectangle.Union(place, menuAt);
            place.Height *= 2;   // and the button below
            place.Inflate(place.Width / 12, place.Height / 8);
            return Rectangle.Intersect(place, all);
        }

        // Every check. true = A was pressed on Start
        public bool Check(Bitmap shot, DateTime now, bool running, bool report)
        {
            if (samples.Count == 0) return false;
            Rectangle normal = Frame.Scale(measured, shot.Width, shot.Height);
            Rectangle place = normal;
            double value = ButtonAt(shot, place);
            // A place the wider search found before is checked as well
            if (WideSearch && !learned.IsEmpty)
            {
                Rectangle other = Frame.Scale(learned, shot.Width, shot.Height);
                double otherValue = ButtonAt(shot, other);
                if (otherValue > value)
                {
                    value = otherValue;
                    place = other;
                }
            }
            if (value >= 0.50 && value < ButtonNeeds) place = Nearby(shot, place, value);
            Reading reading = Read(shot, place);

            // Not seen at a known place: look in a wider area, also a bit smaller and larger. With the setting the result
            // is used for the start; in debug mode it is only written to the log
            bool debug = Debug && report, found = false;
            string wideText = "";
            if ((reading == null || !reading.Seen) && ((WideSearch && now >= nextSearch) || debug))
            {
                nextSearch = now.AddMilliseconds(running || !learned.IsEmpty ? 1000 : 300);
                Rectangle foundPlace;
                Reading wide = Search(shot, normal, out foundPlace, out wideText);
                if (wide != null && wide.Seen && WideSearch)
                {
                    place = foundPlace;
                    reading = wide;
                    found = true;
                }
            }
            Place = reading == null ? Rectangle.Empty : place;
            if (reading == null) return false;
            if (debug)
                log.Write(string.Format("Debug: start button {0:0.00} (needs 0.90), word {1:0.00} (needs 0.65){2}",
                    reading.Button, reading.Word, wideText));
            if (found) Learn(place, shot);

            return Pressed(shot, now, place, reading.AnyWord);
        }

        // "value": how well the word fits at the place, with the button highlighted or not
        private bool Pressed(Bitmap shot, DateTime now, Rectangle place, double value)
        {
            // Without highlight only the word tells where the button is: the place where it was before may fit better
            if (menuSeen != DateTime.MinValue && place != menuAt)
            {
                Reading before = Read(shot, menuAt);
                if (before != null && before.AnyWord > value)
                {
                    value = before.AnyWord;
                    place = menuAt;
                }
            }
            bool word = value >= (menuSeen == DateTime.MinValue ? WordNeeds : WordKeeps);   // the Start button is there
            if (word)
            {
                menuAt = place;
                menuSeen = now;
            }
            if (menuSeen == DateTime.MinValue) return false;

            // While the light covers the word, the place where the button was before counts
            var below = new Rectangle(menuAt.X, menuAt.Y + menuAt.Height, menuAt.Width, menuAt.Height);
            bool lit = FrameLight(shot, menuAt) >= FrameNeeds;
            bool gone = !word && (!lit || (now - menuSeen).TotalSeconds >= 1.0);
            if (pressed)
            {
                if (gone) Forget();
                return false;
            }
            if (lit && !gone)
            {
                plainSince = DateTime.MinValue;
                litAt = now;
                PressedAt = now;
                return pressed = Blue(shot, menuAt) - Blue(shot, below) >= FlashNeeds;
            }
            if (litAt == DateTime.MinValue)
            {
                if (gone) Forget();
                return false;
            }
            if (!gone && FrameLight(shot, below) >= MovedNeeds)
            {
                litAt = DateTime.MinValue;
                plainSince = DateTime.MinValue;
                log.Write("Cursor moved from Start to the button below: no timer start");
                return false;
            }
            // The light was missed. After a press the menu stays, after "back" it is gone at once
            if (gone)
            {
                bool missed = (now - litAt).TotalSeconds >= GapSeconds;
                PressedAt = litAt;   // nothing better is known: the last time it was seen before the gap
                Forget();
                return missed;
            }
            if (plainSince == DateTime.MinValue) plainSince = now;
            PressedAt = plainSince.AddSeconds(-LightSeconds);
            return pressed = (now - plainSince).TotalSeconds >= PlainSeconds;
        }

        private void Forget()
        {
            menuSeen = litAt = plainSince = DateTime.MinValue;
            pressed = false;
        }

        // Average colour of a part of the picture: red, green, blue
        private static double[] Average(Bitmap shot, Rectangle area)
        {
            var sum = new long[3];
            BitmapData data = shot.LockBits(area, ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                var row = new byte[area.Width * 3];
                for (int y = 0; y < area.Height; y++)
                {
                    Marshal.Copy(new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride), row, 0, row.Length);
                    for (int i = 0; i < row.Length; i++) sum[2 - i % 3] += row[i];
                }
            }
            finally { shot.UnlockBits(data); }
            double count = area.Width * area.Height;
            return new[] { sum[0] / count, sum[1] / count, sum[2] / count };
        }

        // The brightest row of the upper frame, 0..255
        private static double FrameLight(Bitmap shot, Rectangle button)
        {
            if (!Inside(shot, button)) return 0.0;
            double best = 0;
            for (int y = 0; y <= button.Height * 16 / 82; y++)
            {
                double[] row = Average(shot, new Rectangle(button.X + button.Width * 40 / 310, button.Y + y, Math.Max(1, button.Width * 230 / 310), 1));
                best = Math.Max(best, (row[0] + row[1] + row[2]) / 3);
            }
            return best;
        }

        // Blue in relation to red inside of the button, left and right of the longest word
        private static double Blue(Bitmap shot, Rectangle button)
        {
            if (!Inside(shot, button)) return 0.0;
            int width = Math.Max(1, button.Width * 26 / 310), top = button.Y + button.Height * 22 / 82, height = Math.Max(1, button.Height * 38 / 82);
            double[] left = Average(shot, new Rectangle(button.X + button.Width * 18 / 310, top, width, height));
            double[] right = Average(shot, new Rectangle(button.X + button.Width * 266 / 310, top, width, height));
            return (left[2] + right[2]) / Math.Max(1.0, left[0] + right[0]);
        }

        private static bool Inside(Bitmap shot, Rectangle area)
        {
            return area.X >= 0 && area.Y >= 0 && area.Right <= shot.Width && area.Bottom <= shot.Height;
        }

        private static SmallPicture Cut(Bitmap image, Rectangle area)
        {
            using (Bitmap cut = image.Clone(area, PixelFormat.Format24bppRgb))
                return SmallPicture.From(cut);
        }

        private static Rectangle WordArea(Rectangle button)
        {
            return new Rectangle(button.X + button.Width * 60 / 310, button.Y + button.Height * 22 / 82,
                button.Width * 190 / 310, button.Height * 40 / 82);
        }

        // The highest value of all languages, 0 outside of the picture
        private double ButtonAt(Bitmap shot, Rectangle area)
        {
            if (!Inside(shot, area)) return 0.0;
            SmallPicture small = Cut(shot, area);
            double best = 0;
            foreach (Sample sample in samples) best = Math.Max(best, sample.Button.Compare(small));
            return best;
        }

        // The thin frame of the button makes the value drop a lot when the capture is a few pixels off. When the button
        // looks close, nearby positions are tried and the best one counts
        private Rectangle Nearby(Bitmap shot, Rectangle area, double value)
        {
            int stepX = Math.Max(1, area.Width / 100), stepY = Math.Max(1, area.Height / 30);
            Rectangle best = area;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var moved = new Rectangle(area.X + dx * stepX, area.Y + dy * stepY, area.Width, area.Height);
                    double movedValue = ButtonAt(shot, moved);
                    if (movedValue <= value) continue;
                    value = movedValue;
                    best = moved;
                }
            return best;
        }

        // Button and word at a place, null = not inside the picture
        private Reading Read(Bitmap shot, Rectangle area)
        {
            if (!Inside(shot, area)) return null;
            SmallPicture button, word;
            using (Bitmap cut = shot.Clone(area, PixelFormat.Format24bppRgb))
            {
                button = SmallPicture.From(cut);
                if (area.Size == sampleSize) word = Cut(shot, WordArea(area));
                else
                {
                    // The button has another size than start.png (smaller or larger capture): bring it to that size first
                    // and cut the word out there. Cut out of the capture directly, the word area is rounded to whole
                    // pixels, which moves and stretches the thin letters
                    using (var sized = new Bitmap(sampleSize.Width, sampleSize.Height, PixelFormat.Format24bppRgb))
                    {
                        using (Graphics g = Graphics.FromImage(sized))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                            g.PixelOffsetMode = PixelOffsetMode.Half;
                            g.DrawImage(cut, new Rectangle(Point.Empty, sampleSize));
                        }
                        word = Cut(sized, WordArea(new Rectangle(Point.Empty, sampleSize)));
                    }
                }
            }

            Reading main = Measure(samples[0], button, word), other = null;
            double anyWord = main.Word;
            for (int i = 1; i < samples.Count; i++)
            {
                Reading one = Measure(samples[i], button, word);
                anyWord = Math.Max(anyWord, one.Word);
                if (other == null || one.Button + one.Word > other.Button + other.Word) other = one;
            }
            main.AnyWord = anyWord;
            if (other == null) return main;
            other.AnyWord = anyWord;
            if (main.Button >= ButtonNeeds || other.Button >= ButtonNeeds)
                pictures.NoteLanguage(main.Sample.Language, main.Word, other.Sample.Language, other.Word, WordNeeds);
            return other.Button + other.Word > main.Button + main.Word ? other : main;
        }

        private static Reading Measure(Sample sample, SmallPicture button, SmallPicture word)
        {
            return new Reading { Sample = sample, Button = sample.Button.Compare(button), Word = sample.Word.Compare(word) };
        }

        // The wider search, then the last pixel: move and resize the place by one pixel as long as the value rises
        private Reading Search(Bitmap shot, Rectangle normal, out Rectangle place, out string text)
        {
            place = Rectangle.Empty;
            ButtonSearch.Place? result = null;
            try { result = search.Find(shot, normal); }
            catch (Exception) { }   // the extra search must never stop the checks of the splits
            text = string.Format(", wider area: nothing (fit {0:0.00})", result == null ? 0.0 : result.Value.Fit);
            if (result == null || result.Value.Fit < 0.60) return null;

            place = new Rectangle((int)Math.Round(result.Value.X), (int)Math.Round(result.Value.Y),
                Math.Max(1, (int)Math.Round(result.Value.Width)), Math.Max(1, (int)Math.Round(result.Value.Height)));
            double value = ButtonAt(shot, place);
            for (int round = 0; round < 4 && value < 0.97; round++)
            {
                Rectangle best = place;
                double bestValue = value;
                for (int change = 0; change < 8; change++)
                {
                    int sign = change % 2 == 0 ? 1 : -1;
                    var changed = new Rectangle(place.X + (change < 2 ? sign : 0), place.Y + (change / 2 == 1 ? sign : 0),
                        place.Width + (change / 2 == 2 ? sign : 0), place.Height + (change / 2 == 3 ? sign : 0));
                    if (changed.Width < 4 || changed.Height < 4) continue;
                    double changedValue = ButtonAt(shot, changed);
                    if (changedValue <= bestValue) continue;
                    bestValue = changedValue;
                    best = changed;
                }
                if (bestValue <= value) break;
                place = best;
                value = bestValue;
            }
            Reading reading = Read(shot, place);
            if (reading == null) return null;
            // Place and size as in a 1669x933 picture, so logs of different captures can be compared
            text = string.Format(", wider area: {0:0.00}, word {1:0.00} at {2:+0;-0;0},{3:+0;-0;0} px, size {4:0}x{5:0} %{6}",
                reading.Button, reading.Word, (place.X - normal.X) * Frame.MeasuredWidth / shot.Width,
                (place.Y - normal.Y) * Frame.MeasuredHeight / shot.Height,
                100.0 * place.Width / normal.Width, 100.0 * place.Height / normal.Height,
                WideSearch || !reading.Seen ? "" : " (not used: the setting for the wider search is off)");
            return reading;
        }

        // Found by the wider search: from now on this place is checked every time
        private void Learn(Rectangle place, Bitmap shot)
        {
            double byX = Frame.MeasuredWidth / shot.Width, byY = Frame.MeasuredHeight / shot.Height;
            learned = new Rectangle((int)Math.Round(place.X * byX), (int)Math.Round(place.Y * byY),
                (int)Math.Round(place.Width * byX), (int)Math.Round(place.Height * byY));
            log.Write(string.Format("Start button found at another place than measured: {0:+0;-0;0},{1:+0;-0;0} px, size {2:0}x{3:0} % "
                + "(in a 1669x933 picture). It is checked there too from now on. If region.txt does not show exactly the "
                + "game picture (borders, cut edges), correct it: other checks use measured places too",
                learned.X - measured.X, learned.Y - measured.Y,
                100.0 * learned.Width / measured.Width, 100.0 * learned.Height / measured.Height));
        }
    }
}
