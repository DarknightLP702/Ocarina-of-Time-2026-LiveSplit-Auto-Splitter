// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;

namespace OoT26
{
    // Follows the rule of the current split through its steps (ported from the .asl script)
    public sealed class RuleRunner
    {
        // Limits of the colour words, 0..255. Measured on own recordings and captures of testers, see the script
        private const double WhiteNeeds = 205.0, WarmNeeds = 25.0;
        private const double BlueNeeds = 25.0, BlueOverRed = 15.0, BlueOverGreen = 5.0;
        private const double TurnedAwayBrightness = 45.0;

        private enum Kind { Similarity, Brightness, Blue }

        // What the pictures and words of one step say about a frame
        private struct Reading
        {
            public bool Matched;
            public Kind Kind;
            public double Value;     // highest value
            public double Needs;     // threshold of the picture with that value, 0 = not a picture
            public string Detail;    // more values for the log
        }

        private readonly PictureStore pictures;
        private readonly BlackLevel black;
        private readonly DeathGuard death;
        private readonly ILog log;

        private int split;                               // index of the split, for the log
        private Rule rule;                               // null = split manually
        private IDictionary<string, double> thresholds;
        private int step;
        private bool armed;                              // the step was not visible once, so now it counts
        private int hits;                                // matching checks in a row
        private DateTime matchSince;                     // first check of the current unbroken match
        private double matchHigh;                        // highest value of it
        private DateTime stepStarted;
        private bool otherArmed;                         // the same for the second way of the rule
        private int otherHits;
        private DateTime otherSince;
        private double otherHigh;
        private readonly SeenTime seen;

        public RuleRunner(PictureStore pictures, BlackLevel black, DeathGuard death, ILog log)
        {
            this.pictures = pictures;
            this.black = black;
            this.death = death;
            this.log = log;
            seen = new SeenTime(pictures, log);
            Clear();
        }

        // Highest and lowest value of the current step, "" = nothing measured
        public string RangeText { get; private set; }
        public double Low { get; private set; }
        public double High { get; private set; }
        public double Needs { get; private set; }      // threshold that belongs to High, 0 = not a picture
        public string FiredText { get; private set; }  // what triggered the split
        public int MostHits { get; private set; }      // most matching checks in a row of the step of RangeText
        public int NeededHits { get; private set; }    // and how many it needs

        public SeenTime Watched { get { return seen; } }  // how long the picture of the last split could be seen

        // For the tests
        public string State { get { return step + " " + armed + " " + hits + " " + otherArmed + " " + otherHits; } }

        // A rule with a "death" step expects the death: it is not paused
        public bool ExpectsDeath { get; private set; }

        public bool HasRule { get { return rule != null; } }

        // For the log. Index -1 = the rule that starts the timer
        private string Name { get { return split < 0 ? "Start" : "Split " + (split + 1); } }
        private string Done { get { return split < 0 ? " -> TIMER START" : " -> SPLIT"; } }

        // Another split or another rule: begin at its first step
        public void Begin(int splitIndex, Rule newRule, IDictionary<string, double> newThresholds)
        {
            Clear();
            split = splitIndex;
            rule = newRule;
            thresholds = newThresholds;
            ExpectsDeath = false;
            if (rule == null) return;
            foreach (Step one in rule.Steps)
                if (Array.IndexOf(one.Alternatives, "death") >= 0) ExpectsDeath = true;
        }

        private void Clear()
        {
            Restart();
            otherArmed = false;
            otherHits = 0;
            RangeText = "";
            FiredText = "";
            Low = High = Needs = 0;
            MostHits = NeededHits = 0;
        }

        private void Restart()
        {
            step = 0;
            armed = false;
            hits = 0;
        }

        // The Game Over screen came or is over
        public void DeathChanged(DeathChange change)
        {
            if (change == DeathChange.None) return;
            hits = 0;
            if (change == DeathChange.Over) armed = false;
        }

