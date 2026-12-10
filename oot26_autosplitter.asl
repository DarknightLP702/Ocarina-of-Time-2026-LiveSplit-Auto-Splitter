// OoT26 Autosplitter, version 2.0.1 - split rules from splits.txt + automatic timer start
// Data folder "oot26_images" next to this .asl file:
//   log.txt          messages (no file paths, restarted on every load)
//   log_previous.txt last log with detection data from an earlier load
//   region.txt       game picture on screen: x,y,width,height
//   _current.png     preview image, only saved while enabled in the script settings
//   splits.txt       which split uses which images (rules matched by split name, typos are tolerated)
//   *.png            reference images used by splits.txt
//   start.png        Start button crop; starts the timer when shown
//   GameOver.png     "GAME OVER" lettering; pauses the splits so a death is not counted as loading zone
//   FriedhofBanner.png  "Friedhof" area name, compared only in the lower left corner
//   TitleConfirm.png    "back to the title screen" dialog; starts a rule over
//   en\*.png         English versions of pictures with text; German and English are recognised automatically
// Privacy: nothing is captured until region.txt is set, and nothing is sent anywhere.
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only (see LICENSE). The pictures are not covered.

state("LiveSplit") {}

startup
{
    settings.Add("preview", false, "Save preview image _current.png (for setup only)");
    settings.Add("debug", false, "Debug mode: log start button, Game Over and brightness values every second");
    settings.Add("english", false, "English game text only (off: German and English are recognised automatically)");
    settings.Add("autoreset", false, "Reset the timer 10 seconds after a finished run");
    settings.Add("background", true, "Check the pictures in an own thread (recommended: no missed splits while LiveSplit is busy)");

    string version = "2.0.1";   // used for the log and the backup folder

    // Folder of this .asl file: ask the LiveSplit layout for the script path
    string baseDir = null;
    string lookupError = "";
    try
    {
        dynamic state = timer;
        System.Type xmlType = System.Type.GetType(
            "System.Xml.XmlDocument, System.Xml, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089");
        foreach (dynamic component in state.Layout.Components)
        {
            if (component.GetType().Name != "ASLComponent") continue;
            dynamic document = System.Activator.CreateInstance(xmlType);
            dynamic node = component.GetSettings(document);
            dynamic entry = node["ScriptPath"];
            string scriptPath = entry.InnerText;
            if (System.IO.Path.GetFileName(scriptPath).ToLowerInvariant().StartsWith("oot26"))
                baseDir = System.IO.Path.GetDirectoryName(scriptPath);
        }
    }
    catch (Exception e) { lookupError = e.GetType().Name; }

    bool found = baseDir != null;
    // Fallback if the path cannot be determined: next to LiveSplit.exe
    if (!found)
        baseDir = System.IO.Path.GetDirectoryName(System.Windows.Forms.Application.ExecutablePath);
    string folder = System.IO.Path.Combine(baseDir, "oot26_images");
    System.IO.Directory.CreateDirectory(folder);

    // Backup of images and settings in oot26_backup/<version>, so extracting a newer release over this
    // folder does not lose your own files. A differing earlier backup file is kept as *.old
    string backupNote = null;
    if (found)
    {
        try
        {
            string backup = System.IO.Path.Combine(System.IO.Path.Combine(baseDir, "oot26_backup"), "v" + version);
            System.IO.Directory.CreateDirectory(backup);
            int copied = 0;
            var files = new System.Collections.Generic.List<string>(System.IO.Directory.GetFiles(folder));
            string englishFolder = System.IO.Path.Combine(folder, "en");
            if (System.IO.Directory.Exists(englishFolder)) files.AddRange(System.IO.Directory.GetFiles(englishFolder));
            foreach (string file in files)
            {
                string name = System.IO.Path.GetFileName(file);
                string lower = name.ToLowerInvariant();
                if (lower.StartsWith("_") || lower.StartsWith("log")) continue;
                if (!lower.EndsWith(".png") && lower != "splits.txt" && lower != "region.txt") continue;
                string target = System.IO.Path.Combine(backup, file.Substring(folder.Length + 1));
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target));
                if (System.IO.File.Exists(target))
                {
                    if (Convert.ToBase64String(System.IO.File.ReadAllBytes(target))
                        == Convert.ToBase64String(System.IO.File.ReadAllBytes(file))) continue;
                    System.IO.File.Copy(target, target + ".old", true);
                }
                System.IO.File.Copy(file, target, true);
                copied++;
            }
            backupNote = "Backup in oot26_backup/v" + version + ": " + copied + " file(s) updated";
        }
        catch (Exception e) { backupNote = "Backup failed: " + e.GetType().Name; }
    }

    // Keep the last log that contains detection data, so a reload after a run does not lose it
    try
    {
        string oldLog = System.IO.Path.Combine(folder, "log.txt");
        if (System.IO.File.Exists(oldLog) && System.IO.File.ReadAllText(oldLog).Contains(", step "))
            System.IO.File.Copy(oldLog, System.IO.Path.Combine(folder, "log_previous.txt"), true);
    }
    catch (Exception) { }

    // Start with a clean log and remove any old preview image
    try
    {
        System.IO.File.Delete(System.IO.Path.Combine(folder, "log.txt"));
        System.IO.File.Delete(System.IO.Path.Combine(folder, "_current.png"));
    }
    catch (Exception) { }

    Action<string> log = text =>
    {
        try
        {
            System.IO.File.AppendAllText(System.IO.Path.Combine(folder, "log.txt"),
                DateTime.Now.ToString("HH:mm:ss") + "  " + text + System.Environment.NewLine);
        }
        catch (Exception) { }   // a log file held by another program must not stop the detection
    };
    log("Version " + version + ": script starting");
    log("Data folder: oot26_images");
    if (backupNote != null) log(backupNote);
    if (!found) log("Script path not found, data folder is next to LiveSplit.exe. " + lookupError);

    string areaFile = System.IO.Path.Combine(folder, "region.txt");
    if (!System.IO.File.Exists(areaFile))
    {
        System.IO.File.WriteAllLines(areaFile, new string[] {
            "# Area of the game picture on your screen: x,y,width,height",
            "# Nothing is captured until you add a line without '#'.",
            "# Examples for a 1920x1080 primary monitor, window maximized:",
            "#   Elgato 4K Capture Utility:  125,56,1669,933",
            "#   Lichii:                     114,56,1691,951",
            "#   Fullscreen game:            0,0,1920,1080",
            "#   OBS fullscreen projector on a second 1920x1080 monitor right of the primary: 1920,0,1920,1080",
            ""
        });
    }

    // Check region.txt once and explain problems in the log
    try
    {
        foreach (string raw in System.IO.File.ReadAllLines(areaFile))
        {
            string line = raw.Trim();
            if (line == "" || line.StartsWith("#")) continue;
            string[] p = line.Split(',');
            int x, y, w, h;
            if (p.Length != 4 || !int.TryParse(p[0].Trim(), out x) || !int.TryParse(p[1].Trim(), out y)
                || !int.TryParse(p[2].Trim(), out w) || !int.TryParse(p[3].Trim(), out h) || w <= 0 || h <= 0)
                log("region.txt is invalid: expected x,y,width,height with whole numbers, width and height above 0");
            else
            {
                log(string.Format("Capture region: {0},{1},{2},{3}", x, y, w, h));
                if (!System.Windows.Forms.SystemInformation.VirtualScreen.Contains(new System.Drawing.Rectangle(x, y, w, h)))
                    log("Warning: region.txt reaches outside the screens (or Windows scaling is not 100%): check the preview");
                if (Math.Abs((double)w / h - 16.0 / 9.0) > 0.09)
                    log("Warning: the region is not 16:9, it may include borders: check the preview");
            }
            break;
        }
    }
    catch (Exception e) { log("region.txt could not be checked: " + e.GetType().Name); }

    // region.txt is read again only when the file changes (not ten times a second)
    DateTime areaStamp = DateTime.MinValue;
    System.Drawing.Rectangle captureArea = System.Drawing.Rectangle.Empty;
    Func<System.Drawing.Bitmap> grab = () =>
    {
        DateTime stamp = System.IO.File.GetLastWriteTimeUtc(areaFile);
        if (stamp != areaStamp)
        {
            System.Drawing.Rectangle readArea = System.Drawing.Rectangle.Empty;
            foreach (string raw in System.IO.File.ReadAllLines(areaFile))
            {
                string line = raw.Trim();
                if (line == "" || line.StartsWith("#")) continue;
                string[] p = line.Split(',');
                readArea = new System.Drawing.Rectangle(
                    int.Parse(p[0].Trim()), int.Parse(p[1].Trim()), int.Parse(p[2].Trim()), int.Parse(p[3].Trim()));
                break;
            }
            captureArea = readArea;   // an invalid line throws above: it is read again on the next check
            areaStamp = stamp;
        }
        if (captureArea.IsEmpty) return null;   // not configured: capture nothing
        {
            System.Drawing.Rectangle r = captureArea;
            System.Drawing.Bitmap shot = new System.Drawing.Bitmap(
                r.Width, r.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            try
            {
                using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(shot))
                {
                    g.CopyFromScreen(r.Location, System.Drawing.Point.Empty, r.Size);
                }
            }
            catch (Exception)
            {
                shot.Dispose();   // capture fails ten times a second while the PC is locked: free the memory
                throw;
            }
            return shot;
        }
    };

    // Shrink the image to 64x36, 4 values per pixel: R, G, B, alpha
    Func<System.Drawing.Bitmap, byte[]> shrink = image =>
    {
        byte[] result = new byte[64 * 36 * 4];
        using (System.Drawing.Bitmap small = new System.Drawing.Bitmap(64, 36))
        {
            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(small))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                g.DrawImage(image, 0, 0, 64, 36);
            }
            for (int y = 0; y < 36; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    System.Drawing.Color color = small.GetPixel(x, y);
                    int i = (y * 64 + x) * 4;
                    result[i] = color.R;
                    result[i + 1] = color.G;
                    result[i + 2] = color.B;
                    result[i + 3] = color.A;
                }
            }
        }
        return result;
    };

    // Similarity 0..1: requires matching structure AND similar brightness
    Func<byte[], byte[], double> compare = (reference, live) =>
    {
        double[] sumRef = new double[3];
        double[] sumLive = new double[3];
        double diff = 0;
        double count = 0;
        for (int i = 0; i < reference.Length; i += 4)
        {
            if (reference[i + 3] < 200) continue;   // transparent = ignored
            count++;
            for (int c = 0; c < 3; c++)
            {
                sumRef[c] += reference[i + c];
                sumLive[c] += live[i + c];
                diff += Math.Abs(reference[i + c] - live[i + c]);
            }
        }
        if (count == 0) return 0.0;

        double product = 0;
        double varRef = 0;
        double varLive = 0;
        for (int i = 0; i < reference.Length; i += 4)
        {
            if (reference[i + 3] < 200) continue;
            for (int c = 0; c < 3; c++)
            {
                double a = reference[i + c] - sumRef[c] / count;
                double b = live[i + c] - sumLive[c] / count;
                product += a * b;
                varRef += a * a;
                varLive += b * b;
            }
        }
        if (varRef == 0 || varLive == 0) return 0.0;
        double brightness = 1.0 - diff / (count * 3 * 255);
        return Math.Max(0.0, Math.Min(product / Math.Sqrt(varRef * varLive), brightness));
    };

    // Split rules from splits.txt: words from the split name = steps (image names or "black")
    Func<string, string> norm = text =>
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (char c in text.ToLowerInvariant())
        {
            if (c == '\u00e4') sb.Append('a');
            else if (c == '\u00f6') sb.Append('o');
            else if (c == '\u00fc') sb.Append('u');
            else if (c == '\u00df') sb.Append("ss");
            else if (char.IsLetterOrDigit(c)) sb.Append(c);
        }
        return sb.ToString();
    };
    var ruleKeys = new System.Collections.Generic.List<string[]>();
    var ruleSteps = new System.Collections.Generic.List<string[][]>();
    var ruleLimits = new System.Collections.Generic.List<int[]>();   // seconds per step, 0 = no time limit
    var ruleCancels = new System.Collections.Generic.List<string[]>();   // pictures that start a rule over
    var ruleQuick = new System.Collections.Generic.List<bool[]>();   // true = this step needs only one hit
    var ruleHolds = new System.Collections.Generic.List<double[]>(); // seconds a step must be seen without a break
    var refThreshold = new System.Collections.Generic.Dictionary<string, double>();
    string rulesFile = System.IO.Path.Combine(folder, "splits.txt");
    if (!System.IO.File.Exists(rulesFile))
    {
        log("splits.txt not found: no automatic splits");
    }
    else
    {
        int lineNumber = 0;
        foreach (string ruleLine in System.IO.File.ReadAllLines(rulesFile))
        {
            lineNumber++;
            string rule = ruleLine.Trim();
            if (rule == "" || rule.StartsWith("#")) continue;
            int eq = rule.IndexOf('=');
            if (eq <= 0)
            {
                log("splits.txt line " + lineNumber + " ignored: expected words = steps");
                continue;
            }
            string[] keys = rule.Substring(0, eq).Split('|');
            for (int k = 0; k < keys.Length; k++) keys[k] = keys[k].Trim().StartsWith("@") ? keys[k].Trim() : norm(keys[k]);
            // "steps ! image": seeing one of the images after "!" starts the rule over at step 1
            string[] parts = rule.Substring(eq + 1).Split('!');
            var cancels = new System.Collections.Generic.List<string>();
            for (int c = 1; c < parts.Length; c++)
            {
                string token = parts[c].Trim().ToLowerInvariant();
                double threshold = 0.85;
                int colon = token.IndexOf(':');
                if (colon > 0)
                {
                    double parsed;
                    if (double.TryParse(token.Substring(colon + 1),
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out parsed) && parsed > 0 && parsed <= 1)
                        threshold = parsed;
                    else
                        log("splits.txt line " + lineNumber + ": threshold must be between 0 and 1, using 0.85");
                    token = token.Substring(0, colon);
                }
                if (token == "") continue;
                cancels.Add(token);
                refThreshold[token] = threshold;
            }
            string[] stepTexts = parts[0].Split(',');
            string[][] steps = new string[stepTexts.Length][];
            int[] limits = new int[stepTexts.Length];
            bool[] quick = new bool[stepTexts.Length];
            double[] holds = new double[stepTexts.Length];
            for (int n = 0; n < stepTexts.Length; n++)
            {
                // "step<20": the step must happen within 20 seconds after the step before it
                string stepText = stepTexts[n];
                // "step*1": one matching check is enough (default: two in a row)
                if (stepText.Contains("*1"))
                {
                    quick[n] = true;
                    stepText = stepText.Replace("*1", "");
                }
                // "step>1.5": the step must be seen without a break for at least 1.5 seconds (a short fade does not count)
                var holdMatch = System.Text.RegularExpressions.Regex.Match(stepText, @">\s*([0-9]+(\.[0-9]+)?)");
                if (holdMatch.Success)
                {
                    holds[n] = double.Parse(holdMatch.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                    stepText = stepText.Remove(holdMatch.Index, holdMatch.Length);
                }
                else if (stepText.Contains(">"))
                {
                    log("splits.txt line " + lineNumber + ": minimum time needs seconds after >, ignored");
                    stepText = stepText.Replace(">", "");
                }
                int less = stepText.IndexOf('<');
                if (less >= 0)
                {
                    int seconds;
                    if (n > 0 && int.TryParse(stepText.Substring(less + 1).Trim(), out seconds) && seconds > 0)
                        limits[n] = seconds;
                    else
                        log("splits.txt line " + lineNumber + ": time limit needs whole seconds above 0 and a step before it, ignored");
                    stepText = stepText.Substring(0, less);
                }
                string[] alts = stepText.Split('/');
                for (int m = 0; m < alts.Length; m++)
                {
                    string token = alts[m].Trim().ToLowerInvariant();
                    double threshold = 0.80;
                    int colon = token.IndexOf(':');
                    if (colon > 0)
                    {
                        double parsed;
                        if (double.TryParse(token.Substring(colon + 1),
                            System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out parsed) && parsed > 0 && parsed <= 1)
                            threshold = parsed;
                        else
                            log("splits.txt line " + lineNumber + ": threshold must be between 0 and 1, using 0.80");
                        token = token.Substring(0, colon);
                    }
                    alts[m] = token;
                    if (token == "")
                        log("splits.txt line " + lineNumber + ": empty step, this rule cannot finish");
                    else if (token != "black" && token != "fullblack" && token != "white" && token != "death")
                    {
                        if (refThreshold.ContainsKey(token) && refThreshold[token] != threshold)
                            log("splits.txt line " + lineNumber + ": " + token + " has two thresholds, the last one counts");
                        refThreshold[token] = threshold;
                    }
                }
                steps[n] = alts;
            }
            ruleKeys.Add(keys);
            ruleSteps.Add(steps);
            ruleLimits.Add(limits);
            ruleCancels.Add(cancels.ToArray());
            ruleQuick.Add(quick);
            ruleHolds.Add(holds);
        }
    }

    var refs = new System.Collections.Generic.Dictionary<string, byte[]>();
    foreach (string refName in refThreshold.Keys)
    {
        string refFile = System.IO.Path.Combine(folder, refName + ".png");
        if (!System.IO.File.Exists(refFile))
        {
            log("Missing image: " + refName + ".png");
            continue;
        }
        using (System.IO.MemoryStream refStream = new System.IO.MemoryStream(System.IO.File.ReadAllBytes(refFile)))
        using (System.Drawing.Bitmap refImage = new System.Drawing.Bitmap(refStream))
        {
            refs[refName] = shrink(refImage);
        }
    }
    log(string.Format("Loaded {0} split rules and {1} images", ruleKeys.Count, refs.Count));

    // Smallest number of typos (edits) between a key and any part of the text
    Func<string, string, int> approx = (key, text) =>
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
    };

    // Assign rules to all splits of the loaded run. Every rule is used once, for the first split that fits.
    // Keys like @3 fit the third split regardless of its name.
    Func<System.Collections.Generic.List<string>, int[]> mapRules = names =>
    {
        int[] map = new int[names.Count];
        for (int q1 = 0; q1 < map.Length; q1++) map[q1] = -1;
        bool[] used = new bool[ruleKeys.Count];

        for (int q2 = 0; q2 < names.Count; q2++)
        {
            for (int r2 = 0; r2 < ruleKeys.Count; r2++)
            {
                if (used[r2] || map[q2] != -1) continue;
                foreach (string key in ruleKeys[r2])
                {
                    if (key == "@" + (q2 + 1))
                    {
                        map[q2] = r2;
                        used[r2] = true;
                        break;
                    }
                }
            }
        }

        for (int q3 = 0; q3 < names.Count; q3++)
        {
            if (map[q3] != -1) continue;
            string normalized = norm(names[q3]);
            for (int r3 = 0; r3 < ruleKeys.Count; r3++)
            {
                if (used[r3] || map[q3] != -1) continue;
                foreach (string key in ruleKeys[r3])
                {
                    if (key == "" || key.StartsWith("@")) continue;
                    int allowed = key.Length >= 8 ? 2 : (key.Length >= 5 ? 1 : 0);
                    if (approx(key, normalized) <= allowed)
                    {
                        map[q3] = r3;
                        used[r3] = true;
                        break;
                    }
                }
            }
        }
        return map;
    };

    // Button and lettering areas were measured in a 1669x933 picture: scale them to the captured size
    Func<System.Drawing.Rectangle, int, int, System.Drawing.Rectangle> scale = (area, width, height) =>
        new System.Drawing.Rectangle(
            (int)Math.Round(area.X * width / 1669.0), (int)Math.Round(area.Y * height / 933.0),
            Math.Max(1, (int)Math.Round(area.Width * width / 1669.0)),
            Math.Max(1, (int)Math.Round(area.Height * height / 933.0)));

    // Reset from the update block (needed for a finished run)
    Action<LiveSplit.Model.LiveSplitState> resetTimer = state =>
        new LiveSplit.Model.TimerModel { CurrentState = state }.Reset();

    vars.ResetTimer = resetTimer;
    vars.Scale = scale;
    vars.Log = log;
    vars.Grab = grab;
    vars.Shrink = shrink;
    vars.Compare = compare;
    vars.MapRules = mapRules;
    vars.RuleKeys = ruleKeys;
    vars.RuleSteps = ruleSteps;
    vars.RuleLimits = ruleLimits;
    vars.RuleCancels = ruleCancels;
    vars.RuleQuick = ruleQuick;
    vars.RuleHolds = ruleHolds;
    vars.matchSince = DateTime.MinValue;      // first check of the current unbroken match
    vars.Refs = refs;
    // Images that are only compared in one area (measured in a 1669x933 picture), not with the whole picture
    var refAreas = new System.Collections.Generic.Dictionary<string, System.Drawing.Rectangle>();
    refAreas["friedhofbanner"] = new System.Drawing.Rectangle(48, 753, 384, 88);
    vars.RefAreas = refAreas;
    vars.stepStarted = DateTime.MinValue;     // when the current step of a rule began
    vars.RefThreshold = refThreshold;
    vars.currentPath = System.IO.Path.Combine(folder, "_current.png");
    vars.ruleMap = null;
    vars.runSig = "";
    vars.step = 0;
    vars.lastIndex = -1;
    vars.armed = false;
    vars.hits = 0;
    vars.hit = false;
    vars.fired = false;       // the current split was triggered by the script
    vars.rangeText = "";      // step the value range below belongs to, empty = nothing measured
    vars.low = 0.0;
    vars.high = 0.0;
    vars.nextCheck = DateTime.MinValue;
    vars.checkLock = new object();   // the check thread and the update block take turns
    vars.Check = null;               // one check, made in the first update (it needs the timer)
    vars.Act = null;                 // start, split or restart the timer
    vars.workerRunning = false;      // the check thread is running
    vars.stopWorker = false;         // asks the check thread to end (script unloaded)
    vars.noThread = false;           // test tools: check in the update block only
    vars.checkMode = "";             // where the checks ran last, for the log
    vars.nextReport = DateTime.MinValue;
    vars.cooldownUntil = DateTime.MinValue;   // no rule is checked shortly after an automatic split
    vars.checkTime = 0.0;                     // performance: milliseconds spent in checks since the last report
    vars.checkMax = 0.0;
    vars.checkCount = 0;
    vars.lastCheckAt = DateTime.MinValue;     // pauses between checks while the timer runs
    vars.longestPause = 0.0;
    vars.nextPauseWarning = DateTime.MinValue;
    vars.nextPerformance = DateTime.Now.AddSeconds(60);
    vars.lastError = "";
    vars.options = "";        // script settings as last written to the log
    vars.blackChecks = 0;     // black level check: evenly dark pictures in a row
    vars.blackLow = 255.0;    // darkest value of the current black screen
    vars.blackBest = 255.0;   // darkest black screen seen so far
    vars.blackCount = 0;      // black screens measured
    vars.blackWarned = false;
    // Death protection: the "GAME OVER" lettering, area measured in a 1669x933 game picture
    vars.deathRef = null;
    string deathFile = System.IO.Path.Combine(folder, "GameOver.png");
    if (System.IO.File.Exists(deathFile))
    {
        using (System.IO.MemoryStream deathStream = new System.IO.MemoryStream(System.IO.File.ReadAllBytes(deathFile)))
        using (System.Drawing.Bitmap deathImage = new System.Drawing.Bitmap(deathStream))
        {
            vars.deathRef = shrink(deathImage);
        }
    }
    else log("Missing image: GameOver.png (death protection off)");
    vars.deathRoi = new System.Drawing.Rectangle(420, 260, 835, 200);
    vars.deathState = 0;      // 0 = alive, 1 = Game Over screen seen, 2 = loading screen after it
    vars.deathHits = 0;
    vars.aliveHits = 0;
    vars.deathSeen = DateTime.MinValue;
    vars.startPath = System.IO.Path.Combine(folder, "start.png");
    vars.startRef = null;
    vars.startWordRef = null;
    vars.startHit = false;
    vars.startHits = 0;
    vars.restartPending = false;
    vars.restartAfterReset = false;
    vars.endedSince = DateTime.MinValue;
    // Area of the Start button, measured in a 1669x933 game picture; scaled to the captured size
    vars.startRoi = new System.Drawing.Rectangle(680, 525, 310, 82);

    // Language of the game text. German pictures are in oot26_images, English ones with the same name in
    // oot26_images/en. Automatic (default): both are compared and the better one counts. While "English game
    // text only" is enabled, an English picture replaces the German one. Without one the German picture stays
    string englishPictures = System.IO.Path.Combine(folder, "en");
    Func<string, byte[]> load = file =>
    {
        using (System.IO.MemoryStream stream = new System.IO.MemoryStream(System.IO.File.ReadAllBytes(file)))
        using (System.Drawing.Bitmap image = new System.Drawing.Bitmap(stream))
        {
            return shrink(image);
        }
    };
    // The word in the middle of the Start button
    Func<string, byte[]> loadWord = file =>
    {
        using (System.IO.MemoryStream stream = new System.IO.MemoryStream(System.IO.File.ReadAllBytes(file)))
        using (System.Drawing.Bitmap image = new System.Drawing.Bitmap(stream))
        using (System.Drawing.Bitmap middle = image.Clone(new System.Drawing.Rectangle(image.Width * 60 / 310,
            image.Height * 22 / 82, image.Width * 190 / 310, image.Height * 40 / 82), System.Drawing.Imaging.PixelFormat.Format24bppRgb))
        {
            return shrink(middle);
        }
    };
    var englishRefs = new System.Collections.Generic.Dictionary<string, byte[]>();   // second pictures in automatic mode
    vars.EnglishRefs = englishRefs;
    Action<bool> setLanguage = englishOnly =>
    {
        var available = new System.Collections.Generic.List<string>();
        englishRefs.Clear();
        vars.deathRefEnglish = null;
        vars.startEnglish = null;
        vars.startEnglishWord = null;
        // The picture to use as the main one; in automatic mode an English one is kept as second picture
        Func<string, string> pick = name =>
        {
            string german = System.IO.Path.Combine(folder, name + ".png");
            string english = System.IO.Path.Combine(englishPictures, name + ".png");
            if (!System.IO.File.Exists(english)) return german;
            available.Add(name);
            if (englishOnly || !System.IO.File.Exists(german)) return english;
            if (name == "GameOver") vars.deathRefEnglish = load(english);
            else if (name == "start")
            {
                vars.startEnglish = load(english);
                vars.startEnglishWord = loadWord(english);
            }
            else englishRefs[name] = load(english);
            return german;
        };
        foreach (string refName in refThreshold.Keys)
        {
            string file = pick(refName);
            if (System.IO.File.Exists(file)) refs[refName] = load(file);
            else refs.Remove(refName);
        }
        string gameOver = pick("GameOver");
        vars.deathRef = System.IO.File.Exists(gameOver) ? load(gameOver) : null;
        vars.startPath = pick("start");
        vars.startRef = null;
        vars.startWordRef = null;
        vars.startHits = 0;
        vars.language = "";   // last recognised language
        log("Game text: " + (englishOnly ? "English only" : "automatic (German / English)") + ", English pictures: "
            + (available.Count == 0 ? "none" : string.Join(", ", available.ToArray())));
        // The Start button reads the same in both languages, so no English start.png is expected
        foreach (string textPicture in new string[] { "FriedhofBanner", "TitleConfirm" })
            if (!System.IO.File.Exists(System.IO.Path.Combine(englishPictures, textPicture + ".png")))
                log("Missing image: en/" + textPicture + ".png, only the German picture is used");
    };
    // Log the language once a picture matches clearly better in one of them
    Action<double, double, double> noteLanguage = (german, english, needed) =>
    {
        string seen = "";
        if (english >= needed && english > german + 0.05) seen = "English";
        else if (german >= needed && german > english + 0.05) seen = "German";
        if (seen != "" && seen != (string)vars.language)
        {
            vars.language = seen;
            log("Game language recognised: " + seen);
        }
    };
    vars.SetLanguage = setLanguage;
    vars.NoteLanguage = noteLanguage;
    vars.english = false;
    setLanguage(false);

    log("Script loaded");
}

