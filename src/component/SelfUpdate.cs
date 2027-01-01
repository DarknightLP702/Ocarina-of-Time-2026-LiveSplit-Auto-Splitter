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
        private static bool looked;        // false until the first look after the start of LiveSplit
        private static bool held;          // the file could not be read, said once

        // A newer DLL was installed since LiveSplit was started
        public static bool Installed { get; private set; }

        // Its version
        internal static SemVer InstalledVersion { get; private set; }

        // The version before the last update, known when its rest is removed. null = there was no update
        internal static SemVer Previous { get; private set; }

        // The rest of the last update, at the start. False: still in use, the LiveSplit before may not be closed completely
        public static bool Clean(string own)
        {
            bool all = true;
            for (int i = 1; i <= 9; i++)
            {
                string old = OldName(own, i);
                if (!File.Exists(old)) continue;
                SemVer version = null;
                try { version = SemVer.OfDll(old); }
                catch (Exception) { }   // damaged: only removed
                if (!Remove(old)) all = false;
                else if (Previous == null) Previous = version;   // the first one was the loaded one
            }
            return all;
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
            bool first = !looked;
            looked = true;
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
                // Maybe still being written. At the first look after the start a file that nobody writes to is taken at once
                if (DateTime.UtcNow - file.LastWriteTimeUtc < TimeSpan.FromSeconds(3) && !(first && !IsWritten(other))) return false;
                string stamp = other + file.LastWriteTimeUtc.Ticks + "/" + file.Length;
                if (stamp == seen) return false;
                seen = stamp;
                byte[] content = File.ReadAllBytes(other);
                bool newer = Newer(content, other, own);
                held = false;
                if (!newer) return false;

                step = "write";
                Replace(own, content, file.LastWriteTimeUtc);
                log.Write("Update: the DLL next to the data folder is newer and was installed (version "
                    + SemVer.OfDll(own) + "). It is used when LiveSplit is started again");
                return true;
            }
            catch (Exception e)
            {
                // Held by another program (virus scanner, unpacking): looked at again, a damaged file is not
                if (step == "read" && (e is IOException || e is UnauthorizedAccessException))
                {
                    seen = "";
                    if (held) return false;
                    held = true;
                }
                log.Write(step == "read" ? "The DLL next to the data folder could not be read: " + e.GetType().Name
                    : "The new DLL could not be installed (" + e.GetType().Name + "): close LiveSplit and copy " + FileName
                        + " into its Components folder by hand");
                return false;
            }
        }

        // Puts a DLL in the place of the loaded one. If it throws, the old one is still there
        internal static void Replace(string own, byte[] content, DateTime writeTime)
        {
            string fresh = own + ".new", old = OldName(own, 1);
            try
            {
                File.WriteAllBytes(fresh, content);
                File.SetLastWriteTimeUtc(fresh, writeTime);
                for (int i = 2; i <= 9 && !Remove(old); i++) old = OldName(own, i);
                File.Move(own, old);
                try { File.Move(fresh, own); }
                catch (Exception)
                {
                    File.Move(old, own);   // LiveSplit must never be left without the DLL
                    throw;
                }
            }
            catch (Exception)
            {
                Remove(fresh);
                throw;
            }
            Installed = true;
            try { InstalledVersion = SemVer.OfDll(own); }
            catch (Exception) { InstalledVersion = null; }
        }

        private static bool IsWritten(string file)
        {
            try { using (File.Open(file, FileMode.Open, FileAccess.Read, FileShare.Read)) return false; }
            catch (Exception) { return true; }
        }

        // The data folder comes from the layout. A layout of somebody else must not bring a program from another computer
        internal static bool OnThisPc(string file)
        {
            string root = Path.GetPathRoot(Path.GetFullPath(file));
            return !root.StartsWith(@"\\") && new DriveInfo(root).DriveType != DriveType.Network;
        }

        // A higher version, or another build of the same version that was made later. Never an older version
        private static bool Newer(byte[] content, string other, string own)
        {
            AssemblyName name = AssemblyName.GetAssemblyName(other), mine = AssemblyName.GetAssemblyName(own);
            if (name.Name != mine.Name) return false;
            // 3.3.0-rc.1, rc.2 and 3.3.0 have the same assembly version: the product version of the file tells them apart
            int order = SemVer.OfDll(other).CompareTo(SemVer.OfDll(own));
            if (order != 0) return order > 0;
            if (File.GetLastWriteTimeUtc(other) <= File.GetLastWriteTimeUtc(own)) return false;
            byte[] present = File.ReadAllBytes(own);
            if (present.Length != content.Length) return true;
            for (int i = 0; i < content.Length; i++) if (present[i] != content[i]) return true;
            return false;
        }
    }
}