        // One check. true = split now. "time" is the run time for the log, "report" writes a line even if nothing happens
        public bool Check(Frame frame, DateTime now, bool report, Func<string> time)
        {
            if (rule == null) return false;
            CheckLimit(frame, now);
            CheckCancel(frame);
            CheckTurnedAway(frame);

            int current = step;
            Reading reading = Read(rule.Steps[current], frame);
            Count(reading, now);
            Note(reading, current);

            Step of = rule.Steps[current];
            bool advance = hits >= NeededHits
                && (of.HoldSeconds <= 0 || (now - matchSince).TotalSeconds >= of.HoldSeconds);
            bool fire = false;
            if (advance)
            {
                int counted = hits;
                hits = 0;
                if (current + 1 >= rule.Steps.Length)
                {
                    fire = true;
                    FiredText = string.Format("{0} {1:0.00}{2}", reading.Kind == Kind.Blue ? "blue"
                        : reading.Kind == Kind.Brightness ? "brightness" : reading.Needs > 0 ? "similarity" : "value",
                        reading.Value, reading.Needs > 0 ? string.Format(", needs {0:0.00}", reading.Needs) : "");
                    seen.Begin(Name, of.Alternatives, thresholds, matchSince, now, counted, matchHigh, reading.Needs);
                }
                else
                {
                    step = current + 1;
                    stepStarted = now;
                    armed = false;
                }
            }
            bool other = !fire && CheckOtherWay(frame, now, time);
            if (report || advance)
                log.Write(string.Format("{0}, step {1}/{2}: {3} {4:0.00}{5}{6}", Name, current + 1, rule.Steps.Length,
                    reading.Kind == Kind.Blue ? (Array.Exists(of.Alternatives, word => RuleSet.WarpBlueNeeds(word) > 0) ? "warp blue minus red" : "blue minus red (needs 15)")
                        : reading.Kind == Kind.Brightness ? "brightness" : "similarity",
                    reading.Value, reading.Detail, !advance ? "" : (fire ? Done : " -> next step") + time()));
            return fire || other;
        }

        // Every step must be NOT visible once before it counts. This makes several black screens in a row
        // (loading zones) count one by one
        private void Count(Reading reading, DateTime now)
        {
            if (!reading.Matched)
            {
                armed = true;
                hits = 0;
            }
            else if (armed)
            {
                if (hits == 0)
                {
                    matchSince = now;
                    matchHigh = 0;
                }
                hits++;
                matchHigh = Math.Max(matchHigh, reading.Value);
            }
        }

        // Value range of the current step over every check (the log lines are only once per second)
        private void Note(Reading reading, int current)
        {
            string text = string.Format("step {0}/{1} {2}", current + 1, rule.Steps.Length, reading.Kind == Kind.Blue ? "blue"
                : reading.Kind == Kind.Brightness ? "brightness" : "similarity");
            if (RangeText != text)
            {
                RangeText = text;
                Low = High = reading.Value;
                Needs = reading.Needs;
                MostHits = hits;
                NeededHits = rule.Steps[current].QuickHits == 0 ? 2 : rule.Steps[current].QuickHits;
                return;
            }
            if (reading.Value > High) Needs = reading.Needs;
            Low = Math.Min(Low, reading.Value);
            High = Math.Max(High, reading.Value);
            MostHits = Math.Max(MostHits, hits);
        }

        // Time limit of the step: it counts from the last moment the picture of the step before was seen
        private void CheckLimit(Frame frame, DateTime now)
        {
            int limit = rule.Steps[step].LimitSeconds;
            if (limit <= 0) return;
            foreach (string before in rule.Steps[step - 1].Alternatives)
            {
                double blueNeeds = RuleSet.WarpBlueNeeds(before);
                if (Seen(before, frame) || (blueNeeds > 0 && frame.Colours.WarpBlue >= blueNeeds)
                    || (before == "warm" && frame.Colours.Warm >= WarmNeeds)) stepStarted = now;
            }
            if (now - stepStarted <= TimeSpan.FromSeconds(limit)) return;
            log.Write(string.Format("{0}: step {1} not seen within {2} s, back to step 1", Name, step + 1, limit));
            Restart();
        }

        // A picture after "!" in the rule (for example the way back to the title screen) starts it over
        private void CheckCancel(Frame frame)
        {
            if (step == 0) return;
            foreach (string cancel in rule.Cancels)
            {
                if (!Seen(cancel, frame)) continue;
                log.Write(string.Format("{0}: {1} seen, back to step 1", Name, cancel));
                Restart();
                return;
            }
        }

