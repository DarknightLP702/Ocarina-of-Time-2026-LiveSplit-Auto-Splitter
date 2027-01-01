// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using LiveSplit.Model;

namespace OoT26
{
    // The loaded splits, read by the LiveSplit window for the check thread
    public sealed class RunInfo
    {
        public string Category, Route;
        public string[] Names;

        public bool Same(RunInfo other)
        {
            if (other == null || Category != other.Category || Route != other.Route || Names.Length != other.Names.Length) return false;
            for (int i = 0; i < Names.Length; i++) if (Names[i] != other.Names[i]) return false;
            return true;
        }
    }

    // Captures and checks the game picture in an own thread, so a busy LiveSplit window cannot delay it and the checks
    // cannot make the window lag. It never touches the timer itself: "act" hands that to the LiveSplit window, together with the
    // moment it happened on the screen.
    // A capture card is read frame by frame (LiveFrames). A window or an area of the screen is looked at 10 to 20 times a second
    public sealed class Checker
    {
        private const double FastestCheck = 50, SlowestCheck = 100;   // milliseconds between two checks
        private const double FramesMissing = 1;   // seconds without a frame of the card: back to asking for pictures

        private readonly string folder;
        private readonly FileLog log;
        private readonly LiveSplitState state;
        private readonly Action<TimerActions, int, DateTime> act;   // what to do, the split it was meant for and when it happened
        private readonly Thread thread;
        private readonly ManualResetEvent stop = new ManualResetEvent(false);
        private readonly Performance performance;

        // Handed over by the LiveSplit window, never changed afterwards
        private volatile RunInfo wantedRun;
        private volatile Options wantedOptions;

        // Only for the check thread
        private Options options;
        private RunInfo run;
        private Choice choice;
        private List<RuleSet> sets;
        private RuleSet mine;                    // made by the user in the tab "My splits", null = none
        private readonly Likenesses likenesses = new Likenesses();
        private volatile bool readAgain;
        private PictureStore pictures;
        private Detection detection;
        private Capture capture;
        private RunSummary summary;
        private SetupCheck setup;
        private int split = -1, attempt;
        private readonly LiveFrames live = new LiveFrames();
        private Bitmap canvas;                   // the surroundings of the Start button of the last frame, at their place
        private DateTime splitSince = DateTime.MinValue;   // frames from before the current split do not count for it
        private DateTime nextFrameLog = DateTime.MinValue;
        private CaptureDevice withoutFrames;     // a card that gives pictures but no single frames
        private DateTime framesAgain;            // then it is tried again, the first second of a card can be a hiccup
        private DateTime nextLook = DateTime.MinValue;
        private string source = "";              // where the picture came from
        private volatile Status status = new Status();
        private Bitmap small;                    // for the settings page
        private Bitmap full;                     // for a problem report
        private volatile int pictureWanted = Environment.TickCount - 60000;
        private double interval = SlowestCheck;
        private DateTime nextCheck = DateTime.MinValue, nextStartCheck = DateTime.MinValue, nextReport = DateTime.MinValue;
        private string captureProblem = "", lastError = "";

        public Checker(string folder, FileLog log, LiveSplitState state, RunInfo run, Options options, Action<TimerActions, int, DateTime> act)
        {
            this.folder = folder;
            this.log = log;
            this.state = state;
            this.act = act;
            wantedRun = run;
            wantedOptions = options;
            performance = new Performance(log, DateTime.UtcNow);
            thread = new Thread(Work) { IsBackground = true, Name = "OoT26 checks" };   // never keeps LiveSplit open
            thread.Start();
        }

        public RunInfo Run { set { wantedRun = value; } }
        public Options Options { set { wantedOptions = value; } }
        public Status Status { get { return status; } }   // for the settings page

        // Small picture of the game for the settings page, null = no new one. Made as long as it is asked for
        public Bitmap TakePicture()
        {
            pictureWanted = Environment.TickCount;
            return Interlocked.Exchange(ref small, null);
        }

        // Picture of the game in full size for a problem report, null = none. Kept while the settings page is shown
        public Bitmap TakeFullPicture()
        {
            return Interlocked.Exchange(ref full, null);
        }

        // For the tab "My splits": the last pictures of the game, the newest at the end. Kept as long as somebody asks. The caller disposes them
        public Bitmap[] TakeLastPictures() { return likenesses.TakePictures(); }

