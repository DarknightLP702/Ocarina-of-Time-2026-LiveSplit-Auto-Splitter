// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;

namespace OoT26
{
    // What was seen in the split that was just left
    public sealed class SplitResult
    {
        public bool HasMeasured;    // RangeText != ""
        public string RangeText;
        public double High, Needs;
        public bool Fired;
        public string FiredText;
        public int MostHits, NeededHits;   // matching checks in a row: most seen, needed
        public double MostSeen, NeededSeen;   // every frame of the card: the same in milliseconds, needed 0 = ten checks a second
    }

    // Run summary (ported from the .asl script): notes every split that was left and writes all of them when the run
    // ends or is reset
    public sealed class RunSummary
    {
        private const string Automatic = "automatic", ByHand = "by hand", Skipped = "skipped";

        private sealed class Note
        {
            public string Kind, Name, Time, Detail;
            public int Entries = 1;       // more than one: entered again, the last one counts
            public string LastEntry;
        }

        private readonly ILog log;
        private readonly SortedDictionary<int, Note> notes = new SortedDictionary<int, Note>();
        private readonly List<string> undone = new List<string>();   // automatic splits that were undone
        private int runAttempt;     // attempt counter at the last change of the split
        private bool written;       // the summary of this run is in the log
        private double longestPause, longestStandstill;

        public RunSummary(ILog log)
        {
            this.log = log;
        }

        // The last hit ended the run while an earlier split was still open (see FinalHit)
        public bool FinishedByHit { private get; set; }

        // Pause between two checks while running: the longest counts
        public void NotePause(double seconds)
        {
            longestPause = Math.Max(longestPause, seconds);
        }

        // Standstill of the LiveSplit window: the longest counts
        public void NoteStandstill(double seconds)
        {
            longestStandstill = Math.Max(longestStandstill, seconds);
        }

        // Call it when the split index has changed (-1 = timer not running), before anything of the old split is forgotten.
        // "splitTime": null = skipped. "splitOn": the setting "Split". "time": " at h:mm:ss" or ""
        public void SplitChanged(int last, int index, int attempt, IList<string> names, Func<int, TimeSpan?> splitTime,
            Func<int, bool> hasRule, bool splitOn, SplitResult result, Func<string> time)
        {
            // Another attempt: a reset and restart between two checks jumps from any split straight to the first
            bool otherRun = last >= 0 && index >= 0 && attempt != runAttempt;
            if (last >= 0 && (index < 0 || otherRun))
                Write("reset at split " + (last + 1) + (last < names.Count ? " \"" + names[last] + "\"" : ""), names.Count);
            else if (last >= 0 && index > last)
            {
                for (int left = last; left < index && left < names.Count; left++)
                {
                    notes[left] = Left(left, last, names[left], splitTime(left), hasRule, splitOn, result);
                    if (!FinishedByHit || left != names.Count - 1 || notes[left].Kind == Skipped) continue;
                    notes[left].Kind = Automatic;
                    notes[left].Detail = "the last hit was seen, an earlier split was still open";
                }
                if (index >= names.Count) Write("finished" + time(), names.Count);
            }
            else if (last >= 0)
            {
                // Undone splits: an automatic one was probably too early
                for (int back = last - 1; back >= index; back--)
                {
                    Note note;
                    if (!notes.TryGetValue(back, out note)) continue;
                    if (note.Kind == Automatic) undone.Add((back + 1) + " \"" + note.Name + "\"" + note.Time);
                    notes.Remove(back);
                }
                written = false;
            }
            if (last < 0 || index < 0 || otherRun)
            {
                notes.Clear();
                undone.Clear();
                written = FinishedByHit = false;
                longestPause = 0;
                longestStandstill = 0;
            }
            runAttempt = attempt;
        }

        // An entrance was entered again: the time of its split was moved ("@entrance" in the rule)
        public void EnteredAgain(int split, string time)
        {
            Note note;
            if (!notes.TryGetValue(split, out note) || note.Kind != Automatic) return;
            note.Entries++;
            note.LastEntry = time;
        }

        // The note of a split that was left. Only the first of several left at once ("last") was measured
        private static Note Left(int left, int last, string name, TimeSpan? splitTime, Func<int, bool> hasRule,
            bool splitOn, SplitResult result)
        {
            if (splitTime == null) return new Note { Kind = Skipped, Name = name, Time = "", Detail = "" };
            var note = new Note { Kind = ByHand, Name = name, Time = " at " + splitTime.Value.ToString(@"h\:mm\:ss") };
            if (!hasRule(left)) note.Detail = "no rule";
            else if (left != last || (!result.Fired && !result.HasMeasured)) note.Detail = "nothing measured";
            else if (result.Fired)
            {
                note.Detail = result.FiredText;
                if (splitOn) note.Kind = Automatic;
                else note.Detail += ", recognised but not split (setting \"Split\" off?)";
            }
            else
            {
                double high = result.High, needs = result.Needs;
                note.Detail = string.Format("{0}, highest {1:0.00}", result.RangeText, high);
                if (needs > 0)
                    note.Detail += string.Format(", needs {0:0.00}{1}", needs, high >= needs
                        ? result.MostHits == 0 ? " (reached, but already there when the step began)"
                        : result.NeededSeen > 0 ? (result.MostSeen < result.NeededSeen
                            ? string.Format(" (reached, but too short: seen for {0:0} ms, needs {1:0} ms)", result.MostSeen, result.NeededSeen) : " (reached)")
                        : result.MostHits < result.NeededHits ? string.Format(" (reached, but too short: {0} check{1} in a row, needs {2})",
                            result.MostHits, result.MostHits == 1 ? "" : "s", result.NeededHits) : " (reached)"
                        : high >= needs - 0.05 ? " (almost)" : "");
            }
            return note;
        }

        // Once per run, and only when there is something to tell
        private void Write(string how, int splits)
        {
            if (written || (notes.Count == 0 && undone.Count == 0)) return;
            written = true;
            int automatic = 0, byHand = 0, skipped = 0;
            foreach (Note note in notes.Values)
            {
                if (note.Kind == Automatic) automatic++;
                else if (note.Kind == Skipped) skipped++;
                else byHand++;
            }
            log.Write(string.Format("Run summary ({0}): {1} automatic, {2} by hand, {3} skipped, {4} splits in the list",
                how, automatic, byHand, skipped, splits));
            foreach (KeyValuePair<int, Note> pair in notes)
            {
                Note note = pair.Value;
                log.Write(string.Format("  {0} \"{1}\"{2}: {3}{4}", pair.Key + 1, note.Name, note.Time, note.Kind,
                    (note.Detail == "" ? "" : ", " + note.Detail)
                    + (note.Entries > 1 ? string.Format(", entered {0} times, the last entry{1} counts", note.Entries, note.LastEntry) : "")));
            }
            if (undone.Count > 0)
                log.Write("  Automatic splits that were undone (too early?): " + string.Join(", ", undone.ToArray()));
            log.Write(string.Format("  Longest pause of the checks {0:0.0} s, longest standstill of the LiveSplit window {1:0.00} s",
                longestPause, longestStandstill));
        }
    }
}
