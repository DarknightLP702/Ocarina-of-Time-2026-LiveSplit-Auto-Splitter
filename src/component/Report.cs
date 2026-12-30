// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace OoT26
{
    // The ZIP of "Report a problem": logs, region.txt, the rule file and, if wanted, a picture of the game. It is only
    // written next to the logs, nothing is sent. Paths and the Windows user name are taken out of the texts
    public static class Report
    {
        // ruleFile: as RuleSet.Name, "" = none. picture: null = none. Returns the file
        public static string Make(string logFolder, string dataFolder, string ruleFile, Bitmap picture, DateTime now)
        {
            string file = Path.Combine(logFolder, "report-" + now.ToString("yyyy-MM-dd-HHmmss") + ".zip");
            try
            {
                using (var stream = new FileStream(file, FileMode.Create))
                using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
                {
                    AddText(zip, "component-log.txt", Path.Combine(logFolder, "component-log.txt"));
                    AddText(zip, "component-log_previous.txt", Path.Combine(logFolder, "component-log_previous.txt"));
                    AddText(zip, "region.txt", Path.Combine(dataFolder, "region.txt"));
                    if (ruleFile != "")
                    {
                        AddText(zip, ruleFile, Path.Combine(dataFolder, ruleFile));
                        // A file with the same name in the own folder counts instead of it
                        string own = OwnFolder.Of(dataFolder);
                        if (own != "") AddText(zip, OwnFolder.Name + "/" + ruleFile, Path.Combine(own, ruleFile));
                    }
                    if (picture != null)
                        using (Stream entry = zip.CreateEntry("game-picture.png").Open())
                        using (var png = new MemoryStream())
                        {
                            picture.Save(png, ImageFormat.Png);   // needs a stream it can go back in
                            png.WriteTo(entry);
                        }
                }
            }
            catch (Exception)
            {
                try { File.Delete(file); }   // no half report
                catch (Exception) { }
                throw;
            }
            return file;
        }

        // A file that is missing is left out
        private static void AddText(ZipArchive zip, string name, string path)
        {
            if (!File.Exists(path)) return;
            string text;
            // The log is written all the time: reading must not stand in its way
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream))
                text = reader.ReadToEnd();
            using (var writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false)))
                writer.Write(Clean(text));
        }

        // The log has no paths, but window titles, split names and own lines in the files can have private things
        private static string Clean(string text)
        {
            // Paths with a drive or of the network, to the end of the line or quote
            text = Regex.Replace(text, @"(?<![A-Za-z])[A-Za-z]:[\\/][^\r\n""<>|*?]*|\\\\[^\\/\s""]+\\[^\r\n""<>|*?]*", "(path)");
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (string user in new[] { Environment.UserName, Path.GetFileName(home) })
                if (!string.IsNullOrEmpty(user))
                    text = Regex.Replace(text, @"(?<!\w)" + Regex.Escape(user) + @"(?!\w)", "(user)", RegexOptions.IgnoreCase);
            return text;
        }
    }
}