        // After the blue view the picture only fades to black. A bright picture that is not blue means that the view
        // was turned away: the next black screen is something else
        private void CheckTurnedAway(Frame frame)
        {
            if (step == 0 || Array.IndexOf(rule.Steps[step - 1].Alternatives, "blue") < 0
                || Array.IndexOf(rule.Steps[step].Alternatives, "black") < 0) return;
            if (frame.Colours.Brightness < TurnedAwayBrightness || frame.Colours.BlueMinusRed >= BlueOverRed) return;
            log.Write(string.Format("{0}: bright picture after the blue one, back to step 1", Name));
            Restart();
        }

        // The second way of the rule (after ";"): not visible once, then enough hits in a row
        private bool CheckOtherWay(Frame frame, DateTime now, Func<string> time)
        {
            if (rule.OtherPictures.Length == 0) return false;
            double best = 0, needs = 0;
            bool visible = false;
            foreach (string name in rule.OtherPictures)
            {
                if (!pictures.Contains(name)) continue;
                double score = pictures.Score(name, frame, thresholds[name]);
                if (score > best)
                {
                    best = score;
                    needs = thresholds[name];
                }
                if (score >= thresholds[name]) visible = true;
            }
            if (!visible)
            {
                otherArmed = true;
                otherHits = 0;
                return false;
            }
            if (!otherArmed) return false;
            if (otherHits == 0)
            {
                otherSince = now;
                otherHigh = 0;
            }
            otherHigh = Math.Max(otherHigh, best);
            if (++otherHits < rule.OtherHits) return false;
            seen.Begin(Name, rule.OtherPictures, thresholds, otherSince, now, otherHits, otherHigh, needs);
            otherHits = 0;
            otherArmed = false;
            FiredText = string.Format("second way, similarity {0:0.00}, needs {1:0.00}", best, needs);
            log.Write(string.Format("{0}, second way: similarity {1:0.00}{2}{3}", Name, best, Done, time()));
            return true;
        }

        private bool Seen(string name, Frame frame)
        {
            return pictures.Contains(name) && pictures.Score(name, frame, thresholds[name]) >= thresholds[name];
        }

        // Any of the pictures or words of a step
        private Reading Read(Step of, Frame frame)
        {
            var reading = new Reading { Detail = "" };
            ColourValues colours = frame.Colours;
            foreach (string name in of.Alternatives)
            {
                double blueNeeds = RuleSet.WarpBlueNeeds(name);
                if (blueNeeds > 0)   // light beam of the boss warp, in front of its white screen
                {
                    reading.Kind = Kind.Blue;
                    reading.Value = colours.WarpBlue;
                    if (reading.Value >= blueNeeds) reading.Matched = true;
                    reading.Detail = string.Format(" (needs {0:0})", blueNeeds);
                    continue;
                }
                switch (name)
                {
                    case "blue":   // the view into a shaft
                        reading.Kind = Kind.Blue;
                        reading.Value = colours.BlueMinusRed;
                        if (colours.PartBlue >= BlueNeeds && colours.BlueMinusRed >= BlueOverRed
                            && colours.BlueMinusGreen >= BlueOverGreen) reading.Matched = true;
                        reading.Detail = string.Format(" (blue {0:0} needs 25, minus green {1:0} needs 5)",
                            colours.PartBlue, colours.BlueMinusGreen);
                        break;
                    case "warm":
                        reading.Value = colours.Warm;
                        if (reading.Value >= WarmNeeds) reading.Matched = true;
                        break;
                    case "black":
                    case "fullblack":
                    case "white":
                        reading.Kind = reading.Kind == Kind.Blue ? Kind.Blue : Kind.Brightness;
                        reading.Value = colours.Brightness;
                        if (name == "black" ? black.IsBlack(colours) : name == "fullblack" ? black.IsFullBlack(colours)
                            : colours.Brightness >= WhiteNeeds) reading.Matched = true;
                        break;
                    case "death":
                        if (!death.IsGameOver) break;
                        reading.Matched = true;
                        reading.Value = 1;
                        break;
                    default:
                        if (!pictures.Contains(name)) break;
                        double score = pictures.Score(name, frame, thresholds[name]);
                        if (score > reading.Value)
                        {
                            reading.Value = score;
                            reading.Needs = thresholds[name];
                        }
                        if (score >= thresholds[name]) reading.Matched = true;
                        break;
                }
            }
            return reading;
        }
    }
}
