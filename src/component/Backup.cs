// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.IO;

namespace OoT26
{
    // Copies pictures, rules and region.txt to oot26_backup\v<version> next to the data folder, so extracting a newer
    // release over it does not lose own files. An earlier copy that differs is kept as *.old
    public static class Backup
    {
        public static void Make(string dataFolder, string version, ILog log)
        {
            try
            {
                string target = Path.Combine(Path.Combine(Path.GetDirectoryName(dataFolder), "oot26_backup"), "v" + version);
                int copied = 0;
                foreach (string file in FindFiles(dataFolder))
                    if (Copy(Path.Combine(dataFolder, file), Path.Combine(target, file))) copied++;
                log.Write("Backup in oot26_backup/v" + version + ": " + copied + " file(s) updated");
            }
            catch (Exception e) { log.Write("Backup failed: " + e.GetType().Name); }   // the detection works without it
        }

        // Relative to the data folder
        private static List<string> FindFiles(string dataFolder)
        {
            var files = new List<string>();
            Add(files, dataFolder, "", "*.png");
            foreach (string name in new string[] { "splits.txt", "region.txt" })
                if (File.Exists(Path.Combine(dataFolder, name))) files.Add(name);
            foreach (string path in Directory.GetDirectories(dataFolder))
            {
                string folder = Path.GetFileName(path);
                if (PictureStore.IsLanguageFolder(folder)) Add(files, dataFolder, folder, "*.png");
                else if (folder.Equals("categories", StringComparison.OrdinalIgnoreCase)) Add(files, dataFolder, folder, "*.txt");
            }
            return files;
        }

        private static void Add(List<string> files, string dataFolder, string folder, string pattern)
        {
            foreach (string path in Directory.GetFiles(Path.Combine(dataFolder, folder), pattern))
            {
                string name = Path.GetFileName(path);
                if (name.StartsWith("_")) continue;   // previews of old versions
                files.Add(Path.Combine(folder, name));
            }
        }

        // false = the copy is already up to date
        private static bool Copy(string file, string target)
        {
            byte[] content = File.ReadAllBytes(file);
            if (File.Exists(target))
            {
                if (Same(content, File.ReadAllBytes(target))) return false;
                File.Copy(target, target + ".old", true);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            File.WriteAllBytes(target, content);
            return true;
        }

        private static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }
}
