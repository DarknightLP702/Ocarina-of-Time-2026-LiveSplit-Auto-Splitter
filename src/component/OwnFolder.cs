// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System.IO;

namespace OoT26
{
    // The folder oot26_own next to the data folder. It is never in the release ZIP, so an update does not replace it.
    // A picture or rule file in it counts instead of the one with the same name in the data folder
    public static class OwnFolder
    {
        public const string Name = "oot26_own";

        // "" = the data folder has no folder above it
        public static string Of(string dataFolder)
        {
            string parent = Path.GetDirectoryName(dataFolder.TrimEnd('\\', '/'));
            return string.IsNullOrEmpty(parent) ? "" : Path.Combine(parent, Name);
        }
    }
}
