// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;

namespace OoT26
{
    // Rules with "@entrance": the last entry counts. After such a split the same rule is followed on until the next split. Entered
    // again (a trick failed, or the split came too early): the time of the split moves to the new entry
    public sealed class Reentry
    {
        private const double Apart = 10;            // seconds: sooner it is still the same entry (opening scene, area name)
        private const double AfterDeath = 20;       // seconds: after Game Over the game goes on at the entrance, that is no new entry
        private const double AfterTitle = 90;       // the same after the title screen, with the time to load the file
        private const double AfterLoading = 15;     // so long the view behind a loading screen can take
        private const double Between = 3;           // without the symbol: the next one is another loading screen
        private const string Loading = "loadingtriforce", Title = "titleconfirm", LoadQuestion = "trialsskipown";
        private const double LoadingNeeds = 0.65, TitleNeeds = 0.85;

        private readonly PictureStore pictures;
        private readonly RuleRunner runner;
        private Rule rule;                          // null = nothing to follow
        private RuleSet set;
        private int split;
        private bool seesInside, coloursOnly, asksToLoad;
        private DateTime entered, loadingBegan, loadingSeen, notBefore;

        public Reentry(PictureStore pictures, BlackLevel black, WhiteLevel white, DeathGuard death)
        {
            this.pictures = pictures;
            runner = new RuleRunner(pictures, black, white, death, new CountingLog(null));   // quiet
        }

        public DateTime Moment { get; private set; }   // when it was entered again

        // The pictures of the next checks
        public IEnumerable<string> Names
        {
            get
            {
                if (rule == null) yield break;
                foreach (string name in runner.Names) yield return name;
                if (pictures.Contains(Loading)) yield return Loading;
                if (pictures.Contains(Title)) yield return Title;
            }
        }

        public void Stop()
        {
            rule = null;
        }

        // The split was just made by its rule. "next": the rule of the split that is due now, null = by hand
        public void Begin(int splitIndex, Rule newRule, Rule next, RuleSet from, DateTime moment)
        {
            Stop();
            if (newRule == null || !newRule.IsEntrance || SamePicture(newRule, next, from)) return;
            split = splitIndex;
            rule = newRule;
            set = from;
            entered = moment;
            loadingBegan = loadingSeen = notBefore = DateTime.MinValue;
            seesInside = SeesOnlyInside(rule, from);
            coloursOnly = rule.OtherPictures.Length > 0 && !Array.Exists(rule.Steps, step => Array.Exists(step.Alternatives, from.Thresholds.ContainsKey));
            // Trials Skip: the question "Load / Cancel" itself is seen. After "Save and exit" it is the next try, not the game going on
            asksToLoad = Array.Exists(rule.Steps[0].Alternatives, name => name.Equals(LoadQuestion, StringComparison.OrdinalIgnoreCase));
            Again();
        }

        // The next split waits for the same place (for example "Enter Fire 2"): then the second entry belongs to it
        private static bool SamePicture(Rule one, Rule other, RuleSet from)
        {
            if (other == null) return false;
            var names = new List<string>(PicturesOf(one, from));
            foreach (string name in PicturesOf(other, from)) if (names.Contains(name)) return true;
            return false;
        }

        private static IEnumerable<string> PicturesOf(Rule rule, RuleSet from)
        {
            foreach (Step step in rule.Steps)
                foreach (string name in step.Alternatives) if (from.Thresholds.ContainsKey(name)) yield return name;
            foreach (string name in rule.OtherPictures) yield return name;
        }

        // Nothing in the rule is seen outside, only black and the view behind it
        private static bool SeesOnlyInside(Rule rule, RuleSet from)
        {
            for (int i = 0; i < rule.Steps.Length - 1; i++)
                foreach (string name in rule.Steps[i].Alternatives) if (name != "black") return false;
            return Array.Exists(rule.Steps[rule.Steps.Length - 1].Alternatives, from.Thresholds.ContainsKey);
        }

        private void Again()
        {
            runner.Begin(split, rule, set.Thresholds, set.Edges);
        }

        // Every check while the timer runs. true = entered again at Moment
        public bool Check(Frame frame, DateTime now, bool everyFrame, double interval, bool dead)
        {
            if (rule == null) return false;
            if (dead)
            {
                notBefore = now.AddSeconds(AfterDeath);
                Again();
                return false;
            }
            // Forest escape: the way itself is only colours, which come again later. The cave behind it is seen: the trick has worked
            if (coloursOnly && Array.Exists(rule.OtherPictures, name => Sees(name, set.Thresholds[name], frame)))
            {
                Stop();
                return false;
            }
            if (Sees(Title, TitleNeeds, frame)) notBefore = now.AddSeconds(AfterTitle);
            if (Sees(Loading, LoadingNeeds, frame))
            {
                if ((now - loadingSeen).TotalSeconds > Between) loadingBegan = now;
                loadingSeen = now;
            }
            runner.EveryFrame = everyFrame;
            runner.Interval = interval;
            if (!runner.Check(frame, now, false, () => "")) return false;
            DateTime moment = runner.MatchedAt;
            // The view behind the loading screen alone does not say that Link was outside: a fall into a hole of the first room looks the
            // same, but has no loading symbol. The area name can come long after the entry, but has no loading screen of its own
            bool inside = seesInside || runner.ByOtherWay;
            Again();
            if ((moment - entered).TotalSeconds < Apart || (now < notBefore && !asksToLoad)) return false;
            if (inside && ((loadingBegan - entered).TotalSeconds < Apart / 2 || (moment - loadingSeen).TotalSeconds > AfterLoading)) return false;
            Moment = entered = moment;
            return true;
        }

        private bool Sees(string name, double needs, Frame frame)
        {
            return pictures.Contains(name) && pictures.Score(name, frame, needs) >= needs;
        }
    }
}