        // How well this split fits right now, null = not known yet
        public Likeness Test(string name) { return likenesses.Ask(name); }

        // Rules and pictures were changed: they are read again as soon as the timer stands at zero
        public void ReadAgain() { readAgain = true; }

        public Performance Performance { get { return performance; } }

        // Gives the capture device back too. A check that hangs in a device does not hang LiveSplit
        public void Stop()
        {
            stop.Set();
            thread.Join(2000);
        }

        private void Work()
        {
            try
            {
                WaitForData();
                var signals = new WaitHandle[] { stop, live.Ready };
                while (WaitHandle.WaitAny(signals, 10) != 0)
                {
                    try
                    {
                        if (capture == null) Load();
                        Prepare();
                        FollowTimer();
                        DateTime now = Clock.Now;
                        if (live.Device != null && CheckFrames(now)) continue;
                        if (now < nextCheck)
                        {
                            if (detection.Button.Waiting && now >= nextStartCheck) CheckStart(now);
                            continue;
                        }
                        nextCheck = now.AddMilliseconds(interval);
                        nextStartCheck = now.AddMilliseconds(FastestCheck);
                        Stopwatch check = Stopwatch.StartNew();
                        Check(now);
                        // Longer than 25 ms (slow PC, large area): less often, the thread rests at least as long as it works
                        interval = Math.Max(FastestCheck, Math.Min(SlowestCheck, check.Elapsed.TotalMilliseconds * 2));
                        nextCheck = now.AddMilliseconds(interval);
                    }
                    catch (Exception e) { NoteError(e); }
                }
            }
            finally
            {
                live.Detach();
                if (capture != null) capture.Dispose();
                if (canvas != null) canvas.Dispose();
                likenesses.Dispose();
                Bitmap left = Interlocked.Exchange(ref small, null);
                if (left != null) left.Dispose();
                KeepFull(null);
            }
        }

        private void NoteError(Exception e)
        {
            // Never log the raw error message: it can contain local file paths
            string problem = e.GetType().Name;
            NoteTrouble(problem);
            if (problem == lastError) return;
            lastError = problem;
            log.Write("Error: " + problem + (problem == "Win32Exception" ? " (screen capture not possible, e.g. PC locked)" : ""));
        }

        // --- Data, splits and settings ---

        // Without the data folder nothing is read, captured or created
        private void WaitForData()
        {
            if (Directory.Exists(folder)) return;
            status = new Status { Kind = StatusKind.Attention, Title = "Almost done", NoData = true, Points = new[] {
                "Choose the folder oot26_images from the ZIP you downloaded." } };
            log.Write("Data folder not found: copy oot26_images next to the DLL or choose it in the settings of the component");
            while (!Directory.Exists(folder))
                if (stop.WaitOne(1000)) return;
            log.Write("Data folder found");
        }

        private void Load()
        {
            Backup.Make(folder, Component.Version, log);   // before region.txt is made, if it is missing
            summary = new RunSummary(log);
            setup = new SetupCheck(log);
            LoadRules();
            capture = new Capture(folder, log);
            captureProblem = capture.Problem ?? "";
        }

        private void LoadRules()
        {
            sets = new List<RuleSet>();   // stays empty if the folder cannot be read
            try { sets = RuleSet.LoadFolder(folder, log); }
            catch (Exception e) { log.Write("Rules could not be read: " + e.GetType().Name); }
            mine = OwnSplits.Load(folder, log);
            setup.RuleProblems = mine == null ? 0 : mine.Problems;
            foreach (RuleSet set in sets) setup.RuleProblems += set.Problems;
        }

        private void LoadPictures()
        {
            var loaded = new List<string>();
            var names = new List<string>();
            foreach (RuleSet set in sets)
            {
                loaded.Add(set.Name + " (" + set.Rules.Count + " rules)");
                foreach (string name in set.Thresholds.Keys)
                    if (!names.Contains(name)) names.Add(name);
            }
            if (mine != null) names.AddRange(mine.Thresholds.Keys);
            pictures = new PictureStore(folder, names, log);
            log.Write("Loaded " + string.Join(", ", loaded.ToArray()) + " and " + pictures.Count + " images");
            LogOwnFolder();
            detection = new Detection(pictures, log);
            detection.SetRules(choice);
            split = -1;   // the new detection does not know the running timer yet
        }

