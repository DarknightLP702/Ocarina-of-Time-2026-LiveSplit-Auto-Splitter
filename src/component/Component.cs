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
        public const string Version = "3.0.0";

        private readonly LiveSplitState state;
        private readonly TimerModel model;
        private readonly Control window = new Control();   // brings the timer actions of the check thread into this thread
        private readonly Timer clock = new Timer { Interval = 15 };
        private Options options = new Options();
        private SettingsPage page;       // made when it is opened for the first time
        private FileLog log;             // made on the first look, after the settings are known
        private Checker checker;
        private RunInfo run;
        private DateTime endedSince = DateTime.MinValue, nextLook = DateTime.MinValue;
        private string lastError = "";
        private bool second, disposed;   // second: another OoT26 autosplitter is in the layout

        // LiveSplit makes components in the thread of its window
        public Component(LiveSplitState state)
        {
            this.state = state;
            model = new TimerModel { CurrentState = state };
            IntPtr made = window.Handle;   // BeginInvoke needs it
            clock.Tick += (sender, e) => Look();
            clock.Start();
        }

        public override string ComponentName { get { return Name; } }

        public string DataFolder
        {
            get
            {
                if (options.DataFolder == "") return NormalFolder;
                try { return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(NormalFolder), options.DataFolder)); }
                catch (Exception) { return ""; }   // no valid path: treated like a missing folder
            }
        }

        private static string NormalFolder
        {
            get { return Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "oot26_images"); }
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
                LookForSecond();
                if (second) return;

                RunInfo loaded = ReadRun(state.Run);
                bool same = loaded.Same(run);
                if (!same) run = loaded;
                if (checker == null) checker = new Checker(DataFolder, log, state, run, options.Copy(), Send);
                else if (!same) checker.Run = run;
                checker.Performance.WindowUpdated();
                ResetFinishedRun();
            }
            catch (Exception e)
            {
                // Never log the raw error message: it can contain local file paths
                if (log != null && lastError != e.GetType().Name) log.Write("Error in the LiveSplit window: " + e.GetType().Name);
                lastError = e.GetType().Name;
            }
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
        private void Send(TimerActions actions, int split)
        {
            try { window.BeginInvoke((Action)(() => Act(actions, split))); }
            catch (InvalidOperationException) { }   // the window is already closed
        }

        private void Act(TimerActions actions, int split)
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
                    if (options.Start && state.CurrentPhase == TimerPhase.NotRunning) model.Start();
                }
                // Only the split it was meant for: after a manual split in between nothing is split again
                else if (options.Split && state.CurrentPhase == TimerPhase.Running && state.CurrentSplitIndex == split) model.Split();
            }
            catch (Exception e) { log.Write("The timer could not be changed: " + e.GetType().Name); }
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
            if (page == null || page.IsDisposed) page = new SettingsPage(() => Use(page.Read()));
            page.Fill(options);
            return page;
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
                log = null;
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
            StopChecker();
            clock.Dispose();
            window.Dispose();
            if (page != null) page.Dispose();
        }
    }
}
