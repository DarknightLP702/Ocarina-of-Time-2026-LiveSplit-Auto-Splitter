// OoT26 Autosplitter, version 1.3.0 - split rules from splits.txt + automatic timer start
// Data folder "oot26_images" next to this .asl file:
//   log.txt          messages (no file paths, restarted on every load)
//   log_previous.txt last log with detection data from an earlier load
//   region.txt       game picture on screen: x,y,width,height
//   _current.png     preview image, only saved while enabled in the script settings
//   splits.txt       which split uses which images (rules matched by split name, typos are tolerated)
//   *.png            reference images used by splits.txt
//   start.png        Start button crop; starts the timer when shown
//   GameOver.png     "GAME OVER" lettering; pauses the splits so a death is not counted as loading zone
// Privacy: nothing is captured until region.txt is set, and nothing is sent anywhere.

state("LiveSplit") {}

startup
{
    settings.Add("preview", false, "Save preview image _current.png (for setup only)");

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
        System.IO.File.AppendAllText(System.IO.Path.Combine(folder, "log.txt"),
            DateTime.Now.ToString("HH:mm:ss") + "  " + text + System.Environment.NewLine);
    };
    log("Version 1.3.0: script starting");
    log("Data folder: oot26_images");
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

    Func<System.Drawing.Bitmap> grab = () =>
    {
        foreach (string raw in System.IO.File.ReadAllLines(areaFile))
        {
            string line = raw.Trim();
            if (line == "" || line.StartsWith("#")) continue;
            string[] p = line.Split(',');
            System.Drawing.Rectangle r = new System.Drawing.Rectangle(
                int.Parse(p[0].Trim()), int.Parse(p[1].Trim()), int.Parse(p[2].Trim()), int.Parse(p[3].Trim()));
            System.Drawing.Bitmap shot = new System.Drawing.Bitmap(
                r.Width, r.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(shot))
            {
                g.CopyFromScreen(r.Location, System.Drawing.Point.Empty, r.Size);
            }
            return shot;
        }
        return null;   // not configured: capture nothing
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
    var refThreshold = new System.Collections.Generic.Dictionary<string, double>();
    string rulesFile = System.IO.Path.Combine(folder, "splits.txt");
    if (!System.IO.File.Exists(rulesFile))
    {
        log("splits.txt not found: no automatic splits");
    }
    else
    {
        foreach (string ruleLine in System.IO.File.ReadAllLines(rulesFile))
        {
            string rule = ruleLine.Trim();
            if (rule == "" || rule.StartsWith("#")) continue;
            int eq = rule.IndexOf('=');
            if (eq <= 0) continue;
            string[] keys = rule.Substring(0, eq).Split('|');
            for (int k = 0; k < keys.Length; k++) keys[k] = keys[k].Trim().StartsWith("@") ? keys[k].Trim() : norm(keys[k]);
            string[] stepTexts = rule.Substring(eq + 1).Split(',');
            string[][] steps = new string[stepTexts.Length][];
            for (int n = 0; n < stepTexts.Length; n++)
            {
                string[] alts = stepTexts[n].Split('/');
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
                            System.Globalization.CultureInfo.InvariantCulture, out parsed))
                            threshold = parsed;
                        token = token.Substring(0, colon);
                    }
                    alts[m] = token;
                    if (token != "black" && token != "white" && token != "death") refThreshold[token] = threshold;
                }
                steps[n] = alts;
            }
            ruleKeys.Add(keys);
            ruleSteps.Add(steps);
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

    vars.Scale = scale;
    vars.Log = log;
    vars.Grab = grab;
    vars.Shrink = shrink;
    vars.Compare = compare;
    vars.MapRules = mapRules;
    vars.RuleKeys = ruleKeys;
    vars.RuleSteps = ruleSteps;
    vars.Refs = refs;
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
    vars.nextReport = DateTime.MinValue;
    vars.lastError = "";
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
    vars.startHit = false;
    vars.startHits = 0;
    vars.restartPending = false;
    vars.restartAfterReset = false;
    vars.endedSince = DateTime.MinValue;
    // Area of the Start button, measured in a 1669x933 game picture; scaled to the captured size
    vars.startRoi = new System.Drawing.Rectangle(680, 525, 310, 82);

    log("Script loaded");
}

