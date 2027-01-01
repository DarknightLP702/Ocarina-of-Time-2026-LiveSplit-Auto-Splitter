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
        public bool GivesTime;       // "black^": the split gets the moment this black screen began, the steps after it only make sure
        public double DelaySeconds;  // "+0.3", last step only: the split belongs so long after the first moment it was seen
    }

    public sealed class Rule
    {
        public string[] Keys;            // words from the split name, "@3" or "-word"
        public Step[] Steps;
        public string[] Cancels;         // "!": pictures that start the rule over
        public string[] OtherPictures;   // ";": pictures that split on their own
        public int OtherHits;
        public double OtherMinus;        // "; picture:0.80-0.83": the split belongs so many seconds before the first moment that picture is seen
        public bool OtherFromBlack;      // "; black^, picture": the split gets the beginning of the black screen before that picture, when there was one
        internal string Place;           // file and line, for messages
        internal readonly List<string> Unchecked = new List<string>();   // names damaged by a mistake already said

        // "@start = steps": starts the timer instead of splitting
        public bool IsStart { get { return Has("@start"); } }

        // "... | @entrance = steps": entered again before the next split, the last entry counts (see Reentry)
        public bool IsEntrance { get { return Has("@entrance"); } }

        // "... | @end = hit ; calm view": ends the run, whatever split is due (see FinalHit)
        public bool IsEnd { get { return Has("@end"); } }

        private bool Has(string word) { return Array.Exists(Keys, key => key.Equals(word, StringComparison.OrdinalIgnoreCase)); }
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
        public bool IsOwn { get; private set; }        // read from the own folder
        public int Problems { get; internal set; }     // mistakes found in it
        public List<Rule> Rules { get; private set; }
        public Dictionary<string, double> Thresholds { get; private set; }   // picture name -> threshold
        public Dictionary<string, double> Edges { get; private set; }        // "image:0.85~0.6": the edges must fit too, so well
        public Rule StartRule { get { return Rules.Find(rule => rule.IsStart); } }   // null = only the Start button starts

        public Rule EndRule { get { return Rules.Find(rule => rule.IsEnd); } }       // null = only the last split ends the run

        // Reads all rule files of the data folder: categories\*.txt in name order, then splits.txt. A file with the same
        // name in the own folder counts instead, a new name is one more category
        public static List<RuleSet> LoadFolder(string folder, ILog log)
        {
            // File name -> { file of the data folder, file of the own folder }, null = not there
            var files = new SortedDictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in CategoryFiles(folder))
                files[Path.GetFileName(file)] = new string[] { file, null };
            string generalFile = Path.Combine(folder, GeneralName);
            string[] general = { File.Exists(generalFile) ? generalFile : null, null };

            string own = OwnFolder.Of(folder);
            if (own != "")
            {
                try
                {
                    foreach (string file in CategoryFiles(own))
                    {
                        string[] pair;
                        if (!files.TryGetValue(Path.GetFileName(file), out pair))
                            files[Path.GetFileName(file)] = pair = new string[2];
                        pair[1] = file;
                    }
                    string ownGeneral = Path.Combine(own, GeneralName);
                    if (File.Exists(ownGeneral)) general[1] = ownGeneral;
                }
                catch (Exception e) { log.Write(OwnFolder.Name + " could not be read: " + e.GetType().Name); }
            }
            if (general[0] == null && general[1] == null) log.Write("splits.txt not found: no rules for other categories");

            var sets = new List<RuleSet>();
            foreach (KeyValuePair<string, string[]> pair in files)
                Read(sets, "categories/" + pair.Key, pair.Value, log);
            Read(sets, GeneralName, general, log);
            RuleCheck.Pictures(sets, folder, log);
            return sets;
        }

        private static string[] CategoryFiles(string folder)
        {
            string categoryFolder = Path.Combine(folder, "categories");
            return Directory.Exists(categoryFolder) ? Directory.GetFiles(categoryFolder, "*.txt") : new string[0];
        }

        // The own file first. One that cannot be read (held by another program) leaves the other files working
        private static void Read(List<RuleSet> sets, string name, string[] pair, ILog log)
        {
            for (int i = 1; i >= 0; i--)
            {
                if (pair[i] == null) continue;
                string shown = i == 1 ? OwnFolder.Name + "/" + name : name;
                string[] lines;
                try { lines = File.ReadAllLines(pair[i]); }
                catch (Exception e)
                {
                    log.Write(shown + " could not be read: " + e.GetType().Name);
                    continue;
                }
                RuleSet set = Parse(name, shown, lines, log);
                set.IsOwn = i == 1;
                sets.Add(set);
                return;
            }
        }

        // Format: words from the split name = steps (picture names or "black")
        public static RuleSet Parse(string name, IEnumerable<string> lines, ILog log)
        {
            return Parse(name, name, lines, log);
        }

        // "shown": the file name in messages
        private static RuleSet Parse(string name, string shown, IEnumerable<string> lines, ILog log)
        {
            var set = new RuleSet(name);
            var counting = new CountingLog(log);
            int lineNumber = 0;
            foreach (string ruleLine in lines)
            {
                lineNumber++;
                string line = ruleLine.Trim();
                if (line == "" || line.StartsWith("#")) continue;
                string place = shown + " line " + lineNumber;
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    counting.Write(place + " ignored: expected words = steps (put = between the words of the split name and the steps)");
                    continue;
                }
                string left = line.Substring(0, eq), right = line.Substring(eq + 1);
                RuleCheck.Words(left, place, counting);
                MatchCollection commas = RuleCheck.DecimalComma.Matches(right);
                foreach (Match comma in commas)
                    counting.Write(place + ": \"" + comma.Groups[1].Value.Substring(1).Trim() + "," + comma.Groups[2].Value
                        + "\" has a decimal comma, write " + comma.Groups[1].Value.Substring(1).Trim() + "." + comma.Groups[2].Value);
                if (commas.Count == 0)
                {
                    Rule rule = set.ParseRule(left, right, place, counting);
                    rule.Place = place;
                    set.Rules.Add(rule);
                }
                else
                {
                    // The rule stays as it is read; other mistakes are looked for with points instead of the commas
                    new RuleSet(name).ParseRule(left, RuleCheck.DecimalComma.Replace(right, "$1.$2"), place, counting);
                    Rule rule = set.ParseRule(left, right, place, new CountingLog(null));
                    rule.Place = place;
                    foreach (Match comma in commas) rule.Unchecked.Add(comma.Groups[2].Value);   // the cut off digits
                    set.Rules.Add(rule);
                }
            }
            set.Problems = counting.Count;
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
                    : keyText.StartsWith("?") ? "?" + SplitNames.Norm(keyText.Substring(1))
                    : SplitNames.Norm(keyText);
            }
            rule.Keys = keys;

            // "steps ; image": a second way for the same split. The picture after ";" splits on its own at any step
            var otherWay = new List<string>();
            rule.OtherHits = 2;
            int semicolon = right.IndexOf(';');
            if (semicolon >= 0 && right.Substring(semicolon + 1).Trim() == "")
                log.Write(place + ": nothing after ;, remove it or write a picture there");
            if (semicolon >= 0)
            {
                string otherText = right.Substring(semicolon + 1);
                right = right.Substring(0, semicolon);
                Match fromBlack = Regex.Match(otherText, @"^\s*black\s*\^\s*,", RegexOptions.IgnoreCase);
                if (fromBlack.Success)
                {
                    rule.OtherFromBlack = true;
                    otherText = otherText.Substring(fromBlack.Length);
                }
                // Only after a number (limit or *), a name can end with "-2" itself
                Match minus = Regex.Match(otherText, @"([:~*]\s*[0-9.]+\s*)-\s*([0-9]+(\.[0-9]+)?)\s*$");
                if (minus.Success)
                {
                    rule.OtherMinus = double.Parse(minus.Groups[2].Value, CultureInfo.InvariantCulture);
                    otherText = otherText.Substring(0, minus.Index) + minus.Groups[1].Value;
                }
                if (RuleCheck.BadStar(otherText))
                {
                    log.Write(place + ": * needs one whole number from 1 to 9 after ;, for example name*3");
                    // The names with what is left of the wrong *: not looked for, the mistake is said
                    rule.Unchecked.AddRange(Array.ConvertAll(Regex.Replace(otherText.ToLowerInvariant(), @"\*\s*[1-9]", "").Split('/'),
                        part => part.Split(':')[0].Trim()));
                }
                Match hits = Regex.Match(otherText, @"\*\s*([1-9])");
                if (hits.Success)
                {
                    rule.OtherHits = int.Parse(hits.Groups[1].Value);
                    otherText = otherText.Remove(hits.Index, hits.Length);
                }
                foreach (string part in otherText.Split('/'))
                {
                    double threshold;
                    string token = OldName(ReadOtherPicture(part.Trim().ToLowerInvariant(), place, log, out threshold));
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
                string token = ReadOtherPicture(parts[c].Trim().ToLowerInvariant(), place, log, out threshold);
                if (parts[c].Trim() == "") log.Write(place + ": nothing after !, remove it or write a picture there");
                if (token == "") continue;
                cancels.Add(token);
                Thresholds[token] = threshold;
            }
            rule.Cancels = cancels.ToArray();

            string[] stepTexts = parts[0].Split(',');
            rule.Steps = new Step[stepTexts.Length];
            for (int n = 0; n < stepTexts.Length; n++)
                rule.Steps[n] = ParseStep(stepTexts[n], n, n == stepTexts.Length - 1, place, log, rule.Unchecked);
            return rule;
        }

        // A picture after "!" or ";": words work only as steps
        private string ReadOtherPicture(string token, string place, ILog log, out double threshold)
        {
            string word = token.Split(':')[0].Trim();
            bool isWord = IsBuiltIn(word) || word == "warpblue";
            if (isWord) log.Write(place + ": \"" + word + "\" only works as a step, not after ! or ;");
            return ReadThreshold(token, 0.85, "0.85", place, isWord ? new CountingLog(null) : log, out threshold);
        }

        private Step ParseStep(string stepText, int number, bool last, string place, ILog log, List<string> damaged)
        {
            var step = new Step();
            bool bad = RuleCheck.BadStar(stepText);
            if (bad) log.Write(place + ": * needs one whole number from 1 to 9 after it, for example name*3");
            // "step*1": one matching check is enough, "step*3": three in a row are needed (default: two)
            Match hit = Regex.Match(stepText, @"\*\s*([1-9])");
            if (hit.Success)
            {
                step.QuickHits = int.Parse(hit.Groups[1].Value);
                stepText = stepText.Remove(hit.Index, hit.Length);
            }
            // "step>1.5": seen without a break for at least 1.5 seconds (a short fade does not count)
            Match hold = Regex.Match(stepText, @">\s*([0-9]+(\.[0-9]+)?)");
            Match after = Regex.Match(stepText, @">([^<+]*)");
            if (hold.Success && !Regex.IsMatch(after.Groups[1].Value.Trim(), @"^[0-9]+(\.[0-9]+)?$"))
            {
                log.Write(place + ": minimum time needs only seconds after >, for example black>1.5");
                bad = true;
            }
            if (hold.Success)
            {
                step.HoldSeconds = double.Parse(hold.Groups[1].Value, CultureInfo.InvariantCulture);
                stepText = stepText.Remove(hold.Index, hold.Length);
            }
            else if (stepText.Contains(">"))
            {
                log.Write(place + ": minimum time needs seconds after >, ignored (write for example black>1.5)");
                bad = true;
                stepText = stepText.Replace(">", "");
            }
            // "step+0.3": the split comes 0.3 seconds after the picture was seen for the first time, also when it is gone by then
            Match delay = Regex.Match(stepText, @"\+\s*([0-9]+(\.[0-9]+)?)");
            if (delay.Success)
            {
                step.DelaySeconds = double.Parse(delay.Groups[1].Value, CultureInfo.InvariantCulture);
                stepText = stepText.Remove(delay.Index, delay.Length);
                if (!last) log.Write(place + ": + and seconds only work in the last step, ignored");
            }
            else if (stepText.Contains("+"))
            {
                log.Write(place + ": a delay needs seconds after +, for example name+0.3");
                bad = true;
            }
            // "black^": the time of the split is the beginning of this black screen (the way in), also when the view behind it comes seconds later
            if (stepText.Contains("^"))
            {
                stepText = stepText.Replace("^", "");
                step.GivesTime = !last && stepText.Split('<')[0].Trim().ToLowerInvariant() == "black";
                if (!step.GivesTime) log.Write(place + ": ^ only works after the word black, and not in the last step, ignored (write for example black^, picture<10)");
            }
            // "step<20": within 20 seconds after the step before it
            int less = stepText.IndexOf('<');
            if (less >= 0)
            {
                int seconds;
                if (number > 0 && int.TryParse(stepText.Substring(less + 1).Trim(), out seconds) && seconds > 0)
                    step.LimitSeconds = seconds;
                else
                    log.Write(place + ": time limit needs whole seconds above 0 and a step before it, ignored (write for example black<20, not in the first step)");
                stepText = stepText.Substring(0, less);
            }
            string[] alts = stepText.Split('/');
            for (int m = 0; m < alts.Length; m++)
            {
                double threshold;
                if (alts[m].Trim().ToLowerInvariant().StartsWith("warpblue:"))
                {
                    // "warpblue:20": own limit of this rule instead of 55, "warpblue:45:50": also at most 50 % as bright as a
                    // white screen. Both stay in the word (see WarpBlueNeeds)
                    alts[m] = alts[m].Trim().ToLowerInvariant();
                    int needs, light = 1;
                    string[] numbers = alts[m].Split(':');
                    if (numbers.Length <= 3 && int.TryParse(numbers[1], out needs) && needs >= 1 && needs <= 255
                        && (numbers.Length == 2 || int.TryParse(numbers[2], out light)) && light >= 1 && light <= 100) continue;
                    log.Write(place + ": warpblue needs a whole number from 1 to 255, using 55 (write for example warpblue:20)");
                    alts[m] = "warpblue";
                    continue;
                }
                string written = alts[m].Trim().ToLowerInvariant();
                string token = OldName(ReadThreshold(written, 0.80, "0.80", place, log, out threshold));
                alts[m] = token;
                if (token == "")
                    log.Write(place + (alts.Length == 1
                        ? ": empty step, this rule cannot finish (remove the extra comma, or write a picture or word there)"
                        : ": nothing next to a /, remove the extra /"));
                else if (IsBuiltIn(token) && written != token)
                    log.Write(place + ": \"" + token + "\" is a word, not a picture: a threshold has no effect, remove it");
                else if (!IsBuiltIn(token))
                {
                    if (Thresholds.ContainsKey(token) && Thresholds[token] != threshold)
                        log.Write(place + ": " + token + " has two thresholds, the last one counts");
                    Thresholds[token] = threshold;
                }
            }
            step.Alternatives = alts;
            if (bad) damaged.AddRange(alts);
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
                log.Write(place + ": threshold must be between 0 and 1, using " + fallbackText
                    + " (write for example " + token.Substring(0, colon) + ":0.9)");
            return token.Substring(0, colon);
        }

        // Limit of a warp blue word: 55, or the number of the rule ("warpblue:20"), 0 = another word.
        // King Dodongo needs less: over his brown room the beam only reaches 28 (issue #15)
        public static double WarpBlueNeeds(string word)
        {
            return word == "warpblue" ? 55.0 : word.StartsWith("warpblue:") ? int.Parse(word.Split(':')[1]) : 0.0;
        }

        // "warpblue:45:50": the picture is at most 50 % as bright as a white screen, 0 = any brightness. The room of a boss is dark;
        // the flight of a warp song, the ice cavern and the sky are as blue in front of their white screens, but bright
        public static double WarpBlueLight(string word)
        {
            string[] numbers = word.Split(':');
            return numbers.Length > 2 && numbers[0] == "warpblue" ? int.Parse(numbers[2]) : 0.0;
        }

        // Old name of the picture (until 2.8)
        private static string OldName(string token)
        {
            return token.StartsWith("friedhofbanner") ? "graveyardbanner" + token.Substring(14) : token;
        }

        // Words that are not pictures
        internal static readonly string[] Words = { "black", "fullblack", "white", "blue", "warpblue", "warm", "dark", "death" };

        internal static bool IsBuiltIn(string token)
        {
            return Array.IndexOf(Words, token) >= 0;
        }
    }
}
