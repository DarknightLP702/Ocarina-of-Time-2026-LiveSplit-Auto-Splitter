// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.IO;
using System.Reflection;

namespace OoT26
{
    // Nobody has to copy the DLL again after an update: when a newer one lies next to the data folder (as in the ZIP), it is
    // put into the Components folder of LiveSplit and used from the next start of LiveSplit on. Windows does not let a
    // loaded DLL be overwritten, but it can be renamed
    public static class SelfUpdate
    {
        public const string FileName = "LiveSplit.OoT26.dll";
        private static string seen = "";   // the file looked at last, so that nothing is read twice
        private static bool refused;       // said once

        // A newer DLL was installed since LiveSplit was started
        public static bool Installed { get; private set; }

        // The rest of the last update, at the start
        public static void Clean(string own)
        {
            for (int i = 1; i <= 9; i++) Remove(OldName(own, i));
        }

        private static string OldName(string own, int number) { return own + ".old" + (number == 1 ? "" : number.ToString()); }

        // False: still in use, by this LiveSplit after two updates in a row or by another one
        private static bool Remove(string file)
        {
            try { File.Delete(file); }
            catch (Exception) { return false; }
            return true;
        }

        // Every few seconds while no run is going on. "own": the DLL in the Components folder. True = installed now
        public static bool Look(string own, string dataFolder, ILog log)
        {
            string step = "read";
            try
            {
                string parent = Path.GetDirectoryName(dataFolder.TrimEnd('\\', '/'));
                if (string.IsNullOrEmpty(parent) || own == "") return false;
                string other = Path.Combine(parent, FileName);
                if (!OnThisPc(other))
                {
                    if (!refused) log.Write("Updates are only installed from a drive of this PC, not from the network: after an update copy "
                        + FileName + " into the Components folder of LiveSplit by hand");
                    refused = true;
                    return false;
                }
                if (!File.Exists(other) || string.Equals(Path.GetFullPath(other), Path.GetFullPath(own), StringComparison.OrdinalIgnoreCase)) return false;
                var file = new FileInfo(other);
                if (DateTime.UtcNow - file.LastWriteTimeUtc < TimeSpan.FromSeconds(3)) return false;   // maybe still being written
                string stamp = other + file.LastWriteTimeUtc.Ticks + "/" + file.Length;
                if (stamp == seen) return false;
                seen = stamp;
                byte[] content = File.ReadAllBytes(other);
                if (!Newer(content, other, own)) return false;

                step = "write";
                string fresh = own + ".new", old = OldName(own, 1);
                File.WriteAllBytes(fresh, content);
                File.SetLastWriteTimeUtc(fresh, file.LastWriteTimeUtc);
                for (int i = 2; i <= 9 && !Remove(old); i++) old = OldName(own, i);
                File.Move(own, old);
                try { File.Move(fresh, own); }
                catch (Exception)
                {
                    File.Move(old, own);   // LiveSplit must never be left without the DLL
                    throw;
                }
                Installed = true;
                log.Write("Update: the DLL next to the data folder is newer and was installed (version "
                    + AssemblyName.GetAssemblyName(own).Version.ToString(3) + "). It is used when LiveSplit is started again");
                return true;
            }
            catch (Exception e)
            {
                log.Write(step == "read" ? "The DLL next to the data folder could not be read: " + e.GetType().Name
                    : "The new DLL could not be installed (" + e.GetType().Name + "): close LiveSplit and copy " + FileName
                        + " into its Components folder by hand");
                Remove(own + ".new");
                return false;
            }
        }

        // The data folder comes from the layout. A layout of somebody else must not bring a program from another computer
        private static bool OnThisPc(string file)
        {
            string root = Path.GetPathRoot(Path.GetFullPath(file));
            return !root.StartsWith(@"\\") && new DriveInfo(root).DriveType != DriveType.Network;
        }

        // A higher version, or another build of the same version that was made later. Never an older version
        private static bool Newer(byte[] content, string other, string own)
        {
            AssemblyName name = AssemblyName.GetAssemblyName(other), mine = AssemblyName.GetAssemblyName(own);
            if (name.Name != mine.Name || name.Version < mine.Version) return false;
            if (name.Version > mine.Version) return true;
            if (File.GetLastWriteTimeUtc(other) <= File.GetLastWriteTimeUtc(own)) return false;
            byte[] present = File.ReadAllBytes(own);
            if (present.Length != content.Length) return true;
            for (int i = 0; i < content.Length; i++) if (present[i] != content[i]) return true;
            return false;
        }
    }
}
