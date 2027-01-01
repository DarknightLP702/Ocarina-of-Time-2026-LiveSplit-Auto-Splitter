// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;

namespace OoT26
{
    // The reference pictures of the data folder, with the ones of all languages, and how well they fit a frame.
    // Pictures with text are in a folder per language (oot26_images\en, \de, \fr ...) under the same name; English is
    // the main one. All languages are compared and the best one counts
    public sealed class PictureStore
    {
        public const string GameOver = "GameOver", StartButton = "start";
        public const string Intro = "introown";        // the beginning of the intro, see IntroStart

        private sealed class Entry
        {
            public string Language;   // for the log, "" = picture without text
            public SmallPicture Picture;
            public string File;
        }

        private sealed class LanguageFolder
        {
            public string Folder;     // "es-419"
            public string Language;   // "Spanish (es-419)"
        }

        // Pictures that are only compared in one area, measured in a 1669x933 picture (why: see refAreas in the script)
        private static readonly Dictionary<string, Rectangle> areas =
            new Dictionary<string, Rectangle>(StringComparer.OrdinalIgnoreCase)
        {
            { GameOver, new Rectangle(420, 260, 835, 200) },
            { StartButton, new Rectangle(680, 525, 310, 82) },
            { "graveyardbanner", new Rectangle(40, 745, 500, 116) },
            { "graveyardbannerbig", new Rectangle(634, 740, 400, 90) },
            { "firetemplebannerbig", new Rectangle(609, 734, 461, 95) },
            { "boleroglow", new Rectangle(680, 300, 360, 300) },
            { "bolerofairy", new Rectangle(600, 60, 500, 560) },
            { "requiemglow", new Rectangle(680, 300, 360, 300) },
            { "loadingtriforce", new Rectangle(1570, 840, 80, 60) },
            { "forestescapeexit", new Rectangle(460, 0, 1209, 780) },
            { "dinsfireown2", new Rectangle(600, 0, 470, 560) },
            { "faroreswindown2", new Rectangle(600, 0, 470, 560) },
            { "rutoletterown", new Rectangle(600, 100, 470, 520) }
        };

