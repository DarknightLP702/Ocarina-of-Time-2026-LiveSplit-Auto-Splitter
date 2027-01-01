// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace OoT26
{
    // What the tab "My splits" needs from the running autosplitter
    public sealed class SplitTools
    {
        public Func<Bitmap[]> LastPictures;          // the newest at the end, the page disposes them
        public Func<string, Likeness> Test;          // how well a split fits right now, null = not known yet
        public Action Changed;                       // rules and pictures have to be read again
    }

    // The tab "My splits": make a split from the picture of the game, and see live how well a split fits
    public sealed partial class SettingsPage
    {
        private const string SplitsHelp = "https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/blob/main/docs/setup.md#my-splits";
        private static readonly RectangleF WholePicture = new RectangleF(0, 0, 1, 1);
        private static readonly Rectangle Bar = new Rectangle(24, 432, 428, 14);

        private readonly List<Control> mySplits = new List<Control>();
        private SplitTools tools;
        private CardButton splitsTab, hold, earlier, later, save, remove;
        private PictureBox stage;
        private ComboBox which;
        private NumericUpDown limit;
        private SwitchCard atLoading;
        private Bitmap[] held;           // null = the picture is live
        private int heldAt;
        private RectangleF marked = WholePicture;
        private PointF from;             // of the corner where the mouse was pressed
        private bool marking;
        private Likeness likeness;
        private double bestValue;        // of the last ten seconds
        private DateTime bestAt;
        private string hint = "";        // what just happened, shown for some seconds
        private DateTime hintAt;
        private Func<string, bool> askSure;

        // Set by the component. Without it the tab is not there
        public SplitTools Tools
        {
            set
            {
                tools = value;
                splitsTab.Visible = value != null;
            }
        }

        private void MakeSplitsTab()
        {
            askSure = words => MessageBox.Show(this, words, Component.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
            splitsTab = Button(null, 193, 70, 90, 40, "My splits", () => Show(2));
            splitsTab.Visible = false;
            splitsTab.TabIndex = overviewTab.TabIndex;   // the keys go through the three tabs in this order
            stage = new PictureBox { BackColor = Color.FromArgb(10, 14, 14), SizeMode = PictureBoxSizeMode.StretchImage };
            stage.Paint += (sender, e) => PaintMark(e.Graphics);
            stage.MouseDown += (sender, e) => { if (held != null && e.Button == MouseButtons.Left) { marking = true; from = Share(e.Location); } };
            stage.MouseMove += (sender, e) => { if (marking) Mark(from, Share(e.Location)); };
            stage.MouseUp += (sender, e) => { marking = false; };
            tips.SetToolTip(stage, "Hold the picture, then drag a frame around what has to be seen. Without a frame the whole picture counts");
            Add(mySplits, stage, 20, 121, 320, 180);
            hold = Button(mySplits, 348, 120, 112, 40, "Hold", Hold, "Keeps the picture of this moment. With the two arrows you can go back up to 12 seconds");
            earlier = Button(mySplits, 348, 160, 56, 40, "<", () => Turn(-1), "One second earlier");
            later = Button(mySplits, 404, 160, 56, 40, ">", () => Turn(1), "One second later");
            save = Button(mySplits, 348, 214, 112, 44, "Save", SaveSplit, "This split now comes when the held picture is seen. If the picture is live, only the likeness and the switch are saved");
            remove = Button(mySplits, 348, 258, 112, 44, "Delete", RemoveSplit, "Your picture is not used any more. The rule that comes with the autosplitter counts again, if there is one");
            which = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
            which.SelectedIndexChanged += (sender, e) => NewSplit();
            tips.SetToolTip(which, "The splits you have loaded in LiveSplit");
            Add(mySplits, which, 64, 318, 262, 24);
            limit = new NumericUpDown { Minimum = 50, Maximum = 99, Value = 85, BorderStyle = BorderStyle.FixedSingle, TextAlign = HorizontalAlignment.Right };
            tips.SetToolTip(limit, "So many percent the picture must look the same. Lower: it splits more easily, but maybe also somewhere else");
            Add(mySplits, limit, 400, 318, 52, 24);
            atLoading = Switch(mySplits, 348, "Time of the loading screen before it", "for entrances: your picture is the first view inside", "The split comes when the view is seen, but it gets the time when the screen went black", () => { });
            Button(mySplits, 6, 459, 168, 44, "Open my folder", OpenOwn, "oot26_own: your pictures and my-splits.txt. An update does not touch it");
            Button(mySplits, 328, 459, 142, 44, "How it works", () => Open(SplitsHelp), "Opens the instructions in the browser");
        }

        // --- Picture ---

        private PointF Share(Point at)
        {
            return new PointF(Math.Max(0f, Math.Min(1f, (float)at.X / Math.Max(1, stage.Width))), Math.Max(0f, Math.Min(1f, (float)at.Y / Math.Max(1, stage.Height))));
        }

        // A click without dragging: the whole picture again
        private void Mark(PointF a, PointF b)
        {
            float width = Math.Abs(a.X - b.X), height = Math.Abs(a.Y - b.Y);
            marked = width < .08f || height < .08f ? WholePicture : new RectangleF(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), width, height);
            stage.Invalidate();
        }

        private void PaintMark(Graphics g)
        {
            if (held == null || marked == WholePicture) return;
            var inside = new RectangleF(marked.X * stage.Width, marked.Y * stage.Height, marked.Width * stage.Width, marked.Height * stage.Height);
            using (var around = new Region(stage.ClientRectangle))
            using (var shade = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
            using (var gold = new Pen(Look.Gold, Math.Max(2f, look.Scale * 2)))
            {
                around.Exclude(inside);
                g.FillRegion(shade, around);
                g.DrawRectangle(gold, inside.X, inside.Y, inside.Width, inside.Height);
            }
        }

        private void Hold()
        {
            if (held != null)
            {
                Release();
                return;
            }
            Bitmap[] last = tools.LastPictures();
            if (last.Length == 0)
            {
                Tell("There is no picture of the game yet.");
                return;
            }
            held = last;
            hold.Text = "Live again";
            Turn(last.Length);
            Tell("Drag a frame around what has to be seen, then Save.");
        }

        private void Release()
        {
            SetStage(null);
            if (held != null) foreach (Bitmap one in held) one.Dispose();
            held = null;
            marked = WholePicture;
            marking = false;
            hold.Text = "Hold";
            Turn(0);
        }

        private void Turn(int by)
        {
            if (held != null)
            {
                heldAt = Math.Max(0, Math.Min(held.Length - 1, heldAt + by));
                SetStage((Bitmap)held[heldAt].Clone());
            }
            earlier.Enabled = held != null && heldAt > 0;
            later.Enabled = held != null && heldAt < held.Length - 1;
        }

        private void SetStage(Bitmap picture)
        {
            Image old = stage.Image;
            stage.Image = picture;
            if (old != null) old.Dispose();
        }

        // --- Split ---

        private string Chosen { get { return which.SelectedIndex >= 0 && which.SelectedIndex < status.Splits.Length ? status.Splits[which.SelectedIndex] : ""; } }
        private SplitKind ChosenKind { get { return Chosen == "" ? SplitKind.ByHand : status.Kinds[which.SelectedIndex]; } }

        private void NewSplit()
        {
            likeness = null;
            bestValue = 0;
            remove.Enabled = ChosenKind == SplitKind.Own;
            if (!filling) hint = "";
            // What was saved for it
            RuleSet own = ChosenKind == SplitKind.Own ? OwnSplits.Load(dataFolder(), new CountingLog(null)) : null;
            Rule rule = OwnSplits.RuleOf(own, Chosen);
            atLoading.Checked = rule != null && rule.Steps[0].GivesTime;
            double needs;
            limit.Value = rule != null && own.Thresholds.TryGetValue(OwnSplits.PictureOf(Chosen), out needs) ? Math.Max(limit.Minimum, Math.Min(limit.Maximum, (decimal)Math.Round(needs * 100))) : 85;
            InvalidateBar();
        }

        private void FillSplits()
        {
            var names = new List<string>();
            for (int i = 0; i < status.Splits.Length; i++)
                names.Add((i + 1) + ". " + status.Splits[i] + (status.Kinds[i] == SplitKind.Own ? "  (mine)" : status.Kinds[i] == SplitKind.ByHand ? "  (by hand)" : ""));
            bool same = names.Count == which.Items.Count;
            for (int i = 0; same && i < names.Count; i++) same = names[i] == (string)which.Items[i];
            if (same) return;
            int before = which.SelectedIndex;
            // At the beginning the first split that has no rule: most people come here for that
            if (before < 0 || before >= names.Count) before = Math.Max(0, Array.IndexOf(status.Kinds, SplitKind.ByHand));
            bool was = filling;
            filling = true;
            which.Items.Clear();
            which.Items.AddRange(names.ToArray());
            if (names.Count > 0) which.SelectedIndex = before;
            filling = was;
        }

        private void SaveSplit()
        {
            try
            {
                string split = Chosen;
                if (OwnSplits.PictureOf(split) == "")
                {
                    Tell("Choose a split first. Its name needs letters or numbers.");
                    return;
                }
                if (held == null && ChosenKind != SplitKind.Own)
                {
                    Tell("Press Hold first, at the moment when the split should come.");
                    return;
                }
                double needs = (double)limit.Value / 100;
                if (held != null)
                {
                    if (OwnSplits.IsPlain(held[heldAt], marked))
                    {
                        Tell("There is too little to see here: black, white or one colour comes all the time.");
                        return;
                    }
                    string like = OwnSplits.Double(dataFolder(), split, held[heldAt], marked, needs);
                    if (like != "" && !askSure("This looks very much like the picture \"" + like + "\" of the autosplitter. The split could come at the wrong place.\n\nSave it anyway?")) return;
                    if (ChosenKind == SplitKind.Shipped && !askSure("The autosplitter already knows \"" + split + "\". Use your own picture instead?\n\nWith Delete you get the old rule back.")) return;
                }
                OwnSplits.Save(dataFolder(), split, held == null ? null : held[heldAt], marked, needs, atLoading.Checked);
                bool first = held != null;
                Release();
                tools.Changed();
                Tell(status.Kind == StatusKind.Ready && status.Title == "Running" ? "Saved. It counts as soon as the timer stands at zero." : first ? "Saved. Play the scene again: the bar shows how well it fits." : "Saved.");
            }
            catch (Exception e) { Tell("This could not be saved (" + e.GetType().Name + ")."); }
        }

        private void RemoveSplit()
        {
            if (ChosenKind != SplitKind.Own || !askSure("Delete your picture for \"" + Chosen + "\"?")) return;
            try
            {
                OwnSplits.Remove(dataFolder(), Chosen);
                tools.Changed();
                Tell("Deleted.");
            }
            catch (Exception e) { Tell("This could not be deleted (" + e.GetType().Name + ")."); }
        }

        private void OpenOwn()
        {
            string own = OwnFolder.Of(dataFolder());
            if (Directory.Exists(own)) Open(own);
            else Tell("There is nothing in it yet. Save a split first.");
        }

        // --- Shown ---

        private void Tell(string words)
        {
            hint = words;
            hintAt = DateTime.UtcNow;
            InvalidateBar();
        }

        private void InvalidateBar() { Invalidate(Area(6, 404, PageWidth - 12, 54)); }

        private void ShowSplits()
        {
            FillSplits();
            SplitKind kind = ChosenKind;
            if (remove.Enabled != (kind == SplitKind.Own)) NewSplit();   // saved or deleted
            Likeness now = kind == SplitKind.ByHand ? null : tools.Test(Chosen);
            if (now != null && (now.Value >= bestValue || (DateTime.UtcNow - bestAt).TotalSeconds > 10))
            {
                bestValue = now.Value;
                bestAt = DateTime.UtcNow;
            }
            likeness = now;
            InvalidateBar();
            if (held != null) return;
            Bitmap[] last = tools.LastPictures();
            for (int i = 0; i < last.Length - 1; i++) last[i].Dispose();
            if (last.Length > 0) SetStage(last[last.Length - 1]);
            else if (status.Picture == "") SetStage(null);
        }

        private void PaintSplits(Graphics g)
        {
            Rectangle line = Area(24, 410, PageWidth - 48, 18), bar = Area(Bar.X, Bar.Y, Bar.Width, Bar.Height);
            Likeness now = likeness;
            string words = held == null && now != null && (DateTime.UtcNow - hintAt).TotalSeconds > 6 ? "" : hint;
            if (words == "" && now != null && now.Needs > 0)
                words = string.Format("Right now {0:0} %, best of the last 10 s {1:0} %, needed {2:0} %{3}", now.Value * 100, bestValue * 100, now.Needs * 100, now.Fits ? "  -  fits" : "");
            else if (words == "") words = ChosenKind == SplitKind.ByHand ? "No rule yet: press Hold at the moment when this split should come." : now != null ? "This split is recognised by colours, there is no picture to compare." : "One moment, please.";
            Look.Write(g, words, look.Small, line, Look.Cream, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
            using (var dark = new SolidBrush(Look.Input)) g.FillRectangle(dark, bar);
            if (now == null || now.Needs <= 0) return;
            using (var fill = new SolidBrush(now.Fits ? Color.FromArgb(90, 190, 90) : Look.Brass))
                g.FillRectangle(fill, bar.X, bar.Y, (int)(bar.Width * Math.Max(0, Math.Min(1, now.Value))), bar.Height);
            using (var gold = new Pen(Look.Gold, Math.Max(2f, look.Scale * 2)))
            {
                int at = bar.X + (int)(bar.Width * now.Needs);
                g.DrawLine(gold, at, bar.Y - P(2), at, bar.Bottom + P(2));
            }
        }
    }
}