        // One line about what comes from the own folder, none without the folder
        private void LogOwnFolder()
        {
            string own = OwnFolder.Of(folder);
            if (own == "" || !Directory.Exists(own)) return;
            var used = new List<string>();
            foreach (RuleSet set in sets)
                if (set.IsOwn) used.Add(set.Name);
            foreach (string name in pictures.OwnPictures) used.Add(name + ".png");
            log.Write("Own folder " + OwnFolder.Name + ": " + (used.Count == 0 ? "nothing of it is used"
                : used.Count + " file(s) used: " + string.Join(", ", used.ToArray())));
        }

        // Takes over changed settings and splits
        private void Prepare()
        {
            Options wanted = wantedOptions;
            if (!ReferenceEquals(wanted, options))
            {
                options = wanted;
                log.Write(options.ToString());
                if (!options.Preview) DeletePreview();
            }
            if (readAgain && state.CurrentPhase == TimerPhase.NotRunning)
            {
                readAgain = false;
                log.Write("My splits were changed: rules and pictures are read again");
                LoadRules();
                detection = null;
                run = null;
            }
            if (detection == null) LoadPictures();   // tried again when it failed
            detection.Button.WideSearch = options.WideStart;
            detection.Button.Debug = options.Debug;
            detection.Death.Debug = options.Debug;
            detection.StartOn = options.Start;

            RunInfo loaded = wantedRun;
            if (ReferenceEquals(loaded, run)) return;
            run = loaded;   // also after an error: try again only when the splits change
            choice = null;
            choice = OwnSplits.Apply(RuleChooser.Choose(sets, run.Category, run.Names, run.Route, log), mine, run.Names, log);
            for (int i = 0; i < run.Names.Length; i++)
                log.Write(string.Format("Split {0} \"{1}\": {2}", i + 1, run.Names[i],
                    HasRule(i) ? "rule \"" + choice.Rules[i].Keys[0] + "\"" : "no rule, split manually"));
            if (choice.Set != null && choice.Set.StartRule != null) log.Write("Timer start: rule \"@start\"");
            detection.SetRules(choice);
        }

        private bool HasRule(int index)
        {
            return choice != null && index < choice.Rules.Length && choice.Rules[index] != null;
        }

        // --- Timer ---

        // Run time for log lines, so they can be matched with a recording of the run
        private string Time()
        {
            TimeSpan? time = state.CurrentTime.RealTime;
            return time == null ? "" : " at " + time.Value.ToString(@"h\:mm\:ss");
        }

        private TimeSpan? SplitTime(int index)
        {
            return index < state.Run.Count ? state.Run[index].SplitTime.RealTime : null;
        }

        private void FollowTimer()
        {
            int index = state.CurrentSplitIndex, count = state.Run.AttemptCount;
            // Another attempt without a stop in between: reset and started again between two looks
            if (split >= 0 && index >= 0 && count != attempt) Move(-1);
            attempt = count;
            if (index != split) Move(index);
        }

        private void Move(int index)
        {
            RuleRunner runner = detection.Runner;
            var result = new SplitResult
            {
                HasMeasured = runner.RangeText != "", RangeText = runner.RangeText, High = runner.High, Needs = runner.Needs,
                Fired = detection.Fired, FiredText = runner.FiredText, MostHits = runner.MostHits, NeededHits = runner.NeededHits,
                MostSeen = runner.MostSeen, NeededSeen = runner.NeededSeen
            };
            int last = split;
            split = index;
            splitSince = Clock.Now;
            detection.SplitChanged(index, run.Names.Length, Time);
            summary.SplitChanged(last, index, state.Run.AttemptCount, run.Names, SplitTime, HasRule, options.Split, result, Time);
        }

        private void Do(TimerActions actions, int expected)
        {
            if (actions == TimerActions.None) return;
            if ((actions & TimerActions.EnteredAgain) != 0 && options.Split) summary.EnteredAgain(expected - 1, Time());
            if ((actions & TimerActions.Finish) != 0 && options.Split) summary.FinishedByHit = true;
            act(actions, expected, detection.Moment);
        }

        // --- One check of the picture, 10 to 20 times a second ---

