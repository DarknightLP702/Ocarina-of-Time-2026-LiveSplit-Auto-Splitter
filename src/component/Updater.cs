// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace OoT26
{
    // The online update, the way back from a test version and the offer to restart. One per LiveSplit, not per component: a
    // layout that is loaded again neither asks GitHub again nor forgets "Later". Everything runs in the thread of the
    // LiveSplit window, except the question to GitHub and the download. Nothing is shown and nothing is installed while the
    // timer is not at zero
    public static class Updater
    {
        // Required: a full version newer than the running test version is out. Retry: that update did not work.
        // Done: the first start after an update
        internal enum View { None, Offer, Required, Back, Loading, Failed, Retry, Restart, Done }

        private static bool later, restartLater, installed, auto, restartWanted, waiting, refused, busy;
        private static bool askBack, wentBack;
        private static volatile bool asking;
        private static int tries;          // of the question to GitHub
        private static long nextTry;       // ticks
        private static bool ran;           // a run since the last tick at zero
        private static volatile bool fresh;   // a later question found another version
        private static DateTime lastAsk;
        private static readonly TimeSpan pause = TimeSpan.FromMinutes(30);   // at least, between two questions
        private static DateTime comeBack;  // of the window of a required update, after it was closed
        private static string wentTo = "";   // the older version that was installed
        private static string before = "";   // the version before the update, until its window was seen
        private static bool told;            // about the update, once per LiveSplit
        private static volatile UpdateCheck on = UpdateCheck.Full;
        private static volatile List<Release> found;
        private static UpdateJob job;
        private static string problem = "";
        private static UpdateWindow window;
        private static Form asker;   // the settings window, if a button there was pressed
        private static ILog log;

        // Only the tests put something else here: they show no window and open no browser
        internal static Action<UpdateWindow, Form> Present = (shown, owner) => { if (owner != null) shown.Show(owner); else shown.Show(); };
        internal static Action<string> Browse = address => Process.Start(address);
        internal static string Running = Component.Version;
        internal static Func<DateTime> Now = () => DateTime.UtcNow;

        // A file next to the data folder: this folder is kept up to date by hand (the developer's test folder). Then nothing asks,
        // offers or tells anything about versions. The file is in no release
        internal const string ByHandFile = "updates-by-hand.txt";
        private static string byHandFolder;
        private static long byHandNext;   // ticks
        internal static bool ByHand { get; private set; }

        // Looked at again every few seconds: the clock of the window ticks often
        internal static void LookByHand(string dataFolder)
        {
            long now = Now().Ticks;
            if (dataFolder == byHandFolder && now < byHandNext && now > byHandNext - 2 * TimeSpan.TicksPerMinute) return;
            byHandFolder = dataFolder;
            byHandNext = now + 5 * TimeSpan.TicksPerSecond;
            bool found = false;
            try
            {
                string parent = string.IsNullOrEmpty(dataFolder) ? null : Path.GetDirectoryName(dataFolder.TrimEnd('\\', '/'));
                found = !string.IsNullOrEmpty(parent) && File.Exists(Path.Combine(parent, ByHandFile));
            }
            catch (Exception) { }
            ByHand = found;
        }

        internal static bool RunningEarly
        {
            get
            {
                SemVer running = SemVer.Parse(Running);
                return running != null && running.Early;
            }
        }

        private static string OwnFile { get { return Assembly.GetExecutingAssembly().Location; } }

        // All the time while the component works. idle: the timer stands at zero. toFull: after going back, the setting
        // becomes "Full versions"
        public static void Tick(Form main, bool idle, UpdateCheck check, string dataFolder, ILog to, Action toFull)
        {
            on = check;
            log = to;
            // Without the window of LiveSplit there is nobody to tell (and the tests ask no server)
            if (busy || main == null || main.IsDisposed || !main.IsHandleCreated || to == null) return;
            LookByHand(dataFolder);
            if (ByHand)
            {
                auto = restartWanted = askBack = false;
                before = "";
                Hide();
                return;
            }
            if (!idle)
            {
                auto = restartWanted = askBack = false;   // after a run nothing restarts by itself
                before = "";
                ran = true;
                Hide();
                return;
            }
            busy = true;   // closing LiveSplit and dialogs let the clock tick again
            try
            {
                // A test version looks for its full one also with "Off". No answer: again after 1 and 10 minutes, then not any more
                if ((check != UpdateCheck.Off || RunningEarly) && found == null && !asking && tries < 3
                    && Now().Ticks >= Interlocked.Read(ref nextTry)) Ask(to, false);
                // Quietly again after a reset: a new version may have come out while somebody plays for hours
                else if (ran && (check != UpdateCheck.Off || RunningEarly) && (found != null || tries >= 3) && !asking && job == null
                    && !installed && !SelfUpdate.Installed && Now() - lastAsk >= pause) Ask(to, true);
                ran = false;
                if (fresh)
                {
                    fresh = later = false;   // "Later" was said to another version
                }
                if (job != null && job.Done) Finish(dataFolder, toFull);
                // A modal window (the settings, for example) must be closed first
                waiting = restartWanted && !IsWindowEnabled(main.Handle);
                if (restartWanted && !waiting)
                {
                    restartWanted = false;
                    Hide();
                    restartLater = true;   // closed or not: not asked again
                    if (!Restart.Now(main))
                    {
                        refused = true;
                        log.Write("Update: LiveSplit was not closed. The new version is used at its next start");
                    }
                }
                if (!main.IsDisposed) Show(main);
            }
            finally { busy = false; }
        }

        // The first start after an update: says so, once. previous: the version before, null = there was no update
        internal static void Updated(SemVer previous, ILog to)
        {
            SemVer running = SemVer.Parse(Running);
            if (told || previous == null || running == null || previous.CompareTo(running) == 0) return;
            told = true;
            before = previous.ToString();
            to.Write("Update: done, version " + Running + " is running now (before: " + before + ")");
        }

        // The component is gone
        public static void Hide()
        {
            if (window == null) return;
            UpdateWindow old = window;
            window = null;
            old.Dispose();
        }

        // On a thread of its own: nothing ever waits for it
        private static void Ask(ILog to, bool again)
        {
            asking = true;
            lastAsk = Now();
            int number = again ? 3 : ++tries;
            new Thread(() =>
            {
                try
                {
                    Release known = Offer();
                    found = Release.Ask();
                    Release newest = Offer();
                    if (again && newest != null && (known == null || known.Version != newest.Version)) fresh = true;
                    to.Write(newest != null ? "Update check: version " + newest.Version + " is available" : "Update check: no newer version");
                }
                catch (Exception e)
                {
                    int minutes = number == 1 ? 1 : number == 2 ? 10 : 0;
                    Interlocked.Exchange(ref nextTry, Now().AddMinutes(minutes).Ticks);
                    to.Write("Update check not possible (" + e.GetType().Name + ")"
                        + (minutes == 0 ? "" : ", next try in " + minutes + (minutes == 1 ? " minute" : " minutes")));
                }
                finally { asking = false; }
            }) { IsBackground = true, Name = "OoT26 update check" }.Start();
        }

        // The running one, or one extracted by hand since the start
        private static SemVer Have()
        {
            SemVer have = SemVer.Parse(Running);
            if (have != null && SelfUpdate.Installed && have.CompareTo(SelfUpdate.InstalledVersion) < 0) have = SelfUpdate.InstalledVersion;
            return have;
        }

        // A test version has ended when a newer full version is out: that one must be installed
        internal static Release Required()
        {
            List<Release> list = found;
            SemVer have = Have();
            if (list == null || installed || !RunningEarly) return null;
            Release best = null;
            foreach (Release release in list)
                if (!release.Test && SemVer.Parse(release.Version).CompareTo(have) > 0
                    && (best == null || Release.IsNewer(release.Version, best.Version))) best = release;
            return best;
        }

        // The newest release that is newer than the running one, and than one that was extracted by hand since the start.
        // Test versions only if wanted, or if a test version is running
        internal static Release Offer()
        {
            List<Release> list = found;
            SemVer running = SemVer.Parse(Running), have = Have();
            if (ByHand || list == null || wentBack || running == null) return null;
            Release required = Required();
            if (required != null) return required;
            if (on == UpdateCheck.Off) return null;
            Release best = null;
            foreach (Release release in list)
                if ((!release.Test || on == UpdateCheck.Test || running.Early) && SemVer.Parse(release.Version).CompareTo(have) > 0
                    && (best == null || Release.IsNewer(release.Version, best.Version))) best = release;
            return best;
        }

        // The way back from a test version: the newest full version below it. None if a newer full version exists
        internal static Release Older()
        {
            List<Release> list = found;
            SemVer running = SemVer.Parse(Running);
            if (ByHand || list == null || installed || SelfUpdate.Installed || running == null || !running.Early) return null;
            Release best = null;
            foreach (Release release in list)
            {
                if (release.Test) continue;
                if (Release.IsNewer(release.Version, Running)) return null;
                if (best == null || Release.IsNewer(release.Version, best.Version)) best = release;
            }
            return best;
        }

        private static void Finish(string dataFolder, Action toFull)
        {
            UpdateJob done = job;
            job = null;
            if (done.Cancelled) return;
            try
            {
                if (done.Package == null) throw new UpdateProblem(done.Problem + " Nothing was changed.");
                UpdateInstall.Run(done.Package, dataFolder, OwnFile, log);
                installed = true;
                restartLater = false;
                restartWanted = auto;
                if (!done.Back) return;
                wentBack = true;
                wentTo = done.Version;
                on = UpdateCheck.Full;   // the same test version is not offered again
                Mark(dataFolder);
                if (toFull != null) toFull();   // before the restart: LiveSplit asks to save the layout
            }
            catch (UpdateProblem e) { Fail(e.Message); }
            catch (Exception e) { Fail("The update did not work (" + e.GetType().Name + ")."); }
        }

        // A note next to the data folder, in case the layout is not saved after going back
        private static string MarkFile(string dataFolder)
        {
            string parent = string.IsNullOrEmpty(dataFolder) ? null : Path.GetDirectoryName(dataFolder.TrimEnd('\\', '/'));
            return string.IsNullOrEmpty(parent) ? "" : Path.Combine(Path.Combine(parent, "oot26_logs"), "updates-full.txt");
        }

        private static void Mark(string dataFolder)
        {
            try
            {
                string file = MarkFile(dataFolder);
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, "You went back to a full version: the setting \"Look for updates\" is \"Full versions\"");
            }
            catch (Exception) { }   // then only the layout remembers it
        }

        internal static bool Marked(string dataFolder)
        {
            try { return File.Exists(MarkFile(dataFolder)); }
            catch (Exception) { return false; }
        }

        // The layout has it now, or the user wants test versions again
        internal static void Forget(string dataFolder)
        {
            try { File.Delete(MarkFile(dataFolder)); }
            catch (Exception) { }
        }

        private static void Fail(string words)
        {
            problem = words;
            later = true;   // not offered again at once. The settings page keeps the button
            log.Write("Update: " + words);
        }

        private static View Wanted()
        {
            if (job != null) return View.Loading;
            bool required = Required() != null;
            if (problem != "") return required ? View.Retry : View.Failed;
            if (required) return Now() < comeBack ? View.None : View.Required;   // no "Later"
            if (askBack && Older() != null) return View.Back;
            // Also after an extraction by hand, if the release is newer than what was extracted
            if (!installed && !later && Offer() != null) return View.Offer;
            if ((installed || SelfUpdate.Installed) && !restartLater) return View.Restart;
            return before != "" ? View.Done : View.None;
        }

        private static void Show(Form main)
        {
            View view = Wanted();
            if (window != null && (window.IsDisposed || window.View != view)) Hide();
            if (view == View.None) return;
            if (view != View.Done) before = "";   // something else to say: that is enough
            if (window == null)
            {
                window = new UpdateWindow(view, Words(view));
                window.Primary.Click += (sender, e) => Accept();
                window.Secondary.Click += (sender, e) => Dismiss();
                window.Link.LinkClicked += (sender, e) => OpenPage();
                window.FormClosed += (sender, e) =>
                {
                    if (!ReferenceEquals(sender, window)) return;   // closed by the program
                    window = null;
                    if (e.CloseReason == CloseReason.UserClosing) Dismiss();
                };
                Form owner = asker != null && !asker.IsDisposed && asker.Visible ? asker : main;
                window.PlaceAt(owner);
                Present(window, owner);
            }
            window.Words.Text = Words(view);
            if (view == View.Offer || view == View.Required) window.Link.Visible = Offer().Page != "";
            if (view == View.Loading && job.Size > 0)
                window.Bar.Value = (int)Math.Min(100, Interlocked.Read(ref job.Read) * 100 / job.Size);
        }

        private static string Words(View view)
        {
            if (view == View.Offer)
            {
                Release offer = Offer();
                return "OoT26 Autosplitter " + offer.Version + (offer.Test ? " (test version)" : "") + " is available (you have " + Running + ").";
            }
            if (view == View.Required) return "The test version " + Running + " has ended: version " + Required().Version + " is out. Please update now.";
            if (view == View.Retry) return problem;
            if (view == View.Back)
            {
                Release older = Older();
                return "Go back to the full version " + older.Version + "?"
                    + (SemVer.Parse(older.Version).Core < new Version(3, 3, 0) ? "\n\nIt has no one-click update, later updates are by hand." : "");
            }
            if (view == View.Loading) return job.Back ? "Downloading version " + job.Version + "..." : "Downloading the new version...";
            if (view == View.Failed) return problem;
            if (view == View.Done) return "The update worked. OoT26 Autosplitter " + Running + " is running now (before: " + before + ").";
            if (wentBack)
                return "Version " + wentTo + " is installed. " + (waiting ? "LiveSplit restarts when you close the settings." : "Restart LiveSplit to use it.");
            return waiting ? "The new version is installed. LiveSplit restarts when you close the settings."
                : "A new version of OoT26 Autosplitter is installed. Restart LiveSplit to use it.";
        }

        // The first button of the window
        internal static void Accept()
        {
            View view = Wanted();
            if (view == View.Offer || view == View.Required || view == View.Retry) Download(Offer(), false);
            else if (view == View.Back) Download(Older(), true);
            else if (view == View.Restart) restartWanted = true;
            else if (view == View.Failed) problem = "";
            // done with the next tick, not inside the click
        }

        // "Later", "Cancel", "Close" and the X of the window
        internal static void Dismiss()
        {
            View view = Wanted();
            if (view == View.Loading)
            {
                job.Cancel();
                job = null;
                auto = false;
                later = true;
                comeBack = Now().AddSeconds(30);   // only matters for a required update
                if (log != null) log.Write("Update: download cancelled");
            }
            else if (view == View.Offer) later = true;
            else if (view == View.Required) comeBack = Now().AddSeconds(30);
            else if (view == View.Retry)
            {
                problem = "";
                comeBack = Now().AddMinutes(5);
            }
            else if (view == View.Back) askBack = false;
            else if (view == View.Restart)
            {
                restartLater = true;
                restartWanted = false;
            }
            else if (view == View.Done) before = "";
            else problem = "";
            Hide();
        }

        private static void Download(Release release, bool back)
        {
            if (release == null || job != null) return;
            auto = true;
            later = askBack = false;
            problem = "";
            job = new UpdateJob();
            job.Start(release, back);
        }

        internal static void OpenPage()
        {
            Release offer = Offer();
            string page = Wanted() == View.Done ? Release.PageOf(Running) : offer == null ? "" : offer.Page;
            if (Release.Allowed(page, Release.PageStart) == "") return;
            try { Browse(page); }
            catch (Exception) { }   // no program for it
        }

        // --- For the settings page: it shows the same, also after "Later" ---

        // Unknown: not asked, or no answer. Test: a test version, and there is nothing newer
        internal enum Age { Unknown, Newest, Test, Old }

        internal static Age State
        {
            get
            {
                if (Notice != "") return Age.Old;
                if (ByHand || found == null || on == UpdateCheck.Off) return Age.Unknown;
                return RunningEarly ? Age.Test : Age.Newest;
            }
        }

        // Something is installed and there is nothing newer to get
        private static bool Pending { get { return installed || SelfUpdate.Installed && Offer() == null; } }

        public static string Notice
        {
            get
            {
                if (job != null) return "downloading...";
                if (Pending)
                    return waiting ? "close the settings to restart" : refused ? "new version at the next start"
                        : wentBack ? wentTo + " is installed" : "a new version is installed";
                Release offer = Offer();
                return offer != null ? offer.Version + " is available" : "";
            }
        }

        public static string ButtonText
        {
            get
            {
                if (job != null) return "";
                if (Pending) return waiting || restartWanted ? "" : "Restart";
                return Offer() != null ? "Update now" : "";
            }
        }

        // "Back to 3.2.0", "" = no way back
        public static string BackText
        {
            get
            {
                Release older = job == null ? Older() : null;
                return older == null ? "" : "Back to " + older.Version;
            }
        }

        public static void Press(Form from)
        {
            asker = from;
            if (ButtonText == "Restart")
            {
                restartLater = false;
                restartWanted = true;
            }
            else if (ButtonText == "Update now")
            {
                Hide();
                Download(Offer(), false);
            }
        }

        // It asks first, in the window of the update
        public static void PressBack(Form from)
        {
            if (BackText == "") return;
            asker = from;
            askBack = true;
            problem = "";
            Hide();
        }

        [DllImport("user32.dll")]
        private static extern bool IsWindowEnabled(IntPtr window);
    }
}
