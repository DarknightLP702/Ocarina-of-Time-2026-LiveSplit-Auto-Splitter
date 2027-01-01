// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;

namespace OoT26
{
    // The chosen rule file and the rule of every split
    public sealed class Choice
    {
        public Choice(RuleSet set, Rule[] rules)
        {
            Set = set;
            Rules = rules;
        }

        public RuleSet Set { get; private set; }     // null = no rule file fits
        public Rule[] Rules { get; private set; }    // one per split, null = split manually
    }

    // Picks the rule file of a run and gives every split its rule (ported from the .asl script)
    public static class RuleChooser
    {
        // Every rule is used once. Keys like @3 fit the third split regardless of its name. The other rules are
        // matched in the order of the rule file (the order of the route), so a name that fits two rules gets the
        // one that fits its place. Splits in another order still get a rule that is left over, if their name fits
        // no rule that is already used.
        // Words with "?" are left out while the rule file is chosen (choosing = true): other categories use the name too
        public static Rule[] MapRules(IList<Rule> rules, IList<string> names, bool choosing = false)
        {
            int splitCount = names.Count, ruleCount = rules.Count;
            int[] map = new int[splitCount];
            for (int s = 0; s < splitCount; s++) map[s] = -1;
            bool[] used = new bool[ruleCount];

            for (int s = 0; s < splitCount; s++)
                for (int r = 0; r < ruleCount; r++)
                {
                    if (used[r] || map[s] != -1) continue;
                    foreach (string key in rules[r].Keys)
                    {
                        if (key == "@" + (s + 1))
                        {
                            map[s] = r;
                            used[r] = true;
                            break;
                        }
                    }
                }

            // How well every rule fits every split (0 = not at all, or a word with "-" is in the name)
            int[,] fit = new int[splitCount, ruleCount];
            for (int s = 0; s < splitCount; s++)
            {
                if (map[s] != -1) continue;
                PreparedName name = SplitNames.Prepare(names[s]);
                for (int r = 0; r < ruleCount; r++)
                {
                    if (used[r]) continue;
                    bool excluded = false;
                    int best = 0;
                    foreach (string key in rules[r].Keys)
                    {
                        if (key == "" || key.StartsWith("@")) continue;
                        if (key.StartsWith("-"))
                        {
                            if (key.Length > 1 && name.Letters.Contains(key.Substring(1))) excluded = true;
                            continue;
                        }
                        bool shared = key.StartsWith("?");
                        if (key == "?" || (shared && choosing)) continue;
                        best = Math.Max(best, SplitNames.FitScore(shared ? key.Substring(1) : key, name));
                    }
                    fit[s, r] = excluded ? 0 : best;
                }
            }

            // Best assignment in the order of the rules: most splits with a rule, then the best fitting words
            int[,] total = new int[splitCount + 1, ruleCount + 1];
            for (int s = 1; s <= splitCount; s++)
                for (int r = 1; r <= ruleCount; r++)
                {
                    int value = Math.Max(total[s - 1, r], total[s, r - 1]);
                    if (fit[s - 1, r - 1] > 0) value = Math.Max(value, total[s - 1, r - 1] + fit[s - 1, r - 1]);
                    total[s, r] = value;
                }
            for (int s = splitCount, r = ruleCount; s > 0 && r > 0; )
            {
                if (fit[s - 1, r - 1] > 0 && total[s, r] == total[s - 1, r - 1] + fit[s - 1, r - 1])
                {
                    map[s - 1] = r - 1;
                    used[r - 1] = true;
                    s--;
                    r--;
                }
                else if (total[s, r] == total[s - 1, r]) s--;
                else r--;
            }

            // Splits in another order than the rules: they may take a rule that is left over, unless their name
            // also fits a rule that is already used (then the order decided, the other meaning is meant)
            for (int s = 0; s < splitCount; s++)
            {
                if (map[s] != -1) continue;
                int pick = -1;
                bool taken = false;
                for (int r = 0; r < ruleCount; r++)
                {
                    if (fit[s, r] <= 0) continue;
                    if (used[r]) taken = true;
                    else if (pick < 0 || fit[s, r] > fit[s, pick]) pick = r;
                }
                if (pick >= 0 && !taken)
                {
                    map[s] = pick;
                    used[pick] = true;
                }
            }

            var result = new Rule[splitCount];
            for (int s = 0; s < splitCount; s++)
                if (map[s] >= 0) result[s] = rules[map[s]];
            return result;
        }

