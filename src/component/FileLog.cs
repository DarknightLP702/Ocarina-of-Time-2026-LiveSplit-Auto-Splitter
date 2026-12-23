// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.IO;

namespace OoT26
{
    // oot26_logs\component-log.txt next to the data folder, restarted by every component that works. The LiveSplit
    // window and the check thread both write to it
    public sealed class FileLog : ILog
    {
        private readonly object gate = new object();
        private readonly string file;

        // "keep": go on with the file of another component
        public FileLog(string dataFolder, bool keep)
        {
            Folder = Path.Combine(Path.GetDirectoryName(dataFolder) ?? dataFolder, "oot26_logs");
            try { Directory.CreateDirectory(Folder); }
            catch (Exception) { Folder = dataFolder; }   // no write access there
            file = Path.Combine(Folder, "component-log.txt");
            if (keep) return;
            try
            {
                // Keep the last log of a run, so loading the layout again after a run does not lose it
                if (File.Exists(file) && File.ReadAllText(file).Contains(", step "))
                    File.Copy(file, Path.Combine(Folder, "component-log_previous.txt"), true);
                File.Delete(file);
            }
            catch (Exception) { }
        }

        public string Folder { get; private set; }   // the preview pictures go there too

        public void Write(string text)
        {
            lock (gate)
            {
                try { File.AppendAllText(file, DateTime.Now.ToString("HH:mm:ss") + "  " + text + Environment.NewLine); }
                catch (Exception) { }   // a log file held by another program must not stop LiveSplit
            }
        }
    }
}
