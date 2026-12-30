// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace OoT26
{
    // oot26_logs\component-log.txt next to the data folder, restarted by every component that works. The LiveSplit
    // window and the check thread both write to it. The file itself is written by a thread of the pool: a disk can take its time
    // (a virus scanner looks into it, for example), and neither the checks nor the window may wait for that
    public sealed class FileLog : ILog
    {
        private const double SlowMilliseconds = 300;

        private readonly object gate = new object();
        private readonly string file;
        private StringBuilder waiting = new StringBuilder();   // lines that are not in the file yet
        private bool writing;                                  // a thread is on its way with them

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
                Add(text);
                if (writing) return;
                writing = true;
            }
            ThreadPool.QueueUserWorkItem(ignored => WriteWaiting());
        }

        // Waits until everything is in the file, for the end of LiveSplit
        public void Flush(int milliseconds)
        {
            Stopwatch watch = Stopwatch.StartNew();
            lock (gate)
                while (writing)
                {
                    int left = milliseconds - (int)watch.ElapsedMilliseconds;
                    if (left <= 0 || !Monitor.Wait(gate, left)) return;
                }
        }

        private void Add(string text)
        {
            waiting.Append(DateTime.Now.ToString("HH:mm:ss")).Append("  ").Append(text).Append(Environment.NewLine);
        }

        private void WriteWaiting()
        {
            double took = 0;
            while (true)
            {
                string lines;
                lock (gate)
                {
                    if (took >= SlowMilliseconds) Add(string.Format("The disk needed {0:0.0} s to write this log. The checks did not wait for it", took / 1000));
                    if (waiting.Length == 0)
                    {
                        writing = false;
                        Monitor.PulseAll(gate);
                        return;
                    }
                    lines = waiting.ToString();
                    waiting = new StringBuilder();
                }
                Stopwatch watch = Stopwatch.StartNew();
                try { File.AppendAllText(file, lines); }
                catch (Exception) { }   // a log file held by another program must not stop LiveSplit
                took = watch.Elapsed.TotalMilliseconds;
            }
        }
    }
}
