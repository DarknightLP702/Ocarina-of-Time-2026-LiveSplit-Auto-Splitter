// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;

namespace OoT26
{
    // For tuning: how long the picture that triggered a split could be seen. It is watched until it is gone, also while
    // the next split has begun or the run is finished. Only for the log, nothing else depends on it
    public sealed class SeenTime
    {
        private const double Longest = 10;   // seconds, then it is not watched any more

        private readonly PictureStore pictures;
        private readonly ILog log;
        private string name;                 // "Split 5", for the log
        private string[] watched;            // null = nothing to watch
        private IDictionary<string, double> thresholds;
        private DateTime since, last;
        private int checks;
        private double high, needs;

        public SeenTime(PictureStore pictures, ILog log)
        {
            this.pictures = pictures;
            this.log = log;
        }

        public void Clear()
        {
            watched = null;
        }

        // The split was just triggered. "since", "checks", "high": what was seen of the picture until now
        public void Begin(string split, string[] names, IDictionary<string, double> limits, DateTime since, DateTime now, int checks,
            double high, double needs)
        {
            name = split;
            thresholds = limits;
            this.since = since;
            last = now;
            this.checks = checks;
            this.high = high;
            this.needs = needs;
            // Words like white and black have no threshold: only steps made of pictures are watched
            watched = Array.TrueForAll(names, limits.ContainsKey) ? names : null;
        }

        // Every check, before the rule of the current split
        public void Watch(Frame frame, DateTime now)
        {
            if (watched == null) return;
            bool seen = false;
            foreach (string picture in watched)
            {
                if (!pictures.Contains(picture)) continue;
                double score = pictures.Score(picture, frame, thresholds[picture]);
                if (score < thresholds[picture]) continue;
                seen = true;
                if (score <= high) continue;
                high = score;
                needs = thresholds[picture];
            }
            bool tooLong = (now - since).TotalSeconds >= Longest;
            if (seen && !tooLong)
            {
                last = now;
                checks++;
                return;
            }
            watched = null;
            log.Write(string.Format("{0}: the picture was seen for {1} ({2} check{3}), highest {4:0.00}, needs {5:0.00}", name,
                tooLong ? "10 s or longer" : string.Format("about {0:0.0} s", (last - since).TotalSeconds + 0.1), checks, checks == 1 ? "" : "s", high, needs));
        }
    }
}
