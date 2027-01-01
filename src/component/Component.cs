// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Xml;
using LiveSplit.Model;
using LiveSplit.UI;
using LiveSplit.UI.Components;

namespace OoT26
{
    // The LiveSplit side: hands splits and settings to the check thread and starts, splits and resets the timer.
    // Everything here runs in the thread of the LiveSplit window, on a timer of its own: LiveSplit calls Update from
    // different threads
    public sealed class Component : LogicComponent
    {
        public const string Name = "OoT26 Autosplitter";
        public const string Version = "3.3.0-rc.5";

        private readonly LiveSplitState state;
        private readonly TimerModel model;
        private readonly Control window = new Control();   // brings the timer actions of the check thread into this thread
        private readonly Timer clock = new Timer { Interval = 15 };
        private readonly System.Threading.Timer beat;
        private int beatWaits;
        private Options options = new Options();
        private readonly Skin skin;
        private bool undressed;
        private SettingsPage page;       // made when it is opened for the first time
        private readonly LogShare share = new LogShare();
        private FileLog log;             // made on the first look, after the settings are known
        private Checker checker;
        private RunInfo run;
        private DateTime endedSince = DateTime.MinValue, nextLook = DateTime.MinValue, nextUpdate = DateTime.MinValue;
        private string splitsSaved = "";   // state of the split files at their last backup
        private string lastError = "";
        private volatile bool disposed;
        private bool markSeen;   // looked for the note about going back
        private bool cleaned;    // the rest of the last update is gone
        private bool second;   // second: another OoT26 autosplitter is in the layout

        // LiveSplit makes components in the thread of its window
        public Component(LiveSplitState state)
        {
            this.state = state;
            model = new TimerModel { CurrentState = state };
            skin = new Skin(state);
            IntPtr made = window.Handle;   // BeginInvoke needs it
            clock.Tick += (sender, e) => Look();
            clock.Start();
            beat = new System.Threading.Timer(unused => Beat(), null, 15, 15);
        }

        // Measures whether the window answers. The clock above cannot: Windows holds its ticks back as long as there is something
        // to draw, so with a layout that takes long to draw they stop for seconds although the window runs smoothly
        private void Beat()
        {
            if (disposed || System.Threading.Interlocked.Exchange(ref beatWaits, 1) == 1) return;
            try
            {
                window.BeginInvoke((Action)(() =>
                {
                    System.Threading.Interlocked.Exchange(ref beatWaits, 0);
                    if (!disposed && checker != null) checker.Performance.WindowUpdated();
                }));
            }
            catch (Exception) { }   // the window is already closed. An error in this thread would end LiveSplit
        }

        public override string ComponentName { get { return Name; } }