        private void Check(DateTime now)
        {
            TimerPhase phase = state.CurrentPhase;
            bool running = phase == TimerPhase.Running;
            bool report = now >= nextReport;
            if (report) nextReport = now.AddSeconds(1);
            double pause = performance.Begin(now, running);
            if (pause > 0) summary.NotePause(pause);
            summary.NoteStandstill(performance.NewStandstill());
            if (report) setup.Configure(run.Names.Length, CountRules(), pictures.MissingCount, options.Start, options.Split);

            Stopwatch watch = Stopwatch.StartNew();
            using (Bitmap shot = capture.Grab())
            {
                if (shot == null)
                {
                    if (!report) return;
                    KeepFull(null);
                    setup.NoPicture(now);
                    NoteStatus(false, running);
                    // Not set up, window closed or minimized: say why once, and again when the reason changes
                    string why = capture.Problem ?? "Nothing captured";
                    if (why != captureProblem) log.Write(why);
                    captureProblem = why;
                    return;
                }
                if (captureProblem != "") log.Write("The game picture is captured again");
                captureProblem = "";
                now = Clock.Now;   // taking the picture takes time too: this is when it was on the screen
                setup.PictureSeen(now);

                int expected = split;
                // From now on every frame of the card, if it is one
                if (withoutFrames != null && !running && now >= framesAgain) withoutFrames = null;
                if (!ReferenceEquals(capture.Live, withoutFrames)) live.Attach(capture.Live);
                if (capture.Source != source)
                {
                    source = capture.Source;
                    detection.SourceChanged();
                }
                detection.Runner.EveryFrame = false;
                detection.Runner.Interval = interval;
                TimerActions actions = detection.Check(shot, now, running, phase != TimerPhase.NotRunning, Time);
                Do(actions, expected);
                likenesses.Look(detection.Frame, choice, run.Names, pictures, now);
                if (report) likenesses.Keep(shot);
                if (report) setup.Picture(detection.Frame, shot.Size, running, now);
                if (report) NoteStatus(true, running);
                bool shown = Environment.TickCount - pictureWanted < 3000;
                if (report && shown) MakeSmall(shot);
                if (report) KeepFull(shown ? (Bitmap)shot.Clone() : null);
                if (report && options.Preview) SavePreview(shot);
            }
            lastError = "";
            performance.End(Clock.Now, watch.Elapsed.TotalMilliseconds, running, options.Debug);
        }

        // --- Every frame of the capture card ---

        // All frames that came in since the last look, each with its own time. false = the card is silent or was changed: the
        // way with single pictures goes on, it opens the card again and says what is wrong
        private bool CheckFrames(DateTime now)
        {
            TimerPhase phase = state.CurrentPhase;
            bool running = phase == TimerPhase.Running, active = phase != TimerPhase.NotRunning;
            if (now >= nextReport && !LookAtCard(now, running) || live.Silent > FramesMissing)
            {
                if (!live.Any && live.Silent > FramesMissing)
                {
                    withoutFrames = live.Device;
                    framesAgain = now.AddSeconds(30);
                    if (withoutFrames != null) log.Write("The capture card gives no single frames, it is looked at 10 to 20 times a second. Tried again when the timer does not run");
                }
                live.Detach();
                nextCheck = DateTime.MinValue;
                return false;
            }
            WantParts();
            List<LiveFrame> frames = live.Take();
            if (frames.Count == 0) return true;
            double pause = performance.Begin(now, running);
            if (pause > 0) summary.NotePause(pause);
            summary.NoteStandstill(performance.NewStandstill());
            Stopwatch watch = Stopwatch.StartNew();
            detection.Runner.EveryFrame = true;
            List<Rectangle> needed = pictures.Areas(NeededNames());
            foreach (LiveFrame frame in frames)
            {
                using (frame.Piece)
                {
                    // Just after a split: the frame is older than the split, or came in before the card knew which areas are needed
                    if (frame.Time < splitSince || !needed.TrueForAll(frame.Frame.Has)) continue;
                    bool slow = frame.Slow && deathAreas.TrueForAll(frame.Frame.Has);
                    TimerActions actions = detection.Check(frame.Frame, Paint(frame), frame.Time, running, active, slow, Time);
                    Do(actions, split);
                    likenesses.Look(frame.Frame, choice, run.Names, pictures, frame.Time);
                }
            }
            lastError = "";
            performance.End(Clock.Now, watch.Elapsed.TotalMilliseconds, running, options.Debug);
            if (now >= nextFrameLog)
            {
                string report = live.Report();
                if (nextFrameLog != DateTime.MinValue && (running || options.Debug)) log.Write(report);
                nextFrameLog = now.AddSeconds(60);
            }
            return true;
        }