        // 1. the Run Category names a category and route ("Any% Forest Escape") -> that file
        // 2. the Run Category names a category -> its routes: the route value if one fits, else the best file
        // 3. no Run Category fits -> the best file, if at least two thirds and five of the split names fit
        // 4. else splits.txt
        // Best file: most split names fit, then the higher share of its own rules, then the standard route
        public static Choice Choose(IList<RuleSet> sets, string category, IList<string> names, string route, ILog log)
        {
            category = category ?? "";
            route = route ?? "";
            RuleSet general = null;
            foreach (RuleSet set in sets)
                if (general == null && set.IsGeneral) general = set;
            RuleSet chosen = null;
            string how = "";
            string wanted = SplitNames.Norm(category);
            string wantedWords = SplitNames.CategoryWords(category);
            var fits = new FitCounter(names);

            // 1. Category and route in the Run Category, words in any order
            if (wantedWords != "")
            {
                foreach (RuleSet set in sets)
                {
                    if (chosen != null || set.IsGeneral || set.Route == "") continue;
                    if (SplitNames.CategoryWords(set.Category + " " + set.Route.Replace('-', ' ')) == wantedWords)
                    {
                        chosen = set;
                        how = "Run Category \"" + category + "\", route " + set.Route;
                    }
                }
            }

            // 2. The category: first the same name or the same words in another order, then names with one typo
            var candidates = new List<RuleSet>();
            for (int pass = 0; pass < 2 && chosen == null && candidates.Count == 0 && wanted != ""; pass++)
            {
                foreach (RuleSet set in sets)
                {
                    if (set.IsGeneral) continue;
                    string have = SplitNames.Norm(set.Category);
                    bool match = pass == 0
                        ? have == wanted || (wantedWords != "" && SplitNames.CategoryWords(set.Category) == wantedWords)
                        : have.Length >= 5 && Math.Abs(have.Length - wanted.Length) <= 1
                            && SplitNames.TypoDistance(have, wanted) <= 1;
                    if (match) candidates.Add(set);
                }
            }
            if (chosen == null && candidates.Count == 1)
            {
                chosen = candidates[0];
                how = "Run Category \"" + category + "\"";
            }
            else if (chosen == null && candidates.Count > 1)
            {
                if (route != "")
                {
                    string wantedRoute = SplitNames.Norm(route);
                    foreach (RuleSet set in candidates)
                        if (chosen == null && (SplitNames.Norm(set.Route) == wantedRoute
                            || (set.Route == "" && (wantedRoute == "standard" || wantedRoute == "default"))))
                            chosen = set;
                    if (chosen != null) how = "Run Category \"" + category + "\", route variable \"" + route + "\"";
                    else log.Write("Route \"" + route + "\" not found for this category, the best fitting route is used");
                }
                if (chosen == null)
                {
                    foreach (RuleSet set in candidates)
                        if (fits.Better(set, chosen)) chosen = set;
                    how = "Run Category \"" + category + "\", "
                        + (chosen.Route == "" ? "standard route" : "route " + chosen.Route)
                        + ", " + fits.Count(chosen) + " of " + names.Count + " split names fit";
                }
            }

            // 3. By the split names alone
            if (chosen == null)
            {
                RuleSet best = null;
                foreach (RuleSet set in sets)
                    if (!set.IsGeneral && fits.Count(set) > 0 && fits.Better(set, best)) best = set;
                if (best != null && fits.Count(best) >= 5 && fits.Count(best) * 3 >= names.Count * 2)
                {
                    chosen = best;
                    how = fits.Count(best) + " of " + names.Count + " split names fit";
                }
            }
            if (chosen == null)
            {
                chosen = general;
                how = "no category file fits";
            }

            if (chosen == null) log.Write("No rule file fits: no automatic splits");
            else log.Write("Rules: " + chosen.Name + " (" + how + ")"
                + (chosen != general && general != null ? ", splits.txt is not used" : ""));
            return new Choice(chosen, MapRules(chosen == null ? new List<Rule>() : chosen.Rules, names));
        }

        // How many split names each file fits, counted once when needed
        private sealed class FitCounter
        {
            private readonly IList<string> names;
            private readonly Dictionary<RuleSet, int> counts = new Dictionary<RuleSet, int>();

            public FitCounter(IList<string> names)
            {
                this.names = names;
            }

            public int Count(RuleSet set)
            {
                int count;
                if (counts.TryGetValue(set, out count)) return count;
                foreach (Rule rule in MapRules(set.Rules, names, true))
                    if (rule != null) count++;
                counts[set] = count;
                return count;
            }

            // a is better than b: more names fit, then a higher share of its own rules, then the standard route
            public bool Better(RuleSet a, RuleSet b)
            {
                if (b == null) return true;
                if (Count(a) != Count(b)) return Count(a) > Count(b);
                long shareA = (long)Count(a) * Math.Max(1, b.Rules.Count);
                long shareB = (long)Count(b) * Math.Max(1, a.Rules.Count);
                if (shareA != shareB) return shareA > shareB;
                return a.Route == "" && b.Route != "";
            }
        }
    }
}
