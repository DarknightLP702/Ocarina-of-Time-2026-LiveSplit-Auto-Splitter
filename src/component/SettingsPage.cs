// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace OoT26
{
    // The page of the component in the layout settings of LiveSplit. "Overview" is all most people need: what the
    // autosplitter sees, whether everything is fine, and what it may do. The rest is on "More". The page fills
    // the window of LiveSplit and grows with it
    public sealed partial class SettingsPage : UserControl, IBackground
    {
        private const int PageWidth = 476, PageHeight = 510;   // all places on the page are given for this size
        private const string HelpPage = "https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter#readme";

        private readonly Action changed;
        private readonly Func<Status> readStatus;
        private readonly Func<Bitmap> takePicture, takeFullPicture;
        private readonly Func<string> dataFolder, logFolder;
        private readonly Look look;
        private readonly ToolTip tips = new ToolTip { AutoPopDelay = 20000 };
        private readonly Timer clock = new Timer { Interval = 400 };
        private readonly List<Control> overview = new List<Control>(), more = new List<Control>();
        private readonly Dictionary<Control, Rectangle> places = new Dictionary<Control, Rectangle>();
        private int left;                // of the page in a window that is wider than the page can grow
        private readonly SwitchCard start, split, reset, autoReset, wide, debug, preview, wooden, woodenTimer, updates, testVersions;
        private readonly CardButton overviewTab, moreTab, choose, update, older;
        private readonly bool early = Updater.RunningEarly;   // a test version is running
        private string notice = "";      // about a newer version
        private bool byHand;                          // the two switches for updates are off and grey
        private Updater.Age age = Updater.Age.Unknown;
        private UpdateCheck check = UpdateCheck.Full;
        private readonly TextBox folder = new TextBox();
        private readonly PictureBox game = new PictureBox();
        private Bitmap back;             // everything that does not change, painted once
        private bool showMore, showSplits;
        private Status status = new Status();
        private string headline = "", details = "";
        private bool filling;            // the switches are being set by the program

        // Put aside by the tests, so that they open no window
        private Func<DialogResult> askPicture;
        private Action<string> showFile;
        private readonly LogShare share = new LogShare();
        private bool askLog = true;   // the setting, its box is in the window of the log
        private Action<string> say;

        // "changed" is called after every change by the user, "readStatus" and "takePicture" while the page is visible.
        // The page disposes the pictures. The two folders are the ones in use, for the buttons
        public SettingsPage(Action changed, Func<Status> readStatus, Func<Bitmap> takePicture, Func<string> dataFolder,
            Func<string> logFolder, Func<Bitmap> takeFullPicture)
        {
            this.dataFolder = dataFolder;
            this.logFolder = logFolder;
            this.takeFullPicture = takeFullPicture;
            askPicture = () => MessageBox.Show(this, "Add a picture of your game to the log? Only needed if something goes wrong.\nIt can show private things, for example a chat or a name.",
                Component.Name, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            showFile = file => share.Ready(file, FindForm(), askLog, value => { askLog = value; Changed(); });
            say = words => MessageBox.Show(this, words, Component.Name);
            this.changed = changed;
            this.readStatus = readStatus;
            this.takePicture = takePicture;
            AutoScaleMode = AutoScaleMode.None;   // scaled here
            using (Graphics g = CreateGraphics()) look = new Look(g.DpiX / 96f);
            Font = look.Text;
            DoubleBuffered = true;
            Size = new Size(P(PageWidth), P(PageHeight));

            overviewTab = Button(null, 102, 70, 90, 40, "Overview", () => Show(0));
            moreTab = Button(null, 284, 70, 90, 40, "More", () => Show(1));

            // Left of the tabs, on both pages. Only there when there is something to do
            update = Button(null, 4, 70, 96, 40, "", () => Updater.Press(FindForm()));
            update.Visible = false;

            game.BackColor = Color.FromArgb(10, 14, 14);
            game.SizeMode = PictureBoxSizeMode.StretchImage;
            tips.SetToolTip(game, "This is what the autosplitter sees. It must show only your game");
            Add(overview, game, 23, 129, 192, 109);
            choose = Button(overview, 223, 203, 232, 40, "Choose the folder...", Browse);

            start = Switch(overview, 251, "Start the timer", "when you press Start in the game", "Starts at the question \"Start / Cancel\" of a new file");
            split = Switch(overview, 301, "Split", "at every split it knows", "The log says which of your splits it knows. The others are split by hand");
            reset = Switch(overview, 351, "Start over", "when you press Start again during a run", "Resets the timer and starts it again");
            autoReset = Switch(overview, 401, "Reset after a finished run", "10 seconds after the last split", "New best times are kept without asking");
            Button(overview, 6, 459, 168, 44, "Set up the picture", () => Open(Path.Combine(dataFolder(), "region.txt")),
                "Opens region.txt: only needed if the picture above does not show your game");
            Button(overview, 182, 459, 138, 44, "Share my log", MakeReport, "Perfect runs are welcome too, not only problems. Makes one ZIP to paste into Discord, nothing is sent by itself");
            Button(overview, 328, 459, 142, 44, "Help", () => Open(HelpPage), "Opens the instructions in the browser");

            wide = Switch(more, 116, "Look harder for the Start button", "if the timer does not start by itself", "For captures that crop, shift or shrink the picture. Leave it off when the timer starts");
            debug = Switch(more, 166, "Write more into the log", "before a run in which something could go wrong", "Debug mode: Start button, Game Over and brightness every second");
            preview = Switch(more, 216, "Save a test picture", "to check in full size what the autosplitter sees", "_current.png in the folder of the log, only for the setup. Turn it off again afterwards");
            folder.BorderStyle = BorderStyle.FixedSingle;
            tips.SetToolTip(folder, "Folder oot26_images with the pictures and rules. Empty: next to the DLL");
            // Not with every letter: the data is read again each time. Enter closes the settings without leaving the box
            folder.Leave += (sender, e) => Changed();
            folder.PreviewKeyDown += (sender, e) => { if (e.KeyCode == Keys.Enter) Changed(); };
            Add(more, folder, 140, 429, 196, 24);
            Button(more, 344, 423, 116, 36, "Choose...", Browse);
            Button(more, 6, 459, 172, 44, "Open this folder", () => Open(dataFolder()), "Your pictures, rules and region.txt");
            Button(more, 298, 459, 172, 44, "Open the log", () => Open(logFolder()), "What was detected and why");
            wooden = Switch(more, 266, "All of LiveSplit in this look", "wood for the windows and menus", "Only the look, nothing is saved in your layout");
            woodenTimer = Switch(more, 316, "Timer in this look too", "leave it off if your stream makes the timer transparent", "Wood behind the splits. Your layout is not changed. A layout with an own picture, video or green screen keeps it");
            updates = Switch(more, 366, "Look for updates", "never during a run", "Asks GitHub at the start, and after a reset at most every 30 minutes. Nothing about you is sent. A test version finds its full version also when this is off", () => Pick(false));
            testVersions = Switch(more, 366, "Test versions too", early ? "on: you have one" : "for people who help testing", early ? "You have a test version: newer ones are offered too. The way out is the button \"Back to ...\"" : "Also versions like 3.4.0-rc.1. You can go back to the full version on this page", () => Pick(true));
            places[updates] = new Rectangle(6, 366, 232, 56);
            places[testVersions] = new Rectangle(232, 366, 232, 56);
            // Only with a test version, between the two buttons at the bottom of "More"
            older = Button(null, 182, 459, 112, 44, "", () => Updater.PressBack(FindForm()), "The last full version again. It asks first");
            older.Visible = false;
            MakeSplitsTab();
            Show(false);

            // Shown: go on. That the window was closed is not reported, the clock finds out
            clock.Tick += (sender, e) => { if (Visible) ShowStatus(); else clock.Stop(); };
            VisibleChanged += (sender, e) =>
            {
                if (!Visible) return;
                clock.Start();
                ShowStatus();
            };
        }

        // --- Building the page ---

        private int P(double pixels) { return look.P(pixels); }
        private Rectangle Area(int x, int y, int width, int height) { return new Rectangle(left + P(x), P(y), P(width), P(height)); }

        private void Add(List<Control> page, Control control, int x, int y, int width, int height)
        {
            if (page != null) page.Add(control);
            places[control] = new Rectangle(x, y, width, height);
            Controls.Add(control);
        }

        private SwitchCard Switch(List<Control> page, int y, string caption, string words, string tip, Action action = null)
        {
            var card = new SwitchCard(look, caption, words);
            card.CheckedChanged += (sender, e) => (action ?? Changed)();
            tips.SetToolTip(card, tip);
            Add(page, card, 6, y, PageWidth - 12, 56);
            return card;
        }

        private CardButton Button(List<Control> page, int x, int y, int width, int height, string caption, Action action, string tip = "")
        {
            var button = new CardButton(look, caption);
            button.Click += (sender, e) => action();
            tips.SetToolTip(button, tip);
            Add(page, button, x, y, width, height);
            return button;
        }

        // LiveSplit puts the page into its window: take all of it
        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            if (Parent != null) Dock = DockStyle.Fill;
        }

        // Some LiveSplit versions leave an edge and room for a scroll bar around the page: not needed, it always fits
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            if (Parent == null) base.SetBoundsCore(x, y, width, height, specified);
            else base.SetBoundsCore(0, 0, Parent.ClientSize.Width, Parent.ClientSize.Height, BoundsSpecified.All);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (places.Count > 0) Place();
        }

        // Everything as large as the window allows
        private void Place()
        {
            if (Width < 50 || Height < 50) return;   // minimised
            Margin = Padding.Empty;
            var around = Parent as ScrollableControl;
            if (around != null) around.AutoScroll = false;
            float scale = Math.Min(3f, Math.Min((float)Width / PageWidth, (float)Height / PageHeight));
            Font[] before = Math.Abs(scale - look.Scale) > .001f ? look.SetScale(scale) : null;
            left = (Width - P(PageWidth)) / 2;
            SuspendLayout();
            Font = look.Text;
            folder.Font = look.Small;
            folder.BackColor = Look.Input;
            folder.ForeColor = Look.Cream;
            which.Font = limit.Font = look.Small;
            which.BackColor = limit.BackColor = Look.Input;
            which.ForeColor = limit.ForeColor = Look.Cream;
            foreach (KeyValuePair<Control, Rectangle> place in places)
                place.Key.Bounds = Area(place.Value.X, place.Value.Y, place.Value.Width, place.Value.Height);
            ResumeLayout();
            if (before != null) foreach (Font font in before) font.Dispose();
            NewBack();
        }

        private void NewBack()
        {
            if (back != null) back.Dispose();
            back = null;
            Invalidate(true);
        }

        private void Show(bool second) { Show(second ? 1 : 0); }

        // 0 = "Overview", 1 = "More", 2 = "My splits"
        private void Show(int page)
        {
            bool second = page == 1, first = page == 0;
            showMore = second;
            showSplits = page == 2;
            overviewTab.Chosen = first;
            moreTab.Chosen = second;
            splitsTab.Chosen = showSplits;
            if (!showSplits) Release();
            SuspendLayout();
            foreach (Control control in overview) control.Visible = first && (control != choose || status.NoData);
            foreach (Control control in mySplits) control.Visible = showSplits;
            foreach (Control control in more) control.Visible = second;
            older.Visible = second && older.Text != "";
            ResumeLayout();
            NewBack();
            if (showSplits && tools != null) ShowSplits();
        }

        private void PaintBack()
        {
            back = new Bitmap(Width, Height);
            using (Graphics g = Graphics.FromImage(back))
            {
                g.Clear(Look.Night);
                Look.Best(g);
                Bitmap page = Look.Page;
                // The forest as high as the head of the page, below it the boards. What does not fit is cut
                float edge = page.Width * 89f / PageWidth, wide = (float)Width / page.Width;
                float head = 89 * look.Scale, high = Math.Min(edge, head / wide), boards = Math.Max(wide, (Height - head) / (page.Height - edge));
                g.DrawImage(page, new RectangleF(0, 0, Width, head + 1), new RectangleF(0, (edge - high) * .5f, page.Width, high), GraphicsUnit.Pixel);
                g.DrawImage(page, new RectangleF(0, head, Width, Height - head), new RectangleF((page.Width - Width / boards) / 2, edge, Width / boards, (Height - head) / boards), GraphicsUnit.Pixel);
                look.Draw(g, Part.Title, Area(10, 6, 300, 48));
                look.Draw(g, Part.Watch, Area(PageWidth - 88, 3, 78, 78));
                // The gem of the version: green = newest, gold = newest test version, orange = there is a newer one
                Rectangle gem = Area(19, 51, 11, 18);
                if (age == Updater.Age.Newest) look.Draw(g, Part.GemGreen, gem);
                else if (age == Updater.Age.Unknown) look.Draw(g, Part.GemGrey, gem);
                else look.Gem(g, age == Updater.Age.Test ? Color.FromArgb(255, 214, 60) : Color.FromArgb(255, 120, 30), gem);
                string words = notice != "" ? notice : age == Updater.Age.Newest ? "up to date" : age == Updater.Age.Test ? "test version, up to date" : byHand ? "updated by hand" : "";
                Look.Write(g, "Version " + Component.Version + (words == "" ? "" : "  -  " + words), look.Small, Area(34, 52, 346, 16), Look.Cream, TextFormatFlags.Default);
                // A quiet echo of the banner ornament, where the green head ends
                int ornamentY = (int)Math.Round(head), middle = left + P(PageWidth / 2);
                using (var line = new Pen(Look.Brass, Math.Max(1f, look.Scale)))
                using (var gold = new SolidBrush(Look.Gold))
                {
                    g.DrawLine(line, left + P(12), ornamentY, middle - P(9), ornamentY);
                    g.DrawLine(line, middle + P(9), ornamentY, left + P(PageWidth - 12), ornamentY);
                    Point[] diamond = { new Point(middle, ornamentY - P(3)), new Point(middle + P(4), ornamentY),
                        new Point(middle, ornamentY + P(3)), new Point(middle - P(4), ornamentY) };
                    g.FillPolygon(gold, diamond);
                }
                if (showSplits)
                {
                    look.Plate(g, Part.RowOff, Area(6, 112, PageWidth - 12, 198));
                    look.Plate(g, Part.RowOff, Area(6, 311, PageWidth - 12, 38));
                    look.Plate(g, Part.RowOff, Area(6, 404, PageWidth - 12, 54));
                    Look.Write(g, "Split", look.Bold, Area(20, 321, 44, 20), Look.Cream, TextFormatFlags.Default);
                    Look.Write(g, "Needs %", look.Bold, Area(334, 321, 66, 20), Look.Cream, TextFormatFlags.Default);
                }
                else if (!showMore) look.Draw(g, Part.Card, Area(6, 116, PageWidth - 12, 136));
                else
                {
                    look.Plate(g, Part.RowOff, Area(6, 424, PageWidth - 12, 34));
                    Look.Write(g, "oot26_images:", look.Bold, Area(24, 431, 112, 20), Look.Cream, TextFormatFlags.Default);
                }
            }
        }

        void IBackground.PaintBehind(Graphics g, Control control)
        {
            if (back == null) PaintBack();
            g.DrawImageUnscaled(back, -control.Left, -control.Top);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (back == null) PaintBack();
            e.Graphics.DrawImageUnscaled(back, 0, 0);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (showSplits) PaintSplits(e.Graphics);
            if (showMore || showSplits) return;
            look.Draw(e.Graphics, status.Kind == StatusKind.Ready ? Part.GemGreen : status.Kind == StatusKind.Attention ? Part.GemAmber : Part.GemGrey, Area(228, 126, 20, 34));
            Look.Write(e.Graphics, status.Title, look.Large, Area(254, 130, 196, 26), Look.Cream, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            // Only whole lines; a long text gets the smaller letters
            Rectangle area = Area(229, 160, 224, status.NoData ? 46 : 80);
            Font font = TextHeight(e.Graphics, headline, look.Text, area.Width) <= area.Height ? look.Text : look.Small;
            int used = Math.Min(TextHeight(e.Graphics, headline, font, area.Width), area.Height / font.Height * font.Height);
            Look.Write(e.Graphics, headline, font, new Rectangle(area.X, area.Y, area.Width, used), Look.Cream, TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
            int rest = (area.Height - used - P(2)) / look.Small.Height * look.Small.Height;
            if (rest > 0 && !status.NoData)
                Look.Write(e.Graphics, details, look.Small, new Rectangle(area.X, area.Bottom - rest, area.Width, rest), Look.Soft, TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
        }

        private static int TextHeight(Graphics g, string words, Font font, int width)
        {
            return TextRenderer.MeasureText(g, words, font, new Size(width, 9999), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Height;
        }

        // --- What the autosplitter does at the moment ---

        private void ShowStatus()
        {
            ShowUpdate();
            Status now = readStatus();
            if (!ReferenceEquals(now, status))
            {
                bool other = now.NoData != status.NoData;
                string before = status.Title + status.Kind + headline + details;
                status = now;
                headline = Headline(now);
                var lines = new List<string>();
                if (now.Rules != "") lines.Add(now.Rules);
                if (now.Language != "") lines.Add("Game language: " + now.Language);
                if (now.Picture != "") lines.Add("Picture: " + now.Picture);
                details = string.Join("\n", lines.ToArray());
                if (other) choose.Visible = !showMore && !showSplits && now.NoData;
                if (before != now.Title + now.Kind + headline + details)
                {
                    tips.SetToolTip(this, headline + "\n\n" + details);
                    Invalidate(Area(224, 126, PageWidth - 236, 116));
                }
            }
            if (showSplits)
            {
                if (tools != null) ShowSplits();
                return;
            }
            Bitmap picture = takePicture();
            if (picture != null) SetPicture(picture);
            else if (now.Picture == "" && game.Image != null) SetPicture(null);
        }

        private void ShowUpdate()
        {
            string words = Updater.Notice, button = Updater.ButtonText, back = Updater.BackText;
            Updater.Age now = Updater.State;
            if (byHand != Updater.ByHand)
            {
                byHand = !byHand;
                Choose(check);
                NewBack();
            }
            if (words == notice && button == update.Text && back == older.Text && now == age) return;
            notice = words;
            age = now;
            update.Text = button;
            update.Visible = button != "";
            older.Text = back;
            older.Visible = showMore && back != "";
            NewBack();
        }

        private void Choose(UpdateCheck value)
        {
            check = value;
            bool before = filling;
            filling = true;   // the two switches are one setting
            updates.Checked = !byHand && value != UpdateCheck.Off;
            testVersions.Checked = !byHand && (value == UpdateCheck.Test || early && value == UpdateCheck.Full);
            updates.Enabled = testVersions.Enabled = !byHand;   // the saved choice stays
            filling = before;
        }

        // With a test version the second switch goes with the first: it is told about the next test version in any case
        private void Pick(bool second)
        {
            if (filling) return;
            UpdateCheck value = second ? testVersions.Checked || early ? UpdateCheck.Test : UpdateCheck.Full
                : updates.Checked ? UpdateCheck.Full : UpdateCheck.Off;
            Choose(value);
            changed();
        }

        // One or two sentences everybody understands
        private string Headline(Status now)
        {
            if (now.Points.Length > 0) return string.Join("\n", Array.ConvertAll(now.Points, Simple));
            if (now.Split != "") return "Next: " + now.Split;
            if (SelfUpdate.Installed) return "A new version is installed. Start LiveSplit again to use it.";
            if (now.Kind != StatusKind.Ready) return "One moment, please.";
            return !start.Checked ? "Start the timer yourself." : now.StartByRule ? "Enter the dungeon, the timer starts by itself." : "Press Start in the game, the timer starts by itself.";
        }

        // The usual problems without technical words. The exact reason is in the log
        private static string Simple(string point)
        {
            if (point.StartsWith("Capture device not available", StringComparison.Ordinal))
                return "Your capture card was not found, or another program (like OBS) keeps it for itself. The log says more.";
            if (point.StartsWith("The capture device delivers no picture", StringComparison.Ordinal))
                return "Your capture card sends no picture. Is the console on?";
            return char.ToUpperInvariant(point[0]) + point.Substring(1);
        }

        private void SetPicture(Bitmap picture)
        {
            Image old = game.Image;
            game.Image = picture;
            if (old != null) old.Dispose();
        }

        private void Open(string path)
        {
            try
            {
                if (path == HelpPage || path != "" && (File.Exists(path) || Directory.Exists(path))) Process.Start(path);
                else MessageBox.Show(this, "This is not there yet:\n" + path, Component.Name);
            }
            catch (Exception) { }   // no program for it
        }

        // The user sends the file: nothing leaves the PC by itself
        private void MakeReport()
        {
            try
            {
                string logs = logFolder();
                if (logs == "" || !Directory.Exists(logs))
                {
                    say("There is no log yet. Try again in a moment.");
                    return;
                }
                using (Bitmap picture = takeFullPicture())
                {
                    DialogResult answer = picture == null ? DialogResult.No : askPicture();
                    if (answer == DialogResult.Cancel) return;
                    showFile(Report.Make(logs, dataFolder(), readStatus().RuleFile, answer == DialogResult.Yes ? picture : null, DateTime.Now));
                }
            }
            catch (Exception e) { say("The log could not be packed (" + e.GetType().Name + ")."); }
        }

        private void Browse()
        {
            using (var dialog = new FolderBrowserDialog { Description = "Choose the folder oot26_images from the ZIP", SelectedPath = folder.Text })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                string chosen = dialog.SelectedPath, inside = Path.Combine(chosen, "oot26_images");
                if (Directory.Exists(inside)) chosen = inside;   // the folder of the ZIP was chosen
                if (!Directory.Exists(Path.Combine(chosen, "categories")))
                {
                    MessageBox.Show(this, "This is not the right folder. Choose the folder oot26_images from the ZIP.", Component.Name);
                    return;
                }
                folder.Text = chosen;
                Changed();
            }
        }

        // --- Settings ---

        private void Changed()
        {
            if (!filling) changed();
        }

        public void Fill(Options options)
        {
            filling = true;
            start.Checked = options.Start;
            split.Checked = options.Split;
            reset.Checked = options.Reset;
            autoReset.Checked = options.AutoReset;
            wide.Checked = options.WideStart;
            debug.Checked = options.Debug;
            preview.Checked = options.Preview;
            Choose(options.Updates);
            wooden.Checked = options.Wooden;
            woodenTimer.Checked = options.WoodenTimer;
            askLog = options.AskLog;
            folder.Text = options.DataFolder;
            filling = false;
        }

        public Options Read()
        {
            return new Options
            {
                Start = start.Checked, Split = split.Checked, Reset = reset.Checked, AutoReset = autoReset.Checked,
                WideStart = wide.Checked, Debug = debug.Checked, Preview = preview.Checked, Updates = check, Wooden = wooden.Checked, WoodenTimer = woodenTimer.Checked,
                AskLog = askLog, DataFolder = folder.Text.Trim()
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                clock.Dispose();
                share.Hide();
                tips.Dispose();
                SetPicture(null);
                Release();
                if (back != null) back.Dispose();
            }
            base.Dispose(disposing);
            if (disposing) look.Dispose();
        }
    }
}
