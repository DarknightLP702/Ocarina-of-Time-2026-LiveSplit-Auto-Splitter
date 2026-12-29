// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;

namespace OoT26
{
    // Setup check (ported from the .asl script): one line in the log when everything is ready, otherwise what to look at.
    // Written again only when the result changes
    public sealed class SetupCheck
    {
        private static readonly string[] sides = { "left", "right", "top", "bottom" };

        private readonly ILog log;
        private readonly int[] edges = new int[4];   // brightest pixel seen at the left, right, upper and lower edge
        private int edgeCount;                       // pictures looked at for it
        private int splits, splitsWithRule, missingImages;
        private bool startOn, splitOn;
        private string written = "";                 // result as last written to the log
        private DateTime pictureAt = DateTime.MinValue;   // last picture of the capture
        private DateTime flatSince = DateTime.MinValue;   // the picture has only one colour since
        private SmallPicture still;                  // the picture that is compared with, null = none
        private DateTime stillSince;
        private bool stillWritten;

        public SetupCheck(ILog log)
        {
            this.log = log;
        }

        public string[] Points { get; private set; }     // of the last result, null = no result yet
        public string PictureSize { get; private set; }  // "" = no picture
        public int RuleProblems { get; set; }            // mistakes in the rule files

        // The points that do not depend on the picture
        public void Configure(int splits, int splitsWithRule, int missingImages, bool startOn, bool splitOn)
        {
            this.splits = splits;
            this.splitsWithRule = splitsWithRule;
            this.missingImages = missingImages;
            this.startOn = startOn;
            this.splitOn = splitOn;
        }

        // Every check that got a picture
        public void PictureSeen(DateTime now)
        {
            pictureAt = now;
        }

        // Once per second without a picture. A single missing one is no problem
        public void NoPicture(DateTime now)
        {
            if (pictureAt == DateTime.MinValue) pictureAt = now;
            if (now - pictureAt >= TimeSpan.FromSeconds(5))
                Report("", "no game picture for 5 s: see the lines about the capture above");
        }

        // Once per second with a picture. "size": of the captured picture, "running": the time goes on
        public void Picture(Frame frame, Size size, bool running, DateTime now)
        {
            pictureAt = now;
            SmallPicture live = frame.Whole;
            int darkest = 255, brightest = 0;
            long sum = 0;
            var edge = new int[4];
            for (int y = 0; y < SmallPicture.Height; y++)
                for (int x = 0; x < SmallPicture.Width; x++)
                {
                    int p = y * SmallPicture.Width + x;
                    int value = (live.Red(p) + live.Green(p) + live.Blue(p)) / 3;
                    darkest = Math.Min(darkest, value);
                    brightest = Math.Max(brightest, value);
                    sum += value;
                    if (x == 0) edge[0] = Math.Max(edge[0], value);
                    if (x == SmallPicture.Width - 1) edge[1] = Math.Max(edge[1], value);
                    if (y == 0) edge[2] = Math.Max(edge[2], value);
                    if (y == SmallPicture.Height - 1) edge[3] = Math.Max(edge[3], value);
                }

            // Black borders: an edge that stays black in 90 bright pictures of a run. The area then shows more
            // than the game, and all pictures are compared a bit shifted
            if (running && sum / SmallPicture.Pixels >= 30)
            {
                for (int e = 0; e < 4; e++) edges[e] = Math.Max(edges[e], edge[e]);
                edgeCount++;
            }
            string border = "";
            if (edgeCount >= 90)
                for (int e = 0; e < 4; e++)
                    if (edges[e] <= 20) border += (border == "" ? "" : ", ") + sides[e];

            bool flat = brightest - darkest <= 6;
            Still(flat ? null : live, now);
            if (!flat) flatSince = DateTime.MinValue;
            else if (flatSince == DateTime.MinValue) flatSince = now;
            string pictureSize = size.Width + "x" + size.Height;
            if (!flat)
                Report(pictureSize, border != "" ? "the picture has a black border (" + border + "): check the area in region.txt with _current.png"
                    : Math.Abs((double)size.Width / size.Height - 16.0 / 9.0) > 0.09 ? "the picture is " + pictureSize + ", not 16:9: it may include borders" : "");
            // Loading screens are black too, so only a longer time counts
            else if (now - flatSince >= TimeSpan.FromSeconds(running ? 30 : 10))
                Report(pictureSize, "the picture is only " + (brightest <= 20 ? "black" : "one colour")
                    + ": console off, wrong card or area, or a protected picture");
        }

        // Only for the log: a console that is off, or a card that repeats its last picture, looks like a ready game otherwise.
        // null = one colour, that has its own point
        private void Still(SmallPicture live, DateTime now)
        {
            if (still == null || live == null || !Same(still, live))
            {
                if (stillWritten) log.Write(string.Format("The picture changes again, it stood still for {0:0} s", (now - stillSince).TotalSeconds));
                still = live;
                stillSince = now;
                stillWritten = false;
            }
            else if (!stillWritten && now - stillSince >= TimeSpan.FromSeconds(60))
            {
                stillWritten = true;
                log.Write("The picture has not changed for 60 s: console off or asleep, game paused, or the picture hangs");
            }
        }

        // An analog card or a compressed picture never gives exactly the same twice
        private static bool Same(SmallPicture a, SmallPicture b)
        {
            for (int p = 0; p < SmallPicture.Pixels; p++)
                if (Math.Abs(a.Red(p) - b.Red(p)) > 3 || Math.Abs(a.Green(p) - b.Green(p)) > 3 || Math.Abs(a.Blue(p) - b.Blue(p)) > 3) return false;
            return true;
        }

        // "pictureProblem": "" for none
        private void Report(string pictureSize, string pictureProblem)
        {
            var points = new List<string>();
            if (pictureProblem != "") points.Add(pictureProblem);
            if (splitsWithRule == 0) points.Add("no split name fits a rule: check the split names and the Run Category");
            if (missingImages > 0) points.Add(missingImages + " image(s) missing, see \"Missing image\" above: copy the whole oot26_images folder of the ZIP");
            if (RuleProblems > 0) points.Add(RuleProblems + " mistake(s) in the rule files: the lines with file and line number above say how to fix them");
            if (!startOn) points.Add("\"Start\" is off in the settings: the timer is started by hand");
            if (!splitOn) points.Add("\"Split\" is off in the settings: all splits are made by hand");
            Points = points.ToArray();
            PictureSize = pictureSize;
            string result = points.Count == 0
                ? string.Format("Setup check: OK, game picture {0}, {1} of {2} splits with a rule", pictureSize, splitsWithRule, splits)
                : "Setup check: " + points.Count + " point(s) to look at\n" + string.Join("\n", points.ToArray());
            if (result == written) return;
            written = result;
            string[] lines = result.Split('\n');
            for (int n = 0; n < lines.Length; n++) log.Write((n == 0 ? "" : "  - ") + lines[n]);
        }
    }
}
