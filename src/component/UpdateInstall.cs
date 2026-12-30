// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace OoT26
{
    // Puts the files of a release where the last ZIP was extracted: into the folder above the data folder. All or nothing:
    // every file is first written next to its place, then the old ones are renamed. The renamed ones are kept in oot26_backup
    internal static class UpdateInstall
    {
        private const string New = ".oot26new", Old = ".oot26old";

        private sealed class Change
        {
            public string Target;
            public UpdatePackage.Item Item;
            public bool Moved, Placed;   // the old file is renamed, the new one is in its place
        }

        // own: the DLL in the Components folder
        public static void Run(UpdatePackage package, string dataFolder, string own, ILog log)
        {
            if (string.IsNullOrEmpty(dataFolder) || string.IsNullOrEmpty(own)) throw Refused("The folder of the autosplitter is unknown.");
            string data = Path.GetFullPath(dataFolder).TrimEnd('\\', '/'), parent = Path.GetDirectoryName(data);
            if (string.IsNullOrEmpty(parent)) throw Refused("The folder of the autosplitter is unknown.");
            if (!SelfUpdate.OnThisPc(data) || !SelfUpdate.OnThisPc(own))
                throw Refused("Updates are only installed on a drive of this PC, not on the network.");
            if (Directory.Exists(Path.Combine(parent, ".git")) || File.Exists(Path.Combine(parent, ".git")))
                throw Refused("This is a Git folder: update it with Git.");

            List<Change> changes = Plan(package, data, parent, own);
            if (Directory.Exists(data)) Backup.Make(data, Component.Version, log);   // own files, as at every start

            var folders = new List<string>();   // made here, the deepest last
            bool restored = true;
            try
            {
                foreach (Change change in changes)
                {
                    MakeFolder(Path.GetDirectoryName(change.Target), folders);
                    File.WriteAllBytes(change.Target + New, change.Item.Content);
                    File.SetLastWriteTimeUtc(change.Target + New, change.Item.Time);
                }
                foreach (Change change in changes)
                {
                    if (File.Exists(change.Target))
                    {
                        File.Delete(change.Target + Old);
                        File.Move(change.Target, change.Target + Old);   // fails if another program holds the file
                        change.Moved = true;
                    }
                    File.Move(change.Target + New, change.Target);
                    change.Placed = true;
                }
                // Last: after it nothing can fail any more
                if (!Same(own, package.Dll.Content)) SelfUpdate.Replace(own, package.Dll.Content, package.Dll.Time);
            }
            catch (Exception e)
            {
                for (int i = changes.Count - 1; i >= 0; i--)
                {
                    Change change = changes[i];
                    try
                    {
                        if (change.Placed) File.Delete(change.Target);
                        if (change.Moved) File.Move(change.Target + Old, change.Target);
                    }
                    catch (Exception) { restored = false; }
                    try { File.Delete(change.Target + New); }
                    catch (Exception) { }
                }
                for (int i = folders.Count - 1; i >= 0; i--)
                    try { Directory.Delete(folders[i]); }   // only if empty
                    catch (Exception) { }
                log.Write("Update: not installed (" + e.GetType().Name + ")" + (restored ? ", nothing was changed" : ", not every file could be put back"));
                throw new UpdateProblem(Words(e) + (restored ? " Nothing was changed."
                    : " Not every file could be put back: extract the ZIP of the release over your folder by hand."));
            }
            Keep(changes, parent, package.Version);
            log.Write("Update: version " + package.Version + " installed, " + changes.Count + " file(s). It is used when LiveSplit is started again");
        }

        private static UpdateProblem Refused(string why) { return new UpdateProblem(why + " Nothing was changed."); }

        // What changes: only files of the ZIP, never the ones of the user
        private static List<Change> Plan(UpdatePackage package, string data, string parent, string own)
        {
            // Where the data folder lies in Components, or the folder above it is not one of an extracted ZIP, only the
            // data folder and the DLL are written: nothing else is put between other files
            bool components = Equal(parent, Path.GetDirectoryName(own)) || Equal(Path.GetFileName(parent), "Components");
            bool whole = !components && Equal(Path.GetFileName(data), UpdatePackage.Images)
                && (File.Exists(Path.Combine(parent, SelfUpdate.FileName)) || File.Exists(Path.Combine(parent, "oot26_autosplitter.asl")));
            var changes = new List<Change>();
            foreach (UpdatePackage.Item item in package.Items)
            {
                string[] parts = item.Path.Split('\\');
                if (Array.Exists(parts, p => Equal(p, OwnFolder.Name) || Equal(p, "oot26_logs") || Equal(p, "oot26_backup"))) continue;
                string target;
                if (parts.Length > 1 && Equal(parts[0], UpdatePackage.Images)) target = Path.Combine(data, item.Path.Substring(parts[0].Length + 1));
                else if (whole || Equal(item.Path, SelfUpdate.FileName)) target = Path.Combine(parent, item.Path);
                else continue;
                if (Equal(target, own)) continue;   // the loaded DLL: at the end, by renaming
                if (File.Exists(target) && (Equal(target, Path.Combine(data, "region.txt"))
                    || target.EndsWith(".lss", StringComparison.OrdinalIgnoreCase))) continue;
                if (Same(target, item.Content)) continue;
                changes.Add(new Change { Target = target, Item = item });
            }
            return changes;
        }

        // The replaced files, so that nothing the user changed is lost. Problems here change nothing about the update
        private static void Keep(List<Change> changes, string parent, string version)
        {
            string root = parent.TrimEnd('\\'), name = Path.Combine(Path.Combine(root + "\\", "oot26_backup"), "replaced-by-" + version);
            string folder = name;
            for (int i = 2; Directory.Exists(folder); i++) folder = name + "-" + i;
            foreach (Change change in changes)
            {
                if (!change.Moved) continue;
                try
                {
                    string copy = Path.Combine(folder, change.Target.Substring(root.Length + 1));
                    Directory.CreateDirectory(Path.GetDirectoryName(copy));
                    File.Move(change.Target + Old, copy);
                }
                catch (Exception) { }   // it stays next to the new one, as *.oot26old
            }
        }

        private static void MakeFolder(string folder, List<string> made)
        {
            if (Directory.Exists(folder)) return;
            MakeFolder(Path.GetDirectoryName(folder), made);
            Directory.CreateDirectory(folder);
            made.Add(folder);
        }

        private static bool Equal(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

        // False too if it cannot be read: then replacing it is tried and says what is wrong
        private static bool Same(string file, byte[] content)
        {
            try
            {
                if (!File.Exists(file) || new FileInfo(file).Length != content.Length) return false;
                byte[] there = File.ReadAllBytes(file);
                for (int i = 0; i < content.Length; i++) if (there[i] != content[i]) return false;
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        private static string Words(Exception e)
        {
            int code = Marshal.GetHRForException(e) & 0xFFFF;
            if (code == 32 || code == 33) return "A file is in use by another program.";
            if (code == 39 || code == 112) return "The disk is full.";
            if (e is UnauthorizedAccessException) return "No permission to write a file (read-only, or a protected folder).";
            return "A file could not be written (" + e.GetType().Name + ").";
        }
    }
}
