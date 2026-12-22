// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Xml;

namespace OoT26
{
    // The settings of the component. The check thread always gets a copy, so nothing changes during a check
    public sealed class Options
    {
        public string DataFolder = "";   // "" = oot26_images next to the DLL
        public bool Start = true, Split = true, Reset = true;
        public bool AutoReset, EnglishOnly, WideStart, Debug, Preview;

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
            Add(settings, "EnglishOnly", EnglishOnly);
            Add(settings, "WideStart", WideStart);
            Add(settings, "Debug", Debug);
            Add(settings, "Preview", Preview);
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
            options.EnglishOnly = Read(settings, "EnglishOnly", options.EnglishOnly);
            options.WideStart = Read(settings, "WideStart", options.WideStart);
            options.Debug = Read(settings, "Debug", options.Debug);
            options.Preview = Read(settings, "Preview", options.Preview);
            return options;
        }

        // For the log, so a log sent by someone else shows how it was set up
        public override string ToString()
        {
            return "Settings: start " + OnOff(Start) + ", split " + OnOff(Split) + ", reset " + OnOff(Reset)
                + ", reset after finished run " + OnOff(AutoReset) + ", English only " + OnOff(EnglishOnly)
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

        private static bool Read(XmlNode settings, string name, bool normal)
        {
            XmlElement element = settings[name];
            bool value;
            return element != null && bool.TryParse(element.InnerText, out value) ? value : normal;
        }
    }
}