update
{
    // The checks run in their own thread (setting "background", on by default), so a busy LiveSplit window cannot
    // delay them. Settings can only be read here: the checks use these copies
    object gate = vars.checkLock;   // the check thread and this block never change vars at the same time
    bool optPreview = settings["preview"], optDebug = settings["debug"], optEnglish = settings["english"];
    bool optAutoreset = settings["autoreset"], optBackground = settings["background"];
    bool optStart = settings.StartEnabled, optSplit = settings.SplitEnabled, optReset = settings.ResetEnabled;
    lock (gate)
    {
        vars.optPreview = optPreview;
        vars.optDebug = optDebug;
        vars.optEnglish = optEnglish;
        vars.optAutoreset = optAutoreset;
        vars.optBackground = optBackground;
        vars.optStart = optStart;
        vars.optSplit = optSplit;
        vars.optReset = optReset;
        vars.hit = false;
        vars.startHit = false;
    }

    if (vars.Check == null)
    {
        // Timer actions: from the check thread they are handed to the LiveSplit window as a message. Such messages
        // are handled at once, unlike LiveSplit's own update timer, which waits while the window is busy drawing.
        // Without the thread (setting off) the start, split and reset blocks below act as before
        int windowThread = System.Threading.Thread.CurrentThread.ManagedThreadId;
        System.Windows.Forms.Control window = new System.Windows.Forms.Control();
        IntPtr windowHandle = window.Handle;   // created on the LiveSplit window thread
        Action<string, int> act = (what, expected) =>
        {
            if (System.Threading.Thread.CurrentThread.ManagedThreadId == windowThread)
            {
                if (what == "split") vars.hit = true;
                else if (what == "start") vars.startHit = true;
                else vars.restartPending = true;
            }
            else
            {
                try
                {
                    window.BeginInvoke((Action)(() =>
                    {
                        lock (gate)
                        {
                            try
                            {
                                var model = new LiveSplit.Model.TimerModel { CurrentState = timer };
                                if (what == "split")
                                {
                                    // Only the split it was meant for (a manual split in between is not split again)
                                    if ((bool)vars.optSplit && timer.CurrentPhase == TimerPhase.Running
                                        && timer.CurrentSplitIndex == expected) model.Split();
                                }
                                else if (what == "start")
                                {
                                    if ((bool)vars.optStart && timer.CurrentPhase == TimerPhase.NotRunning) model.Start();
                                }
                                else if ((bool)vars.optReset)
                                {
                                    // Restart: reset, then start again. Without reset the wish to restart is dropped
                                    model.Reset();
                                    if ((bool)vars.optStart && timer.CurrentPhase == TimerPhase.NotRunning) model.Start();
                                }
                            }
                            catch (Exception) { }
                        }
                    }));
                }
                catch (Exception) { }   // window already closed
            }
        };
        vars.Act = act;

        // One check of the picture: about ten times a second
        Func<bool> check = () =>
        {
            lock (gate)
            {
                try
                {
                    int index = timer.CurrentSplitIndex;
                    int last = vars.lastIndex;
                    vars.lastIndex = index;

                    // Run time for log lines, so they can be matched with a recording of the run
                    Func<string> runTime = () =>
                    {
                        try
                        {
                            dynamic livesplit = timer;
                            object time = livesplit.CurrentTime.RealTime;
                            return time == null ? "" : " at " + ((TimeSpan)time).ToString(@"h\:mm\:ss");
                        }
                        catch (Exception) { return ""; }
                    };

                    // New split: start again at step 1
                    if (index != last)
                    {
                        // Left without an automatic split (manual split, skip, undo or reset): log what was seen, for tuning
                        if (!(bool)vars.fired && (string)vars.rangeText != "")
                            vars.Log(string.Format("Split {0} left without automatic split{4}: {1}, lowest {2:0.00}, highest {3:0.00}",
                                last + 1, (string)vars.rangeText, (double)vars.low, (double)vars.high, index > last ? runTime() : ""));
                        if (last < 0 && index == 0) vars.Log("Timer started");
                        else if (last >= 0 && index < 0) vars.Log("Timer reset");
                        else if (index >= 0 && index >= timer.Run.Count) vars.Log("Run finished");
                        if (index < 0) vars.cooldownUntil = DateTime.MinValue;
                        vars.fired = false;
                        vars.rangeText = "";
                        vars.step = 0;
                        vars.armed = false;
                        vars.hits = 0;
                        if (index < 0 || last < 0) vars.deathState = 0;   // timer reset or new run: an earlier death does not count
                    }

                    if (DateTime.Now < (DateTime)vars.nextCheck) return true;
                    vars.nextCheck = DateTime.Now.AddMilliseconds(100);

                    // Pauses between checks while the timer runs: LiveSplit or the PC was busy, a picture can be missed
                    if (timer.CurrentPhase == TimerPhase.Running)
                    {
                        if ((DateTime)vars.lastCheckAt != DateTime.MinValue)
                        {
                            double pause = (DateTime.Now - (DateTime)vars.lastCheckAt).TotalSeconds;
                            vars.longestPause = Math.Max((double)vars.longestPause, pause);
                            if (pause >= 1.5 && DateTime.Now >= (DateTime)vars.nextPauseWarning)
                            {
                                vars.Log(string.Format("Warning: no check for {0:0.0} s (LiveSplit or the PC was busy), a split can be missed", pause));
                                vars.nextPauseWarning = DateTime.Now.AddSeconds(10);
                            }
                        }
                        vars.lastCheckAt = DateTime.Now;
                    }
                    else vars.lastCheckAt = DateTime.MinValue;

                    bool report = DateTime.Now >= (DateTime)vars.nextReport;
                    if (report) vars.nextReport = DateTime.Now.AddSeconds(1);

                    bool preview = vars.optPreview;
                    if (!preview && report && System.IO.File.Exists((string)vars.currentPath))
                    {
                        try { System.IO.File.Delete((string)vars.currentPath); }
                        catch (Exception) { }   // still open in another program: try again later
                    }

                    // Settings are only readable here: switch the pictures when the language setting changes
                    bool useEnglish = vars.optEnglish;
                    if (useEnglish != (bool)vars.english)
                    {
                        vars.SetLanguage(useEnglish);
                        vars.english = useEnglish;
                        vars.step = 0;
                        vars.armed = false;
                        vars.hits = 0;
                    }

                    bool running = timer.CurrentPhase == TimerPhase.Running;
                    bool debug = vars.optDebug;

                    // Log the settings once and after every change, so a log sent by someone else shows how it was set up
                    string options = "Settings: start " + ((bool)vars.optStart ? "on" : "off")
                        + ", split " + ((bool)vars.optSplit ? "on" : "off") + ", reset " + ((bool)vars.optReset ? "on" : "off")
                        + ", reset after finished run " + ((bool)vars.optAutoreset ? "on" : "off") + ", own thread " + ((bool)vars.optBackground ? "on" : "off")
                        + ", English only " + (useEnglish ? "on" : "off")
                        + ", debug " + (debug ? "on" : "off") + ", preview " + (preview ? "on" : "off");
                    if (options != (string)vars.options)
                    {
                        vars.options = options;
                        vars.Log(options);
                    }
                    System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();

                    // Match the rules to the split names whenever the loaded splits change (typos are tolerated)
                    System.Collections.Generic.List<string> segmentNames = new System.Collections.Generic.List<string>();
                    for (int q = 0; q < timer.Run.Count; q++) segmentNames.Add(timer.Run[q].Name);
                    string signature = string.Join("|", segmentNames.ToArray());
                    if (signature != (string)vars.runSig)
                    {
                        vars.runSig = signature;
                        // Splits changed: the current split may have another rule now, so start it at step 1
                        vars.step = 0;
                        vars.armed = false;
                        vars.hits = 0;
                        int[] newMap = vars.MapRules(segmentNames);
                        vars.ruleMap = newMap;
                        var allKeys = (System.Collections.Generic.List<string[]>)vars.RuleKeys;
                        for (int w = 0; w < segmentNames.Count; w++)
                        {
                            string label = "no rule, split manually";
                            if (newMap[w] >= 0) label = "rule \"" + allKeys[newMap[w]][0] + "\"";
                            vars.Log(string.Format("Split {0} \"{1}\": {2}", w + 1, segmentNames[w], label));
                        }
                    }

                    using (System.Drawing.Bitmap shot = vars.Grab())
                    {
                        if (shot == null)
                        {
                            if (report && (string)vars.lastError != "region")
                            {
                                vars.lastError = "region";
                                vars.Log("region.txt is not set up: add a line x,y,width,height");
                            }
                            return true;
                        }

                        if (preview && report)
                        {
                            try { shot.Save((string)vars.currentPath, System.Drawing.Imaging.ImageFormat.Png); }
                            catch (Exception) { }   // file locked by another program: the detection goes on
                        }

                        byte[] live = vars.Shrink(shot);

                        // Black level check: how dark does a black screen get on this capture? Only evenly dark pictures
                        // count (98 % of the pixels alike), so a night scene is not taken for a black screen
                        bool evenlyDark = false;
                        double level = 0;
                        if (running)
                        {
                            for (int p = 0; p < live.Length; p += 4)
                                level += live[p] + live[p + 1] + live[p + 2];
                            level /= live.Length / 4 * 3;
                            if (level < 24.0)
                            {
                                int alike = 0;
                                for (int p = 0; p < live.Length; p += 4)
                                    if (Math.Abs((live[p] + live[p + 1] + live[p + 2]) / 3.0 - level) <= 3.0) alike++;
                                evenlyDark = alike >= live.Length / 4 * 98 / 100;
                            }
                        }
                        if (evenlyDark)
                        {
                            vars.blackChecks = (int)vars.blackChecks + 1;
                            vars.blackLow = Math.Min((double)vars.blackLow, level);
                        }
                        else
                        {
                            // A black screen of at least half a second is over: note how dark it was
                            if ((int)vars.blackChecks >= 5)
                            {
                                double low = vars.blackLow;
                                vars.blackCount = (int)vars.blackCount + 1;
                                vars.blackBest = Math.Min((double)vars.blackBest, low);
                                vars.Log(string.Format("Black level: black screen measured {0:0.00}", low));
                                if (!(bool)vars.blackWarned && (int)vars.blackCount >= 3 && (double)vars.blackBest >= 1.0)
                                {
                                    vars.blackWarned = true;
                                    vars.Log(string.Format("Warning: black screens only reach {0:0.00} on this capture. {1}",
                                        (double)vars.blackBest, (double)vars.blackBest < 6.0
                                        ? "Steps with \"fullblack\" (below 1) cannot happen: use \"black\" in splits.txt or set the capture to full colour range"
                                        : "Steps with \"black\" and \"fullblack\" cannot happen: check colour range and brightness of the capture"));
                                }
                            }
                            vars.blackChecks = 0;
                            vars.blackLow = 255.0;
                        }

                        // Start button: a highlighted button that disappears means A was pressed
                        if (System.IO.File.Exists((string)vars.startPath))
                        {
                            if (vars.startRef == null)
                            {
                                using (System.IO.MemoryStream stream = new System.IO.MemoryStream(System.IO.File.ReadAllBytes((string)vars.startPath)))
                                using (System.Drawing.Bitmap image = new System.Drawing.Bitmap(stream))
                                {
                                    vars.startRef = vars.Shrink(image);
                                    // The middle of the button with the word "Start": other highlighted buttons look the same
                                    System.Drawing.Rectangle word = new System.Drawing.Rectangle(
                                        image.Width * 60 / 310, image.Height * 22 / 82, image.Width * 190 / 310, image.Height * 40 / 82);
                                    using (System.Drawing.Bitmap middle = image.Clone(word, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                                    {
                                        vars.startWordRef = vars.Shrink(middle);
                                    }
                                }
                            }
                            System.Drawing.Rectangle roi = vars.Scale((System.Drawing.Rectangle)vars.startRoi, shot.Width, shot.Height);
                            // The thin frame of the button makes the value drop a lot when region.txt (or the capture) is a
                            // few pixels off. When the button looks close, nearby positions are tried and the best one counts
                            Func<System.Drawing.Rectangle, double> buttonAt = area =>
                            {
                                if (area.X < 0 || area.Y < 0 || shot.Width < area.Right || shot.Height < area.Bottom) return 0.0;
                                using (System.Drawing.Bitmap cut = shot.Clone(area, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                                {
                                    byte[] small = vars.Shrink(cut);
                                    double value = vars.Compare((byte[])vars.startRef, small);
                                    if (vars.startEnglish != null) value = Math.Max(value, (double)vars.Compare((byte[])vars.startEnglish, small));
                                    return value;
                                }
                            };
                            double centred = buttonAt(roi);
                            if (centred >= 0.50 && centred < 0.90)
                            {
                                int stepX = Math.Max(1, roi.Width / 100), stepY = Math.Max(1, roi.Height / 30);
                                System.Drawing.Rectangle bestArea = roi;
                                double bestValue = centred;
                                for (int dy = -2; dy <= 2; dy++)
                                    for (int dx = -2; dx <= 2; dx++)
                                    {
                                        if (dx == 0 && dy == 0) continue;
                                        System.Drawing.Rectangle moved = new System.Drawing.Rectangle(
                                            roi.X + dx * stepX, roi.Y + dy * stepY, roi.Width, roi.Height);
                                        double value = buttonAt(moved);
                                        if (value > bestValue) { bestValue = value; bestArea = moved; }
                                    }
                                roi = bestArea;
                            }
                            if (roi.X >= 0 && roi.Y >= 0 && shot.Width >= roi.Right && shot.Height >= roi.Bottom)
                            {
                                using (System.Drawing.Bitmap button = shot.Clone(roi, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                                {
                                    double startScore = vars.Compare((byte[])vars.startRef, vars.Shrink(button));
                                    double wordScore = 0;
                                    System.Drawing.Rectangle wordArea = new System.Drawing.Rectangle(
                                        roi.X + roi.Width * 60 / 310, roi.Y + roi.Height * 22 / 82, roi.Width * 190 / 310, roi.Height * 40 / 82);
                                    using (System.Drawing.Bitmap middle = shot.Clone(wordArea, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                                    {
                                        wordScore = vars.Compare((byte[])vars.startWordRef, vars.Shrink(middle));
                                    }
                                    byte[] buttonRef = (byte[])vars.startRef;
                                    if (vars.startEnglish != null)
                                    {
                                        double englishScore = vars.Compare((byte[])vars.startEnglish, vars.Shrink(button));
                                        double englishWord = 0;
                                        using (System.Drawing.Bitmap middle = shot.Clone(wordArea, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                                        {
                                            englishWord = vars.Compare((byte[])vars.startEnglishWord, vars.Shrink(middle));
                                        }
                                        if (startScore >= 0.90 || englishScore >= 0.90)
                                            vars.NoteLanguage(wordScore, englishWord, 0.65);
                                        if (englishScore + englishWord > startScore + wordScore)
                                        {
                                            startScore = englishScore;
                                            wordScore = englishWord;
                                            buttonRef = (byte[])vars.startEnglish;
                                        }
                                    }
                                    if (debug && report) vars.Log(string.Format(
                                        "Debug: start button {0:0.00} (needs 0.90), word {1:0.00} (needs 0.65)", startScore, wordScore));
                                    if (startScore >= 0.90 && wordScore >= 0.65)
                                    {
                                        vars.startHits = (int)vars.startHits + 1;
                                    }
                                    else
                                    {
                                        // If the highlight is now on the button below, the cursor only moved down
                                        double belowScore = 0;
                                        System.Drawing.Rectangle below = new System.Drawing.Rectangle(
                                            roi.X, roi.Y + roi.Height, roi.Width, roi.Height);
                                        if ((int)vars.startHits >= 2 && shot.Height >= below.Bottom)
                                        {
                                            using (System.Drawing.Bitmap next = shot.Clone(below, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                                            {
                                                belowScore = vars.Compare(buttonRef, vars.Shrink(next));
                                            }
                                        }
                                        if ((int)vars.startHits >= 2 && belowScore >= 0.75)
                                            vars.Log("Cursor moved from Start to the button below: no timer start");
                                        else if ((int)vars.startHits >= 2)
                                        {
                                            // A was pressed on Start
                                            if (timer.CurrentPhase == TimerPhase.NotRunning)
                                            {
                                                vars.Act("start", -1);
                                                vars.Log("Start button pressed -> TIMER START");
                                            }
                                            else
                                            {
                                                vars.Act("restart", -1);
                                                vars.Log("Start button pressed while running -> RESET AND RESTART");
                                            }
                                        }
                                        vars.startHits = 0;
                                    }
                                }
                            }
                        }

                        // Start the timer again right after a restart reset
                        // If the timer was not reset (reset switched off in the settings), the wish to restart is dropped
                        if ((bool)vars.restartAfterReset)
                        {
                            vars.restartAfterReset = false;
                            if (timer.CurrentPhase == TimerPhase.NotRunning) vars.Act("start", -1);
                        }

                        // Death protection: from the Game Over screen until the loading screen after it is over,
                        // no split step counts, so that black screen is not taken for a loading zone
                        System.Drawing.Rectangle deathArea = vars.Scale((System.Drawing.Rectangle)vars.deathRoi, shot.Width, shot.Height);
                        if (vars.deathRef != null && shot.Width >= deathArea.Right && shot.Height >= deathArea.Bottom)
                        {
                            double deathScore;
                            using (System.Drawing.Bitmap lettering = shot.Clone(deathArea, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                            {
                                deathScore = vars.Compare((byte[])vars.deathRef, vars.Shrink(lettering));
                                if (vars.deathRefEnglish != null)
                                {
                                    double englishScore = vars.Compare((byte[])vars.deathRefEnglish, vars.Shrink(lettering));
                                    vars.NoteLanguage(deathScore, englishScore, 0.75);
                                    deathScore = Math.Max(deathScore, englishScore);
                                }
                            }
                            double total = 0;
                            for (int p = 0; p < live.Length; p += 4)
                                total += live[p] + live[p + 1] + live[p + 2];
                            bool dark = total / (live.Length / 4 * 3) < 6.0;
                            if (debug && report)
                                vars.Log(string.Format("Debug: game over {0:0.00} (needs 0.75), brightness {1:0.00}, death state {2}",
                                    deathScore, total / (live.Length / 4 * 3), (int)vars.deathState));

                            if (deathScore >= 0.75)
                            {
                                vars.deathHits = (int)vars.deathHits + 1;
                                vars.deathSeen = DateTime.Now;
                                if ((int)vars.deathHits >= 2 && (int)vars.deathState != 1)
                                {
                                    vars.deathState = 1;
                                    vars.hits = 0;
                                    vars.Log(string.Format("Game Over screen (similarity {0:0.00}): splits paused", deathScore));
                                }
                            }
                            else
                            {
                                vars.deathHits = 0;
                                if ((int)vars.deathState == 1 && dark)
                                {
                                    vars.deathState = 2;
                                    vars.aliveHits = 0;
                                }
                                else if ((int)vars.deathState == 2)
                                {
                                    vars.aliveHits = dark ? 0 : (int)vars.aliveHits + 1;
                                    if ((int)vars.aliveHits >= 3)
                                    {
                                        vars.deathState = 0;
                                        vars.armed = false;
                                        vars.hits = 0;
                                        vars.Log("Loading screen after death is over: splits active again");
                                    }
                                }
                                else if ((int)vars.deathState == 1 && DateTime.Now - (DateTime)vars.deathSeen > TimeSpan.FromSeconds(15))
                                {
                                    vars.deathState = 0;
                                    vars.armed = false;
                                    vars.Log("No loading screen after Game Over: splits active again");
                                }
                            }
                        }

                        // Split rule of the current split: steps must happen in order
                        int ruleIndex = -1;
                        int[] ruleMap = (int[])vars.ruleMap;
                        if (ruleMap != null && index >= 0 && index < ruleMap.Length) ruleIndex = ruleMap[index];
                        // A rule with a "death" step expects the death: it is not paused
                        bool expectsDeath = false;
                        if (ruleIndex >= 0)
                        {
                            foreach (string[] alternatives in ((System.Collections.Generic.List<string[][]>)vars.RuleSteps)[ruleIndex])
                                if (System.Array.IndexOf(alternatives, "death") >= 0) expectsDeath = true;
                        }
                        if (running && ruleIndex >= 0 && ((int)vars.deathState == 0 || expectsDeath)
                            && DateTime.Now >= (DateTime)vars.cooldownUntil)
                        {
                            var allRules = (System.Collections.Generic.List<string[][]>)vars.RuleSteps;
                            var refs = (System.Collections.Generic.Dictionary<string, byte[]>)vars.Refs;
                            var thresholds = (System.Collections.Generic.Dictionary<string, double>)vars.RefThreshold;
                            string[][] rule = allRules[ruleIndex];
                            int step = vars.step;
                            var areas = (System.Collections.Generic.Dictionary<string, System.Drawing.Rectangle>)vars.RefAreas;

                            // Similarity of a reference image with the picture, or with its area for images that have one
                            Func<string, double> imageScore = name =>
                            {
                                byte[] reference;
                                if (!refs.TryGetValue(name, out reference)) return 0.0;
                                byte[] picture = live;
                                System.Drawing.Rectangle measured;
                                if (areas.TryGetValue(name, out measured))
                                {
                                    System.Drawing.Rectangle part = vars.Scale(measured, shot.Width, shot.Height);
                                    if (shot.Width < part.Right || shot.Height < part.Bottom) return 0.0;
                                    using (System.Drawing.Bitmap cut = shot.Clone(part, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                                    {
                                        picture = (byte[])vars.Shrink(cut);
                                    }
                                }
                                double score = (double)vars.Compare(reference, picture);
                                byte[] second;
                                if (!((System.Collections.Generic.Dictionary<string, byte[]>)vars.EnglishRefs).TryGetValue(name, out second))
                                    return score;
                                double secondScore = (double)vars.Compare(second, picture);
                                vars.NoteLanguage(score, secondScore, thresholds[name]);
                                return Math.Max(score, secondScore);
                            };

                            // Time limit of this step: it counts from the last moment the picture of the step before was seen
                            int limit = ((System.Collections.Generic.List<int[]>)vars.RuleLimits)[ruleIndex][step];
                            if (limit > 0)
                            {
                                foreach (string before in rule[step - 1])
                                    if (refs.ContainsKey(before) && imageScore(before) >= thresholds[before]) vars.stepStarted = DateTime.Now;
                                if (DateTime.Now - (DateTime)vars.stepStarted > TimeSpan.FromSeconds(limit))
                                {
                                    vars.Log(string.Format("Split {0}: step {1} not seen within {2} s, back to step 1", index + 1, step + 1, limit));
                                    step = 0;
                                    limit = 0;
                                    vars.step = 0;
                                    vars.armed = false;
                                    vars.hits = 0;
                                }
                            }

                            // A picture after "!" in the rule (for example the way back to the title screen) starts it over
                            if (step > 0)
                            {
                                foreach (string cancel in ((System.Collections.Generic.List<string[]>)vars.RuleCancels)[ruleIndex])
                                {
                                    if (!refs.ContainsKey(cancel) || imageScore(cancel) < thresholds[cancel]) continue;
                                    vars.Log(string.Format("Split {0}: {1} seen, back to step 1", index + 1, cancel));
                                    step = 0;
                                    vars.step = 0;
                                    vars.armed = false;
                                    vars.hits = 0;
                                    break;
                                }
                            }

                            bool matched = false;
                            bool isBrightness = false;
                            double best = 0;
                            foreach (string alt in rule[step])
                            {
                                if (alt == "black" || alt == "fullblack" || alt == "white")
                                {
                                    // Black screen: average brightness almost 0. White screen: average brightness very high.
                                    isBrightness = true;
                                    double sum = 0;
                                    for (int p = 0; p < live.Length; p += 4)
                                        sum += live[p] + live[p + 1] + live[p + 2];
                                    double mean = sum / (live.Length / 4 * 3);
                                    best = mean;
                                    if (alt == "black" && mean < 6.0) matched = true;
                                    if (alt == "fullblack" && mean < 1.0) matched = true;   // the fade to black is over
                                    if (alt == "white" && mean >= 215.0) matched = true;
                                }
                                else if (alt == "death")
                                {
                                    // Game Over screen currently detected
                                    if ((int)vars.deathState == 1) { matched = true; best = 1; }
                                }
                                else
                                {
                                    if (!refs.ContainsKey(alt)) continue;
                                    double score = imageScore(alt);
                                    if (score > best) best = score;
                                    if (score >= thresholds[alt]) matched = true;
                                }
                            }

                            // Every step: must be NOT visible once before it counts (armed), then 2 hits in a row (1 with "*1").
                            // This makes several black screens in a row (loading zones) count one by one.
                            if (matched)
                            {
                                if ((bool)vars.armed)
                                {
                                    if ((int)vars.hits == 0) vars.matchSince = DateTime.Now;
                                    vars.hits = (int)vars.hits + 1;
                                }
                            }
                            else
                            {
                                vars.armed = true;
                                vars.hits = 0;
                            }

                            // Value range of the current step over every check (the log lines below are only once per second)
                            string rangeText = string.Format("step {0}/{1} {2}",
                                step + 1, rule.Length, isBrightness ? "brightness" : "similarity");
                            if ((string)vars.rangeText != rangeText)
                            {
                                vars.rangeText = rangeText;
                                vars.low = best;
                                vars.high = best;
                            }
                            else
                            {
                                vars.low = Math.Min((double)vars.low, best);
                                vars.high = Math.Max((double)vars.high, best);
                            }

                            int needed = ((System.Collections.Generic.List<bool[]>)vars.RuleQuick)[ruleIndex][step] ? 1 : 2;
                            // "step>1.5": the match must also have lasted that long (short fades in cutscenes do not count)
                            double hold = ((System.Collections.Generic.List<double[]>)vars.RuleHolds)[ruleIndex][step];
                            bool advance = (int)vars.hits >= needed
                                && (hold <= 0 || (DateTime.Now - (DateTime)vars.matchSince).TotalSeconds >= hold);
                            bool fire = false;
                            if (advance)
                            {
                                vars.hits = 0;
                                if (step + 1 >= rule.Length)
                                {
                                    fire = true;
                                    vars.Act("split", index);
                                    vars.fired = true;
                                    vars.cooldownUntil = DateTime.Now.AddSeconds(3);
                                }
                                else
                                {
                                    vars.step = step + 1;
                                    vars.stepStarted = DateTime.Now;
                                    vars.armed = false;
                                }
                            }

                            if (report || advance)
                                vars.Log(string.Format("Split {0}, step {1}/{2}: {3} {4:0.00}{5}",
                                    index + 1, step + 1, rule.Length, isBrightness ? "brightness" : "similarity", best,
                                    advance ? (fire ? " -> SPLIT" + runTime() : " -> next step" + runTime()) : ""));
                        }
                    }

                    // Performance: how long a check takes, reported once per minute while the timer runs
                    double elapsed = watch.Elapsed.TotalMilliseconds;
                    vars.checkTime = (double)vars.checkTime + elapsed;
                    vars.checkMax = Math.Max((double)vars.checkMax, elapsed);
                    vars.checkCount = (int)vars.checkCount + 1;
                    if (DateTime.Now >= (DateTime)vars.nextPerformance)
                    {
                        if (running || debug)
                            vars.Log(string.Format("Performance: {0} checks, average {1:0} ms, slowest {2:0} ms, longest pause {3:0.0} s",
                                (int)vars.checkCount, (double)vars.checkTime / (int)vars.checkCount, (double)vars.checkMax,
                                (double)vars.longestPause));
                        // Normal are about 500 checks per minute
                        if (running && (int)vars.checkCount < 300)
                            vars.Log("Warning: far fewer checks than normal (about 500 per minute), splits can be missed");
                        vars.longestPause = 0.0;
                        vars.checkTime = 0.0;
                        vars.checkMax = 0.0;
                        vars.checkCount = 0;
                        vars.nextPerformance = DateTime.Now.AddSeconds(60);
                    }
                }
                catch (Exception e)
                {
                    // Never log the raw error message: it can contain local file paths
                    string problem = e.GetType().Name;
                    if (problem != (string)vars.lastError)
                    {
                        vars.lastError = problem;
                        string hint = "";
                        if (problem == "Win32Exception") hint = " (screen capture not possible, e.g. PC locked)";
                        if (problem == "FormatException" || problem == "IndexOutOfRangeException")
                            hint = " (check region.txt: x,y,width,height)";
                        vars.Log("Error: " + problem + hint);
                    }
                }
            }
            return true;
        };
        vars.Check = check;
    }

    lock (gate)
    {
        try
        {
            // Finished run: LiveSplit does not run the reset block then, so the reset happens here. At once if Start is
            // pressed for a new run, or after 10 seconds if that setting is switched on (off by default)
            if (timer.CurrentPhase == TimerPhase.Ended)
            {
                bool restart = vars.restartPending;
                vars.restartPending = false;
                if ((DateTime)vars.endedSince == DateTime.MinValue) vars.endedSince = DateTime.Now;
                bool timeUp = (bool)vars.optAutoreset && DateTime.Now - (DateTime)vars.endedSince >= TimeSpan.FromSeconds(10);
                if ((bool)vars.optReset && (restart || timeUp))
                {
                    vars.endedSince = DateTime.MinValue;
                    vars.restartAfterReset = restart;
                    vars.ResetTimer(timer);
                }
            }
            else vars.endedSince = DateTime.MinValue;

            // Start or stop the check thread when the setting changes
            bool background = (bool)vars.optBackground && !(bool)vars.noThread;
            if (background && !(bool)vars.workerRunning)
            {
                vars.workerRunning = true;
                vars.stopWorker = false;
                Func<bool> run = vars.Check;
                System.Threading.Thread worker = new System.Threading.Thread(() =>
                {
                    while (true)
                    {
                        bool go;
                        lock (gate)
                        {
                            go = (bool)vars.optBackground && !(bool)vars.stopWorker;
                            if (!go) vars.workerRunning = false;
                        }
                        if (!go) break;
                        run();
                        System.Threading.Thread.Sleep(10);
                    }
                });
                worker.IsBackground = true;   // never keeps LiveSplit open
                worker.Name = "OoT26 checks";
                worker.Start();
                vars.Log("Checks run in their own thread");
            }
            if (!background && (string)vars.checkMode != "window")
            {
                vars.checkMode = "window";
                vars.Log("Checks run in the LiveSplit window (setting \"background\" off)");
            }
            if (background) vars.checkMode = "thread";
        }
        catch (Exception) { }
    }
    if (!(bool)vars.optBackground || (bool)vars.noThread)
    {
        bool busy;
        lock (gate) { busy = vars.workerRunning; }
        if (!busy) vars.Check();   // the thread has stopped: check here as before
    }
    return true;
}

shutdown
{
    // Stop the check thread when the script is unloaded or LiveSplit closes
    try
    {
        object gate = vars.checkLock;
        lock (gate) { vars.stopWorker = true; }
    }
    catch (Exception) { }
}


reset
{
    // Restart: reset, then start again on the next update
    if ((bool)vars.restartPending)
    {
        vars.restartPending = false;
        vars.restartAfterReset = true;
        return true;
    }
    return false;
}

start
{
    return (bool)vars.startHit;
}

split
{
    return vars.hit;
}
