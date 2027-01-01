// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace OoT26
{
    // Finds mistakes in rule lines and says how to fix them. Nothing here changes how a rule is read
    internal static class RuleCheck
    {
        // "name:0,9", "name:0.9~0,6", "black>1,5" or "name+0,3". The comma also ends a step, so the line is read wrong
        public static readonly Regex DecimalComma = new Regex(@"([:~]\s*[01]|[>+]\s*[0-9]+),([0-9]+)(?=\s*($|[,;!/<*~+]))");

        // "*" needs one digit from 1 to 9
        public static bool BadStar(string text)
        {
            MatchCollection stars = Regex.Matches(text, @"\*\s*([0-9]*)");
            return stars.Count > 1 || (stars.Count == 1 && !Regex.IsMatch(stars[0].Groups[1].Value, "^[1-9]$"));
        }

        // Words left of "="
        public static void Words(string left, string place, ILog log)
        {
            foreach (string part in left.Split('|'))
            {
                string word = part.Trim();
                if (word.StartsWith("@"))
                {
                    if (!Regex.IsMatch(word, "^@([1-9][0-9]*|start|entrance|end)$", RegexOptions.IgnoreCase))
                        log.Write(place + ": \"" + word + "\" is not known, write @start, @entrance, @end or @ and the number of the split");
                }
                else if (word.IndexOf(',') >= 0 || word.IndexOf('/') >= 0)
                    log.Write(place + ": use | between words, not , or / (\"" + word + "\")");
                else if (SplitNames.Norm(word) == "")
                    log.Write(place + ": empty word left of =, remove the extra | or write a word there");
            }
        }

        // Every picture named in a rule must exist. Needs the folders, so it runs after all files are read
        public static void Pictures(List<RuleSet> sets, string dataFolder, ILog log)
        {
            var known = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try { Collect(known, dataFolder); }
            catch (Exception) { return; }   // the check is only a help, the rules work without it
            try { Collect(known, OwnFolder.Of(dataFolder)); }
            catch (Exception) { }   // said when the folder is loaded
            if (known.Count == 0) return;   // no pictures at all: "Missing image" says it
            foreach (RuleSet set in sets)
                foreach (Rule rule in set.Rules)
                {
                    if (rule.Place == null) continue;   // Parse alone, without a folder
                    var names = new List<string>();
                    foreach (Step step in rule.Steps) names.AddRange(step.Alternatives);
                    names.AddRange(rule.Cancels);
                    names.AddRange(rule.OtherPictures);
                    var said = new List<string>();
                    foreach (string name in names)
                    {
                        if (name == "" || known.ContainsKey(name) || said.Contains(name) || rule.Unchecked.Contains(name)
                            || RuleSet.IsBuiltIn(name) || name.StartsWith("warpblue:")) continue;
                        said.Add(name);
                        log.Write(rule.Place + ": no picture or word \"" + name + "\"" + Hint(name, known));
                        set.Problems++;
                    }
                }
        }

        // Picture names of a folder and its language folders
        private static void Collect(Dictionary<string, string> known, string folder)
        {
            if (folder == "" || !Directory.Exists(folder)) return;
            var folders = new List<string> { folder };
            foreach (string path in Directory.GetDirectories(folder))
                if (PictureStore.IsLanguageFolder(Path.GetFileName(path))) folders.Add(path);
            foreach (string path in folders)
                foreach (string file in Directory.GetFiles(path, "*.png"))
                {
                    string name = Path.GetFileNameWithoutExtension(file);
                    known[name] = name;
                }
        }

        private static string Hint(string name, Dictionary<string, string> known)
        {
            if (name.IndexOf('#') >= 0) return ": a note needs its own line that starts with #";
            if (name.IndexOf('=') >= 0) return ": write only one = in a line";
            if (name.IndexOf('|') >= 0) return ": use / between pictures, | is only for the words left of =";
            if (name.IndexOf(';') >= 0) return ": write only one ; in a rule, with / between its pictures";
            if (name.IndexOf('!') >= 0) return ": write the ! parts before the ;";
            if (name.IndexOf(',') >= 0) return ": after ; use / between pictures, not ,";
            if (name.IndexOf('/') >= 0) return ": write ! before each picture, not /";
            if (name.IndexOf('*') >= 0 || name.IndexOf('<') >= 0 || name.IndexOf('>') >= 0)
                return ": *, < and > only work in steps (*N also once after ;)";
            if (name.EndsWith(".png")) return ": write the name without .png";
            Match number = Regex.Match(name, @"^(.*?)\s+([0-9]*[.,][0-9]+)$");
            if (number.Success) return ": write " + number.Groups[1].Value + ":" + number.Groups[2].Value.Replace(',', '.');

            var candidates = new List<string>(known.Values);
            candidates.AddRange(RuleSet.Words);
            candidates.Sort(StringComparer.OrdinalIgnoreCase);
            string best = null;
            int bestCost = int.MaxValue;
            foreach (string candidate in candidates)
            {
                string other = candidate.ToLowerInvariant();
                int typos = Math.Max(SplitNames.TypoDistance(name, other), SplitNames.TypoDistance(other, name));
                if (typos > Math.Max(1, name.Length / 3)) continue;
                int cost = typos * 100 + Math.Abs(other.Length - name.Length);
                if (cost < bestCost) { best = candidate; bestCost = cost; }
            }
            if (best != null) return ", did you mean \"" + best + "\"?";
            if (name.IndexOf(' ') >= 0) return ": put , between steps or / between pictures";
            return ": check the spelling or add " + name + ".png";
        }
    }

    // Passes the lines on and counts them, for the point on the settings page. Without a log it stays quiet
    internal sealed class CountingLog : ILog
    {
        private readonly ILog log;

        public CountingLog(ILog log)
        {
            this.log = log;
        }

        public int Count { get; private set; }

        public void Write(string text)
        {
            Count++;
            if (log != null) log.Write(text);
        }
    }
}