        // Only these folders count. "es-419" or "pt_br" count as their first part
        private static readonly Dictionary<string, string> languageNames =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "en", "English" }, { "de", "German" }, { "fr", "French" }, { "es", "Spanish" }, { "it", "Italian" },
            { "nl", "Dutch" }, { "pt", "Portuguese" }, { "ru", "Russian" }, { "ja", "Japanese" }, { "zh", "Chinese" },
            { "ko", "Korean" }, { "pl", "Polish" }, { "th", "Thai" }
        };

        // Picture name -> its pictures, the main one first
        private readonly Dictionary<string, List<Entry>> pictures =
            new Dictionary<string, List<Entry>>(StringComparer.OrdinalIgnoreCase);
        private readonly string folder;
        private readonly string ownFolder;   // "" = none
        private readonly List<string> ownPictures = new List<string>();
        private readonly ILog log;
        private readonly HashSet<string> missing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public PictureStore(string folder, IEnumerable<string> names, ILog log)
        {
            this.folder = folder;
            this.log = log;
            string own = OwnFolder.Of(folder);
            ownFolder = own != "" && Directory.Exists(own) ? own : "";
            Language = "";

            List<LanguageFolder> languages = FindLanguages();
            var fromLanguages = new List<string>();   // for the log
            foreach (string name in names) Load(name, languages, fromLanguages);
            if (!pictures.ContainsKey(GameOver)) Load(GameOver, languages, fromLanguages);
            if (!pictures.ContainsKey(StartButton)) Load(StartButton, languages, fromLanguages);
            if (!pictures.ContainsKey(Intro)) Load("IntroOwn", languages, fromLanguages);

            var known = new List<string>();
            foreach (LanguageFolder language in languages) known.Add(language.Language);
            if (!known.Contains("German")) known.Insert(0, "German");
            log.Write("Game text: automatic (" + string.Join(" / ", known.ToArray()) + "), pictures in language folders: "
                + (fromLanguages.Count == 0 ? "none" : string.Join(", ", fromLanguages.ToArray())));
        }

        public int Count { get { return pictures.Count; } }
        public string Language { get; private set; }   // last recognised game language, "" = none yet
        public int MissingCount { get { return missing.Count; } }   // pictures not found, each counted once (setup check)
        public IList<string> OwnPictures { get { return ownPictures; } }   // taken from the own folder, "en/start"

        // The files of a picture in all languages, the main one first: { language, file }
        public List<KeyValuePair<string, string>> Files(string name)
        {
            var files = new List<KeyValuePair<string, string>>();
            List<Entry> entries;
            if (pictures.TryGetValue(name, out entries))
                foreach (Entry entry in entries) files.Add(new KeyValuePair<string, string>(entry.Language, entry.File));
            return files;
        }

        // The areas these pictures are compared in, without those that need the whole picture
        public List<Rectangle> Areas(IEnumerable<string> names)
        {
            var found = new List<Rectangle>();
            Rectangle area;
            foreach (string name in names)
                if (pictures.ContainsKey(name) && areas.TryGetValue(name, out area) && !found.Contains(area)) found.Add(area);
            return found;
        }

        public bool Contains(string name)
        {
            return pictures.ContainsKey(name);
        }

        // "de", "es-419", "pt_br" ...
        public static bool IsLanguageFolder(string name)
        {
            return languageNames.ContainsKey(name.Split('-', '_')[0]);
        }

        // The Start button, the letterings and every area name (*Banner, *BannerBig)
        public static bool IsTextPicture(string name)
        {
            string lower = name.ToLowerInvariant();
            if (lower.StartsWith("my_")) return false;   // made by the user, see OwnSplits
            return lower == "start" || lower == "gameover" || lower == "titleconfirm" || lower.EndsWith("banner")
                || lower.EndsWith("bannerbig");
        }

        // How well a picture fits the frame (or its area of the frame), 0..1. The best language counts; one that fits
        // clearly better than the main picture (or the other way round) is noted as the game language
        // "edges": so well the edges must fit too, 0 = they do not matter. When they do not, the value stays below "needed" by the same share
        public double Score(string name, Frame frame, double needed, double edges = 0)
        {
            List<Entry> entries;
            if (!pictures.TryGetValue(name, out entries)) return 0.0;
            Rectangle area;
            SmallPicture live = areas.TryGetValue(name, out area) ? frame.Part(area) : frame.Whole;
            if (live == null) return 0.0;

            double main = Fit(entries[0].Picture, live, needed, edges);
            if (entries.Count == 1) return main;
            double other = -1;
            string otherLanguage = "";
            for (int i = 1; i < entries.Count; i++)
            {
                double value = Fit(entries[i].Picture, live, needed, edges);
                if (value <= other) continue;
                other = value;
                otherLanguage = entries[i].Language;
            }
            NoteLanguage(entries[0].Language, main, otherLanguage, other, needed);
            return Math.Max(main, other);
        }

        private static double Fit(SmallPicture picture, SmallPicture live, double needed, double edges)
        {
            double value = picture.Compare(live);
            // Far away from the threshold the edges are not needed to know that it does not fit
            return edges <= 0 || value < needed ? value : Math.Min(value, needed * picture.CompareEdges(live) / edges);
        }

        // The game language is the one that fits clearly better than the best of the others
        public void NoteLanguage(string mainLanguage, double main, string otherLanguage, double other, double needed)
        {
            string language = other >= needed && other > main + 0.05 ? otherLanguage
                : main >= needed && main > other + 0.05 ? mainLanguage : "";
            if (language == "" || language == Language) return;
            Language = language;
            log.Write("Game language recognised: " + language);
        }

        // Language folders next to the pictures: English, German, then by name
        private List<LanguageFolder> FindLanguages()
        {
            var found = new List<LanguageFolder>();
            if (!Directory.Exists(folder)) return found;
            var paths = new List<string>();   // names of the folders
            foreach (string path in Directory.GetDirectories(folder)) paths.Add(Path.GetFileName(path));
            try
            {
                if (ownFolder != "")
                    foreach (string path in Directory.GetDirectories(ownFolder))
                    {
                        string own = Path.GetFileName(path);
                        if (!paths.Exists(have => have.Equals(own, StringComparison.OrdinalIgnoreCase))) paths.Add(own);
                    }
            }
            catch (Exception e) { log.Write(OwnFolder.Name + " could not be read: " + e.GetType().Name); }
            paths.Sort(StringComparer.OrdinalIgnoreCase);
            int front = 0;
            foreach (string first in new string[] { "en", "de", null })
                foreach (string name in paths)
                {
                    string main = name.Split('-', '_')[0], language;
                    bool isFirst = name.Equals("en", StringComparison.OrdinalIgnoreCase)
                        || name.Equals("de", StringComparison.OrdinalIgnoreCase);
                    if (first == null ? isFirst : !name.Equals(first, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!languageNames.TryGetValue(main, out language)) continue;
                    if (main != name) language += " (" + name + ")";
                    found.Insert(front++, new LanguageFolder { Folder = name, Language = language });
                }
            return found;
        }

        private void Load(string name, List<LanguageFolder> languages, List<string> fromLanguages)
        {
            // A wrong rule line can give a name no file can have: missing, the others still load
            if (name.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                missing.Add(name);
                log.Write("Missing image: " + name + ".png");
                return;
            }
            bool text = IsTextPicture(name);
            var entries = new List<Entry>();
            if (!text) Add(entries, name, "");
            // Before 2.9.0 the German pictures were next to the language folders: used where de\ has none
            bool oldGerman = text && !File.Exists(Path.Combine(folder, "de", name + ".png"))
                && !(ownFolder != "" && File.Exists(Path.Combine(ownFolder, "de", name + ".png")));
            bool englishFirst = languages.Count > 0 && languages[0].Folder.Equals("en", StringComparison.OrdinalIgnoreCase);
            if (oldGerman && !englishFirst && Add(entries, name, "German")) fromLanguages.Add(name);
            for (int i = 0; i < languages.Count; i++)
            {
                if (Add(entries, Path.Combine(languages[i].Folder, name), languages[i].Language))
                    fromLanguages.Add(languages[i].Folder + "/" + name);
                if (i == 0 && oldGerman && englishFirst && Add(entries, name, "German")) fromLanguages.Add(name);
            }
            if (entries.Count > 0) pictures[name] = entries;
            else
            {
                missing.Add(name);
                log.Write("Missing image: " + name + ".png" + (text ? " (in no language folder)" : ""));
            }
        }

        // The picture of the own folder, else the one of the data folder
        private bool Add(List<Entry> entries, string name, string language)
        {
            if (ownFolder != "" && AddFile(entries, ownFolder, name, language, OwnFolder.Name + "/"))
            {
                ownPictures.Add(name.Replace('\\', '/'));
                return true;
            }
            return AddFile(entries, folder, name, language, "");
        }

        private bool AddFile(List<Entry> entries, string from, string name, string language, string shown)
        {
            string file = Path.Combine(from, name + ".png");
            if (!File.Exists(file)) return false;
            // One bad picture must not stop everything, only its own splits
            try { entries.Add(new Entry { Language = language, Picture = SmallPicture.FromFile(file), File = file }); }
            catch (Exception e)
            {
                log.Write("Image could not be read: " + shown + name + ".png (" + e.GetType().Name + ")");
                return false;
            }
            return true;
        }
    }
}
