// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Drawing;

namespace OoT26
{
    // What the timer has to do after a check. More than one is possible
    [Flags]
    public enum TimerActions { None = 0, Split = 1, Start = 2, Restart = 4, EnteredAgain = 8, Finish = 16 }

    // Looks at one picture after the other and says when to start and split. Knows nothing of LiveSplit, the capture or the clock:
    // the caller hands over the timer state, the picture and the time
    public sealed class Detection
    {
        private const double Cooldown = 3;   // seconds without a rule after an automatic split
        private const double AfterWarp = 40; // the same between two bosses (medallion scene, the white screen comes after about 20)

        private readonly ILog log;
        private readonly BlackLevel black;
        private readonly WhiteLevel white;
        private readonly DeathGuard death;
        private readonly RuleRunner runner;
        private readonly StartButton button;
        private readonly Reentry reentry;
        private readonly FinalHit finalHit;
        private readonly IntroStart intro;
        private Choice choice;
        private int split = -1;              // current split, -1 = timer not running
        private bool fired;                  // the current split was triggered here
        private bool inScene;                // a boss was split, the next split is a boss too
        private bool waitedForStart;         // the rule "@start" was followed in the last check
        private DateTime cooldownUntil = DateTime.MinValue, nextReport = DateTime.MinValue, nextSlow = DateTime.MinValue;

        public Detection(PictureStore pictures, ILog log)
        {
            this.log = log;
            black = new BlackLevel(log);
            white = new WhiteLevel(log);
            death = new DeathGuard(pictures, black, log);
            runner = new RuleRunner(pictures, black, white, death, log);
            button = new StartButton(pictures, log);
            reentry = new Reentry(pictures, black, white, death);
            finalHit = new FinalHit(pictures);
            intro = new IntroStart(pictures);
        }

        public RuleRunner Runner { get { return runner; } }
        public DeathGuard Death { get { return death; } }
        public StartButton Button { get { return button; } }
        public Reentry Reentry { get { return reentry; } }
        public bool Fired { get { return fired; } }        // the current split was triggered here
        public Frame Frame { get; private set; }           // picture of the last check
        public DateTime Moment { get; private set; }       // when the last split, start or new entry really happened on the screen

        // Setting "Start the timer", for the rule "@start"
        public bool StartOn { get; set; }

        // The timer is started by the rule "@start" (runs of one dungeon). Only from zero, it never restarts
        private bool WaitsForStart(bool active) { return StartOn && !active && split < 0 && runner.HasRule; }

        // Other splits were loaded: the current split may have another rule now
        public void SetRules(Choice newChoice)
        {
            choice = newChoice;
            runner.Watched.Clear();
            reentry.Stop();
            Begin();
        }

        // Call it before every check and whenever the timer changes. "count" is the number of splits
        public void SplitChanged(int index, int count, Func<string> time)
        {
            if (index == split) return;
            // Left without an automatic split (manual split, skip, undo or reset): log what was seen, for tuning
            if (split >= 0 && !fired && runner.RangeText != "")
                log.Write(string.Format("Split {0} left without automatic split{4}: {1}, lowest {2:0.00}, highest {3:0.00}",
                    split + 1, runner.RangeText, runner.Low, runner.High, index > split ? time() : ""));
            if (split < 0 && index == 0) log.Write("Timer started");
            else if (split >= 0 && index < 0) log.Write("Timer reset");
            else if (index >= 0 && index >= count) log.Write("Run finished");
            if (index < 0) cooldownUntil = DateTime.MinValue;
            // Boss after boss: the medallion scene behind the warp is blue and ends white too, that is not the next warp
            bool scene = fired && split >= 0 && index == split + 1 && index < count && IsWarp(RuleOf(split)) && IsWarp(RuleOf(index));
            if (scene) cooldownUntil = cooldownUntil.AddSeconds(AfterWarp - Cooldown);
            else if (inScene) cooldownUntil = DateTime.MinValue;   // for example an undo
            inScene = scene;
            if (index < 0 || split < 0) death.Clear();
            Rule entrance = fired && split >= 0 && index == split + 1 && index < count ? RuleOf(split) : null;
            split = index;
            fired = false;
            Begin();
            if (entrance != null) reentry.Begin(index - 1, entrance, RuleOf(index), choice.Set, Moment);
            else reentry.Stop();
        }

        // The picture comes from another card, window or area now
        public void SourceChanged() { white.Forget(); }

