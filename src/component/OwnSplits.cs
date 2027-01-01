// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;

namespace OoT26
{
    // How well the pictures of a split fit at the moment, for the tab "My splits"
    public sealed class Likeness
    {
        public string Split = "";
        public double Value, Needs;   // of the picture that is nearest to its limit
        public bool Fits { get { return Needs > 0 && Value >= Needs; } }
    }

    // Splits the user made in the tab "My splits": pictures and rules in oot26_own. A rule there counts for the split with exactly
    // this name, in every category, instead of the shipped one. All other splits keep their rules
    public static class OwnSplits
    {
        public const string FileName = "my-splits.txt";
        private const string Prefix = "my_";
        private static readonly Size Kept = new Size(834, 469);   // compared is much smaller, but the user wants to see something

        private static string FileOf(string dataFolder)
        {
            string own = OwnFolder.Of(dataFolder);
            return own == "" ? "" : Path.Combine(own, FileName);
        }

        // null = there are none
        public static RuleSet Load(string dataFolder, ILog log)
        {
            string file = FileOf(dataFolder);
            if (file == "" || !File.Exists(file)) return null;
            try { return RuleSet.Parse(OwnFolder.Name + "/" + FileName, File.ReadAllLines(file), log); }
            catch (Exception e)
            {
                log.Write(OwnFolder.Name + "/" + FileName + " could not be read: " + e.GetType().Name);
                return null;
            }
        }

        // The own rule of a split, null = none
        public static Rule RuleOf(RuleSet own, string split)
        {
            string name = SplitNames.Norm(split);
            if (own == null || name == "") return null;
            return own.Rules.FindLast(rule => Array.IndexOf(rule.Keys, name) >= 0);
        }

        // The own rules put into the choice, the shipped rules of the other splits stay as they are
        public static Choice Apply(Choice choice, RuleSet own, IList<string> names, ILog log)
        {
            if (own == null) return choice;
            var rules = (Rule[])choice.Rules.Clone();
            var used = new List<string>();
            for (int i = 0; i < rules.Length; i++)
            {
                Rule rule = RuleOf(own, names[i]);
                if (rule == null) continue;
                rules[i] = rule;
                used.Add(names[i]);
            }
            if (used.Count == 0) return choice;
            log.Write("My splits: " + used.Count + " (" + string.Join(", ", used.ToArray()) + ")");
            if (choice.Set == null) return new Choice(own, rules);
            foreach (KeyValuePair<string, double> pair in own.Thresholds)
            {
                double shipped;
                // Only in lines written by hand: the tab gives every split a picture of its own
                if (choice.Set.Thresholds.TryGetValue(pair.Key, out shipped) && shipped != pair.Value)
                    log.Write(string.Format(CultureInfo.InvariantCulture, "My splits: {0} counts from {1:0.00} now (before {2:0.00}), in every split with this picture. For one split alone copy the picture under another name",
                        pair.Key, pair.Value, shipped));
                choice.Set.Thresholds[pair.Key] = pair.Value;
            }
            foreach (KeyValuePair<string, double> pair in own.Edges) choice.Set.Edges[pair.Key] = pair.Value;
            return new Choice(choice.Set, rules);
        }

        // "Enter Royal Tomb" -> my_enterroyaltomb, "" = no letters in it
        public static string PictureOf(string split)
        {
            string name = SplitNames.Norm(split);
            return name == "" ? "" : Prefix + name;
        }

        // Black, white or one colour: that comes all the time in the game
        public static bool IsPlain(Bitmap picture, RectangleF part)
        {
            using (Bitmap cut = Cut(picture, part))
            {
                SmallPicture small = SmallPicture.From(cut);
                double sum = 0, squares = 0;
                int count = 0;
                for (int i = 0; i < SmallPicture.Pixels; i++)
                {
                    if (!small.IsSolid(i)) continue;
                    double light = (small.Red(i) + small.Green(i) + small.Blue(i)) / 3.0;
                    sum += light;
                    squares += light * light;
                    count++;
                }
                return count < 60 || Math.Sqrt(Math.Max(0, squares / count - sum / count * sum / count)) < 6;
            }
        }

