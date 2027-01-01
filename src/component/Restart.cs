// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace OoT26
{
    // Closes LiveSplit the normal way, so it asks about unsaved splits and layout as always, and starts it again when this
    // process ends. No script and no helper program that waits: virus scanners do not like those
    internal static class Restart
    {
        // Only the tests put something else here
        internal static Func<string> Program = () => Application.ExecutablePath;
        internal static Action<string> Launch = file => Process.Start(new ProcessStartInfo(file) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(file) });

        // False: the user did not let LiveSplit close. Then nothing happens, now or later
        public static bool Now(Form main)
        {
            string file = Program();
            bool closed = false;
            // The last thing the old LiveSplit does: everything is saved and its window is gone
            EventHandler again = (sender, e) =>
            {
                try { Launch(file); }
                catch (Exception) { }   // then the user starts it
            };
            FormClosedEventHandler gone = (sender, e) => closed = true;
            AppDomain.CurrentDomain.ProcessExit += again;   // before Close: the process may end right after it
            main.FormClosed += gone;
            try { main.Close(); }
            finally
            {
                main.FormClosed -= gone;
                if (!closed) AppDomain.CurrentDomain.ProcessExit -= again;
            }
            return closed;
        }
    }
}
