// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using LiveSplit.Model;

namespace OoT26
{
    // "Share my log": makes the ZIP of Report ready to be pasted, the user sends it. Nothing leaves the PC by itself. After a
    // long finished run a small window asks once, never during a run
    internal sealed class LogShare
    {
        internal const string Problems = "https://github.com/DarknightLP702/Ocarina-of-Time-2026-LiveSplit-Auto-Splitter/issues/new/choose";
        internal const string Contact = "DarknightLP702";
        internal static readonly TimeSpan LongEnough = TimeSpan.FromMinutes(10);   // a shorter one was only a test
        internal static readonly TimeSpan Wait = TimeSpan.FromSeconds(8);          // a wrong last split can be undone first

        // Only the tests put something else here: they show no window, open nothing and leave the clipboard alone
        internal static Action<ShareWindow, Form> Present = (shown, owner) => { if (owner != null) shown.Show(owner); else shown.Show(); };
        internal static Action<string> Start = target => Process.Start(target);
        internal static Action<string> Copy = file => Clipboard.SetFileDropList(new StringCollection { file });
        internal static Func<DateTime> Now = () => DateTime.UtcNow;

        private ShareWindow window;
        private bool ran, asked;
        private DateTime ended = DateTime.MinValue;

        internal ShareWindow Window { get { return window != null && !window.IsDisposed ? window : null; } }

        // All the time while the component works. wanted: the setting. make: writes the ZIP and returns it
        public void Tick(Form main, TimerPhase phase, TimeSpan? time, bool wanted, Func<string> make, Action<bool> setWanted)
        {
            if (phase == TimerPhase.Running || phase == TimerPhase.Paused)
            {
                ran = true;
                asked = false;
                ended = DateTime.MinValue;
                Hide();
                return;
            }
            if (phase == TimerPhase.NotRunning) ran = false;   // reset: a window that is already there stays
            if (phase != TimerPhase.Ended || !ran || asked || !wanted || time == null || time.Value < LongEnough) return;
            if (ended == DateTime.MinValue) ended = Now();
            if (Now() - ended < Wait || main == null || main.IsDisposed || !main.IsHandleCreated) return;
            asked = true;
            Open(new ShareWindow("", wanted), main, make, setWanted);
        }

        // The ZIP is there: from the button on the settings page, or after "Share my log" in the window
        public void Ready(string file, Form owner, bool wanted, Action<bool> setWanted)
        {
            Open(new ShareWindow(file, wanted) { Copied = TryCopy(file) }, owner, null, setWanted);
        }

        public void Hide()
        {
            ShareWindow old = window;
            window = null;
            if (old != null) old.Dispose();
        }

        private void Open(ShareWindow next, Form owner, Func<string> make, Action<bool> setWanted)
        {
            Hide();
            window = next;
            next.Again.CheckedChanged += (sender, e) => setWanted(next.Again.Checked);
            next.Secondary.Click += (sender, e) => Hide();
            if (next.File == "") next.Primary.Click += (sender, e) => Make(next, owner, make, setWanted);
            else
            {
                next.Primary.Click += (sender, e) => OpenDiscord();
                next.GitHub.LinkClicked += (sender, e) => TryStart(Problems);
                next.ShowFile.LinkClicked += (sender, e) => TryStart(next.File);
            }
            next.PlaceAt(owner);
            Present(next, owner);
        }

        private void Make(ShareWindow asking, Form owner, Func<string> make, Action<bool> setWanted)
        {
            string file;
            try { file = make(); }
            catch (Exception e)
            {
                asking.Words.Text = "The log could not be packed (" + e.GetType().Name + "). It lies in the folder oot26_logs.";
                return;
            }
            Ready(file, owner, asking.Again.Checked, setWanted);
        }

        private static bool TryCopy(string file)
        {
            try { Copy(file); return true; }
            catch (Exception) { return false; }   // another program holds the clipboard
        }

        // The program if it is installed, else the page
        private static void OpenDiscord()
        {
            if (!TryStart("discord://-/channels/@me")) TryStart("https://discord.com/channels/@me");
        }

