// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Drawing;

namespace OoT26
{
    // Looks at one picture after the other and says when to split. Knows nothing of LiveSplit, the capture or the clock:
    // the caller hands over the timer state, the picture and the time
    public sealed class Detection
    {
        private const double Cooldown = 3;   // seconds without a rule after an automatic split

        private readonly ILog log;
        private readonly BlackLevel black;
        private readonly DeathGuard death;
        private readonly RuleRunner runner;
        private Choice choice;
        private int split = -1;              // current split, -1 = timer not running
        private bool fired;                  // the current split was triggered here
        private DateTime cooldownUntil = DateTime.MinValue, nextReport = DateTime.MinValue;

        public Detection(PictureStore pictures, ILog log)
        {
            this.log = log;
            black = new BlackLevel(log);
            death = new DeathGuard(pictures, log);
            runner = new RuleRunner(pictures, black, death, log);
        }

        public RuleRunner Runner { get { return runner; } }
        public DeathGuard Death { get { return death; } }

        // Other splits were loaded: the current split may have another rule now
        public void SetRules(Choice newChoice)
        {
            choice = newChoice;
            Begin();
        }

        // Call it before every check and whenever the timer changes. "count" is the number of splits
        public void SplitChanged(int index, int count, Func<string> time)
        {
            if (index == split) return;
            // Left without an automatic split (manual split, skip, undo or reset): log what was seen, for tuning
            if (!fired && runner.RangeText != "")
                log.Write(string.Format("Split {0} left without automatic split{4}: {1}, lowest {2:0.00}, highest {3:0.00}",
                    split + 1, runner.RangeText, runner.Low, runner.High, index > split ? time() : ""));
            if (split < 0 && index == 0) log.Write("Timer started");
            else if (split >= 0 && index < 0) log.Write("Timer reset");
            else if (index >= 0 && index >= count) log.Write("Run finished");
            if (index < 0) cooldownUntil = DateTime.MinValue;
            if (index < 0 || split < 0) death.Clear();
            split = index;
            fired = false;
            Begin();
        }

        private void Begin()
        {
            bool known = choice != null && choice.Set != null && split >= 0 && split < choice.Rules.Length;
            runner.Begin(split, known ? choice.Rules[split] : null, known ? choice.Set.Thresholds : null);
        }

        // One check of a picture, about ten times a second. true = split now
        public bool Check(Bitmap shot, DateTime now, bool running, Func<string> time)
        {
            bool report = now >= nextReport;
            if (report) nextReport = now.AddSeconds(1);
            var frame = new Frame(shot);
            if (running) black.Watch(frame.Colours);
            else black.Interrupt();
            runner.DeathChanged(death.Watch(frame, now));

            if (!running || (death.Active && !runner.ExpectsDeath) || now < cooldownUntil) return false;
            if (!runner.Check(frame, now, report, time)) return false;
            fired = true;
            cooldownUntil = now.AddSeconds(Cooldown);
            return true;
        }
    }
}