        public string DataFolder
        {
            get
            {
                if (options.DataFolder == "") return NormalFolder;
                // Without "\" at the end: the log and the backup go next to the folder, not into it
                try { return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(NormalFolder), options.DataFolder)).TrimEnd('\\', '/'); }
                catch (Exception) { return ""; }   // no valid path: treated like a missing folder
            }
        }

        private static string OwnFile { get { return Assembly.GetExecutingAssembly().Location; } }

        private static string NormalFolder
        {
            get { return Path.Combine(Path.GetDirectoryName(OwnFile), "oot26_images"); }
        }

        public override void Update(IInvalidator invalidator, LiveSplitState current, float width, float height,
            LayoutMode mode)
        {
        }

        private void Look()
        {
            if (disposed || state.Run == null) return;
            try
            {
                bool inLayout = InLayout();
                if (inLayout) LookForSecond();
                Dress(inLayout && !second);
                if (!inLayout || second) return;

                RunInfo loaded = ReadRun(state.Run);
                bool same = loaded.Same(run);
                if (!same) run = loaded;
                if (checker == null) checker = new Checker(DataFolder, log, state, run, options.Copy(), Send);
                else if (!same) checker.Run = run;
                share.Tick(state.Form, state.CurrentPhase, state.CurrentTime.RealTime, options.AskLog && options.Split, MakeReport, AskLog);
                ResetFinishedRun();
                LookForUpdate();
                if (!markSeen)
                {
                    markSeen = true;
                    if (options.Updates == UpdateCheck.Test && Updater.Marked(DataFolder)) ToFullVersions();
                }
                Updater.Tick(state.Form, state.CurrentPhase == TimerPhase.NotRunning, options.Updates, DataFolder, log, ToFullVersions);
            }
            catch (Exception e)
            {
                // Never log the raw error message: it can contain local file paths
                if (log != null && lastError != e.GetType().Name) log.Write("Error in the LiveSplit window: " + e.GetType().Name);
                lastError = e.GetType().Name;
            }
        }

        // The look must never stop the splits: after an error LiveSplit keeps its own
        private void Dress(bool allowed)
        {
            if (undressed) return;
            try { skin.Follow(allowed && options.Wooden, allowed && options.WoodenTimer, page); }
            catch (Exception e)
            {
                undressed = true;
                if (log != null) log.Write("Look of LiveSplit switched off after an error: " + e.GetType().Name);
                try { skin.Dispose(); }
                catch (Exception) { }
            }
        }

        private void LookForUpdate()
        {
            if (state.CurrentPhase != TimerPhase.NotRunning || DateTime.UtcNow < nextUpdate) return;
            if (!cleaned && !SelfUpdate.Installed)
            {
                cleaned = SelfUpdate.Clean(OwnFile);
                if (cleaned) Updater.Updated(SelfUpdate.Previous, log);
            }
            nextUpdate = DateTime.UtcNow.AddSeconds(5);
            splitsSaved = Backup.Splits(DataFolder, Version, splitsSaved, log);
            SelfUpdate.Look(OwnFile, DataFolder, log);
        }

        // After going back to a full version. LiveSplit asks to save the layout when it is closed
        private void ToFullVersions()
        {
            if (options.Updates == UpdateCheck.Full) return;
            options.Updates = UpdateCheck.Full;
            if (state.Layout != null) state.Layout.HasChanged = true;
            if (page != null && !page.IsDisposed) page.Fill(options);
        }

        // From the window after a finished run
        private void AskLog(bool wanted)
        {
            options.AskLog = wanted;
            if (state.Layout != null) state.Layout.HasChanged = true;
            if (page != null && !page.IsDisposed) page.Fill(options);
        }

        private string MakeReport()
        {
            return Report.Make(LogFolder(), DataFolder, ReadStatus().RuleFile, null, DateTime.Now);
        }

        private static RunInfo ReadRun(IRun run)
        {
            var info = new RunInfo { Category = run.CategoryName ?? "", Route = "", Names = new string[run.Count] };
            for (int i = 0; i < run.Count; i++) info.Names[i] = run[i].Name ?? "";
            try
            {
                // Optional variable "Route" of the splits. LiveSplit deletes variables that speedrun.com does not know
                foreach (var variable in run.Metadata.VariableValueNames)
                    if (variable.Key != null && variable.Key.Trim().Equals("Route", StringComparison.OrdinalIgnoreCase))
                        info.Route = (variable.Value ?? "").Trim();
            }
            catch (Exception) { }
            return info;
        }

        // LiveSplit can leave a component behind when a layout is loaded or its changes are taken back. Such a component must
        // not go on: it would start and split a second time
        private bool InLayout()
        {
            if (state.Layout == null) return true;
            foreach (IComponent other in state.Layout.Components)
                if (ReferenceEquals(other, this)) return true;
            if (checker != null)
            {
                StopChecker();
                Updater.Hide();
                share.Hide();
                log.Write("The component was taken out of the layout: stopped");
                nextLook = DateTime.MinValue;
            }
            return false;
        }

        // Two autosplitters would split everything twice and take the capture card from each other
        private void LookForSecond()
        {
            if (DateTime.UtcNow < nextLook) return;
            nextLook = DateTime.UtcNow.AddSeconds(2);
            string found = null;
            bool twin = false;
            if (state.Layout != null)
                foreach (IComponent other in state.Layout.Components)
                {
                    if (ReferenceEquals(other, this)) break;   // only the first one of two components works
                    if (!(other is Component)) continue;
                    found = "another \"" + Name + "\"";
                    twin = true;
                }
            if (found == null && state.Layout != null)
                foreach (IComponent other in state.Layout.Components)
                {
                    if (other.GetType().Name != "ASLComponent") continue;
                    XmlNode settings = other.GetSettings(new XmlDocument());
                    XmlElement path = settings == null ? null : settings["ScriptPath"];
                    if (path != null && Path.GetFileName(path.InnerText).StartsWith("oot26", StringComparison.OrdinalIgnoreCase))
                        found = "the script " + Path.GetFileName(path.InnerText);
                }
            if (log == null)
            {
                string folder = DataFolder;
                // The log of the other one stays. A mistyped folder is not created
                log = new FileLog(Directory.Exists(folder) ? folder : NormalFolder, twin);
                log.Write("Version " + Version + ": component starting");
            }
            if (found != null && !second)
            {
                log.Write("Warning: " + found + " is in the layout too. This component does nothing until one of the two is removed");
                StopChecker();
            }
            if (found == null && second) log.Write("The other autosplitter is gone: this component works again");
            second = found != null;
        }

        // --- Timer ---

        // From the check thread. A message is handled at once, unlike the updates of LiveSplit, which wait while the window
        // is busy drawing
        private void Send(TimerActions actions, int split, DateTime moment)
        {
            try { window.BeginInvoke((Action)(() => Act(actions, split, moment))); }
            catch (InvalidOperationException) { }   // the window is already closed
        }

        // The last entry counts: the split of an entrance gets the time of the new one
        private void MoveEntrance(int split, DateTime moment)
        {
            TimeSpan? before = split >= 0 ? state.Run[split].SplitTime.RealTime : null, after = TimerMoment.MoveLastSplit(state, Clock.Now - moment);
            if (after != null) log.Write(string.Format(@"Split {0}: entered again, the last entry counts: {1:h\:mm\:ss\.ff} instead of {2:h\:mm\:ss\.ff}",
                split + 1, after.Value, before.Value));
        }

        private void Act(TimerActions actions, int split, DateTime moment)
        {
            if (disposed || second || checker == null) return;
            try
            {
                if ((actions & TimerActions.Restart) != 0)
                {
                    // Without reset the wish to restart is dropped
                    if (!options.Reset) return;
                    if (state.CurrentPhase != TimerPhase.NotRunning) model.Reset();
                    actions = TimerActions.Start;
                }
                if ((actions & TimerActions.Start) != 0)
                {
                    if (options.Start && state.CurrentPhase == TimerPhase.NotRunning)
                        NoteMoment("Start", TimerMoment.Start(state, model, Clock.Now - moment));
                }
                // Only the split it was meant for: after a manual split in between nothing is split again
                else if (options.Split && state.CurrentPhase == TimerPhase.Running && state.CurrentSplitIndex == split)
                {
                    if ((actions & TimerActions.Finish) != 0)
                    {
                        // The splits that are still open have no time, the last one gets the moment of the hit
                        for (int open = state.Run.Count - 1 - state.CurrentSplitIndex; open > 0; open--) model.SkipSplit();
                        NoteMoment("Split " + state.Run.Count, TimerMoment.Split(state, model, Clock.Now - moment));
                    }
                    else if ((actions & TimerActions.EnteredAgain) == 0) NoteMoment("Split " + (split + 1), TimerMoment.Split(state, model, Clock.Now - moment));
                    else MoveEntrance(split - 1, moment);
                }
            }
            catch (Exception e) { log.Write("The timer could not be changed: " + e.GetType().Name); }
        }

        private void NoteMoment(string what, TimeSpan back)
        {
            if (back.TotalMilliseconds >= 10)
                log.Write(string.Format("{0}: time put back by {1:0.000} s, to the moment it happened on the screen", what, back.TotalSeconds));
        }

        private void ResetFinishedRun()
        {
            if (state.CurrentPhase != TimerPhase.Ended) endedSince = DateTime.MinValue;
            else if (endedSince == DateTime.MinValue) endedSince = DateTime.UtcNow;
            else if (options.AutoReset && options.Reset && DateTime.UtcNow - endedSince >= TimeSpan.FromSeconds(10)) model.Reset();
        }

        // --- Settings ---

        public override Control GetSettingsControl(LayoutMode mode)
        {
            if (page == null || page.IsDisposed) page = new SettingsPage(() =>
                {
                    Options read = page.Read();
                    if (read.Updates == UpdateCheck.Test && options.Updates != UpdateCheck.Test) Updater.Forget(DataFolder);
                    Use(read);
                }, ReadStatus,
                () => checker == null ? null : checker.TakePicture(), () => DataFolder,
                LogFolder, () => checker == null ? null : checker.TakeFullPicture());
            page.Tools = new SplitTools
            {
                LastPictures = () => checker == null ? new System.Drawing.Bitmap[0] : checker.TakeLastPictures(),
                Test = split => checker == null ? null : checker.Test(split),
                Changed = () => { if (checker != null) checker.ReadAgain(); }
            };
            page.Fill(options);
            return page;
        }

        // For the buttons "Open the log" and "Share my log": with everything that was written until now
        private string LogFolder()
        {
            if (log == null) return "";
            log.Flush(500);
            return log.Folder;
        }

        private static readonly Status starting = new Status(), off = new Status { Kind = StatusKind.Off, Title = "Not active",
            Points = new[] { "Another OoT26 autosplitter is in the layout. Remove one of the two" } };

        private Status ReadStatus()
        {
            return second ? off : checker == null ? starting : checker.Status;
        }

        public override XmlNode GetSettings(XmlDocument document)
        {
            XmlElement settings = document.CreateElement("Settings");
            XmlElement version = document.CreateElement("Version");
            version.InnerText = Version;
            settings.AppendChild(version);
            options.Save(settings);
            return settings;
        }

        public override void SetSettings(XmlNode settings)
        {
            Use(Options.Load(settings));
            // A saved "Full versions" needs no note any more
            if (settings != null && settings["Updates"] != null && options.Updates == UpdateCheck.Full) Updater.Forget(DataFolder);
            markSeen = false;
            if (page != null && !page.IsDisposed) page.Fill(options);
        }

        private void Use(Options changed)
        {
            bool otherFolder = changed.DataFolder != options.DataFolder;
            bool other = changed.ToString() != options.ToString();
            options = changed;
            if (otherFolder)
            {
                StopChecker();   // everything is read again with the next look
                if (log != null)
                {
                    // This file stays where it is. Without the line it looks like the log of a component that does not work
                    if (Directory.Exists(DataFolder)) log.Write("Another data folder was chosen. The log goes on in the folder oot26_logs next to it (settings: Open the log)");
                    log.Flush(500);
                }
                log = null;
                splitsSaved = "";
                second = false;
                nextLook = DateTime.MinValue;
            }
            else if (other && checker != null) checker.Options = options.Copy();
        }

        private void StopChecker()
        {
            if (checker != null) checker.Stop();
            checker = null;
            endedSince = DateTime.MinValue;
        }

        public override void Dispose()
        {
            disposed = true;
            share.Hide();
            beat.Dispose();
            StopChecker();   // first: it gives the capture card back
            if (log != null && !second && splitsSaved != "") Backup.Splits(DataFolder, Version, splitsSaved, log);   // saved while closing
            try { skin.Dispose(); }
            catch (Exception) { }
            clock.Dispose();
            window.Dispose();
            if (page != null) page.Dispose();
            if (log != null) log.Flush(2000);   // the last lines, before the process ends
        }
    }
}
