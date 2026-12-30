// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace OoT26
{
    // Why an update did not work, in words for the user
    public sealed class UpdateProblem : Exception
    {
        public UpdateProblem(string words) : base(words) { }
    }

    // A download on its own thread. The window thread only reads it
    internal sealed class UpdateJob
    {
        public volatile bool Cancelled, Done;
        public bool Back;         // to an older version, which the user asked for
        public string Version = "";
        public long Read, Size;
        public UpdatePackage Package;   // null and Done: see Problem
        public string Problem = "";
        private volatile Action abort;

        public void Cancel()
        {
            Cancelled = true;
            Action stop = abort;
            // A read that waits for the server is ended too
            if (stop != null) ThreadPool.QueueUserWorkItem(ignored => { try { stop(); } catch (Exception) { } });
        }

        public void Start(Release release, bool back)
        {
            Back = back;
            Version = release.Version;
            Size = release.Size;
            new Thread(() => Run(release)) { IsBackground = true, Name = "OoT26 download" }.Start();
        }

        private void Run(Release release)
        {
            string folder = "";
            try
            {
                folder = Path.Combine(Path.GetTempPath(), "oot26-download-" + Guid.NewGuid().ToString("N").Substring(0, 12));
                Directory.CreateDirectory(folder);
                string zip = Path.Combine(folder, "update.zip");
                Download(release, zip);
                Package = UpdatePackage.Open(zip, folder, release.Version, Back);
            }
            catch (UpdateProblem e) { Problem = e.Message; }
            catch (WebException) { Problem = "The download did not work. Is the PC online?"; }
            catch (Exception e) { Problem = "The download did not work (" + e.GetType().Name + ")."; }
            finally
            {
                try { if (folder != "") Directory.Delete(folder, true); }
                catch (Exception) { }
                Done = true;
            }
        }

        // Only the file GitHub names, with exactly its size and its SHA-256
        private void Download(Release release, string file)
        {
            const long Largest = 100 * 1024 * 1024;
            if (Release.Allowed(release.Zip, Release.DownloadStart) != release.Zip || release.Zip == "")
                throw new UpdateProblem("The release has no download from the page of the project.");
            string digest = release.Digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? release.Digest.Substring(7) : "";
            if (digest.Length != 64) throw new UpdateProblem("GitHub gives no checksum for this download, so it cannot be checked.");
            if (release.Size <= 0 || release.Size > Largest) throw new UpdateProblem("The size of the download is not as expected.");
            using (WebAnswer answer = Web.Open(new Uri(release.Zip), 30000))
            using (var sha = SHA256.Create())
            using (var target = new FileStream(file, FileMode.CreateNew))
            {
                abort = answer.Abort;
                var part = new byte[32768];
                long total = 0;
                int read;
                while (!Cancelled && (read = answer.Body.Read(part, 0, part.Length)) > 0)
                {
                    total += read;
                    if (total > release.Size) break;
                    target.Write(part, 0, read);
                    sha.TransformBlock(part, 0, read, part, 0);
                    Interlocked.Exchange(ref Read, total);
                }
                abort = null;
                if (Cancelled) throw new UpdateProblem("Cancelled.");
                if (total != release.Size) throw new UpdateProblem("The download is incomplete or has the wrong size.");
                sha.TransformFinalBlock(part, 0, 0);
                if (!BitConverter.ToString(sha.Hash).Replace("-", "").Equals(digest, StringComparison.OrdinalIgnoreCase))
                    throw new UpdateProblem("The checksum of the download is wrong. The file is damaged or not the one of the release.");
            }
        }
    }

    // The checked content of a release ZIP, in memory
    internal sealed class UpdatePackage
    {
        public const string Images = "oot26_images";
        private const long Largest = 300 * 1024 * 1024;

        public struct Item
        {
            public string Path;   // relative, with "\"
            public byte[] Content;
            public DateTime Time;
        }

        public readonly List<Item> Items = new List<Item>();
        public string Version;
        public Item Dll;

        // "work": an own temp folder, for the look into the DLL
        public static UpdatePackage Open(string zip, string work, string version, bool back)
        {
            var package = new UpdatePackage { Version = version };
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long total = 0;
            bool images = false;
            using (var stream = File.OpenRead(zip))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                if (archive.Entries.Count > 5000) throw Wrong();
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    bool folder;
                    string name = Safe(entry.FullName, out folder);
                    if (folder) continue;
                    if (!seen.Add(name)) throw Wrong();
                    total += entry.Length;
                    if (entry.Length < 0 || total > Largest) throw Wrong();
                    var content = new byte[entry.Length];
                    using (Stream from = entry.Open())
                    {
                        int at = 0, read;
                        while (at < content.Length && (read = from.Read(content, at, content.Length - at)) > 0) at += read;
                        if (at != content.Length || from.ReadByte() != -1) throw Wrong();
                    }
                    var item = new Item { Path = name, Content = content, Time = entry.LastWriteTime.UtcDateTime };
                    package.Items.Add(item);
                    if (name.StartsWith(Images + "\\", StringComparison.OrdinalIgnoreCase)) images = true;
                    if (name.Equals(SelfUpdate.FileName, StringComparison.OrdinalIgnoreCase)) package.Dll = item;
                }
            }
            if (!images || package.Dll.Content == null) throw Wrong();
            CheckDll(package.Dll.Content, Path.Combine(work, SelfUpdate.FileName), version, back);
            return package;
        }

        // The offered version, and never an older one than the running one, unless the user wants to go back
        private static void CheckDll(byte[] content, string file, string version, bool back)
        {
            File.WriteAllBytes(file, content);
            AssemblyName name;
            SemVer there;
            try
            {
                name = AssemblyName.GetAssemblyName(file);   // the file is not loaded
                there = SemVer.OfDll(file);
            }
            catch (Exception) { throw Wrong(); }
            if (name.Name != Assembly.GetExecutingAssembly().GetName().Name || there.CompareTo(SemVer.Parse(version)) != 0
                || !back && there.CompareTo(SemVer.Parse(Updater.Running)) < 0) throw Wrong();
        }

        private static UpdateProblem Wrong() { return new UpdateProblem("The download is not a release of this autosplitter."); }

        // No way out of the folder, and no second name for a file (Windows drops dots and spaces at the end)
        private static string Safe(string full, out bool folder)
        {
            string name = full.Replace('\\', '/');
            folder = name.EndsWith("/");
            if (folder) name = name.Substring(0, name.Length - 1);
            string[] parts = name.Split('/');
            foreach (string part in parts)
            {
                if (part == "" || part == "." || part == ".." || part.EndsWith(".") || part.EndsWith(" ")
                    || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
                    || System.Text.RegularExpressions.Regex.IsMatch(part, @"~[0-9]")   // a short name of Windows
                    || System.Text.RegularExpressions.Regex.IsMatch(part, @"^(CON|PRN|AUX|NUL|COM[0-9]|LPT[0-9])(\..*)?$",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                    throw Wrong();
            }
            return string.Join("\\", parts);
        }
    }
}
