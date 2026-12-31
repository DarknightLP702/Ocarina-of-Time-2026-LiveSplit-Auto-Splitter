// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using LiveSplit.Model;

namespace OoT26
{
    // Starts and splits with the time when it happened on the screen. Recognising something takes a moment (it has to be seen for
    // a short time, a long black screen even 1.5 s), and the window of LiveSplit can be busy: none of that may be in the time
    public static class TimerMoment
    {
        private static readonly TimeSpan Longest = TimeSpan.FromSeconds(20);   // more than any rule needs (a long loading screen and the view behind it): something is wrong then

        // "ago": how long the moment is over. Back: by how much the time was put back
        public static TimeSpan Start(LiveSplitState state, TimerModel model, TimeSpan ago)
        {
            model.Start();
            if (state.CurrentPhase != TimerPhase.Running || ago <= TimeSpan.Zero || ago > Longest) return TimeSpan.Zero;
            // The clock of LiveSplit is "now minus start": an earlier start. "With offset" is used again when pauses are undone
            state.StartTime -= ago;
            state.StartTimeWithOffset -= ago;
            state.AdjustedStartTime -= ago;
            return ago;
        }

        // The split before the current one happened again, "ago" is how long that is over: its time moves there. null = not changed
        public static TimeSpan? MoveLastSplit(LiveSplitState state, TimeSpan ago)
        {
            if (state.CurrentPhase != TimerPhase.Running || state.CurrentSplitIndex < 1) return null;
            ISegment segment = state.Run[state.CurrentSplitIndex - 1];
            Time now = state.CurrentTime, old = segment.SplitTime;
            if (ago < TimeSpan.Zero) ago = TimeSpan.Zero;
            // Skipped, or already later than that
            if (ago > Longest || now.RealTime == null || old.RealTime == null || now.RealTime.Value - ago <= old.RealTime.Value) return null;
            segment.SplitTime = new Time(now.RealTime - ago, now.GameTime == null || old.GameTime == null ? old.GameTime : now.GameTime - ago);
            return segment.SplitTime.RealTime;
        }

        public static TimeSpan Split(LiveSplitState state, TimerModel model, TimeSpan ago)
        {
            TimeSpan? now = state.CurrentTime.RealTime;
            // Never before the split before it
            for (int i = state.CurrentSplitIndex - 1; now != null && i >= 0; i--)
            {
                TimeSpan? before = state.Run[i].SplitTime.RealTime;
                if (before == null) continue;
                TimeSpan most = now.Value - before.Value - TimeSpan.FromMilliseconds(1);
                if (ago > most) ago = most;
                break;
            }
            if (now == null || ago <= TimeSpan.Zero || ago > Longest || ago >= now.Value)
            {
                model.Split();
                return TimeSpan.Zero;
            }
            // LiveSplit writes down the time its clock shows: it is put back for this one moment
            TimeStamp start = state.AdjustedStartTime;
            state.AdjustedStartTime = start - ago.Negate();
            try { model.Split(); }
            finally { state.AdjustedStartTime = start; }
            return ago;
        }
    }
}
