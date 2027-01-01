// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Xml;

namespace OoT26
{
    // Which releases the component tells about. A running test version is told about newer ones too, and with Off still about its full version
    public enum UpdateCheck { Off, Full, Test }

    // The settings of the component. The check thread always gets a copy, so nothing changes during a check
    public sealed class Options
    {
        public string DataFolder = "";   // "" = oot26_images next to the DLL
        public bool Start = true, Split = true, Reset = true;
        public bool AutoReset, WideStart, Debug, Preview;
        public UpdateCheck Updates = UpdateCheck.Full;   // ask GitHub for a newer version when LiveSplit starts
        public bool AskLog = true;   // after a finished run, whether the log may be shared
        public bool Wooden = true, WoodenTimer;   // the look of LiveSplit, nothing for the log. Timer: off, streams may make its background transparent

        public Options Copy()
        {
            return (Options)MemberwiseClone();
        }

        public void Save(XmlElement settings)
        {
            Add(settings, "DataFolder", DataFolder);
            Add(settings, "Start", Start);
            Add(settings, "Split", Split);
            Add(settings, "Reset", Reset);
            Add(settings, "AutoReset", AutoReset);
            Add(settings, "WideStart", WideStart);
            Add(settings, "Debug", Debug);
            Add(settings, "Preview", Preview);
            Add(settings, "Updates", Updates);
            Add(settings, "AskLog", AskLog);
            Add(settings, "Wooden", Wooden);
            Add(settings, "WoodenTimer", WoodenTimer);
        }

        // Missing or damaged entries keep their default
        public static Options Load(XmlNode settings)
        {
            var options = new Options();
            if (settings == null) return options;
            XmlElement folder = settings["DataFolder"];
            if (folder != null) options.DataFolder = folder.InnerText.Trim();
            options.Start = Read(settings, "Start", options.Start);
            options.Split = Read(settings, "Split", options.Split);
            options.Reset = Read(settings, "Reset", options.Reset);
            options.AutoReset = Read(settings, "AutoReset", options.AutoReset);
            options.WideStart = Read(settings, "WideStart", options.WideStart);
            options.Debug = Read(settings, "Debug", options.Debug);
            options.Preview = Read(settings, "Preview", options.Preview);
            options.Updates = ReadUpdates(settings);
            options.AskLog = Read(settings, "AskLog", options.AskLog);
            options.Wooden = Read(settings, "Wooden", options.Wooden);
            options.WoodenTimer = Read(settings, "WoodenTimer", options.WoodenTimer);
            return options;
        }

        // For the log, so a log sent by someone else shows how it was set up
        public override string ToString()
        {
            return "Settings: start " + OnOff(Start) + ", split " + OnOff(Split) + ", reset " + OnOff(Reset)
                + ", reset after finished run " + OnOff(AutoReset)
                + ", wider start search " + OnOff(WideStart) + ", debug " + OnOff(Debug) + ", preview " + OnOff(Preview);
        }

        private static string OnOff(bool value)
        {
            return value ? "on" : "off";
        }

        private static void Add(XmlElement settings, string name, object value)
        {
            XmlElement element = settings.OwnerDocument.CreateElement(name);
            element.InnerText = value.ToString();
            settings.AppendChild(element);
        }

        // Until there were test versions it was "True" or "False"
        private static UpdateCheck ReadUpdates(XmlNode settings)
        {
            XmlElement element = settings["Updates"];
            string value = element == null ? "" : element.InnerText.Trim().ToLowerInvariant();
            return value == "off" || value == "false" ? UpdateCheck.Off : value == "test" ? UpdateCheck.Test : UpdateCheck.Full;
        }

        private static bool Read(XmlNode settings, string name, bool normal)
        {
            XmlElement element = settings[name];
            bool value;
            return element != null && bool.TryParse(element.InnerText, out value) ? value : normal;
        }
    }
}
