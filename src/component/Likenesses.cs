// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace OoT26
{
    // What the tab "My splits" shows: the last pictures of the game and how well one split fits right now. Works only while the tab is
    // open, so it costs nothing during a run. The window asks, the check thread answers
    internal sealed class Likenesses : IDisposable
    {
        private const int Most = 12, StillWanted = 3000;   // pictures, one a second; milliseconds after the last question
        private static readonly TimeSpan Between = TimeSpan.FromMilliseconds(100);

        private readonly object gate = new object();
        private readonly List<Bitmap> pictures = new List<Bitmap>();
        private volatile int picturesAsked = Environment.TickCount - 60000, likenessAsked = Environment.TickCount - 60000;
        private volatile string wanted = "";
        private volatile Likeness last;
        private DateTime next = DateTime.MinValue;

        public bool Wanted { get { return Environment.TickCount - picturesAsked < StillWanted || Environment.TickCount - likenessAsked < StillWanted; } }

        // --- Window ---

        public Bitmap[] TakePictures()
        {
            picturesAsked = Environment.TickCount;
            lock (gate) return pictures.ConvertAll(one => (Bitmap)one.Clone()).ToArray();
        }

        public Likeness Ask(string split)
        {
            likenessAsked = Environment.TickCount;
            if (split != wanted) last = null;
            wanted = split;
            Likeness found = last;
            return found != null && found.Split == split ? found : null;
        }

        // --- Check thread ---

        public void Keep(Bitmap shot)
        {
            if (!Wanted)
            {
                Forget();
                return;
            }
            var made = new Bitmap(834, 469, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(made))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.DrawImage(shot, 0, 0, made.Width, made.Height);
            }
            lock (gate)
            {
                pictures.Add(made);
                if (pictures.Count <= Most) return;
                pictures[0].Dispose();
                pictures.RemoveAt(0);
            }
        }

        public IEnumerable<string> Names(Choice choice, string[] splits)
        {
            Rule rule = Environment.TickCount - likenessAsked < StillWanted ? RuleOf(choice, splits) : null;
            if (rule == null) yield break;
            foreach (Step step in rule.Steps) foreach (string name in step.Alternatives) if (choice.Set.Thresholds.ContainsKey(name)) yield return name;
            foreach (string name in rule.OtherPictures) yield return name;
        }

        public void Look(Frame frame, Choice choice, string[] splits, PictureStore store, DateTime now)
        {
            if (frame == null || Environment.TickCount - likenessAsked >= StillWanted || now < next) return;
            next = now + Between;
            var found = new Likeness { Split = wanted };
            foreach (string name in Names(choice, splits))
            {
                if (!store.Contains(name)) continue;
                double needs = choice.Set.Thresholds[name], edges;
                choice.Set.Edges.TryGetValue(name, out edges);
                double value = store.Score(name, frame, needs, edges);
                if (found.Needs > 0 && value / needs <= found.Value / found.Needs) continue;
                found.Value = value;
                found.Needs = needs;
            }
            last = found;
        }

        private Rule RuleOf(Choice choice, string[] splits)
        {
            int index = Array.IndexOf(splits, wanted);
            return choice == null || choice.Set == null || index < 0 || index >= choice.Rules.Length ? null : choice.Rules[index];
        }

        private void Forget()
        {
            lock (gate)
            {
                foreach (Bitmap one in pictures) one.Dispose();
                pictures.Clear();
            }
        }

        public void Dispose()
        {
            Forget();
        }
    }
}
