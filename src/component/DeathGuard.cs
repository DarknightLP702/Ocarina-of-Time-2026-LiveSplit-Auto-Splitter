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
        private readonly BlackLevel black;
        private readonly ILog log;
        private State state;
        private int hits, bright;       // checks in a row with the lettering, bright checks after the loading screen
        private DateTime seen;          // last time the lettering was seen

        public DeathGuard(PictureStore pictures, BlackLevel black, ILog log)
        {
            this.pictures = pictures;
            this.black = black;
            this.log = log;
        }

        public bool Active { get { return state != State.Alive; } }
        public bool IsGameOver { get { return state == State.GameOver; } }

        // Timer reset or new run: an earlier death does not count
        public void Clear()
        {
            state = State.Alive;
        }

        // Setting: write the values to the log once per second
        public bool Debug { get; set; }

        // Every check
        public DeathChange Watch(Frame frame, DateTime now, bool report)
        {
            if (!pictures.Contains(PictureStore.GameOver)) return DeathChange.None;
            double score = pictures.Score(PictureStore.GameOver, frame, Needed);
            bool dark = black.IsBlack(frame.Colours);   // the loading screen after it
            if (Debug && report)
                log.Write(string.Format("Debug: game over {0:0.00} (needs 0.75), brightness {1:0.00}, death state {2}",
                    score, frame.Colours.Brightness, (int)state));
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
