// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading;

namespace OoT26
{
    // The time for everything that is measured: goes on evenly, also when Windows sets its clock
    public static class Clock
    {
        private static readonly DateTime start = DateTime.UtcNow;
        private static readonly Stopwatch watch = Stopwatch.StartNew();

        public static DateTime Now { get { return start + watch.Elapsed; } }
    }

    // One frame of the capture card, shrunk, with the time it came in
    public sealed class LiveFrame
    {
        public DateTime Time;
        public Frame Frame;
        public bool Slow;          // about ten times a second: also has the areas that are not needed in every frame
        public Bitmap Piece;       // the surroundings of the Start button in full size, null = not wanted for this frame
        public Rectangle PieceAt;
        public Size Size;          // of the game picture, without a black border
    }

    // Every frame of the capture card. They are shrunk in the thread of the card and wait here until the check thread
    // takes them: a busy PC delays the checks but no frame is left out, and every frame keeps its own time
    public sealed class LiveFrames
    {
        private const int Most = 300;              // five seconds; older ones are dropped, so that the memory stays small
        private const double SlowMilliseconds = 95;

        // What the check thread wants from the next frames. Replaced as a whole, never changed
        private sealed class Wish
        {
            public Rectangle[] Every, Slow;        // areas, in the measured size
            public Rectangle Inner;                // the game in the picture of the card, empty = all of it
            public Rectangle Button;               // in the game picture, empty = none
            public bool ButtonEvery;
        }

        private readonly object gate = new object();
        private readonly AutoResetEvent ready = new AutoResetEvent(false);
        private List<LiveFrame> waiting = new List<LiveFrame>();
        private CaptureDevice device;              // null = not attached
        private volatile Wish wish = new Wish { Every = new Rectangle[0], Slow = new Rectangle[0] };
        private DateTime last, nextSlow;
        private bool any;                          // a frame came in since Attach
        private int count, lost;                   // since the last call of Report
        private double work, slowest, longestGap;
        private DateTime reported;

        public WaitHandle Ready { get { return ready; } }
        public CaptureDevice Device { get { return device; } }

        // Frames came in since Attach. A card without any is read with single pictures
        public bool Any { get { lock (gate) return any; } }

        // Seconds since the last frame came in
        public double Silent { get { lock (gate) return (Clock.Now - last).TotalSeconds; } }

        public void Attach(CaptureDevice wanted)
        {
            if (ReferenceEquals(device, wanted)) return;
            Detach();
            if (wanted == null) return;
            lock (gate)
            {
                last = reported = Clock.Now;
                count = lost = 0;
                work = slowest = longestGap = 0;
                nextSlow = DateTime.MinValue;
                any = false;
            }
            device = wanted;
            device.Tap = (buffer, length) => Arrived(wanted, buffer, length);
        }

        public void Detach()
        {
            if (device != null) device.Tap = null;
            device = null;
            foreach (LiveFrame frame in Take()) if (frame.Piece != null) frame.Piece.Dispose();
        }

        public void Want(IEnumerable<Rectangle> every, IEnumerable<Rectangle> slow, Rectangle inner, Rectangle button, bool buttonEvery)
        {
            Wish now = wish;
            var next = new Wish { Every = new List<Rectangle>(every).ToArray(), Slow = new List<Rectangle>(slow).ToArray(), Inner = inner, Button = button, ButtonEvery = buttonEvery };
            if (next.Inner == now.Inner && next.Button == now.Button && next.ButtonEvery == now.ButtonEvery && Same(next.Every, now.Every) && Same(next.Slow, now.Slow)) return;
            wish = next;
        }

        private static bool Same(Rectangle[] a, Rectangle[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        // All frames that came in since the last call, the oldest first
        public List<LiveFrame> Take()
        {
            lock (gate)
            {
                List<LiveFrame> taken = waiting;
                waiting = new List<LiveFrame>();
                return taken;
            }
        }

        // For the log: what happened since the last call
        public string Report()
        {
            lock (gate)
            {
                DateTime now = Clock.Now;
                string text = string.Format("Capture card: {0:0.0} pictures per second, all looked at{1}, longest gap {2:0} ms, {3:0.0} ms of work each, slowest {4:0} ms",
                    count / Math.Max(0.001, (now - reported).TotalSeconds), lost == 0 ? "" : " except " + lost + " (PC too busy)", longestGap, count == 0 ? 0 : work / count, slowest);
                reported = now;
                count = lost = 0;
                work = slowest = longestGap = 0;
                return text;
            }
        }

        // In the thread of the card. It must be quick, and an error must not reach the driver
        private unsafe void Arrived(CaptureDevice from, IntPtr buffer, int length)
        {
            try
            {
                DateTime now = Clock.Now;
                Stopwatch watch = Stopwatch.StartNew();
                Wish wanted = wish;
                int width = from.Width, height = from.Height;
                RawFormat format = from.Format;
                if (length < from.Needed) return;
                var all = new Rectangle(0, 0, width, height);
                Rectangle game = wanted.Inner.IsEmpty || !all.Contains(wanted.Inner) ? all : wanted.Inner;
                var frame = new LiveFrame { Time = now, Slow = now >= nextSlow, Size = game.Size };
                byte[] whole = Shrink.Make((byte*)buffer, width, height, format, game.X, game.Y, game.Width, game.Height);
                if (whole == null) return;   // smaller than the pictures are compared in: such a card is read the old way
                var parts = new Dictionary<Rectangle, SmallPicture>();
                foreach (Rectangle area in wanted.Every) parts[area] = Part((byte*)buffer, width, height, game, format, area, from, buffer, length);
                if (frame.Slow)
                {
                    nextSlow = now.AddMilliseconds(SlowMilliseconds);
                    foreach (Rectangle area in wanted.Slow)
                        if (!parts.ContainsKey(area)) parts[area] = Part((byte*)buffer, width, height, game, format, area, from, buffer, length);
                }
                frame.Frame = new Frame(SmallPicture.FromShrunk(whole), parts);
                if (!wanted.Button.IsEmpty && (frame.Slow || wanted.ButtonEvery))
                {
                    Rectangle button = wanted.Button;
                    button.Offset(game.Location);
                    frame.Piece = from.Piece(buffer, length, button);
                    frame.PieceAt = wanted.Button;
                }
                double took = watch.Elapsed.TotalMilliseconds;
                lock (gate)
                {
                    if (any) longestGap = Math.Max(longestGap, (now - last).TotalMilliseconds);
                    last = now;
                    any = true;
                    count++;
                    work += took;
                    slowest = Math.Max(slowest, took);
                    waiting.Add(frame);
                    if (waiting.Count > Most)
                    {
                        if (waiting[0].Piece != null) waiting[0].Piece.Dispose();
                        waiting.RemoveAt(0);
                        lost++;
                    }
                }
                ready.Set();
            }
            catch (Exception) { }   // the silence is noticed by the check thread
        }

        private static unsafe SmallPicture Part(byte* raw, int width, int height, Rectangle game, RawFormat format, Rectangle measured, CaptureDevice from, IntPtr buffer, int length)
        {
            Rectangle area = Frame.Scale(measured, game.Width, game.Height);
            if (area.Right > game.Width || area.Bottom > game.Height) return null;
            area.Offset(game.Location);
            byte[] small = Shrink.Make(raw, width, height, format, area.X, area.Y, area.Width, area.Height);
            if (small != null) return SmallPicture.FromShrunk(small);
            // Smaller than 64x36 (the loading symbol in 720p): it has to grow, as before
            using (Bitmap piece = from.Piece(buffer, length, area)) return piece == null ? null : SmallPicture.From(piece);
        }
    }
}