        // The rule of a boss: the blue light of the warp, then the white screen
        private static bool IsWarp(Rule rule)
        {
            return rule != null && rule.Steps.Length > 1 && Array.Exists(rule.Steps[0].Alternatives, word => RuleSet.WarpBlueNeeds(word) > 0)
                && Array.IndexOf(rule.Steps[rule.Steps.Length - 1].Alternatives, "white") >= 0;
        }

        private Rule RuleOf(int index)
        {
            return choice != null && choice.Set != null && index < choice.Rules.Length ? choice.Rules[index] : null;
        }

        private void Begin()
        {
            bool known = choice != null && choice.Set != null && split < choice.Rules.Length;
            runner.AfterBoss = split > 0 && IsWarp(RuleOf(split - 1));
            runner.Begin(split, !known ? null : split < 0 ? choice.Set.StartRule : choice.Rules[split], known ? choice.Set.Thresholds : null,
                known ? choice.Set.Edges : null);
            // Only when the list ends with it: after a split for the credits, for example, the hit is not the end
            bool ends = known && split >= 0 && choice.Rules.Length > 0 && RuleOf(choice.Rules.Length - 1) == choice.Set.EndRule;
            finalHit.Begin(ends ? choice.Set : null, ends ? choice.Rules[split] : null);
        }

        // Only the Start button, for the checks in between while its menu is open
        public TimerActions CheckStart(Bitmap shot, DateTime now, bool running, bool active, bool report)
        {
            if (!button.Check(shot, now, running, report)) return TimerActions.None;
            Moment = button.PressedAt;
            log.Write(active ? "Start button pressed while running -> RESET AND RESTART" : "Start button pressed -> TIMER START");
            return active ? TimerActions.Restart : TimerActions.Start;
        }

        // One check of a picture, ten to twenty times a second. "running": the time goes on; "active": the timer
        // was started, also when it is paused or the run is finished
        public TimerActions Check(Bitmap shot, DateTime now, bool running, bool active, Func<string> time)
        {
            // The death and the black level count their checks: they stay at ten a second
            bool slow = now >= nextSlow || now >= nextReport;
            if (slow) nextSlow = now.AddMilliseconds(95);
            return Check(new Frame(shot), shot, now, running, active, slow, time);
        }

        // "shot": for the Start button, null = not looked at now. "slow": also look for the death and the black level, which count
        // ten checks a second even when every frame is looked at
        public TimerActions Check(Frame frame, Bitmap shot, DateTime now, bool running, bool active, bool slow, Func<string> time)
        {
            bool report = now >= nextReport;
            if (report) nextReport = now.AddSeconds(1);
            Frame = frame;
            bool waits = WaitsForStart(active);
            if (waits && !waitedForStart) Begin();   // switched on again: nothing that was seen before counts
            waitedForStart = waits;
            if (slow)
            {
                if (running || waits) black.Watch(frame.Colours);
                else black.Interrupt();
            }
            if (running || waits) white.Watch(frame.Colours, now);
            else white.Interrupt();
            TimerActions actions = shot == null ? TimerActions.None : CheckStart(shot, now, running, active, report);
            if (slow) runner.DeathChanged(death.Watch(frame, now, report));
            runner.Watched.Watch(frame, now);

            // A new game has begun and the press was not recognised. Runs of one dungeon have a start of their own
            bool idle = StartOn && !active && split < 0 && (choice == null || choice.Set == null || choice.Set.StartRule == null);
            if (intro.Check(frame, now, idle && (actions & TimerActions.Start) == 0))
            {
                Moment = intro.Moment;
                log.Write("The press of Start was not recognised, but the intro of a new game -> TIMER START");
                return actions | TimerActions.Start;
            }
            bool again = running && reentry.Check(frame, now, runner.EveryFrame, runner.Interval, death.Active);
            if (running && finalHit.Check(frame, now, runner.EveryFrame, death.Active))
            {
                Moment = finalHit.Moment;
                log.Write("The last hit was seen while split " + (split + 1) + " was still open -> RUN FINISHED" + time());
                return actions | TimerActions.Finish;
            }
            if (!running && !waits || (death.Active && !runner.ExpectsDeath) || now < cooldownUntil
                || !runner.Check(frame, now, report && (running || Death.Debug), time))
            {
                if (!again) return actions;
                Moment = reentry.Moment;
                return actions | TimerActions.EnteredAgain;
            }
            fired = true;
            Moment = runner.MatchedAt;
            cooldownUntil = now.AddSeconds(Cooldown);
            return actions | (waits ? TimerActions.Start : TimerActions.Split);
        }
    }
}
