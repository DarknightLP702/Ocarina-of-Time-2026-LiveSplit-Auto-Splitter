// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Xml;
using LiveSplit.Model;
using LiveSplit.UI;
using LiveSplit.UI.Components;

namespace OoT26
{
    // In development: reads rules and pictures and logs which rule file fits the run.
    // It captures nothing yet and never acts on the timer.
    public sealed class Component : LogicComponent
    {
        public const string Name = "OoT26 Autosplitter";
        public const string Version = "3.0.0";

        private string dataSetting = "";   // from the component settings, "" = oot26_images next to the DLL
        private FileLog log;               // made on the first update, after the settings are known
        private List<RuleSet> sets;        // read once, together with the pictures
        private PictureStore pictures;
        private string runSignature;
        private bool disposed;

        public override string ComponentName { get { return Name; } }

        public string DataFolder
        {
            get
            {
                string own = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                return Path.GetFullPath(Path.Combine(own, dataSetting == "" ? "oot26_images" : dataSetting));
            }
        }

        public override void Update(IInvalidator invalidator, LiveSplitState state, float width, float height,
            LayoutMode mode)
        {
            if (disposed || state == null || state.Run == null) return;
            try
            {
                var names = new List<string>();
                for (int i = 0; i < state.Run.Count; i++) names.Add(state.Run[i].Name ?? "");
                string category = state.Run.CategoryName ?? "";
                string route = ReadRoute(state.Run);
                string signature = category + "||" + route + "||" + string.Join("|", names.ToArray());
                if (signature == runSignature) return;
                runSignature = signature;   // also after an error: try again only when the run changes
                Choose(category, names, route);
            }
            catch (Exception e)
            {
                // Never log the raw error message: it can contain local file paths
                if (log != null) log.Write("Rules could not be read: " + e.GetType().Name);
            }
        }

        // Optional variable "Route" of the splits. LiveSplit deletes variables that speedrun.com does not know
        private static string ReadRoute(IRun run)
        {
            string route = "";
            try
            {
                foreach (var variable in run.Metadata.VariableValueNames)
                    if (variable.Key != null && variable.Key.Trim().Equals("Route", StringComparison.OrdinalIgnoreCase))
                        route = (variable.Value ?? "").Trim();
            }
            catch (Exception) { }
            return route;
        }

        private void Choose(string category, List<string> names, string route)
        {
            if (log == null) Load();
            Choice choice = RuleChooser.Choose(sets, category, names, route, log);
            for (int i = 0; i < names.Count; i++)
            {
                string label = "no rule, split manually";
                if (choice.Rules[i] != null) label = "rule \"" + choice.Rules[i].Keys[0] + "\"";
                log.Write(string.Format("Split {0} \"{1}\": {2}", i + 1, names[i], label));
            }
        }

        private void Load()
        {
            string folder = DataFolder;
            log = new FileLog(folder);
            log.Write("Version " + Version + ": component starting (no automatic splits yet)");
            if (!Directory.Exists(folder)) log.Write("Data folder not found");

            sets = new List<RuleSet>();   // stays empty if the folder cannot be read
            sets = RuleSet.LoadFolder(folder, log);
            var loaded = new List<string>();
            var names = new List<string>();
            foreach (RuleSet set in sets)
            {
                loaded.Add(set.Name + " (" + set.Rules.Count + " rules)");
                foreach (string name in set.Thresholds.Keys)
                    if (!names.Contains(name)) names.Add(name);
            }
            pictures = new PictureStore(folder, names, false, log);
            log.Write("Loaded " + string.Join(", ", loaded.ToArray()) + " and " + pictures.Count + " images");
        }

        public override Control GetSettingsControl(LayoutMode mode)
        {
            return null;   // no own user interface yet
        }

        public override XmlNode GetSettings(XmlDocument document)
        {
            XmlElement settings = document.CreateElement("Settings");
            XmlElement version = document.CreateElement("Version");
            version.InnerText = Version;
            settings.AppendChild(version);
            XmlElement folder = document.CreateElement("DataFolder");
            folder.InnerText = dataSetting;
            settings.AppendChild(folder);
            return settings;
        }

        public override void SetSettings(XmlNode settings)
        {
            XmlElement node = settings == null ? null : settings["DataFolder"];
            string folder = node == null ? "" : node.InnerText.Trim();
            if (folder == dataSetting) return;
            dataSetting = folder;
            log = null;   // everything is read again with the next update
            runSignature = null;
        }

        public override void Dispose()
        {
            // No timers, threads or event handlers, and no file stays open
            disposed = true;
            log = null;
            sets = null;
            pictures = null;
        }

        // oot26_logs\component-log.txt next to the data folder, restarted by every component
        private sealed class FileLog : ILog
        {
            private readonly string file;

            public FileLog(string dataFolder)
            {
                string folder = Path.Combine(Path.GetDirectoryName(dataFolder) ?? dataFolder, "oot26_logs");
                try { Directory.CreateDirectory(folder); }
                catch (Exception) { folder = dataFolder; }   // no write access there
                file = Path.Combine(folder, "component-log.txt");
                try { File.Delete(file); }
                catch (Exception) { }
            }

            public void Write(string text)
            {
                try { File.AppendAllText(file, DateTime.Now.ToString("HH:mm:ss") + "  " + text + Environment.NewLine); }
                catch (Exception) { }   // a log file held by another program must not stop LiveSplit
            }
        }
    }
}
