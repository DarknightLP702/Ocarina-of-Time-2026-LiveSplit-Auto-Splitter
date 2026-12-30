// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Diagnostics;
using System.Threading;

namespace OoT26
{
    // How long the checks take, their pauses and the lags of the LiveSplit window: once per minute in the log.
    // All methods except WindowUpdated belong to the check thread
    public sealed class Performance
    {
        private const double SlowMilliseconds = 300;   // normally a few

        private readonly ILog log;
        private double total, slowest, longestPause;
        private int checks;
        private DateTime lastCheck = DateTime.MinValue, nextWarning = DateTime.MinValue, nextSlow = DateTime.MinValue;
        private DateTime since, next;
        private TimeSpan processor;

        // Written by the LiveSplit window
        private int windowLast = Environment.TickCount, windowUpdates;
        private int windowLongest, windowLongestNew;   // milliseconds: since the last log line, since NewStandstill

        public Performance(ILog log, DateTime now)
        {
            this.log = log;
            since = now;
            next = now.AddSeconds(60);
            processor = Process.GetCurrentProcess().TotalProcessorTime;
        }

        // In the thread of the LiveSplit window, about 60 times per second as long as it answers
        public void WindowUpdated()
        {
            int now = Environment.TickCount, gap = now - windowLast;
            windowLast = now;
            windowUpdates++;
            if (gap > windowLongest) windowLongest = gap;
            if (gap > windowLongestNew) windowLongestNew = gap;
        }

        // Longest standstill of the window since the last call, in seconds
        public double NewStandstill()
        {
            return Interlocked.Exchange(ref windowLongestNew, 0) / 1000.0;
        }

        // Before every check. Returns the pause since the last one, 0 = the timer does not run
        public double Begin(DateTime now, bool running)
        {
            DateTime last = lastCheck;
            lastCheck = running ? now : DateTime.MinValue;
            if (!running || last == DateTime.MinValue) return 0;
            double pause = (now - last).TotalSeconds;
            longestPause = Math.Max(longestPause, pause);
            if (pause >= 1.5 && now >= nextWarning)
            {
                log.Write(string.Format("Warning: no check for {0:0.0} s (LiveSplit or the PC was busy), a split can be missed", pause));
                nextWarning = now.AddSeconds(10);
            }
            return pause;
        }

        // After every check
        public void End(DateTime now, double milliseconds, bool running, bool debug)
        {
            total += milliseconds;
            slowest = Math.Max(slowest, milliseconds);
            if (running && milliseconds >= SlowMilliseconds && now >= nextSlow)
            {
                log.Write(string.Format("Slow check: {0:0} ms", milliseconds));
                nextSlow = now.AddSeconds(10);
            }
            checks++;
            if (now < next) return;

            TimeSpan used = Process.GetCurrentProcess().TotalProcessorTime;
            double seconds = Math.Max(1, (now - since).TotalSeconds);
            double standstill = Interlocked.Exchange(ref windowLongest, 0) / 1000.0;
            int updates = Interlocked.Exchange(ref windowUpdates, 0);
            if (running || debug)
            {
                log.Write(string.Format("Performance: {0} checks, average {1:0} ms, slowest {2:0} ms, longest pause {3:0.0} s",
                    checks, total / checks, slowest, longestPause));
                log.Write(string.Format("LiveSplit window: {0:0} updates per second, longest standstill {1:0.00} s, processor {2:0} % of one core",
                    updates / seconds, standstill, (used - processor).TotalSeconds / seconds * 100));
                if (standstill >= 0.5)
                    log.Write(string.Format("Warning: the LiveSplit window stood still for {0:0.0} s, the timer display lagged", standstill));
            }
            if (running && checks < 300)
                log.Write("Warning: far fewer checks than normal (550 to 1100 per minute), splits can be missed");
            total = slowest = longestPause = 0;
            checks = 0;
            processor = used;
            since = now;
            next = now.AddSeconds(60);
        }
    }
}
