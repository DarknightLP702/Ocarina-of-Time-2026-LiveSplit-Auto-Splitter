// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Drawing;
using System.Windows.Forms;

namespace OoT26
{
    // The small window of an update. It belongs to the window of LiveSplit, does not block it and does not take the
    // keyboard away from the game or the stream program. Dark, so that nothing has to be recoloured
    internal sealed class UpdateWindow : Form
    {
        internal readonly Updater.View View;
        internal readonly Label Words = new Label();
        internal readonly LinkLabel Link = new LinkLabel();
        internal readonly ProgressBar Bar = new ProgressBar();
        internal readonly Button Primary = new Button(), Secondary = new Button();
        private readonly float scale;

        internal UpdateWindow(Updater.View view, string words)
        {
            View = view;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            Text = "OoT26 Autosplitter update";
            AutoScaleMode = AutoScaleMode.None;   // scaled here
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = MaximizeBox = false;
            ShowInTaskbar = false;
            ShowIcon = false;
            StartPosition = FormStartPosition.Manual;
            Font = new Font("Segoe UI", 9.75f);
            BackColor = Color.FromArgb(24, 30, 30);
            ForeColor = Color.FromArgb(245, 234, 208);
            ClientSize = new Size(P(420), P(148));

            Words.Text = words;
            Put(Words, 18, 16, 384, 52);
            Link.Text = "What's new";
            Link.LinkColor = Link.ActiveLinkColor = Link.VisitedLinkColor = Color.FromArgb(240, 196, 90);
            Put(Link, 18, 72, 200, 22);
            Link.Visible = view == Updater.View.Offer || view == Updater.View.Required || view == Updater.View.Done;
            Put(Bar, 18, 74, 384, 16);
            Bar.Visible = view == Updater.View.Loading;

            string first = view == Updater.View.Offer || view == Updater.View.Required ? "Update now" : view == Updater.View.Retry ? "Try again" : view == Updater.View.Back ? "Go back" : view == Updater.View.Restart ? "Restart LiveSplit now" : "";
            string second = view == Updater.View.Loading || view == Updater.View.Back ? "Cancel" : view == Updater.View.Failed || view == Updater.View.Retry ? "Close" : view == Updater.View.Done ? "OK" : "Later";
            Button(Secondary, second, 292, 110);
            Button(Primary, first, 112, 170);
            Primary.Visible = first != "";
            if (view != Updater.View.Required) return;
            Secondary.Visible = false;   // an update that is required has no "Later"
            Primary.Left = P(232);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        // In the middle of the owner, but on the screen
        internal void PlaceAt(Form owner)
        {
            if (owner == null) return;
            Rectangle screen = Screen.FromControl(owner).WorkingArea;
            int x = owner.Left + (owner.Width - Width) / 2, y = owner.Top + (owner.Height - Height) / 2;
            Location = new Point(Math.Max(screen.Left, Math.Min(x, screen.Right - Width)), Math.Max(screen.Top, Math.Min(y, screen.Bottom - Height)));
        }

        private int P(int pixels) { return (int)Math.Round(pixels * scale); }

        private void Put(Control control, int x, int y, int width, int height)
        {
            control.Bounds = new Rectangle(P(x), P(y), P(width), P(height));
            Controls.Add(control);
        }

        private void Button(Button button, string caption, int x, int width)
        {
            button.Text = caption;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Color.FromArgb(176, 140, 70);
            button.BackColor = Color.FromArgb(48, 58, 56);
            button.UseVisualStyleBackColor = false;
            Put(button, x, 104, width, 32);
        }

        protected override void Dispose(bool disposing)
        {
            Font font = disposing ? Font : null;
            base.Dispose(disposing);
            if (font != null) font.Dispose();
        }
    }
}
