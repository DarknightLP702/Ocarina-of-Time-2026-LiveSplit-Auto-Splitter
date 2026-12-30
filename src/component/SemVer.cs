// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;

namespace OoT26
{
    // A version like "3.3.0" or "3.3.0-rc.2", in the order of semantic versioning. One exception: the words of the test
    // versions count dev < alpha < beta < rc, not by the alphabet. Any other word is before them
    public sealed class SemVer : IComparable<SemVer>
    {
        private static readonly string[] words = { "dev", "alpha", "beta", "rc" };
        private readonly string[] early;   // the parts after "-", none = a full version

        private SemVer(Version core, string[] early)
        {
            Core = core;
            this.early = early;
        }

        public Version Core { get; private set; }
        public bool Early { get { return early.Length > 0; } }

        // "v3.4.0" and "3.4.0". null = no version
        public static SemVer Parse(string text)
        {
            Match match = Regex.Match(text ?? "", @"^[vV]?([0-9]{1,6}\.[0-9]{1,6}\.[0-9]{1,6})(?:-([0-9A-Za-z\-]+(?:\.[0-9A-Za-z\-]+)*))?\z");
            if (!match.Success) return null;
            return new SemVer(new Version(match.Groups[1].Value), match.Groups[2].Success ? match.Groups[2].Value.Split('.') : new string[0]);
        }

        // The version of a DLL file, which is not loaded. The assembly version has only the three numbers; the full one is the
        // product version of the file. 3.2.0 and older have none: then the three numbers. Throws if it is no assembly
        public static SemVer OfDll(string file)
        {
            Version numbers = AssemblyName.GetAssemblyName(file).Version;
            var core = new Version(numbers.Major, numbers.Minor, numbers.Build);
            SemVer full = Parse(FileVersionInfo.GetVersionInfo(file).ProductVersion);
            return full != null && full.Core == core ? full : new SemVer(core, new string[0]);
        }

        public int CompareTo(SemVer other)
        {
            if (other == null) return 1;
            int order = Core.CompareTo(other.Core);
            if (order != 0) return order;
            if (early.Length == 0 || other.early.Length == 0) return other.early.Length.CompareTo(early.Length);   // the full one wins
            for (int i = 0; i < Math.Min(early.Length, other.early.Length); i++)
            {
                order = Part(early[i], other.early[i]);
                if (order != 0) return order;
            }
            return early.Length.CompareTo(other.early.Length);
        }

        // Numbers by their value and before words
        private static int Part(string a, string b)
        {
            long x, y;
            bool number = long.TryParse(a, out x), other = long.TryParse(b, out y);
            if (number && other) return x.CompareTo(y);
            if (number || other) return number ? -1 : 1;
            int rank = Array.IndexOf(words, a.ToLowerInvariant()).CompareTo(Array.IndexOf(words, b.ToLowerInvariant()));
            return rank != 0 ? rank : Math.Sign(string.CompareOrdinal(a, b));
        }

        public override string ToString() { return Core + (Early ? "-" + string.Join(".", early) : ""); }
    }
}
