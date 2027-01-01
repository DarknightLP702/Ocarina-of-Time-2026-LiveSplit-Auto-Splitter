// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;

namespace OoT26
{
    // The last hit on Ganon ends the run, whatever split is due: one that was missed before, or that has no rule, must not keep the
    // timer running. Follows the rule with the word "@end" next to the rule of the current split.
    // Stricter than the rule itself, because it looks during the whole run: the hit, and within 3 seconds the calm view after it (the
    // picture behind ";"). In whole runs other scenes come up to 0.77 of the 0.76 of the hit, but only up to 0.60 of the 0.80 of the view
    public sealed class FinalHit
    {
        private const double Confirm = 3;   // seconds from the hit to the view after it, in seven runs 0.9 to 1.2
        private const double SameHit = 1;   // the hit is seen in two pictures one after the other: the first one counts

        private readonly PictureStore pictures;
        private Rule rule;                  // null = nothing to follow
        private RuleSet set;
        private bool armed;                 // the hit was not visible once
        private int frames, calmFrames;
        private DateTime since, hit;        // hit: MinValue = not seen

        public FinalHit(PictureStore pictures)
        {
            this.pictures = pictures;
        }

        public DateTime Moment { get; private set; }   // when the run was over

        // Another split. "current": its rule. The rule with the end does it alone
        public void Begin(RuleSet from, Rule current)
        {
            set = from;
            Rule end = from == null ? null : from.EndRule;
            rule = end == null || end == current || end.OtherPictures.Length == 0 ? null : end;
            Again();
        }

        private void Again()
        {
            armed = false;
            frames = calmFrames = 0;
            hit = DateTime.MinValue;
        }

        // Every check while the timer runs. true = the run was over at Moment
        public bool Check(Frame frame, DateTime now, bool everyFrame, bool dead)
        {
            if (rule == null) return false;
            if (dead)
            {
                Again();
                return false;
            }
            Step last = rule.Steps[rule.Steps.Length - 1];
            if (!Sees(last.Alternatives, frame))
            {
                armed = true;
                frames = 0;
            }
            else if (armed)
            {
                if (frames == 0) since = now;
                frames++;
                DateTime moment = since.AddSeconds(last.DelaySeconds);
                if (frames >= (everyFrame ? 2 : 1) && (hit == DateTime.MinValue || (moment - hit).TotalSeconds > SameHit)) hit = moment;
            }
            if (hit == DateTime.MinValue) return false;
            if ((now - hit).TotalSeconds > Confirm)
            {
                hit = DateTime.MinValue;
                calmFrames = 0;
                return false;
            }
            if (!Sees(rule.OtherPictures, frame))
            {
                calmFrames = 0;
                return false;
            }
            if (++calmFrames < 2) return false;
            Moment = hit;
            Again();
            return true;
        }

        private bool Sees(IEnumerable<string> names, Frame frame)
        {
            foreach (string name in names)
            {
                double needs, also;
                if (!set.Thresholds.TryGetValue(name, out needs) || !pictures.Contains(name)) continue;
                set.Edges.TryGetValue(name, out also);
                if (pictures.Score(name, frame, needs, also) >= needs) return true;
            }
            return false;
        }
    }
}
