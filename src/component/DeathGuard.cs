// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;

namespace OoT26
{
    public enum DeathChange { None, Paused, Over }

    // Death protection: from the Game Over screen until the loading screen after it is over no split step counts,
    // so that black screen is not taken for a loading zone
    public sealed class DeathGuard
    {
        private const double Needed = 0.75;
        private const int NoLoadingScreen = 15;   // seconds after which the protection ends without a loading screen

        private enum State { Alive, GameOver, Loading }

        private readonly PictureStore pictures;
        private readonly ILog log;
        private State state;
        private int hits, bright;       // checks in a row with the lettering, bright checks after the loading screen
        private DateTime seen;          // last time the lettering was seen

        public DeathGuard(PictureStore pictures, ILog log)
        {
            this.pictures = pictures;
            this.log = log;
        }

        public bool Active { get { return state != State.Alive; } }
        public bool IsGameOver { get { return state == State.GameOver; } }

        // Timer reset or new run: an earlier death does not count
        public void Clear()
        {
            state = State.Alive;
        }

        // Every check
        public DeathChange Watch(Frame frame, DateTime now)
        {
            if (!pictures.Contains(PictureStore.GameOver)) return DeathChange.None;
            double score = pictures.Score(PictureStore.GameOver, frame, Needed);
            bool dark = frame.Colours.Brightness < 6.0;
            if (score >= Needed)
            {
                hits++;
                seen = now;
                if (hits < 2 || state == State.GameOver) return DeathChange.None;
                state = State.GameOver;
                log.Write(string.Format("Game Over screen (similarity {0:0.00}): splits paused", score));
                return DeathChange.Paused;
            }

            hits = 0;
            if (state == State.GameOver && dark)
            {
                state = State.Loading;
                bright = 0;
            }
            else if (state == State.Loading)
            {
                bright = dark ? 0 : bright + 1;
                if (bright >= 3)
                {
                    state = State.Alive;
                    log.Write("Loading screen after death is over: splits active again");
                    return DeathChange.Over;
                }
            }
            else if (state == State.GameOver && now - seen > TimeSpan.FromSeconds(NoLoadingScreen))
            {
                state = State.Alive;
                log.Write("No loading screen after Game Over: splits active again");
                return DeathChange.Over;
            }
            return DeathChange.None;
        }
    }
}
