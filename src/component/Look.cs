// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace OoT26
{
    // The parts of the rendered picture art\menu.jpg, in its pixels (three for every pixel of the page at 100 %)
    internal static class Part
    {
        public static readonly Rectangle Card = new Rectangle(0, 0, 1392, 408), RowOn = new Rectangle(0, 408, 1392, 168),
            RowOff = new Rectangle(0, 576, 1392, 168), RowGlow = new Rectangle(0, 744, 1392, 168),
            Button = new Rectangle(0, 912, 456, 132), ButtonGlow = new Rectangle(456, 912, 456, 132),
            Small = new Rectangle(912, 912, 264, 90), SmallGlow = new Rectangle(1176, 912, 264, 90),
            SwitchOn = new Rectangle(912, 1008, 120, 72), SwitchOff = new Rectangle(1032, 1008, 120, 72),
            TickOn = new Rectangle(1152, 1008, 48, 48), TickOff = new Rectangle(1200, 1008, 48, 48),
            Title = new Rectangle(216, 1080, 900, 144), GemGreen = new Rectangle(0, 1236, 144, 240),
            GemAmber = new Rectangle(156, 1236, 144, 240), GemGrey = new Rectangle(312, 1236, 144, 240),
            Watch = new Rectangle(480, 1248, 240, 240);
    }

    // Colours, fonts and pictures: wood, brass and glass, rendered by art\menu.html. Colours and fonts are for the text on
    // them. A part is scaled once for every size and kept
    internal sealed class Look : IDisposable
    {
        public static readonly Color Cream = Color.FromArgb(250, 240, 214), Soft = Color.FromArgb(222, 202, 164), Gold = Color.FromArgb(236, 190, 98),
            Night = Color.FromArgb(24, 14, 8), Input = Color.FromArgb(17, 10, 6),
            Brass = Color.FromArgb(150, 108, 48), Pale = Color.FromArgb(150, 130, 100), Tone = Color.FromArgb(40, 25, 15);
        private static Bitmap menu, forest, wood;
        private readonly Dictionary<string, Bitmap> sized = new Dictionary<string, Bitmap>();

        public float Scale { get; private set; }
        public Font Text { get; private set; }
        public Font Small { get; private set; }
        public Font Bold { get; private set; }
        public Font Large { get; private set; }

        public Look(float scale)
        {
            SetScale(scale);
        }

        // The controls must take the new fonts before the old ones are gone: the caller disposes what it gets back
        public Font[] SetScale(float scale)
        {
            Font[] before = { Text, Small, Bold, Large };
            Scale = scale;
            Forget();
            Text = Make("Candara", 14.5f, FontStyle.Regular);
            Small = Make("Segoe UI", 11.5f, FontStyle.Regular);   // for small numbers easier to read
            Bold = Make("Candara", 15.5f, FontStyle.Bold);
            Large = Make("Candara", 20, FontStyle.Bold);
            return before;
        }

        // Every Windows since 7 has Candara. A missing font would silently become another one that is wider
        private Font Make(string name, float pixels, FontStyle style)
        {
            var font = new Font(name, pixels * Scale, style, GraphicsUnit.Pixel);
            if (font.Name == name) return font;
            font.Dispose();
            return new Font("Segoe UI", pixels * .87f * Scale, style, GraphicsUnit.Pixel);
        }

        public int P(double pixels) { return (int)Math.Round(pixels * Scale); }

        // --- Pictures. They are read once and stay until LiveSplit closes

        private static Bitmap Menu { get { return menu ?? (menu = Join(Read("menu.jpg"), Read("menu-alpha.png"))); } }

        // The forest above a wall of boards
        public static Bitmap Page { get { return forest ?? (forest = Read("page.jpg")); } }

        // Dark boards that can be put next to each other without a seam
        public static Bitmap Wood { get { return wood ?? (wood = Read("wood.jpg")); } }

        // In the format that is drawn fastest
        private static Bitmap Read(string name)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (Image file = Image.FromStream(stream))
            {
                var picture = new Bitmap(file.Width, file.Height, PixelFormat.Format32bppPArgb);
                using (Graphics g = Graphics.FromImage(picture)) g.DrawImage(file, 0, 0, file.Width, file.Height);
                return picture;
            }
        }

        // The colours of one picture with the brightness of the other as cover: much smaller than one PNG
        private static Bitmap Join(Bitmap colours, Bitmap cover)
        {
            var all = new Rectangle(Point.Empty, colours.Size);
            BitmapData to = colours.LockBits(all, ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb), from = cover.LockBits(all, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            var a = new byte[to.Stride * to.Height];
            var b = new byte[a.Length];
            Marshal.Copy(to.Scan0, a, 0, a.Length);
            Marshal.Copy(from.Scan0, b, 0, b.Length);
            for (int i = 0; i < a.Length; i += 4)
            {
                int part = b[i];
                for (int k = 0; k < 3; k++) a[i + k] = (byte)(a[i + k] * part / 255);
                a[i + 3] = (byte)part;
            }
            Marshal.Copy(a, 0, to.Scan0, a.Length);
            colours.UnlockBits(to);
            cover.UnlockBits(from);
            cover.Dispose();
            return colours;
        }

        // --- Drawing ---

        // A part in this size
        public void Draw(Graphics g, Rectangle part, Rectangle to)
        {
            if (to.Width > 0 && to.Height > 0) g.DrawImageUnscaled(Sized(part, to.Size, 0), to.Location);
        }

        // The colourless gem in another colour. Light stays light
        public void Gem(Graphics g, Color colour, Rectangle to)
        {
            if (to.Width <= 0 || to.Height <= 0) return;
            float[] light = { .30f, .59f, .11f };
            var rows = new float[5][];
            for (int i = 0; i < 3; i++) rows[i] = new[] { light[i] * colour.R / 180f, light[i] * colour.G / 180f, light[i] * colour.B / 180f, 0, 0 };
            rows[3] = new float[] { 0, 0, 0, 1, 0 };
            rows[4] = new float[] { 0, 0, 0, 0, 1 };
            Bitmap gem = Sized(Part.GemGrey, to.Size, 0);
            using (var tint = new ImageAttributes())
            {
                tint.SetColorMatrix(new ColorMatrix(rows));
                g.DrawImage(gem, to, 0, 0, gem.Width, gem.Height, GraphicsUnit.Pixel, tint);
            }
        }

        // A part whose edge keeps its thickness, for plates of any size
        public void Plate(Graphics g, Rectangle part, Rectangle to)
        {
            if (to.Width > 0 && to.Height > 0) g.DrawImageUnscaled(Sized(part, to.Size, 33), to.Location);
        }

        // Only the brass edge of a plate
        public void Rim(Graphics g, Rectangle to)
        {
            using (Region before = g.Clip)
            {
                g.ExcludeClip(Rectangle.Inflate(to, -P(6), -P(6)));
                Plate(g, Part.Small, Rectangle.Inflate(to, P(2), P(2)));
                g.Clip = before;
            }
        }

        private Bitmap Sized(Rectangle part, Size size, int edge)
        {
            string key = part.X + " " + part.Y + " " + size.Width + " " + size.Height + " " + edge;
            Bitmap made;
            if (sized.TryGetValue(key, out made)) return made;
            if (sized.Count > 300) Forget();   // a window is being resized
            made = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(made))
            {
                Best(g);
                if (edge == 0) Copy(g, part, new Rectangle(Point.Empty, size));
                else
                {
                    int thick = Math.Min(P(edge / 3.0), Math.Min(size.Width, size.Height) / 2);
                    int[] fromX = { 0, edge, part.Width - edge, part.Width }, fromY = { 0, edge, part.Height - edge, part.Height };
                    int[] toX = { 0, thick, size.Width - thick, size.Width }, toY = { 0, thick, size.Height - thick, size.Height };
                    for (int i = 0; i < 3; i++)
                        for (int k = 0; k < 3; k++)
                            Copy(g, Rectangle.FromLTRB(part.X + fromX[i], part.Y + fromY[k], part.X + fromX[i + 1], part.Y + fromY[k + 1]),
                                Rectangle.FromLTRB(toX[i], toY[k], toX[i + 1], toY[k + 1]));
                }
            }
            return sized[key] = made;
        }

        // Without neighbours: scaling would mix in what lies next to the part
        private static void Copy(Graphics g, Rectangle part, Rectangle to)
        {
            if (to.Width <= 0 || to.Height <= 0) return;
            using (var single = new ImageAttributes())
            using (Bitmap cut = Menu.Clone(part, PixelFormat.Format32bppPArgb))
            {
                single.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(cut, to, 0, 0, part.Width, part.Height, GraphicsUnit.Pixel, single);
            }
        }

        public static void Best(Graphics g)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        private void Forget()
        {
            foreach (Bitmap one in sized.Values) one.Dispose();
            sized.Clear();
        }

        // Letters lie on wood: a dark edge below them keeps them readable
        public static void Write(Graphics g, string words, Font font, Rectangle area, Color colour, TextFormatFlags flags)
        {
            flags |= TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            var below = area;
            below.Offset(1, 1);
            TextRenderer.DrawText(g, words, font, below, Color.FromArgb(18, 9, 4), flags);
            TextRenderer.DrawText(g, words, font, area, colour, flags);
        }

        public void Dispose()
        {
            Forget();
            foreach (Font font in new[] { Text, Small, Bold, Large }) font.Dispose();
        }
    }

    // The page paints the background of its controls itself. Some LiveSplit versions have a colour theme that gives every
    // button a new background colour
    internal interface IBackground
    {
        void PaintBehind(Graphics g, Control control);
    }

    // A setting on a wooden plate with a switch, a name and one line that says what it does. Works like every check box,
    // also with the keyboard
    internal sealed class SwitchCard : CheckBox
    {
        private readonly Look look;
        private readonly string words;
        private bool over;

        public SwitchCard(Look look, string caption, string words)
        {
            this.look = look;
            this.words = words;
            Text = caption;
            AccessibleDescription = words;
            AutoSize = false;
            UseMnemonic = false;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var behind = Parent as IBackground;
            if (behind != null) behind.PaintBehind(e.Graphics, this);
        }

        protected override void OnMouseEnter(EventArgs e) { over = true; BringToFront(); Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            OnPaintBackground(e);
            look.Draw(g, Checked ? Part.RowOn : Part.RowOff, ClientRectangle);
            if (over || Focused && ShowFocusCues) look.Draw(g, Part.RowGlow, ClientRectangle);
            int height = look.P(24), width = look.P(40), x = look.P(17);
            look.Draw(g, Checked ? Part.SwitchOn : Part.SwitchOff, new Rectangle(x, (Height - height) / 2, width, height));
            Color pale = Enabled ? Look.Soft : Color.FromArgb(128, 118, 104);
            int left = x + width + look.P(12), right = Width - left - look.P(12);
            Look.Write(g, Text, look.Bold, new Rectangle(left, Height / 2 - look.P(18), right, look.P(19)), Checked ? Look.Cream : pale, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            Look.Write(g, words, look.Small, new Rectangle(left, Height / 2 + look.P(1), right, look.P(16)), pale, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    // A wooden button. "Chosen": the page that is open
    internal sealed class CardButton : Button
    {
        private readonly Look look;
        private bool over, chosen = true;

        public CardButton(Look look, string caption)
        {
            this.look = look;
            Text = caption;
            UseMnemonic = false;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        }

        public bool Chosen { get { return chosen; } set { chosen = value; Invalidate(); } }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var behind = Parent as IBackground;
            if (behind != null) behind.PaintBehind(e.Graphics, this);
        }

        protected override void OnMouseEnter(EventArgs e) { over = true; BringToFront(); Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { over = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            OnPaintBackground(e);
            look.Draw(e.Graphics, Part.Button, ClientRectangle);
            if (!chosen)
                using (var shade = new SolidBrush(Color.FromArgb(120, 10, 5, 2)))
                    e.Graphics.FillRectangle(shade, Rectangle.Inflate(ClientRectangle, -look.P(9), -look.P(9)));
            if (over || Focused && ShowFocusCues) look.Draw(e.Graphics, Part.ButtonGlow, ClientRectangle);
            Look.Write(e.Graphics, Text, look.Bold, ClientRectangle, chosen ? Look.Cream : Look.Soft, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
}
