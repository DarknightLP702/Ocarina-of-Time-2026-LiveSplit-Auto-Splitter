// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.IO;

namespace OoT26
{
    // Copies pictures, rules and region.txt to oot26_backup\v<version> next to the data folder, so extracting a newer
    // release over it does not lose own files. The own folder is copied into oot26_own there. An earlier copy that differs is kept as *.old
    public static class Backup
    {
        public static void Make(string dataFolder, string version, ILog log)
        {
            try
            {
                string target = Path.Combine(Path.Combine(Path.GetDirectoryName(dataFolder), "oot26_backup"), "v" + version);
                int failed = 0;
                int copied = CopyAll(dataFolder, target, ref failed);
                copied += CopyOwn(dataFolder, Path.Combine(target, OwnFolder.Name), ref failed, log);
                log.Write("Backup in oot26_backup/v" + version + ": " + copied + " file(s) updated"
                    + (failed > 0 ? ", " + failed + " could not be copied" : ""));
            }
            catch (Exception e) { log.Write("Backup failed: " + e.GetType().Name); }   // the detection works without it
        }

        // A problem with the own folder leaves the rest of the backup as it is
        private static int CopyOwn(string dataFolder, string target, ref int failed, ILog log)
        {
            int copied = 0;
            try
            {
                string own = OwnFolder.Of(dataFolder);
                if (own == "" || !Directory.Exists(own)) return 0;
                copied = CopyAll(own, target, ref failed);
            }
            catch (Exception e) { log.Write("Backup of " + OwnFolder.Name + " failed: " + e.GetType().Name); }
            return copied;
        }

        // One file that cannot be read (held by another program) must not stop the others
        private static int CopyAll(string folder, string target, ref int failed)
        {
            int copied = 0;
            foreach (string file in FindFiles(folder))
            {
                try { if (Copy(Path.Combine(folder, file), Path.Combine(target, file))) copied++; }
                catch (Exception) { failed++; }
            }
            return copied;
        }

        // The split files next to the data folder: LiveSplit saves times into them, and the next ZIP replaces them. Called often
        // (window thread, no running timer) and at the end, because times are saved after the start. "seen": the state after the
        // last call. The copies are in the folder of this version, so a newer version never replaces them
        public static string Splits(string dataFolder, string version, string seen, ILog log)
        {
            try
            {
                string parent = Path.GetDirectoryName(dataFolder);
                string folder = string.IsNullOrEmpty(parent) ? "" : Path.Combine(parent, "splits");
                if (folder == "" || !Directory.Exists(folder)) return seen;
                string[] files = Directory.GetFiles(folder, "*.lss", SearchOption.AllDirectories);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                var state = new System.Text.StringBuilder("splits");
                foreach (string file in files) state.Append('|').Append(file).Append(File.GetLastWriteTimeUtc(file).Ticks);
                if (state.ToString() == seen) return seen;
                string target = Path.Combine(Path.Combine(Path.Combine(parent, "oot26_backup"), "v" + version), "splits");
                int copied = 0;
                foreach (string file in files)
                    if (Copy(file, Path.Combine(target, file.Substring(folder.Length + 1)))) copied++;
                if (copied > 0) log.Write("Backup of the split files in oot26_backup/v" + version + "/splits: " + copied + " file(s) updated");
                return state.ToString();
            }
            catch (Exception e)
            {
                string failed = "failed " + e.GetType().Name;   // tried again, said once
                if (seen != failed) log.Write("Backup of the split files failed: " + e.GetType().Name);
                return failed;
            }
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