        private static bool TryStart(string target)
        {
            try
            {
                if (target.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) Select(target);
                else Start(target);
                return true;
            }
            catch (Exception) { return false; }   // no program for it
        }

        internal static Action<string> Select = file => Process.Start("explorer.exe", "/select,\"" + file + "\"");
    }

    // Like the window of an update: dark, does not block LiveSplit and does not take the keyboard away
    internal sealed class ShareWindow : Form
    {
        internal readonly string File;   // "" = still asking
        internal readonly Label Words = new Label();
        internal readonly CheckBox Again = new CheckBox();
        internal readonly LinkLabel GitHub = new LinkLabel(), ShowFile = new LinkLabel();
        internal readonly Button Primary = new Button(), Secondary = new Button();
        private readonly float scale;

        internal bool Copied
        {
            set
            {
                Words.Text = value ? "Your log is ready and copied. Press Ctrl+V in a Discord message to " + LogShare.Contact + ", that is all.\n\nPerfect runs are welcome too, not only problems."
                    : "Your log is ready. Click \"Show the file\" and drag it into a Discord message to " + LogShare.Contact + ".\n\nPerfect runs are welcome too, not only problems.";
            }
        }

        internal ShareWindow(string file, bool wanted)
        {
            File = file;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            Text = "OoT26 Autosplitter";
            AutoScaleMode = AutoScaleMode.None;   // scaled here
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = MaximizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            StartPosition = FormStartPosition.Manual;
            Font = new Font("Segoe UI", 9.75f);
            BackColor = Color.FromArgb(24, 30, 30);
            ForeColor = Color.FromArgb(245, 234, 208);
            ClientSize = new Size(P(420), P(206));

            Words.Text = "Run finished! Do you want to share the log of it?\n\nA perfect run helps as much as one with mistakes: it shows what works with other captures. "
                + "Nothing is sent by itself.";
            Put(Words, 18, 14, 384, 88);
            Link(GitHub, "GitHub instead (public)", 18, 190);
            Link(ShowFile, "Show the file", 214, 180);
            GitHub.Visible = ShowFile.Visible = file != "";
            Again.Text = "Ask me after a finished run";
            Again.Checked = wanted;
            Put(Again, 20, 130, 380, 24);
            Button(Primary, file == "" ? "Share my log" : "Open Discord", 112, 170);
            Button(Secondary, file == "" ? "Not now" : "Close", 292, 110);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        // In the middle of the owner, a bit lower than the window of an update, but on the screen
        internal void PlaceAt(Form owner)
        {
            if (owner == null) return;
            Rectangle screen = Screen.FromControl(owner).WorkingArea;
            int x = owner.Left + (owner.Width - Width) / 2, y = owner.Top + owner.Height / 2 + P(20);
            Location = new Point(Math.Max(screen.Left, Math.Min(x, screen.Right - Width)), Math.Max(screen.Top, Math.Min(y, screen.Bottom - Height)));
        }

        private int P(int pixels) { return (int)Math.Round(pixels * scale); }

        private void Put(Control control, int x, int y, int width, int height)
        {
            control.Bounds = new Rectangle(P(x), P(y), P(width), P(height));
            Controls.Add(control);
        }

        private void Link(LinkLabel link, string caption, int x, int width)
        {
            link.Text = caption;
            link.LinkColor = link.ActiveLinkColor = link.VisitedLinkColor = Color.FromArgb(240, 196, 90);
            Put(link, x, 104, width, 22);
        }

        private void Button(Button button, string caption, int x, int width)
        {
            button.Text = caption;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Color.FromArgb(176, 140, 70);
            button.BackColor = Color.FromArgb(48, 58, 56);
            button.UseVisualStyleBackColor = false;
            Put(button, x, 162, width, 32);
        }

        protected override void Dispose(bool disposing)
        {
            Font font = disposing ? Font : null;
            base.Dispose(disposing);
            if (font != null) font.Dispose();
        }
    }
}
