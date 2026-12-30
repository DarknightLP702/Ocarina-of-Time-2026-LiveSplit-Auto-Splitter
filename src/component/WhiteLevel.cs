// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;

namespace OoT26
{
    // How bright a white screen gets on this capture. The limit 205 fits a capture whose white is 226 (measured on three, a fourth
    // had 209); on a darker one no boss would ever split. So the white is measured, the first time in the intro of the game, and
    // "white" counts from the same share of it. A capture with a normal white keeps 205
    public sealed class WhiteLevel
    {
        private const double Normal = 205.0, Share = 205.0 / 226.0;
        private const double Darkest = 165.0;    // below that nothing is taken for a white screen
        private const double Steady = 1.5;       // a fade changes faster
        private static readonly TimeSpan LongEnough = TimeSpan.FromMilliseconds(150);

        private readonly ILog log;
        private DateTime since = DateTime.MinValue;   // of the even and steady picture, MinValue = none
        private double first;                         // its brightness then

        public WhiteLevel(ILog log)
        {
            this.log = log;
        }

        public double Best { get; private set; }      // brightest white screen so far, 0 = none
        public double Needs { get { return Best == 0 ? Normal : Math.Min(Normal, Best * Share); } }

        // Every check, with the timer running
        public void Watch(ColourValues colours, DateTime now)
        {
            if (colours.Brightness < Darkest || !colours.EvenlyWhite)
            {
                since = DateTime.MinValue;
                return;
            }
            if (since == DateTime.MinValue || Math.Abs(colours.Brightness - first) > Steady)
            {
                since = now;
                first = colours.Brightness;
            }
            if (now - since < LongEnough || colours.Brightness <= Best) return;
            bool tell = colours.Brightness >= Best + 3;
            Best = colours.Brightness;
            if (tell) log.Write(string.Format("White level: white screen measured {0:0}, \"white\" counts from {1:0}", Best, Needs));
        }

        // Light beam of the boss warp, with the limits of the word. A dark capture shows less blue
        public bool IsWarpBlue(string word, ColourValues colours)
        {
            double needs = RuleSet.WarpBlueNeeds(word), light = RuleSet.WarpBlueLight(word), full = Best == 0 ? 226.0 : Best;
            if (light == 0) return colours.WarpBlue >= needs;
            return colours.WarpBlue >= needs * Math.Min(1.0, full / 226.0) && colours.Brightness <= full * light / 100.0;
        }

        // The picture comes from somewhere else now: its white is another one
        public void Forget()
        {
            Best = 0;
            Interrupt();
        }

        public void Interrupt()
        {
            since = DateTime.MinValue;
        }

        public bool IsWhite(ColourValues colours)
        {
            return colours.Brightness >= Needs;
        }
    }
}