update
{
    vars.hit = false;
    vars.startHit = false;
    try
    {
        int index = timer.CurrentSplitIndex;
        int last = vars.lastIndex;
        vars.lastIndex = index;

        // New split: start again at step 1
        if (index != last)
        {
            // Left without an automatic split (manual split, skip, undo or reset): log what was seen, for tuning
            if (!(bool)vars.fired && (string)vars.rangeText != "")
                vars.Log(string.Format("Split {0} left without automatic split: {1}, lowest {2:0.00}, highest {3:0.00}",
                    last + 1, (string)vars.rangeText, (double)vars.low, (double)vars.high));
            vars.fired = false;
            vars.rangeText = "";
            vars.step = 0;
            vars.armed = false;
            vars.hits = 0;
            if (index < 0) vars.deathState = 0;   // timer reset
        }

        if (DateTime.Now < (DateTime)vars.nextCheck) return true;
        vars.nextCheck = DateTime.Now.AddMilliseconds(100);

        bool report = DateTime.Now >= (DateTime)vars.nextReport;
        if (report) vars.nextReport = DateTime.Now.AddSeconds(1);

        bool preview = settings["preview"];
        if (!preview && report && System.IO.File.Exists((string)vars.currentPath))
            System.IO.File.Delete((string)vars.currentPath);

        bool running = timer.CurrentPhase == TimerPhase.Running;

        // Match the rules to the split names whenever the loaded splits change (typos are tolerated)
        System.Collections.Generic.List<string> segmentNames = new System.Collections.Generic.List<string>();
        for (int q = 0; q < timer.Run.Count; q++) segmentNames.Add(timer.Run[q].Name);
        string signature = string.Join("|", segmentNames.ToArray());
        if (signature != (string)vars.runSig)
        {
            vars.runSig = signature;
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

            if (preview && report) shot.Save((string)vars.currentPath, System.Drawing.Imaging.ImageFormat.Png);

            byte[] live = vars.Shrink(shot);

            // Start button: a highlighted button that disappears means A was pressed
            if (System.IO.File.Exists((string)vars.startPath))
            {
                if (vars.startRef == null)
                {
                    using (System.IO.MemoryStream stream = new System.IO.MemoryStream(System.IO.File.ReadAllBytes((string)vars.startPath)))
                    using (System.Drawing.Bitmap image = new System.Drawing.Bitmap(stream))
                    {
                        vars.startRef = vars.Shrink(image);
                    }
                }
                System.Drawing.Rectangle roi = vars.Scale((System.Drawing.Rectangle)vars.startRoi, shot.Width, shot.Height);
                if (shot.Width >= roi.Right && shot.Height >= roi.Bottom)
                {
                    using (System.Drawing.Bitmap button = shot.Clone(roi, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                    {
                        double startScore = vars.Compare((byte[])vars.startRef, vars.Shrink(button));
                        if (startScore >= 0.90)
                        {
                            vars.startHits = (int)vars.startHits + 1;
                        }
                        else
                        {
                            if ((int)vars.startHits >= 2)
                            {
                                // A was pressed on Start
                                if (timer.CurrentPhase == TimerPhase.NotRunning)
                                {
                                    vars.startHit = true;
                                    vars.Log("Start button pressed -> TIMER START");
                                }
                                else
                                {
                                    vars.restartPending = true;
                                    vars.Log("Start button pressed while running -> RESET AND RESTART");
                                }
                            }
                            vars.startHits = 0;
                        }
                    }
                }
            }

            // Start the timer again right after a restart reset
            if (timer.CurrentPhase == TimerPhase.NotRunning && (bool)vars.restartAfterReset)
            {
                vars.restartAfterReset = false;
                vars.startHit = true;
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
                }
                double total = 0;
                for (int p = 0; p < live.Length; p += 4)
                    total += live[p] + live[p + 1] + live[p + 2];
                bool dark = total / (live.Length / 4 * 3) < 6.0;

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
            if (running && ruleIndex >= 0 && ((int)vars.deathState == 0 || expectsDeath))
            {
                var allRules = (System.Collections.Generic.List<string[][]>)vars.RuleSteps;
                var refs = (System.Collections.Generic.Dictionary<string, byte[]>)vars.Refs;
                var thresholds = (System.Collections.Generic.Dictionary<string, double>)vars.RefThreshold;
                string[][] rule = allRules[ruleIndex];
                int step = vars.step;

                bool matched = false;
                bool isBrightness = false;
                double best = 0;
                foreach (string alt in rule[step])
                {
                    if (alt == "black" || alt == "white")
                    {
                        // Black screen: average brightness almost 0. White screen: average brightness very high.
                        isBrightness = true;
                        double sum = 0;
                        for (int p = 0; p < live.Length; p += 4)
                            sum += live[p] + live[p + 1] + live[p + 2];
                        double mean = sum / (live.Length / 4 * 3);
                        best = mean;
                        if (alt == "black" && mean < 6.0) matched = true;
                        if (alt == "white" && mean >= 215.0) matched = true;
                    }
                    else if (alt == "death")
                    {
                        // Game Over screen currently detected
                        if ((int)vars.deathState == 1) { matched = true; best = 1; }
                    }
                    else
                    {
                        byte[] refBytes;
                        if (!refs.TryGetValue(alt, out refBytes)) continue;
                        double score = vars.Compare(refBytes, live);
                        if (score > best) best = score;
                        if (score >= thresholds[alt]) matched = true;
                    }
                }

                // Every step: must be NOT visible once before it counts (armed), then 2 hits in a row.
                // This makes several black screens in a row (loading zones) count one by one.
                if (matched)
                {
                    if ((bool)vars.armed) vars.hits = (int)vars.hits + 1;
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

                bool advance = (int)vars.hits >= 2;
                if (advance)
                {
                    vars.hits = 0;
                    if (step + 1 >= rule.Length)
                    {
                        vars.hit = true;
                        vars.fired = true;
                    }
                    else
                    {
                        vars.step = step + 1;
                        vars.armed = false;
                    }
                }

                if (report || advance)
                    vars.Log(string.Format("Split {0}, step {1}/{2}: {3} {4:0.00}{5}",
                        index + 1, step + 1, rule.Length, isBrightness ? "brightness" : "similarity", best,
                        advance ? ((bool)vars.hit ? " -> SPLIT" : " -> next step") : ""));
            }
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
    return true;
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

    // Run finished: show the time for 10 seconds, then reset
    if (timer.CurrentPhase == TimerPhase.Ended)
    {
        if (vars.endedSince == DateTime.MinValue) vars.endedSince = DateTime.Now;
        if (DateTime.Now - (DateTime)vars.endedSince >= TimeSpan.FromSeconds(10))
        {
            vars.endedSince = DateTime.MinValue;
            return true;
        }
    }
    else
    {
        vars.endedSince = DateTime.MinValue;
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