        // The picture as it is saved: transparent where the user did not mark it. "part": shares of the picture, 0..1
        public static Bitmap Cut(Bitmap picture, RectangleF part)
        {
            var made = new Bitmap(Kept.Width, Kept.Height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(made))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.SetClip(new Rectangle((int)Math.Round(part.X * Kept.Width), (int)Math.Round(part.Y * Kept.Height),
                    (int)Math.Round(part.Width * Kept.Width), (int)Math.Round(part.Height * Kept.Height)));
                g.DrawImage(picture, 0, 0, Kept.Width, Kept.Height);
            }
            return made;
        }

        // The rule line of a split
        public static string Line(string split, double needs, bool atLoading)
        {
            string picture = PictureOf(split) + ":" + needs.ToString("0.00", CultureInfo.InvariantCulture) + "~0.50";
            return SplitNames.Norm(split) + " = " + (atLoading ? "black^, " + picture + "<10 ; " + picture : picture);
        }

        // Writes picture and rule. Another picture of the same split is kept as .old
        public static void Save(string dataFolder, string split, Bitmap picture, RectangleF part, double needs, bool atLoading)
        {
            string name = PictureOf(split);
            if (name == "") throw new ArgumentException("split");
            string file = FileOf(dataFolder), target = Path.Combine(Path.GetDirectoryName(file), name + ".png");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            if (picture != null)
                using (Bitmap cut = Cut(picture, part))
                {
                    cut.Save(target + ".new", ImageFormat.Png);
                    if (File.Exists(target)) File.Copy(target, target + ".old", true);
                    File.Copy(target + ".new", target, true);
                    File.Delete(target + ".new");
                }
            Replace(file, split, Line(split, needs, atLoading));
        }

        // The shipped rule counts again. The picture is kept as .old
        public static void Remove(string dataFolder, string split)
        {
            string file = FileOf(dataFolder), picture = Path.Combine(Path.GetDirectoryName(file), PictureOf(split) + ".png");
            Replace(file, split, null);
            if (!File.Exists(picture)) return;
            File.Copy(picture, picture + ".old", true);
            File.Delete(picture);
        }

        // Only the line of this split changes: the rest can be written by hand
        private static void Replace(string file, string split, string line)
        {
            string name = SplitNames.Norm(split);
            var lines = new List<string>(File.Exists(file) ? File.ReadAllLines(file) : new[] {
                "# Made with the tab \"My splits\" in the settings of the autosplitter. An update does not touch this file.",
                "# Name of the split = picture:likeness it needs. More about rules: docs/rules.md" });
            int at = lines.FindIndex(one => IsLineOf(one, name));
            if (at >= 0) lines.RemoveAll(one => IsLineOf(one, name));
            if (line != null) lines.Insert(at >= 0 ? at : lines.Count, line);
            File.WriteAllLines(file + ".new", lines.ToArray(), new UTF8Encoding(false));
            File.Copy(file + ".new", file, true);
            File.Delete(file + ".new");
        }

        private static bool IsLineOf(string line, string name)
        {
            int eq = line.IndexOf('=');
            return eq > 0 && !line.TrimStart().StartsWith("#") && SplitNames.Norm(line.Substring(0, eq)) == name;
        }

        // The shipped picture that a new one looks like, "" = none: such a split could come at the wrong place
        public static string Double(string dataFolder, string split, Bitmap picture, RectangleF part, double needs)
        {
            SmallPicture made;
            using (Bitmap cut = Cut(picture, part)) made = SmallPicture.From(cut);
            string found = "";
            double best = needs;
            foreach (string file in Directory.GetFiles(dataFolder, "*.png"))
            {
                try
                {
                    // Pictures of only the item are empty around it
                    SmallPicture other = SmallPicture.FromFile(file);
                    if (!other.IsWhole) continue;
                    double value = made.Compare(other);
                    if (value < best || made.CompareEdges(other) < 0.5) continue;
                    best = value;
                    found = Path.GetFileNameWithoutExtension(file);
                }
                catch (Exception) { }   // a damaged one is said elsewhere
            }
            return found;
        }
    }
}
