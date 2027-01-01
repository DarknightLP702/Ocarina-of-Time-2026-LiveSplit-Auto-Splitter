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
        private const double WarmNeeds = 25.0;
        private const double BlueNeeds = 25.0, BlueOverRed = 15.0, BlueOverGreen = 5.0;
        private const double TurnedAwayBrightness = 45.0;
        // The colour of a boss may already be there when the split becomes due (the one before was done late by hand): it counts, but
        // not in a white screen and not after another boss, whose light it can be
        private const double NotYetWhite = 150.0;

        // With every frame of the card the time counts instead of the number of checks: so long something must be seen (in
        // milliseconds, at least two frames), and so long it must be gone until it can count again. Single frames in between do not matter.
        // A white or black screen lasts, a flash (the light of a bomb) does not: it needs the longer time. That costs no accuracy, the split
        // gets the moment of the first frame anyway
        private const double SeenNormal = 45, SeenLong = 145, Gone = 45;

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
        private readonly WhiteLevel white;
        private readonly DeathGuard death;
        private readonly ILog log;

        private int split;                               // index of the split, for the log
        private Rule rule;                               // null = split manually
        private IDictionary<string, double> thresholds, edges;
        private int step;
        private bool beforeWhite;                        // the rule is a colour and then the white screen (bosses)
        private bool armed;                              // the step was not visible once, so now it counts
        private int hits;                                // matching checks in a row
        private DateTime matchSince;                     // first check of the current unbroken match
        private DateTime missSince = DateTime.MinValue;  // every frame: not visible since, MinValue = visible
        private double matchHigh;                        // highest value of it
        private DateTime due = DateTime.MinValue;        // "+0.3": the split waits for this moment, MinValue = nothing waits
        private DateTime stepStarted;
        // "black^": when the black screen that gives the time began and was seen last, MinValue = none. Another one after a break is a new one
        private DateTime loadingSince, loadingSeen;
        private const double AnotherLoading = 1, LoadingTooOld = 15;   // seconds
        private bool otherArmed;                         // the same for the second way of the rule
        private int otherHits;
        private DateTime otherSince, otherMissSince = DateTime.MinValue;
        private double otherHigh;
        // "; black^, picture": the last black screen since the split is due. "maybe": not yet black for long enough
        private bool lit;                                // something else was seen before, so its beginning is known
        private DateTime maybeSince, maybeSeen, screenSince, screenSeen;
        private const double ViewAfterBlack = 10;        // seconds, like the limit of the steps "black^, view<10"
        private readonly SeenTime seen;

        public RuleRunner(PictureStore pictures, BlackLevel black, WhiteLevel white, DeathGuard death, ILog log)
        {
            this.pictures = pictures;
            this.black = black;
            this.white = white;
            this.death = death;
            this.log = log;
            seen = new SeenTime(pictures, log);
            Interval = 100;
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
        public double MostSeen { get; private set; }   // every frame: the longest time it was seen without a break, in milliseconds
        public double NeededSeen { get; private set; } // and how long it needs, 0 = ten checks a second

        public bool ByOtherWay { get; private set; }     // by a picture after ";"
        public DateTime MatchedAt { get; private set; }  // when the thing that triggered the split was seen for the first time

        // Every frame of the card is checked, not ten pictures a second. To be set before the first check
        public bool EveryFrame
        {
            get { return everyFrame; }
            set { everyFrame = seen.EveryFrame = black.EveryFrame = value; }
        }
        private bool everyFrame;

        // Without that: milliseconds between two checks, 50 to 100
        public double Interval
        {
            get { return interval; }
            set { interval = seen.Interval = value; }
        }
        private double interval;

        // All pictures the current rule looks at
        public IEnumerable<string> Names
        {
            get
            {
                if (rule == null) yield break;
                foreach (Step one in rule.Steps) foreach (string name in one.Alternatives) yield return name;
                foreach (string name in rule.OtherPictures) yield return name;
                foreach (string name in rule.Cancels) yield return name;
            }
        }

        public SeenTime Watched { get { return seen; } }  // how long the picture of the last split could be seen

        // For the tests
        public string State { get { return step + " " + armed + " " + hits + " " + otherArmed + " " + otherHits; } }

        // A rule with a "death" step expects the death: it is not paused
        public bool ExpectsDeath { get; private set; }

        public bool HasRule { get { return rule != null; } }

        // For the log. Index -1 = the rule that starts the timer
        private string Name { get { return split < 0 ? "Start" : "Split " + (split + 1); } }
        private string Done { get { return split < 0 ? " -> TIMER START" : " -> SPLIT"; } }

        // The split before is a boss too. Set before Begin
        public bool AfterBoss { get; set; }

        // Another split or another rule: begin at its first step
        public void Begin(int splitIndex, Rule newRule, IDictionary<string, double> newThresholds,
            IDictionary<string, double> newEdges = null)
        {
            Clear();
            split = splitIndex;
            rule = newRule;
            thresholds = newThresholds;
            edges = newEdges;
            ExpectsDeath = false;
            beforeWhite = false;
            if (rule == null) return;
            foreach (Step one in rule.Steps)
                if (Array.IndexOf(one.Alternatives, "death") >= 0) ExpectsDeath = true;
            beforeWhite = rule.Steps.Length > 1 && rule.Steps[1].LimitSeconds > 0 && Array.Exists(rule.Steps[1].Alternatives, word => word == "white" || word == "dark")
                && Array.TrueForAll(rule.Steps[0].Alternatives, word => word == "warm" || RuleSet.WarpBlueNeeds(word) > 0);
        }

        private void Clear()
        {
            Restart();
            otherArmed = false;
            otherHits = 0;
            otherMissSince = DateTime.MinValue;
            ForgetBlack();
            RangeText = "";
            FiredText = "";
            Low = High = Needs = 0;
            MostHits = NeededHits = 0;
            MostSeen = NeededSeen = 0;
        }

        private void Restart()
        {
            step = 0;
            armed = false;
            hits = 0;
            missSince = DateTime.MinValue;
            due = DateTime.MinValue;
            loadingSince = loadingSeen = DateTime.MinValue;
        }

        // The Game Over screen came or is over
        public void DeathChanged(DeathChange change)
        {
            if (change == DeathChange.None) return;
            hits = 0;
            ForgetBlack();   // the black screens of a Game Over are no entrance
            if (change == DeathChange.Over) armed = false;
        }

        // One check. true = split now. "time" is the run time for the log, "report" writes a line even if nothing happens
        public bool Check(Frame frame, DateTime now, bool report, Func<string> time)
        {
            if (rule == null) return false;
            if (due != DateTime.MinValue)
            {
                if (!IsDue(now)) return false;
                due = DateTime.MinValue;
                log.Write(string.Format("{0}: the moment is reached{1}{2}", Name, Done, time()));
                return true;
            }
            FollowBlack(frame, now);
            CheckLimit(frame, now);
            CheckCancel(frame);
            CheckTurnedAway(frame);
            FollowLoading(frame, now);

            int current = step;
            Reading reading = Read(rule.Steps[current], frame);
            if (!armed && reading.Matched && step == 0 && beforeWhite && !AfterBoss && frame.Colours.Brightness < NotYetWhite) armed = true;
            Count(reading, now);
            Note(reading, current, now);

            Step of = rule.Steps[current];
            bool advance = (everyFrame ? reading.Matched && Enough(of.QuickHits == 0 && IsScreen(of) ? 3 : of.QuickHits, hits, matchSince, now) : InRow(hits, matchSince, now) >= NeededHits)
                && (of.HoldSeconds <= 0 || (now - matchSince).TotalSeconds >= of.HoldSeconds);
            bool fire = false, wait = false;
            if (advance)
            {
                int counted = hits;
                hits = 0;
                if (current + 1 >= rule.Steps.Length)
                {
                    fire = true;
                    ByOtherWay = false;
                    bool fromLoading = of.DelaySeconds <= 0 && loadingSince != DateTime.MinValue && (matchSince - loadingSeen).TotalSeconds <= LoadingTooOld;
                    MatchedAt = fromLoading ? loadingSince : matchSince.AddSeconds(of.DelaySeconds);
                    FiredText = string.Format("{0} {1:0.00}{2}", reading.Kind == Kind.Blue ? "blue"
                        : reading.Kind == Kind.Brightness ? "brightness" : reading.Needs > 0 ? "similarity" : "value",
                        reading.Value, reading.Needs > 0 ? string.Format(", needs {0:0.00}", reading.Needs) : "");
                    seen.Begin(Name, of.Alternatives, thresholds, edges, matchSince, now, counted, matchHigh, reading.Needs);
                    if (of.DelaySeconds > 0)
                    {
                        due = MatchedAt;
                        if (IsDue(now)) due = DateTime.MinValue;
                        else
                        {
                            fire = false;
                            wait = true;
                        }
                    }
                }
                else
                {
                    if (of.GivesTime)
                    {
                        loadingSince = matchSince;
                        loadingSeen = now;
                    }
                    step = current + 1;
                    stepStarted = now;
                    armed = false;
                }
            }
            bool other = !fire && !wait && CheckOtherWay(frame, now, time);
            if (report || advance)
                log.Write(string.Format("{0}, step {1}/{2}: {3} {4:0.00}{5}{6}", Name, current + 1, rule.Steps.Length,
                    reading.Kind == Kind.Blue ? (Array.Exists(of.Alternatives, word => RuleSet.WarpBlueNeeds(word) > 0) ? "warp blue minus red" : "blue minus red (needs 15)")
                        : reading.Kind == Kind.Brightness ? "brightness" : "similarity",
                    reading.Value, reading.Detail, !advance ? "" : (fire ? Done : wait ? " -> split follows" : " -> next step") + time()));
            return fire || other;
        }

        // Matching checks in a row, as if there were ten a second: more checks do not make a picture count sooner
        private static int InRow(int hits, DateTime since, DateTime now)
        {
            return hits == 0 ? 0 : Math.Min(hits, 1 + (int)((now - since).TotalMilliseconds / 95));
        }

        // Not every frame: the check that is closest to the moment. What is seen "for the first time" is already half a check late there
        private bool IsDue(DateTime now)
        {
            return now >= (everyFrame ? due : due.AddMilliseconds(-interval));
        }

        private static bool IsScreen(Step of)
        {
            return Array.Exists(of.Alternatives, word => word == "white" || word == "black" || word == "fullblack");
        }

        // Every frame: seen for long enough. "*1" in a rule needs two frames, "*3" and more a longer time
        private static bool Enough(int quickHits, int frames, DateTime since, DateTime now)
        {
            if (frames < 2) return false;
            return quickHits == 1 || (now - since).TotalMilliseconds >= (quickHits >= 3 ? SeenLong : SeenNormal);
        }

        // Every frame: not visible for long enough
        private static bool IsGone(ref DateTime since, DateTime now)
        {
            if (since == DateTime.MinValue) since = now;
            return (now - since).TotalMilliseconds >= Gone;
        }

        // Every step must be NOT visible once before it counts. This makes several black screens in a row
        // (loading zones) count one by one
        private void Count(Reading reading, DateTime now)
        {
            if (!reading.Matched)
            {
                if (everyFrame && !IsGone(ref missSince, now)) return;
                armed = true;
                hits = 0;
            }
            else if (armed)
            {
                missSince = DateTime.MinValue;
                if (hits == 0)
                {
                    matchSince = now;
                    matchHigh = 0;
                }
                hits++;
                matchHigh = Math.Max(matchHigh, reading.Value);
            }
            else missSince = DateTime.MinValue;
        }

        // Value range of the current step over every check (the log lines are only once per second)
        private void Note(Reading reading, int current, DateTime now)
        {
            double lasts = hits > 0 ? (now - matchSince).TotalMilliseconds : 0;
            string text = string.Format("step {0}/{1} {2}", current + 1, rule.Steps.Length, reading.Kind == Kind.Blue ? "blue"
                : reading.Kind == Kind.Brightness ? "brightness" : "similarity");
            if (RangeText != text)
            {
                RangeText = text;
                Low = High = reading.Value;
                Needs = reading.Needs;
                MostHits = InRow(hits, matchSince, now);
                NeededHits = rule.Steps[current].QuickHits == 0 ? 2 : rule.Steps[current].QuickHits;
                Step of = rule.Steps[current];
                MostSeen = lasts;
                NeededSeen = !everyFrame ? 0 : Math.Max(of.HoldSeconds * 1000, of.QuickHits == 1 ? 17 : of.QuickHits >= 3 || (of.QuickHits == 0 && IsScreen(of)) ? SeenLong : SeenNormal);
                return;
            }
            if (reading.Value > High) Needs = reading.Needs;
            Low = Math.Min(Low, reading.Value);
            High = Math.Max(High, reading.Value);
            MostHits = Math.Max(MostHits, InRow(hits, matchSince, now));
            MostSeen = Math.Max(MostSeen, lasts);
        }

        // Time limit of the step: it counts from the last moment the picture of the step before was seen
        private void CheckLimit(Frame frame, DateTime now)
        {
            int limit = rule.Steps[step].LimitSeconds;
            if (limit <= 0) return;
            foreach (string before in rule.Steps[step - 1].Alternatives)
            {
                if (Seen(before, frame) || (RuleSet.WarpBlueNeeds(before) > 0 && white.IsWarpBlue(before, frame.Colours))
                    || (before == "warm" && frame.Colours.Warm >= WarmNeeds)
                    || (before == "dark" && black.IsDark(frame.Colours))) stepStarted = now;
            }
            if (rule.Steps[step - 1].GivesTime && black.IsBlack(frame.Colours)) stepStarted = now;   // a slow console loads longer
            if (now - stepStarted <= TimeSpan.FromSeconds(limit)) return;
            log.Write(string.Format("{0}: step {1} not seen within {2} s, back to step 1", Name, step + 1, limit));
            Restart();
        }

        // The black screen of "black^" goes on, or another one came: the last one before the view counts
        private void FollowLoading(Frame frame, DateTime now)
        {
            if (loadingSince == DateTime.MinValue || !black.IsBlack(frame.Colours)) return;
            if ((now - loadingSeen).TotalSeconds > AnotherLoading) loadingSince = now;
            loadingSeen = now;
        }

        private void ForgetBlack()
        {
            lit = false;
            maybeSince = maybeSeen = screenSince = screenSeen = DateTime.MinValue;
        }

        // The same for the second way, whatever step the rule is at
        private void FollowBlack(Frame frame, DateTime now)
        {
            if (!rule.OtherFromBlack) return;
            if (!black.IsBlack(frame.Colours))
            {
                lit = true;
                return;
            }
            if (!lit) return;
            if (maybeSince == DateTime.MinValue || (now - maybeSeen).TotalSeconds > AnotherLoading) maybeSince = now;
            maybeSeen = now;
            if ((now - maybeSince).TotalMilliseconds < (everyFrame ? SeenLong : 95)) return;   // a flicker
            screenSince = maybeSince;
            screenSeen = now;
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
                double score = Score(name, frame);
                if (score > best)
                {
                    best = score;
                    needs = thresholds[name];
                }
                if (score >= thresholds[name]) visible = true;
            }
            if (!visible)
            {
                if (everyFrame && !IsGone(ref otherMissSince, now)) return false;
                otherArmed = true;
                otherHits = 0;
                return false;
            }
            otherMissSince = DateTime.MinValue;
            if (!otherArmed) return false;
            if (otherHits == 0)
            {
                otherSince = now;
                otherHigh = 0;
            }
            otherHigh = Math.Max(otherHigh, best);
            otherHits++;
            if (everyFrame ? !Enough(rule.OtherHits, otherHits, otherSince, now) : InRow(otherHits, otherSince, now) < rule.OtherHits) return false;
            ByOtherWay = true;
            bool fromBlack = screenSince != DateTime.MinValue && (otherSince - screenSeen).TotalSeconds <= ViewAfterBlack;
            MatchedAt = fromBlack ? screenSince : otherSince.AddSeconds(-rule.OtherMinus);
            seen.Begin(Name, rule.OtherPictures, thresholds, edges, otherSince, now, otherHits, otherHigh, needs);
            otherHits = 0;
            otherArmed = false;
            FiredText = string.Format("second way, similarity {0:0.00}, needs {1:0.00}", best, needs);
            log.Write(string.Format("{0}, second way: similarity {1:0.00}{2}{3}{4}", Name, best,
                fromBlack ? string.Format(", black {0:0.0} s before", (otherSince - screenSince).TotalSeconds) : "", Done, time()));
            return true;
        }

        private double Score(string name, Frame frame)
        {
            double also = 0;
            if (edges != null) edges.TryGetValue(name, out also);
            return pictures.Score(name, frame, thresholds[name], also);
        }

        private bool Seen(string name, Frame frame)
        {
            return pictures.Contains(name) && Score(name, frame) >= thresholds[name];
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
                    if (white.IsWarpBlue(name, colours)) reading.Matched = true;
                    double light = RuleSet.WarpBlueLight(name);
                    reading.Detail = string.Format(light == 0 ? " (needs {0:0})" : " (needs {0:0}, brightness {1:0} of at most {2:0} %)",
                        blueNeeds, colours.Brightness * 100 / (white.Best == 0 ? 226.0 : white.Best), light);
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
                    case "dark":
                    case "white":
                        reading.Kind = reading.Kind == Kind.Blue ? Kind.Blue : Kind.Brightness;
                        reading.Value = colours.Brightness;
                        if (name == "black" ? black.IsBlack(colours) : name == "fullblack" ? black.IsFullBlack(colours)
                            : name == "dark" ? black.IsDark(colours)
                            : white.IsWhite(colours)) reading.Matched = true;
                        break;
                    case "death":
                        if (!death.IsGameOver) break;
                        reading.Matched = true;
                        reading.Value = 1;
                        break;
                    default:
                        if (!pictures.Contains(name)) break;
                        double score = Score(name, frame);
                        if (score > reading.Value)
                        {
                            reading.Value = score;
                            reading.Needs = thresholds[name];
                        }
                        if (score >= thresholds[name] && (name != "trialsskipown" || ColourValues.PurpleSave(frame.Whole))) reading.Matched = true;
                        break;
                }
            }
            return reading;
        }
    }
}
