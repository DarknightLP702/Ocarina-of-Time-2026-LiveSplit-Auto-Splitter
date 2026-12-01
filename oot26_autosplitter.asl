// OoT26 Autosplitter, version 1.1.3 - Kokiri Sword split + automatic timer start
// Data folder "oot26_images" next to this .asl file:
//   log.txt          messages (no file paths, restarted on every load)
//   region.txt       game picture on screen: x,y,width,height
//   _current.png     preview, only saved while enabled and the timer is running
//   kokirisword.png  reference image; if missing, your first manual split saves it
//   start.png        Start button crop (region 125,56,1669,933); starts the timer when shown
// Privacy: nothing is captured until region.txt is set, and nothing is sent anywhere.

state("LiveSplit") {}

startup
{
    settings.Add("preview", false, "Save preview image _current.png while the timer runs (for setup only)");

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
    log("Version 1.1.3: script starting");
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

    vars.Log = log;
    vars.Grab = grab;
    vars.Shrink = shrink;
    vars.Compare = compare;
    vars.imagePath = System.IO.Path.Combine(folder, "kokirisword.png");
    vars.currentPath = System.IO.Path.Combine(folder, "_current.png");
    vars.reference = null;
    vars.referenceTime = DateTime.MinValue;
    vars.lastIndex = -1;
    vars.armed = false;
    vars.hits = 0;
    vars.hit = false;
    vars.nextCheck = DateTime.MinValue;
    vars.nextReport = DateTime.MinValue;
    vars.lastError = "";
    vars.startPath = System.IO.Path.Combine(folder, "start.png");
    vars.startRef = null;
    vars.startHit = false;
    vars.startHits = 0;
    // Area of the Start button inside the 1669x933 game picture (Elgato preset)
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
        string path = vars.imagePath;

        // No reference yet: the manual split at the Kokiri Sword saves it
        if (last == 0 && index == 1 && !System.IO.File.Exists(path)
            && timer.Run[0].SplitTime.RealTime != null)
        {
            using (System.Drawing.Bitmap learned = vars.Grab())
            {
                if (learned != null)
                {
                    learned.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                    vars.Log("Reference image saved: kokirisword.png");
                }
            }
        }

        // New run or different split: reset detection
        if (index != last)
        {
            vars.armed = false;
            vars.hits = 0;
        }

        if (DateTime.Now < (DateTime)vars.nextCheck) return true;
        vars.nextCheck = DateTime.Now.AddMilliseconds(100);

        bool report = DateTime.Now >= (DateTime)vars.nextReport;
        if (report) vars.nextReport = DateTime.Now.AddSeconds(1);

        bool preview = settings["preview"];
        if (!preview && report && System.IO.File.Exists((string)vars.currentPath))
            System.IO.File.Delete((string)vars.currentPath);

        // Start button counter only counts while the timer is stopped; a run or a reset clears it,
        // so a reset does not restart the timer immediately
        if (timer.CurrentPhase != TimerPhase.NotRunning)
        {
            vars.startHits = 0;
            vars.startHit = false;
        }

        // Start the timer when the Start screen is shown (only while the timer is not running)
        if (timer.CurrentPhase == TimerPhase.NotRunning && System.IO.File.Exists((string)vars.startPath))
        {
            if (vars.startRef == null)
            {
                using (System.IO.MemoryStream stream = new System.IO.MemoryStream(System.IO.File.ReadAllBytes((string)vars.startPath)))
                using (System.Drawing.Bitmap image = new System.Drawing.Bitmap(stream))
                {
                    vars.startRef = vars.Shrink(image);
                }
            }
            using (System.Drawing.Bitmap full = vars.Grab())
            {
                System.Drawing.Rectangle roi = (System.Drawing.Rectangle)vars.startRoi;
                if (full != null && full.Width >= roi.Right && full.Height >= roi.Bottom)
                {
                    using (System.Drawing.Bitmap button = full.Clone(roi, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                    {
                    double startScore = vars.Compare((byte[])vars.startRef, vars.Shrink(button));
                    if (startScore >= 0.90)
                    {
                        // Start button is highlighted: wait for the press
                        vars.startHits = (int)vars.startHits + 1;
                        vars.startHit = false;
                    }
                    else if ((int)vars.startHits >= 2)
                    {
                        // Highlight was seen and is now gone: A was pressed -> start the timer
                        vars.startHit = true;
                    }
                    else
                    {
                        vars.startHits = 0;
                    }
                    if (report || (bool)vars.startHit)
                        vars.Log(string.Format("Start screen {0:0.00} (required 0.90){1}",
                            startScore, (bool)vars.startHit ? " -> TIMER START" : ""));
                    }
                }
            }
        }

        // Only look at the screen while the timer runs (first split), or for the preview at any time
        bool running = timer.CurrentPhase == TimerPhase.Running;
        bool detecting = running && index == 0;
        if (!detecting && !preview) return true;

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

            if (!detecting) return true;

            if (!System.IO.File.Exists(path))
            {
                if (report) vars.Log("No reference image: split manually at the Kokiri Sword");
                return true;
            }

            DateTime changed = System.IO.File.GetLastWriteTimeUtc(path);
            if (vars.reference == null || changed != (DateTime)vars.referenceTime)
            {
                using (System.IO.MemoryStream stream = new System.IO.MemoryStream(System.IO.File.ReadAllBytes(path)))
                using (System.Drawing.Bitmap image = new System.Drawing.Bitmap(stream))
                {
                    vars.reference = vars.Shrink(image);
                }
                vars.referenceTime = changed;
            }

            byte[] live = vars.Shrink(shot);
            double score = vars.Compare((byte[])vars.reference, live);

            // Armed only after the image was NOT visible once; then 2 hits are needed
            if (score < 0.90)
            {
                vars.armed = true;
                vars.hits = 0;
            }
            else if ((bool)vars.armed)
            {
                vars.hits = (int)vars.hits + 1;
            }
            vars.hit = (int)vars.hits >= 2;

            if (report || (bool)vars.hit)
                vars.Log(string.Format("Similarity {0:0.00} (required 0.90){1}",
                    score, (bool)vars.hit ? " -> SPLIT" : ""));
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

start
{
    return (bool)vars.startHit;
}

split
{
    return vars.hit;
}
