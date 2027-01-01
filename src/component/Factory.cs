// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Reflection;
using LiveSplit.Model;
using LiveSplit.UI.Components;

[assembly: AssemblyTitle("OoT26 Autosplitter")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Marc. GPL-3.0-only")]
[assembly: AssemblyVersion("3.3.0.0")]
[assembly: AssemblyFileVersion("3.3.0.0")]
[assembly: AssemblyInformationalVersion(OoT26.Component.Version)]   // with "-rc.1": the update reads it
[assembly: ComponentFactory(typeof(OoT26.Factory))]

namespace OoT26
{
    // Tells LiveSplit about the component
    public sealed class Factory : IComponentFactory
    {
        public string ComponentName { get { return Component.Name; } }
        public string Description { get { return "Ocarina of Time 2026 autosplitter"; } }
        public ComponentCategory Category { get { return ComponentCategory.Control; } }

        public IComponent Create(LiveSplitState state)
        {
            return new Component(state);
        }

        // Not the updater of LiveSplit: the component looks for updates itself (Updater)
        public string UpdateName { get { return ComponentName; } }
        public string XMLURL { get { return ""; } }
        public string UpdateURL { get { return ""; } }
        public Version Version { get { return new Version(OoT26.Component.Version.Split('-')[0]); } }
    }
}
