// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;

namespace OoT26
{
    // How dark a black screen gets on this capture. With another colour range or brightness its black is not 0;
    // black screens are then counted from the measured level
    public sealed class BlackLevel
    {
        private const int LongEnough = 5;        // checks: half a second
        private const double Raised = 1.0;       // from here on the black of a capture is not 0

        private readonly ILog log;
        private int checks;                      // evenly dark pictures in a row
        private double lowest = 255.0;           // darkest value of the current black screen
        private int count;                       // black screens measured
        private bool warned;

        public BlackLevel(ILog log)
        {
            this.log = log;
            Best = 255.0;
        }

        public double Best { get; private set; }   // darkest black screen seen so far

        // Every frame of the card is checked: the moment of a black screen counts, so a capture whose black is about 1
        // must not depend on luck before its level is measured
        public bool EveryFrame { get; set; }

        // Every check, with the timer running
        public void Watch(ColourValues colours)
        {
            if (colours.EvenlyDark)
            {
                checks++;
                lowest = Math.Min(lowest, colours.Brightness);
                return;
            }
            Interrupt();
        }

        // The black screen is over (or the timer does not run)
        public void Interrupt()
        {
            if (checks >= LongEnough)
            {
                count++;
                Best = Math.Min(Best, lowest);
                log.Write(string.Format("Black level: black screen measured {0:0.00}", lowest));
                if (!warned && count >= 3 && Best >= Raised)
                {
                    warned = true;
                    log.Write(string.Format("Warning: black screens only reach {0:0.00} on this capture. Steps with"
                        + " \"black\" and \"fullblack\" count from this level. If splits at black screens come late or"
                        + " not at all, check colour range and brightness of the capture", Best));
                }
            }
            checks = 0;
            lowest = 255.0;
        }

        // Black screen, also while it still fades
        public bool IsBlack(ColourValues colours)
        {
            return Reaches(colours, 6.0, 6.0);
        }

        // The fade to black is over
        public bool IsFullBlack(ColourValues colours)
        {
            return Reaches(colours, 1.0, 1.5) || (EveryFrame && colours.EvenlyDark && colours.Brightness < 2.0);
        }

        // Almost black, something may still be seen: the moment before Ganondorf's white screen
        public bool IsDark(ColourValues colours)
        {
            return colours.Brightness < (count >= 1 ? Math.Max(12.0, Best + 12.0) : 12.0);
        }

        private bool Reaches(ColourValues colours, double limit, double aboveLevel)
        {
            return colours.Brightness < limit
                || (count >= 1 && Best >= Raised && colours.EvenlyDark && colours.Brightness < Best + aboveLevel);
        }
    }
}
