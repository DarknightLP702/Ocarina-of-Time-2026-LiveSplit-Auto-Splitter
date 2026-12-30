// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;

namespace OoT26
{
    // Second way to start the timer, when the press of Start was not recognised (another language, a menu without the warning, a picture
    // area that is off): the wall hanging at the beginning of the intro. It fades in the same time after every press, 4.58 to 4.73 s in
    // seven runs of four people, so the start is known to about 0.1 s. Only from zero, it never restarts
    public sealed class IntroStart
    {
        private const double Needs = 0.93, NotThere = 0.50;
        private const double AfterPress = 4.65;   // seconds from the press until it fits so well
        private const double Quiet = 8;           // seconds: a run that was just reset by hand must not start again in its own intro

        private readonly PictureStore pictures;
        private DateTime idleSince = DateTime.MinValue, since;
        private bool armed;
        private int frames;

        public IntroStart(PictureStore pictures)
        {
            this.pictures = pictures;
        }

        public DateTime Moment { get; private set; }   // when Start was pressed

        // Every check. "idle": the timer stands at zero and may be started. true = a new game has begun at Moment
        public bool Check(Frame frame, DateTime now, bool idle)
        {
            if (!idle || !pictures.Contains(PictureStore.Intro))
            {
                idleSince = DateTime.MinValue;
                armed = false;
                frames = 0;
                return false;
            }
            if (idleSince == DateTime.MinValue) idleSince = now;
            double value = pictures.Score(PictureStore.Intro, frame, Needs);
            if (value < NotThere) armed = (now - idleSince).TotalSeconds >= Quiet;
            if (!armed || value < Needs)
            {
                frames = 0;
                return false;
            }
            if (frames++ == 0) since = now;
            if (frames < 2) return false;
            armed = false;
            frames = 0;
            Moment = since.AddSeconds(-AfterPress);
            return true;
        }
    }
}
