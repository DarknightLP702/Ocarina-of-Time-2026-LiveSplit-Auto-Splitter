// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Drawing;
using System.Windows.Forms;

namespace OoT26
{
    // The page of the component in the layout settings of LiveSplit
    public sealed class SettingsPage : UserControl
    {
        private readonly TableLayoutPanel rows = new TableLayoutPanel();
        private readonly TextBox folder = new TextBox();
        private readonly CheckBox start, split, reset, autoReset, english, wide, debug, preview;
        private readonly Action changed;
        private bool filling;   // the boxes are being set by the program

        // "changed" is called after every change by the user
        public SettingsPage(Action changed)
        {
            this.changed = changed;
            Size = new Size(476, 360);
            Padding = new Padding(7);
            rows.Dock = DockStyle.Fill;
            rows.ColumnCount = 1;
            rows.AutoScroll = true;
            Controls.Add(rows);
            start = Box("Start: start the timer when Start is pressed in the game");
            split = Box("Split: split automatically");
            reset = Box("Reset: reset and start again when Start is pressed while the timer runs");
            autoReset = Box("Reset the timer 10 seconds after a finished run");
            english = Box("English game text only (off: all game languages are recognised automatically)");
            wide = Box("Start button: also look for it a bit shifted, smaller or larger");
            debug = Box("Debug mode: more values in the log every second");
            preview = Box("Save preview image _current.png in oot26_logs (for setup only)");
            var title = new Label { Text = "Data folder (empty: oot26_images next to the DLL):", AutoSize = true, Margin = new Padding(3, 10, 3, 0) };
            rows.Controls.Add(title);
            folder.Width = 440;
            // Not with every letter: the data is read again each time. Enter closes the settings without leaving the box
            folder.Leave += (sender, e) => Changed();
            folder.PreviewKeyDown += (sender, e) => { if (e.KeyCode == Keys.Enter) Changed(); };
            rows.Controls.Add(folder);
            var browse = new Button { Text = "Browse...", AutoSize = true };
            browse.Click += (sender, e) => Browse();
            rows.Controls.Add(browse);
        }

        private CheckBox Box(string text)
        {
            var box = new CheckBox { Text = text, AutoSize = true };
            box.CheckedChanged += (sender, e) => Changed();
            rows.Controls.Add(box);
            return box;
        }

        private void Browse()
        {
            using (var dialog = new FolderBrowserDialog { Description = "Folder oot26_images", SelectedPath = folder.Text })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                folder.Text = dialog.SelectedPath;
                Changed();
            }
        }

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
            english.Checked = options.EnglishOnly;
            wide.Checked = options.WideStart;
            debug.Checked = options.Debug;
            preview.Checked = options.Preview;
            folder.Text = options.DataFolder;
            filling = false;
        }

        public Options Read()
        {
            return new Options
            {
                Start = start.Checked, Split = split.Checked, Reset = reset.Checked, AutoReset = autoReset.Checked,
                EnglishOnly = english.Checked, WideStart = wide.Checked, Debug = debug.Checked, Preview = preview.Checked,
                DataFolder = folder.Text.Trim()
            };
        }
    }
}
