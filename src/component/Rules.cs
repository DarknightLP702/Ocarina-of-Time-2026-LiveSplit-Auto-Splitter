// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace OoT26
{
    // One step of a rule: any of the pictures (or words like "black") in Alternatives
    public sealed class Step
    {
        public string[] Alternatives;
        public int LimitSeconds;     // "<20": seconds after the step before, 0 = no time limit
        public int QuickHits;        // "*3": matching checks in a row, 0 = two
        public double HoldSeconds;   // ">1.5": seconds it must be seen without a break
        public double DelaySeconds;  // "+0.3", last step only: the split belongs so long after the first moment it was seen
    }

    public sealed class Rule
    {
        public string[] Keys;            // words from the split name, "@3" or "-word"
        public Step[] Steps;
        public string[] Cancels;         // "!": pictures that start the rule over
        public string[] OtherPictures;   // ";": pictures that split on their own
        public int OtherHits;

        // "@start = steps": starts the timer instead of splitting
        public bool IsStart { get { return Array.Exists(Keys, key => key.Equals("@start", StringComparison.OrdinalIgnoreCase)); } }
    }

    // The rules of one file
    public sealed class RuleSet
    {
        public const string GeneralName = "splits.txt";

        private RuleSet(string name)
        {
            Name = name;
            Rules = new List<Rule>();
            Thresholds = new Dictionary<string, double>();
            Edges = new Dictionary<string, double>();
            string fileName = Path.GetFileNameWithoutExtension(name);
            int dash = fileName.IndexOf("--");
            Category = dash >= 0 ? fileName.Substring(0, dash) : fileName;
            Route = dash >= 0 ? fileName.Substring(dash + 2) : "";
        }

        public string Name { get; private set; }       // "categories/any.txt" or "splits.txt"
        public string Category { get; private set; }   // file name before "--"
        public string Route { get; private set; }      // file name after "--", "" = standard route
        public bool IsGeneral { get { return Name == GeneralName; } }
        public List<Rule> Rules { get; private set; }
        public Dictionary<string, double> Thresholds { get; private set; }   // picture name -> threshold
        public Dictionary<string, double> Edges { get; private set; }        // "image:0.85~0.6": the edges must fit too, so well
        public Rule StartRule { get { return Rules.Find(rule => rule.IsStart); } }   // null = only the Start button starts

        // Reads all rule files of the data folder: categories\*.txt in name order, then splits.txt
        public static List<RuleSet> LoadFolder(string folder, ILog log)
        {
            var files = new List<string>();
            string categoryFolder = Path.Combine(folder, "categories");
            if (Directory.Exists(categoryFolder))
            {
                string[] categoryFiles = Directory.GetFiles(categoryFolder, "*.txt");
                Array.Sort(categoryFiles, StringComparer.OrdinalIgnoreCase);
                files.AddRange(categoryFiles);
            }
            string generalFile = Path.Combine(folder, GeneralName);
            if (File.Exists(generalFile)) files.Add(generalFile);
            else log.Write("splits.txt not found: no rules for other categories");

            var sets = new List<RuleSet>();
            foreach (string file in files)
            {
                string shortName = file == generalFile ? GeneralName : "categories/" + Path.GetFileName(file);
                string[] lines;
                try { lines = File.ReadAllLines(file); }
                catch (Exception e)   // held by another program: the other files still work
                {
                    log.Write(shortName + " could not be read: " + e.GetType().Name);
                    continue;
                }
                sets.Add(Parse(shortName, lines, log));
            }
            return sets;
        }

        // Format: words from the split name = steps (picture names or "black")
        public static RuleSet Parse(string name, IEnumerable<string> lines, ILog log)
        {
            var set = new RuleSet(name);
            int lineNumber = 0;
            foreach (string ruleLine in lines)
            {
                lineNumber++;
                string line = ruleLine.Trim();
                if (line == "" || line.StartsWith("#")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    log.Write(name + " line " + lineNumber + " ignored: expected words = steps");
                    continue;
                }
                set.Rules.Add(set.ParseRule(line.Substring(0, eq), line.Substring(eq + 1), name + " line " + lineNumber, log));
            }
            return set;
        }

        private Rule ParseRule(string left, string right, string place, ILog log)
        {
            var rule = new Rule();
            string[] keys = left.Split('|');
            // "@3" stays as it is, "-iron" (names with this word do not fit) keeps its "-"
            for (int k = 0; k < keys.Length; k++)
            {
                string keyText = keys[k].Trim();
                keys[k] = keyText.StartsWith("@") ? keyText
                    : keyText.StartsWith("-") ? "-" + SplitNames.Norm(keyText.Substring(1))
                    : SplitNames.Norm(keyText);
            }
            rule.Keys = keys;

            // "steps ; image": a second way for the same split. The picture after ";" splits on its own at any step
            var otherWay = new List<string>();
            rule.OtherHits = 2;
            int semicolon = right.IndexOf(';');
            if (semicolon >= 0)
            {
                string otherText = right.Substring(semicolon + 1);
                right = right.Substring(0, semicolon);
                Match hits = Regex.Match(otherText, @"\*\s*([1-9])");
                if (hits.Success)
                {
                    rule.OtherHits = int.Parse(hits.Groups[1].Value);
                    otherText = otherText.Remove(hits.Index, hits.Length);
                }
                foreach (string part in otherText.Split('/'))
                {
                    double threshold;
                    string token = OldName(ReadThreshold(part.Trim().ToLowerInvariant(), 0.85, "0.85", place, log, out threshold));
                    if (token == "") continue;
                    otherWay.Add(token);
                    Thresholds[token] = threshold;
                }
            }
            rule.OtherPictures = otherWay.ToArray();

            // "steps ! image": seeing one of the images after "!" starts the rule over at step 1
            string[] parts = right.Split('!');
            var cancels = new List<string>();
            for (int c = 1; c < parts.Length; c++)
            {
                double threshold;
                string token = ReadThreshold(parts[c].Trim().ToLowerInvariant(), 0.85, "0.85", place, log, out threshold);
                if (token == "") continue;
                cancels.Add(token);
                Thresholds[token] = threshold;
            }
            rule.Cancels = cancels.ToArray();

            string[] stepTexts = parts[0].Split(',');
            rule.Steps = new Step[stepTexts.Length];
            for (int n = 0; n < stepTexts.Length; n++)
                rule.Steps[n] = ParseStep(stepTexts[n], n, place, log);
            return rule;
        }

        private Step ParseStep(string stepText, int number, string place, ILog log)
        {
            var step = new Step();
            // "step*1": one matching check is enough, "step*3": three in a row are needed (default: two)
            Match hit = Regex.Match(stepText, @"\*\s*([1-9])");
            if (hit.Success)
            {
                step.QuickHits = int.Parse(hit.Groups[1].Value);
                stepText = stepText.Remove(hit.Index, hit.Length);
            }
            // "step>1.5": seen without a break for at least 1.5 seconds (a short fade does not count)
            Match hold = Regex.Match(stepText, @">\s*([0-9]+(\.[0-9]+)?)");
            if (hold.Success)
            {
                step.HoldSeconds = double.Parse(hold.Groups[1].Value, CultureInfo.InvariantCulture);
                stepText = stepText.Remove(hold.Index, hold.Length);
            }
            else if (stepText.Contains(">"))
            {
                log.Write(place + ": minimum time needs seconds after >, ignored");
                stepText = stepText.Replace(">", "");
            }
            // "step+0.3": the split comes 0.3 seconds after the picture was seen for the first time, also when it is gone by then
            Match delay = Regex.Match(stepText, @"\+\s*([0-9]+(\.[0-9]+)?)");
            if (delay.Success)
            {
                step.DelaySeconds = double.Parse(delay.Groups[1].Value, CultureInfo.InvariantCulture);
                stepText = stepText.Remove(delay.Index, delay.Length);
            }
            // "step<20": within 20 seconds after the step before it
            int less = stepText.IndexOf('<');
            if (less >= 0)
            {
                int seconds;
                if (number > 0 && int.TryParse(stepText.Substring(less + 1).Trim(), out seconds) && seconds > 0)
                    step.LimitSeconds = seconds;
                else
                    log.Write(place + ": time limit needs whole seconds above 0 and a step before it, ignored");
                stepText = stepText.Substring(0, less);
            }
            string[] alts = stepText.Split('/');
            for (int m = 0; m < alts.Length; m++)
            {
                double threshold;
                if (alts[m].Trim().ToLowerInvariant().StartsWith("warpblue:"))
                {
                    // "warpblue:20": own limit of this rule instead of 55, stays in the word (see WarpBlueNeeds)
                    alts[m] = alts[m].Trim().ToLowerInvariant();
                    int needs;
                    if (int.TryParse(alts[m].Substring(9), out needs) && needs >= 1 && needs <= 255) continue;
                    log.Write(place + ": warpblue needs a whole number from 1 to 255, using 55");
                    alts[m] = "warpblue";
                    continue;
                }
                string token = OldName(ReadThreshold(alts[m].Trim().ToLowerInvariant(), 0.80, "0.80", place, log, out threshold));
                alts[m] = token;
                if (token == "")
                    log.Write(place + ": empty step, this rule cannot finish");
                else if (!IsBuiltIn(token))
                {
                    if (Thresholds.ContainsKey(token) && Thresholds[token] != threshold)
                        log.Write(place + ": " + token + " has two thresholds, the last one counts");
                    Thresholds[token] = threshold;
                }
            }
            step.Alternatives = alts;
            return step;
        }

        // Splits "name:0.9~0.6" into name and threshold; what the edges need is kept in Edges
        private string ReadThreshold(string token, double fallback, string fallbackText, string place, ILog log,
            out double threshold)
        {
            threshold = fallback;
            double edges = 0;
            int wave = token.IndexOf('~');
            if (wave > 0)
            {
                if (!double.TryParse(token.Substring(wave + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out edges)
                    || !(edges > 0 && edges <= 1))
                {
                    log.Write(place + ": the number after ~ (edges) must be between 0 and 1, ignored");
                    edges = 0;
                }
                token = token.Substring(0, wave).Trim();
            }
            token = ReadLimit(token, fallbackText, place, log, ref threshold);
            if (edges > 0) Edges[OldName(token)] = edges;
            else Edges.Remove(OldName(token));
            return token;
        }

        private static string ReadLimit(string token, string fallbackText, string place, ILog log, ref double threshold)
        {
            int colon = token.IndexOf(':');
            if (colon <= 0) return token;
            double parsed;
            if (double.TryParse(token.Substring(colon + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out parsed)
                && parsed > 0 && parsed <= 1)
                threshold = parsed;
            else
                log.Write(place + ": threshold must be between 0 and 1, using " + fallbackText);
            return token.Substring(0, colon);
        }

        // Limit of a warp blue word: 55, or the number of the rule ("warpblue:20"), 0 = another word.
        // King Dodongo needs less: over his brown room the beam only reaches 28 (issue #15)
        public static double WarpBlueNeeds(string word)
        {
            return word == "warpblue" ? 55.0 : word.StartsWith("warpblue:") ? int.Parse(word.Substring(9)) : 0.0;
        }

        // Old name of the picture (until 2.8)
        private static string OldName(string token)
        {
            return token.StartsWith("friedhofbanner") ? "graveyardbanner" + token.Substring(14) : token;
        }

        // Words that are not pictures
        private static bool IsBuiltIn(string token)
        {
            return token == "black" || token == "fullblack" || token == "white" || token == "blue"
                || token == "warpblue" || token == "warm" || token == "death";
        }
    }
}
