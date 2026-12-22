// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace OoT26
{
    // A split name prepared for matching
    public sealed class PreparedName
    {
        public PreparedName(string letters, bool[] starts)
        {
            Letters = letters;
            Starts = starts;
        }

        public string Letters { get; private set; }   // letters and digits like Norm
        public bool[] Starts { get; private set; }    // true where a word starts
    }

    // Text handling for split names, rule words and category names (ported from the .asl script)
    public static class SplitNames
    {
        // Lower case letters and digits only, umlauts without dots
        public static string Norm(string text)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in text.ToLowerInvariant())
            {
                if (c == '\u00e4') sb.Append('a');
                else if (c == '\u00f6') sb.Append('o');
                else if (c == '\u00fc') sb.Append('u');
                else if (c == '\u00df') sb.Append("ss");
                else if (char.IsLetterOrDigit(c)) sb.Append(c);
            }
            return sb.ToString();
        }

        // Smallest number of typos (edits) between a key and any part of the text
        public static int TypoDistance(string key, string text)
        {
            int[] before = new int[text.Length + 1];
            int[] now = new int[text.Length + 1];
            for (int row = 1; row <= key.Length; row++)
            {
                now[0] = row;
                for (int col = 1; col <= text.Length; col++)
                {
                    int cost = key[row - 1] == text[col - 1] ? 0 : 1;
                    now[col] = Math.Min(before[col - 1] + cost, Math.Min(before[col] + 1, now[col - 1] + 1));
                }
                int[] swap = before;
                before = now;
                now = swap;
            }
            int smallest = key.Length;
            for (int col = 0; col < before.Length; col++) smallest = Math.Min(smallest, before[col]);
            return smallest;
        }

        // Without the "-" and "{Section}" of subsplits and without text in brackets like "(Minuet)".
        // A word starts after a space or other sign, at a capital letter after a small one ("FairyBow")
        // and where letters and digits meet.
        public static PreparedName Prepare(string raw)
        {
            string body = raw.Trim();
            if (body.StartsWith("-")) body = body.Substring(1);
            if (body.StartsWith("{") && body.IndexOf("}") > 0) body = body.Substring(body.IndexOf("}") + 1);
            string outside = Regex.Replace(body, @"\([^)]*\)?|\[[^\]]*\]?", " ");
            if (Norm(outside) == "") outside = body;
            var letters = new StringBuilder();
            var starts = new List<bool>();
            char previous = ' ';
            bool inWord = false;
            foreach (char ch in outside)
            {
                string add = Norm(ch.ToString());
                if (add == "")
                {
                    inWord = false;
                    continue;
                }
                bool begins = !inWord || (char.IsLower(previous) && char.IsUpper(ch)) || (char.IsLetter(previous) != char.IsLetter(ch));
                for (int a = 0; a < add.Length; a++)
                {
                    letters.Append(add[a]);
                    starts.Add(begins && a == 0);
                }
                previous = ch;
                inWord = true;
            }
            return new PreparedName(letters.ToString(), starts.ToArray());
        }

        // How well a word of a rule fits a prepared split name: 0 = not at all, else 100 and more (longer words and
        // fewer typos fit better, a word that is nearly the whole name a bit more). Words with up to 4 letters must
        // be found without typos at the start of a word ("bow" fits "Fairy Bow", not "Elbow")
        public static int FitScore(string word, PreparedName name)
        {
            string letters = name.Letters;
            int whole = letters.Length <= word.Length + 1 ? 3 : 0;
            if (word.Length < 5)
            {
                for (int at = letters.IndexOf(word, StringComparison.Ordinal); at >= 0;
                    at = letters.IndexOf(word, at + 1, StringComparison.Ordinal))
                    if (name.Starts[at]) return 100 + 2 * word.Length + whole;
                return 0;
            }
            int typos = TypoDistance(word, letters);
            if (typos > (word.Length >= 8 ? 2 : 1)) return 0;
            return 100 + 2 * word.Length - 3 * typos + whole;
        }

        // Words of a category name in a fixed order, without "all": "Any% Glitchless" and "Glitchless Any%"
        // give the same, "All Child Dungeons" fits child-dungeons
        public static string CategoryWords(string text)
        {
            var wordList = new List<string>();
            var wordText = new StringBuilder();
            foreach (char letter in text + " ")
            {
                if (char.IsLetterOrDigit(letter))
                {
                    wordText.Append(letter);
                    continue;
                }
                string oneWord = Norm(wordText.ToString());
                wordText.Length = 0;
                if (oneWord != "" && oneWord != "all") wordList.Add(oneWord);
            }
            wordList.Sort(StringComparer.Ordinal);
            return string.Join(" ", wordList.ToArray());
        }
    }
}