        private List<Rectangle> deathAreas = new List<Rectangle>();

        private IEnumerable<string> NeededNames()
        {
            foreach (string name in detection.Runner.Names) yield return name;
            if (detection.Runner.Watched.Names != null)
                foreach (string name in detection.Runner.Watched.Names) yield return name;
            foreach (string name in detection.Reentry.Names) yield return name;
            foreach (string name in likenesses.Names(choice, run.Names)) yield return name;
        }

        // Tells the card thread which areas and which part around the Start button the next checks look at
        private void WantParts()
        {
            deathAreas = pictures.Areas(new[] { PictureStore.GameOver });
            Rectangle inner = capture.Inner;
            Size game = inner.IsEmpty ? new Size(live.Device.Width, live.Device.Height) : inner.Size;
            live.Want(pictures.Areas(NeededNames()), deathAreas, inner, detection.Button.Reach(game.Width, game.Height), detection.Button.Waiting);
        }

        // The check of the Start button works with a whole picture: the part that is known is put to its place in it
        private Bitmap Paint(LiveFrame frame)
        {
            if (frame.Piece == null) return null;
            int width = frame.Size.Width, height = frame.Size.Height;
            if (canvas == null || canvas.Width != width || canvas.Height != height)
            {
                if (canvas != null) canvas.Dispose();
                canvas = new Bitmap(width, height, PixelFormat.Format24bppRgb);
            }
            if (frame.Piece.Size == canvas.Size) return frame.Piece;
            BitmapData from = frame.Piece.LockBits(new Rectangle(Point.Empty, frame.Piece.Size), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                BitmapData to = canvas.LockBits(frame.PieceAt, ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                try
                {
                    var row = new byte[frame.PieceAt.Width * 3];
                    for (int y = 0; y < frame.PieceAt.Height; y++)
                    {
                        System.Runtime.InteropServices.Marshal.Copy(new IntPtr(from.Scan0.ToInt64() + (long)y * from.Stride), row, 0, row.Length);
                        System.Runtime.InteropServices.Marshal.Copy(row, 0, new IntPtr(to.Scan0.ToInt64() + (long)y * to.Stride), row.Length);
                    }
                }
                finally { canvas.UnlockBits(to); }
            }
            finally { frame.Piece.UnlockBits(from); }
            return canvas;
        }

        // Once per second a whole picture: for the settings page, the setup check, the preview and a changed region.txt.
        // false = the card gives none any more
        private bool LookAtCard(DateTime now, bool running)
        {
            nextReport = now.AddSeconds(1);
            // During a run nobody needs it, only a changed region.txt is noticed with it: less often
            if (running && now < nextLook && !options.Preview && Environment.TickCount - pictureWanted >= 3000 && !likenesses.Wanted) return true;
            nextLook = now.AddSeconds(5);
            setup.Configure(run.Names.Length, CountRules(), pictures.MissingCount, options.Start, options.Split);
            using (Bitmap shot = capture.Grab())
            {
                if (shot == null || !ReferenceEquals(capture.Live, live.Device))
                {
                    nextReport = DateTime.MinValue;
                    return false;
                }
                setup.Picture(detection.Frame ?? new Frame(shot), shot.Size, running, now);
                NoteStatus(true, running);
                bool shown = Environment.TickCount - pictureWanted < 3000;
                if (shown) MakeSmall(shot);
                KeepFull(shown ? (Bitmap)shot.Clone() : null);
                likenesses.Keep(shot);
                if (options.Preview) SavePreview(shot);
            }
            return true;
        }

        // --- For the settings page, once per second ---

        // The check failed: without this the page would keep its last "Ready". The next good check replaces it
        private void NoteTrouble(string problem)
        {
            Status last = status;
            status = new Status
            {
                Kind = StatusKind.Attention, Title = "Please check", RuleFile = last.RuleFile, Rules = last.Rules, Language = last.Language, Split = last.Split,
                Points = new[] { problem == "Win32Exception" ? "The screen cannot be read right now, for example because the PC is locked"
                    : "Nothing is recognised right now (" + problem + "). It is tried again all the time. If this stays, start LiveSplit again and send the log" }
            };
        }

        private void NoteStatus(bool picture, bool running)
        {
            var next = new Status { Language = pictures.Language };
            if (choice != null && choice.Set != null)
                next.Rules = "Knows " + CountRules() + " of " + run.Names.Length + " splits (" + Path.GetFileName(choice.Set.Name) + ")";
            if (choice != null && choice.Set != null) next.RuleFile = choice.Set.Name;
            next.Splits = run.Names;
            next.Kinds = new SplitKind[run.Names.Length];
            for (int i = 0; i < next.Kinds.Length; i++)
                next.Kinds[i] = !HasRule(i) ? SplitKind.ByHand : OwnSplits.RuleOf(mine, run.Names[i]) != null ? SplitKind.Own : SplitKind.Shipped;
            next.StartByRule = choice != null && choice.Set != null && choice.Set.StartRule != null;
            if (running && split >= 0 && split < run.Names.Length)
                next.Split = run.Names[split] + (HasRule(split) ? "" : " (by hand, no rule)");
            if (picture && !string.IsNullOrEmpty(setup.PictureSize)) next.Picture = setup.PictureSize + ", " + capture.Source;
            if (setup.Points == null) next.Title = "Looking for the game";
            else
            {
                // The points are written for the log, next to its other lines. Here the reason itself helps more
                next.Points = Array.ConvertAll(setup.Points, point => point.Replace(" above", " in the log"));
                if (!picture && next.Points.Length > 0 && setup.PictureSize == "" && capture.Problem != null) next.Points[0] = capture.Problem;
                if (picture && capture.ExampleUsed)
                {
                    var points = new List<string>(next.Points);
                    points.Insert(0, "No capture card is read, so you see a part of your screen here. The log says why");
                    next.Points = points.ToArray();
                }
                if (capture.ConnectionPoint != null)
                {
                    var points = new List<string>(next.Points);
                    points.Add(capture.ConnectionPoint);
                    next.Points = points.ToArray();
                }
                next.Kind = next.Points.Length == 0 ? StatusKind.Ready : StatusKind.Attention;
                next.Title = next.Points.Length > 0 ? "Please check" : running ? "Running" : "Ready";
            }
            status = next;
        }

        private void MakeSmall(Bitmap shot)
        {
            var made = new Bitmap(352, 198, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(made))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                g.DrawImage(shot, 0, 0, made.Width, made.Height);
            }
            Bitmap old = Interlocked.Exchange(ref small, made);
            if (old != null) old.Dispose();
        }

        private void KeepFull(Bitmap made)
        {
            Bitmap old = Interlocked.Exchange(ref full, made);
            if (old != null) old.Dispose();
        }

        // In between while the menu with the Start button is open. The steps of the splits count checks, so they stay out
        private void CheckStart(DateTime now)
        {
            nextStartCheck = nextCheck;
            TimerPhase phase = state.CurrentPhase;
            using (Bitmap shot = capture.Grab())
            {
                if (shot == null) return;
                TimerActions actions = detection.CheckStart(shot, now, phase == TimerPhase.Running, phase != TimerPhase.NotRunning, false);
                if (actions != TimerActions.None) act(actions, split, detection.Moment);
            }
        }

        private int CountRules()
        {
            int count = 0;
            for (int i = 0; i < run.Names.Length; i++) if (HasRule(i)) count++;
            return count;
        }

        // --- Preview pictures for the setup ---

        private string CurrentPath { get { return Path.Combine(log.Folder, "_current.png"); } }
        private string StartAreaPath { get { return Path.Combine(log.Folder, "_start_area.png"); } }

        private void SavePreview(Bitmap shot)
        {
            try
            {
                shot.Save(CurrentPath, ImageFormat.Png);
                Rectangle place = detection.Button.Place;
                if (place.IsEmpty) return;
                // Where the Start button is looked for: with the button highlighted it can replace start.png
                using (Bitmap button = shot.Clone(place, PixelFormat.Format24bppRgb))
                    button.Save(StartAreaPath, ImageFormat.Png);
            }
            catch (Exception) { }   // file held by another program: the detection goes on
        }

        private void DeletePreview()
        {
            try
            {
                File.Delete(CurrentPath);
                File.Delete(StartAreaPath);
            }
            catch (Exception) { }
        }
    }
}
