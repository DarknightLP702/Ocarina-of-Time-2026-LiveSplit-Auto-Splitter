// OoT26 Autosplitter, version 3.3.0 - split rules from categories/*.txt or splits.txt + automatic timer start
// Folder "oot26_logs" next to this .asl file (since 2.9.0; before these files were in oot26_images):
//   log.txt          messages (no file paths, restarted on every load)
//   log_previous.txt last log with detection data from an earlier load
//   _current.png     preview image, only saved while enabled in the script settings
//   _start_area.png  the place where the Start button is looked for, saved together with the preview image
// Data folder "oot26_images" next to this .asl file:
//   region.txt       where the game picture comes from: "device: auto" (find the capture card), "device: part of a
//                    capture card name", an area of the screen (x,y,width,height) or a window ("window: part of its title")
//   categories/*.txt rules of one category (any.txt = Any%, glitchless-any.txt, ...), picked by the Run Category or the split names;
//                    since 2.10.0 more routes of a category as <category>--<route>.txt (any--forest-escape.txt)
//   splits.txt       used when no category file fits (rules matched by split name in route order, typos are tolerated)
//   *.png            reference images used by splits.txt
//   Pictures with text, one folder per language (en\ is the base, de\ German, fr\, es\, it\, ja\, pt\ ... the same):
//   start.png        Start button crop; starts the timer when shown
//   GameOver.png     "GAME OVER" lettering; pauses the splits so a death is not counted as loading zone
//   GraveyardBanner.png  "Graveyard" area name (small text with the line and ornament under it), compared only in the lower left corner
//   GraveyardBannerBig.png  the same area name in the big frame of the first visit
//   FireTempleBannerBig.png  "Fire Temple" in the big frame of the first visit (since 2.10.0, Forest Escape route of Any%)
//   TitleConfirm.png    "back to the title screen" dialog; starts a rule over
//                    All languages with pictures are recognised automatically (English is the main one)
// Privacy: only what region.txt names is captured; without any line a capture card is looked for (never a webcam).
// Nothing is sent anywhere.
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only (see LICENSE). The pictures are not covered.

state("LiveSplit") {}

startup
{
    // LiveSplit cuts long texts off, so the explanation is in the tooltip. A group that is off switches its settings off too
    settings.Add("background", true, "Check the pictures in an own thread (recommended)");
    settings.SetToolTip("background", "No missed splits while LiveSplit is busy");
    settings.Add("autoreset", false, "Reset the timer 10 seconds after a finished run");
    settings.Add("detection", true, "Detection");
    settings.Add("widestart", false, "Look for the Start button in a wider area", "detection");
    settings.SetToolTip("widestart", "Also a bit shifted, smaller or larger, for captures that crop or shrink the picture");
    settings.Add("setup", true, "Setup and help");
    settings.Add("preview", false, "Save preview image", "setup");
    settings.SetToolTip("preview", "_current.png and _start_area.png in oot26_logs, only needed for the setup");
    settings.Add("debug", false, "Debug mode: more values in the log", "setup");
    settings.SetToolTip("debug", "Start button, Game Over and brightness values every second");

    string version = "3.3.0";   // used for the log and the backup folder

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
            int copied = 0, failed = 0;
            var files = new System.Collections.Generic.List<string>(System.IO.Directory.GetFiles(folder));
            // Pictures in the language folders (en, de, fr ...); folders with a dash ("es-419") count too
            foreach (string subFolder in System.IO.Directory.GetDirectories(folder))
            {
                string subName = System.IO.Path.GetFileName(subFolder).Split('-', '_')[0].ToLowerInvariant();
                if (System.Array.IndexOf(new string[] { "en", "de", "fr", "es", "it", "nl", "pt", "ru", "ja", "zh", "ko", "pl", "th" }, subName) >= 0)
                    files.AddRange(System.IO.Directory.GetFiles(subFolder));
            }
            string categoryBackup = System.IO.Path.Combine(folder, "categories");
            if (System.IO.Directory.Exists(categoryBackup)) files.AddRange(System.IO.Directory.GetFiles(categoryBackup, "*.txt"));
            foreach (string file in files)
            {
                string name = System.IO.Path.GetFileName(file);
                string lower = name.ToLowerInvariant();
                if (lower.StartsWith("_") || lower.StartsWith("log")) continue;
                if (!lower.EndsWith(".png") && lower != "splits.txt" && lower != "region.txt"
                    && System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(file)).ToLowerInvariant() != "categories") continue;
                string target = System.IO.Path.Combine(backup, file.Substring(folder.Length + 1));
                // One file that cannot be read (held by another program) must not stop the others
                try
                {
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
                catch (Exception) { failed++; }
            }
            backupNote = "Backup in oot26_backup/v" + version + ": " + copied + " file(s) updated"
                + (failed > 0 ? ", " + failed + " could not be copied" : "");
        }
        catch (Exception e) { backupNote = "Backup failed: " + e.GetType().Name; }
    }

    // Since 2.9.0 the log and the preview pictures are in their own folder oot26_logs next to the script,
    // so they are easy to find. Before they were in oot26_images; those old files are moved once.
    string logFolder = System.IO.Path.Combine(baseDir, "oot26_logs");
    try { System.IO.Directory.CreateDirectory(logFolder); }
    catch (Exception) { logFolder = folder; }   // no write access: keep the old place
    try
    {
        if (logFolder != folder)
        {
            string oldPrevious = System.IO.Path.Combine(folder, "log_previous.txt");
            string newPrevious = System.IO.Path.Combine(logFolder, "log_previous.txt");
            if (System.IO.File.Exists(oldPrevious))
            {
                if (!System.IO.File.Exists(newPrevious)) System.IO.File.Copy(oldPrevious, newPrevious);
                System.IO.File.Delete(oldPrevious);
            }
            string oldPlaceLog = System.IO.Path.Combine(folder, "log.txt");
            if (System.IO.File.Exists(oldPlaceLog))
            {
                if (!System.IO.File.Exists(System.IO.Path.Combine(logFolder, "log.txt")) && System.IO.File.ReadAllText(oldPlaceLog).Contains(", step "))
                    System.IO.File.Copy(oldPlaceLog, newPrevious, true);
                System.IO.File.Delete(oldPlaceLog);
            }
            System.IO.File.Delete(System.IO.Path.Combine(folder, "_current.png"));
            System.IO.File.Delete(System.IO.Path.Combine(folder, "_start_area.png"));
        }
    }
    catch (Exception) { }

    // Keep the last log that contains detection data, so a reload after a run does not lose it
    try
    {
        string oldLog = System.IO.Path.Combine(logFolder, "log.txt");
        if (System.IO.File.Exists(oldLog) && System.IO.File.ReadAllText(oldLog).Contains(", step "))
            System.IO.File.Copy(oldLog, System.IO.Path.Combine(logFolder, "log_previous.txt"), true);
    }
    catch (Exception) { }

    // Start with a clean log and remove any old preview image
    try
    {
        System.IO.File.Delete(System.IO.Path.Combine(logFolder, "log.txt"));
        System.IO.File.Delete(System.IO.Path.Combine(logFolder, "_current.png"));
        System.IO.File.Delete(System.IO.Path.Combine(logFolder, "_start_area.png"));
    }
    catch (Exception) { }

    Action<string> log = text =>
    {
        try
        {
            System.IO.File.AppendAllText(System.IO.Path.Combine(logFolder, "log.txt"),
                DateTime.Now.ToString("HH:mm:ss") + "  " + text + System.Environment.NewLine);
        }
        catch (Exception) { }   // a log file held by another program must not stop the detection
    };
    log("Version " + version + ": script starting");
    log("Data folder: oot26_images, log folder: " + (logFolder == folder ? "oot26_images" : "oot26_logs"));
    if (backupNote != null) log(backupNote);
    if (!found) log("Script path not found, data folder is next to LiveSplit.exe. " + lookupError);

    // The split files next to the data folder: LiveSplit saves times into them, and the next ZIP replaces them. Copied at
    // the start and at the end, into the folder of this version, so a newer version never replaces the copies
    Action backupSplits = () =>
    {
        try
        {
            string splitFolder = System.IO.Path.Combine(baseDir, "splits");
            string target = System.IO.Path.Combine(System.IO.Path.Combine(System.IO.Path.Combine(baseDir, "oot26_backup"), "v" + version), "splits");
            int copied = 0;
            foreach (string file in found && System.IO.Directory.Exists(splitFolder)
                ? System.IO.Directory.GetFiles(splitFolder, "*.lss", System.IO.SearchOption.AllDirectories) : new string[0])
            {
                string copy = System.IO.Path.Combine(target, file.Substring(splitFolder.Length + 1));
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(copy));
                if (System.IO.File.Exists(copy))
                {
                    if (Convert.ToBase64String(System.IO.File.ReadAllBytes(copy)) == Convert.ToBase64String(System.IO.File.ReadAllBytes(file))) continue;
                    System.IO.File.Copy(copy, copy + ".old", true);
                }
                System.IO.File.Copy(file, copy, true);
                copied++;
            }
            if (copied > 0) log("Backup of the split files in oot26_backup/v" + version + "/splits: " + copied + " file(s) updated");
        }
        catch (Exception e) { log("Backup of the split files failed: " + e.GetType().Name); }
    };
    vars.BackupSplits = backupSplits;
    backupSplits();

    // Not in the ZIP: extracting a new release must never replace the file of the user. Made when it is missing
    string areaFile = System.IO.Path.Combine(folder, "region.txt");
    if (!System.IO.File.Exists(areaFile))
    {
        // Without write access the script works as with "device: auto"
        try { System.IO.File.WriteAllLines(areaFile, new string[] {
            "# Without a line without '#' a capture card is looked for by itself (needs oot26_capture.dll next to",
            "# the script; webcams are never opened).",
            "# Area of the game picture on your screen: x,y,width,height",
            "# Examples for a 1920x1080 primary monitor, window maximized:",
            "#   Elgato 4K Capture Utility:  125,56,1669,933",
            "#   Lichii:                     114,56,1691,951",
            "#   Fullscreen game:            0,0,1920,1080",
            "#   OBS fullscreen projector on a second 1920x1080 monitor right of the primary: 1920,0,1920,1080",
            "# One monitor only: capture a window instead of an area of the screen. Other windows (LiveSplit too)",
            "# may then cover it; it only must not be minimized. Write a part of its title after \"window:\".",
            "#   OBS windowed projector:     window: Projector   (or the name of the source, in any OBS language)",
            "# The game picture is the largest 16:9 area in the middle of the window, as OBS shows it. For other",
            "# windows add a second line x,y,width,height: the game picture inside the window (without title bar).",
            "# Capture card without any window (needs oot26_capture.dll next to the script): write a part of its",
            "# name after \"device:\". Several device lines are tried in order, an area or window after them is used",
            "# when no device works. While OBS has the card, no other program can read it: start the Virtual Camera",
            "# in OBS (Output Type: Source, your game capture). \"auto\" then reads it, unless an own area or window",
            "# is set here.",
            "#   device: auto",
            "#   device: Game Capture 4K60",
            "#   device: OBS Virtual Camera",
            "# The card is looked for by itself. The area below is only used when no card can be read (Elgato 4K",
            "# Capture Utility, maximized): change it if your game is shown elsewhere.",
            "device: auto",
            "125,56,1669,933"
        }); }
        catch (Exception e) { log("region.txt could not be created: " + e.GetType().Name); }
    }

    // region.txt: an area of the screen (x,y,width,height), or "window: part of a window title" to capture that
    // window itself. An optional second line x,y,width,height is then the game picture inside the window
    string areaWindow = null;                                             // null = an area of the screen
    System.Drawing.Rectangle areaRect = System.Drawing.Rectangle.Empty;   // empty = not set
    var deviceNames = new System.Collections.Generic.List<string>();      // "device:" lines, tried in this order
    Func<string> readArea = () =>
    {
        deviceNames.Clear();
        bool areaDone = false;
        string window = null;
        System.Drawing.Rectangle rect = System.Drawing.Rectangle.Empty;
        string problem = null;
        // Missing and it could not be made: the same as an empty file, a capture card is looked for
        foreach (string raw in System.IO.File.Exists(areaFile) ? System.IO.File.ReadAllLines(areaFile) : new string[0])
        {
            string line = raw.Trim();
            if (line == "" || line.StartsWith("#")) continue;
            System.Text.RegularExpressions.Match device = System.Text.RegularExpressions.Regex.Match(
                line, @"^device\s*[:=](.*)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (device.Success)
            {
                if (device.Groups[1].Value.Trim() != "") deviceNames.Add(device.Groups[1].Value.Trim());
                continue;
            }
            if (areaDone) continue;   // only the first area counts
            System.Text.RegularExpressions.Match named = System.Text.RegularExpressions.Regex.Match(
                line, @"^window\s*[:=](.*)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (named.Success && window == null)
            {
                window = named.Groups[1].Value.Trim();
                if (window == "")
                {
                    problem = "region.txt is invalid: write a part of the window title after \"window:\"";
                    break;
                }
                continue;   // the game picture inside the window may follow
            }
            string[] p = line.Split(',');
            int x, y, w, h;
            if (p.Length != 4 || !int.TryParse(p[0].Trim(), out x) || !int.TryParse(p[1].Trim(), out y)
                || !int.TryParse(p[2].Trim(), out w) || !int.TryParse(p[3].Trim(), out h) || w <= 0 || h <= 0)
                problem = "region.txt is invalid: expected x,y,width,height with whole numbers, width and height above 0";
            else if (window != null && (x < 0 || y < 0))
                problem = "region.txt is invalid: x and y inside a window cannot be below 0";
            else rect = new System.Drawing.Rectangle(x, y, w, h);
            areaDone = true;
            if (problem != null) break;
        }
        areaWindow = problem == null ? window : null;
        areaRect = problem == null ? rect : System.Drawing.Rectangle.Empty;
        // Nothing is set up: look for a capture card
        if (problem == null && deviceNames.Count == 0 && window == null && rect.IsEmpty) deviceNames.Add("auto");
        return problem;
    };

    // Window capture needs a few Windows functions (user32.dll). A script cannot declare them, so they are defined
    // in a small in-memory assembly. Nothing is written to disk
    Func<IntPtr, IntPtr, string, string, IntPtr> findWindowEx = null;
    Func<IntPtr, System.Text.StringBuilder, int, int> getWindowText = null;
    Func<IntPtr, uint[], uint> getWindowProcess = null;
    Func<IntPtr, bool> isWindow = null;
    Func<IntPtr, bool> isWindowVisible = null;
    Func<IntPtr, bool> isIconic = null;
    Func<IntPtr, int[], bool> getWindowRect = null;
    Func<IntPtr, int[], bool> getClientRect = null;
    Func<IntPtr, int[], bool> clientToScreen = null;
    Func<IntPtr, IntPtr, uint, bool> printWindow = null;
    Func<IntPtr, IntPtr> setThreadDpi = null;
    string nativeError = null;
    try
    {
        System.Reflection.Emit.TypeBuilder nativeType = System.AppDomain.CurrentDomain.DefineDynamicAssembly(
                new System.Reflection.AssemblyName("OoT26Native"), System.Reflection.Emit.AssemblyBuilderAccess.Run)
            .DefineDynamicModule("OoT26Native")
            .DefineType("User32", System.Reflection.TypeAttributes.Public | System.Reflection.TypeAttributes.Class);
        Action<string, System.Type, System.Type[]> import = (name, result, parameters) =>
        {
            System.Reflection.Emit.MethodBuilder method = nativeType.DefinePInvokeMethod(name, "user32.dll",
                System.Reflection.MethodAttributes.Public | System.Reflection.MethodAttributes.Static
                    | System.Reflection.MethodAttributes.PinvokeImpl | System.Reflection.MethodAttributes.HideBySig,
                System.Reflection.CallingConventions.Standard, result, parameters,
                System.Runtime.InteropServices.CallingConvention.Winapi, System.Runtime.InteropServices.CharSet.Unicode);
            method.SetImplementationFlags(method.GetMethodImplementationFlags() | System.Reflection.MethodImplAttributes.PreserveSig);
        };
        import("FindWindowExW", typeof(IntPtr), new System.Type[] { typeof(IntPtr), typeof(IntPtr), typeof(string), typeof(string) });
        import("GetWindowTextW", typeof(int), new System.Type[] { typeof(IntPtr), typeof(System.Text.StringBuilder), typeof(int) });
        import("GetWindowThreadProcessId", typeof(uint), new System.Type[] { typeof(IntPtr), typeof(uint[]) });
        import("IsWindow", typeof(bool), new System.Type[] { typeof(IntPtr) });
        import("IsWindowVisible", typeof(bool), new System.Type[] { typeof(IntPtr) });
        import("IsIconic", typeof(bool), new System.Type[] { typeof(IntPtr) });
        import("GetWindowRect", typeof(bool), new System.Type[] { typeof(IntPtr), typeof(int[]) });
        import("GetClientRect", typeof(bool), new System.Type[] { typeof(IntPtr), typeof(int[]) });
        import("ClientToScreen", typeof(bool), new System.Type[] { typeof(IntPtr), typeof(int[]) });
        import("PrintWindow", typeof(bool), new System.Type[] { typeof(IntPtr), typeof(IntPtr), typeof(uint) });
        import("SetThreadDpiAwarenessContext", typeof(IntPtr), new System.Type[] { typeof(IntPtr) });
        System.Type user32 = nativeType.CreateType();
        findWindowEx = (Func<IntPtr, IntPtr, string, string, IntPtr>)Delegate.CreateDelegate(
            typeof(Func<IntPtr, IntPtr, string, string, IntPtr>), user32.GetMethod("FindWindowExW"));
        getWindowText = (Func<IntPtr, System.Text.StringBuilder, int, int>)Delegate.CreateDelegate(
            typeof(Func<IntPtr, System.Text.StringBuilder, int, int>), user32.GetMethod("GetWindowTextW"));
        getWindowProcess = (Func<IntPtr, uint[], uint>)Delegate.CreateDelegate(
            typeof(Func<IntPtr, uint[], uint>), user32.GetMethod("GetWindowThreadProcessId"));
        isWindow = (Func<IntPtr, bool>)Delegate.CreateDelegate(typeof(Func<IntPtr, bool>), user32.GetMethod("IsWindow"));
        isWindowVisible = (Func<IntPtr, bool>)Delegate.CreateDelegate(typeof(Func<IntPtr, bool>), user32.GetMethod("IsWindowVisible"));
        isIconic = (Func<IntPtr, bool>)Delegate.CreateDelegate(typeof(Func<IntPtr, bool>), user32.GetMethod("IsIconic"));
        getWindowRect = (Func<IntPtr, int[], bool>)Delegate.CreateDelegate(typeof(Func<IntPtr, int[], bool>), user32.GetMethod("GetWindowRect"));
        getClientRect = (Func<IntPtr, int[], bool>)Delegate.CreateDelegate(typeof(Func<IntPtr, int[], bool>), user32.GetMethod("GetClientRect"));
        clientToScreen = (Func<IntPtr, int[], bool>)Delegate.CreateDelegate(typeof(Func<IntPtr, int[], bool>), user32.GetMethod("ClientToScreen"));
        printWindow = (Func<IntPtr, IntPtr, uint, bool>)Delegate.CreateDelegate(
            typeof(Func<IntPtr, IntPtr, uint, bool>), user32.GetMethod("PrintWindow"));
        setThreadDpi = (Func<IntPtr, IntPtr>)Delegate.CreateDelegate(
            typeof(Func<IntPtr, IntPtr>), user32.GetMethod("SetThreadDpiAwarenessContext"));
    }
    catch (Exception e) { nativeError = e.GetType().Name; }

    // Check region.txt once and explain problems in the log
    string loadProblem = "";
    try
    {
        string problem = readArea();
        if (problem != null)
        {
            log(problem);
            loadProblem = problem;
        }
        else if (deviceNames.Count > 0 && areaWindow == null && areaRect.IsEmpty) { }   // only devices: see below
        else if (areaWindow != null)
        {
            log("Capture window: title contains \"" + areaWindow + "\", game picture: " + (areaRect.IsEmpty
                ? "largest 16:9 area in the middle of the window"
                : string.Format("{0},{1},{2},{3} inside the window", areaRect.X, areaRect.Y, areaRect.Width, areaRect.Height)));
            if (nativeError != null)
                log("Warning: window capture is not possible here (" + nativeError + "): use an area of the screen in region.txt");
        }
        else if (!areaRect.IsEmpty)
        {
            log(string.Format("Capture region: {0},{1},{2},{3}", areaRect.X, areaRect.Y, areaRect.Width, areaRect.Height));
            if (!System.Windows.Forms.SystemInformation.VirtualScreen.Contains(areaRect))
                log("Warning: region.txt reaches outside the screens (or Windows scaling is not 100%): check the preview");
        }
        if (problem == null && deviceNames.Count > 0)
            log("Capture device from region.txt (\"auto\" = found by itself): " + string.Join(", then ", deviceNames.ToArray())
                + (areaWindow != null || !areaRect.IsEmpty ? " (the area or window is used when no device works)" : ""));
        if (problem == null && !areaRect.IsEmpty && Math.Abs((double)areaRect.Width / areaRect.Height - 16.0 / 9.0) > 0.09)
            log("Warning: the region is not 16:9, it may include borders: check the preview");
    }
    catch (Exception e) { log("region.txt could not be checked: " + e.GetType().Name); }

    // The first visible window whose title contains the text (LiveSplit's own windows never count). A window that
    // is not minimized is preferred
    uint own = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
    Func<string, IntPtr> findWindow = part =>
    {
        IntPtr minimized = IntPtr.Zero;
        IntPtr handle = IntPtr.Zero;
        for (int n = 0; n < 5000; n++)
        {
            handle = findWindowEx(IntPtr.Zero, handle, null, null);   // next top-level window
            if (handle == IntPtr.Zero) break;
            if (!isWindowVisible(handle)) continue;
            System.Text.StringBuilder title = new System.Text.StringBuilder(512);
            getWindowText(handle, title, title.Capacity);
            if (title.ToString().IndexOf(part, StringComparison.OrdinalIgnoreCase) < 0) continue;
            uint[] process = new uint[1];
            getWindowProcess(handle, process);
            if (process[0] == own) continue;
            if (!isIconic(handle)) return handle;
            if (minimized == IntPtr.Zero) minimized = handle;
        }
        return minimized;
    };

    // Why nothing was captured (null = a picture was captured); the checks write it to the log once
    string captureNote = null;
    Func<string> captureProblem = () => captureNote;
    IntPtr windowHandle = IntPtr.Zero;
    DateTime nextWindowSearch = DateTime.MinValue;
    string windowSeen = "";   // size of the window as last written to the log
    DateTime nextWindowLog = DateTime.MinValue;
    bool dpiCalls = true;     // false once Windows turned out to be too old for them

    // Picture of a window, taken from the window itself and not from the screen: it does not matter what covers it.
    // PrintWindow with "render full content" (Windows 8.1 and newer) also works for windows drawn by the graphics
    // card, like an OBS projector. A minimized window has no picture
    Func<System.Drawing.Bitmap> grabWindow = () =>
    {
        if (nativeError != null)
        {
            captureNote = "Window capture is not possible here (" + nativeError + "): use an area of the screen in region.txt";
            return null;
        }
        if (windowHandle != IntPtr.Zero && !isWindow(windowHandle)) windowHandle = IntPtr.Zero;   // window closed
        if (windowHandle == IntPtr.Zero)
        {
            if (DateTime.UtcNow >= nextWindowSearch)
            {
                nextWindowSearch = DateTime.UtcNow.AddSeconds(1);
                windowHandle = findWindow(areaWindow);
                windowSeen = "";
            }
            if (windowHandle == IntPtr.Zero)
            {
                captureNote = "No window with \"" + areaWindow + "\" in its title: open it (see region.txt). Waiting for it";
                return null;
            }
        }
        if (isIconic(windowHandle))
        {
            captureNote = "The window \"" + areaWindow + "\" is minimized: nothing can be captured. Restore it; other windows may cover it";
            return null;
        }

        // Sizes in real pixels, also with Windows scaling above 100 % (Windows 10 1607 and newer; older: as before)
        IntPtr oldDpi = IntPtr.Zero;
        if (dpiCalls)
        {
            try
            {
                oldDpi = setThreadDpi(new IntPtr(-4));
                if (oldDpi == IntPtr.Zero) oldDpi = setThreadDpi(new IntPtr(-3));
            }
            catch (Exception) { dpiCalls = false; }
        }
        try
        {
            int[] outer = new int[4];    // left, top, right, bottom on the screen, with title bar and borders
            int[] inner = new int[4];    // 0, 0, width, height of the content
            int[] origin = new int[2];   // where the content starts on the screen
            if (!getWindowRect(windowHandle, outer) || !getClientRect(windowHandle, inner)
                || !clientToScreen(windowHandle, origin) || inner[2] <= 0 || inner[3] <= 0
                || outer[2] - outer[0] <= 0 || outer[3] - outer[1] <= 0)
            {
                captureNote = "The window \"" + areaWindow + "\" has no visible content";
                return null;
            }
            System.Drawing.Rectangle content = new System.Drawing.Rectangle(
                origin[0] - outer[0], origin[1] - outer[1], inner[2], inner[3]);

            // Game picture inside the content: as set in region.txt, or the largest 16:9 area in the middle
            // (an OBS projector shows its picture as large as it fits, centred)
            System.Drawing.Rectangle picture = areaRect;
            if (picture.IsEmpty)
            {
                int w = content.Width, h = (int)Math.Round(content.Width * 9.0 / 16.0);
                if (h > content.Height)
                {
                    h = content.Height;
                    w = (int)Math.Round(content.Height * 16.0 / 9.0);
                }
                picture = new System.Drawing.Rectangle((content.Width - w) / 2, (content.Height - h) / 2, w, h);
            }
            else if (picture.Right > content.Width || picture.Bottom > content.Height)
            {
                captureNote = string.Format("The area in region.txt does not fit into the window \"{0}\" (its content is {1}x{2})",
                    areaWindow, content.Width, content.Height);
                return null;
            }
            picture.Offset(content.Location);

            using (System.Drawing.Bitmap whole = new System.Drawing.Bitmap(
                outer[2] - outer[0], outer[3] - outer[1], System.Drawing.Imaging.PixelFormat.Format32bppRgb))
            {
                bool printed;
                using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(whole))
                {
                    IntPtr dc = g.GetHdc();
                    try { printed = printWindow(windowHandle, dc, 2); }   // 2 = PW_RENDERFULLCONTENT
                    finally { g.ReleaseHdc(dc); }
                }
                picture.Intersect(new System.Drawing.Rectangle(0, 0, whole.Width, whole.Height));
                if (!printed || picture.Width <= 0 || picture.Height <= 0)
                {
                    captureNote = "The window \"" + areaWindow + "\" could not be captured";
                    return null;
                }
                string seen = string.Format("content {0}x{1}, game picture {2},{3},{4},{5}", content.Width, content.Height,
                    picture.X - content.X, picture.Y - content.Y, picture.Width, picture.Height);
                if (seen != windowSeen && DateTime.UtcNow >= nextWindowLog)   // not ten lines a second while it is resized
                {
                    windowSeen = seen;
                    nextWindowLog = DateTime.UtcNow.AddSeconds(2);
                    log("Window \"" + areaWindow + "\" found: " + seen + " (check the preview)");
                }
                captureNote = null;
                return whole.Clone(picture, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            }
        }
        finally
        {
            if (oldDpi != IntPtr.Zero)
            {
                try { setThreadDpi(oldDpi); }
                catch (Exception) { }
            }
        }
    };

    // Capture devices are read by oot26_capture.dll (next to the script). It is loaded from its bytes, so a
    // downloaded file is not blocked and can be replaced while LiveSplit runs
    System.Type deviceType = null;
    string deviceDllProblem = null;
    IDisposable deviceOpen = null;
    // A new region.txt has this area (Elgato 4K Capture Utility) below "device: auto"
    System.Drawing.Rectangle exampleArea = new System.Drawing.Rectangle(125, 56, 1669, 933);
    Func<System.Drawing.Bitmap> deviceGrab = null;
    DateTime nextDeviceTry = DateTime.MinValue;
    int deviceMisses = 0;
    DateTime deviceOpenedAt = DateTime.MinValue;
    int deviceStallWait = 0;     // seconds until a device that stopped is opened again
    bool deviceWorked = false;   // it has delivered pictures since region.txt was read
    string deviceNote = null;   // why the device is not used
    string deviceNoteLogged = null;   // fallback message as last written to the log
    // With every picture of the card: fetched before the check, so that LiveSplit never waits for the card
    System.Drawing.Bitmap fetched = null;
    Action fetchPicture = () =>
    {
        Func<System.Drawing.Bitmap> from = deviceGrab;
        // The check before did not get to its picture (an error), or there is no card: a rest, so that the thread never runs without a
        // pause, and a new picture instead of the old one
        if (fetched != null || from == null) System.Threading.Thread.Sleep(10);
        if (fetched != null) fetched.Dispose();
        fetched = null;
        try { if (from != null) fetched = from(); }
        catch (Exception) { }   // the card was closed at this moment
    };
    Action closeDevice = () =>
    {
        if (deviceOpen != null) deviceOpen.Dispose();
        deviceOpen = null;
        deviceGrab = null;
        deviceMisses = 0;
    };
    Func<System.Drawing.Bitmap> grabDevice = () =>
    {
        if (deviceOpen == null)
        {
            if (DateTime.UtcNow < nextDeviceTry) return null;
            nextDeviceTry = DateTime.UtcNow.AddSeconds(Math.Max(10, deviceStallWait));
            if (deviceType == null)
            {
                string dll = System.IO.Path.Combine(baseDir, "oot26_capture.dll");
                try
                {
                    if (!System.IO.File.Exists(dll)) throw new System.IO.FileNotFoundException();
                    deviceType = System.Reflection.Assembly.Load(System.IO.File.ReadAllBytes(dll)).GetType("OoT26.CaptureDevice", true);
                }
                catch (Exception e)
                {
                    deviceDllProblem = "oot26_capture.dll (next to the script) could not be loaded: " + e.GetType().Name;
                    deviceNote = deviceDllProblem;
                    return null;
                }
                // Only the .asl replaced after an update: the old DLL still works, but without the newer fixes
                Version helper = deviceType.Assembly.GetName().Version;
                log("Capture helper " + helper.ToString(3) + " loaded");
                if (helper < new Version(2, 5))
                    log("Warning: oot26_capture.dll is older than the script (needs 2.5.0, from the ZIP of version " + version
                        + "). " + (helper < new Version(2, 3) ? "Capture cards that refuse 1920x1080 are not tried with less data. " : "")
                        + (helper < new Version(2, 4) ? "The OBS Virtual Camera is not used by itself while OBS has the capture card. " : "")
                        + "A capture card with wrong time stamps can stop delivering pictures");
            }
            var reasons = new System.Collections.Generic.List<string>();
            // "auto" stands for every capture card the helper finds
            var tries = new System.Collections.Generic.List<string>();
            var cards = new System.Collections.Generic.List<string>();   // those found by "auto"
            foreach (string wanted in deviceNames)
            {
                if (!wanted.Equals("auto", StringComparison.OrdinalIgnoreCase))
                {
                    if (!tries.Contains(wanted)) tries.Add(wanted);
                    continue;
                }
                System.Reflection.MethodInfo find = deviceType.GetMethod("AutoDevices");
                if (find == null)
                {
                    reasons.Add("auto: oot26_capture.dll is older than the script");
                    continue;
                }
                // The OBS Virtual Camera counts when region.txt has no area or window of the user's own to fall back to:
                // none at all, or still the example area. An own area or window is the user's choice and
                // wins. Helper 2.4 leaves the camera out while it is not started in OBS; an older helper would open
                // it with its logo, so there it only counts without any fallback, as before
                bool ownFallback = areaWindow != null || !(areaRect.IsEmpty || areaRect == exampleArea);
                if (deviceType.Assembly.GetName().Version < new Version(2, 4))
                    ownFallback = areaWindow != null || !areaRect.IsEmpty;
                string[] foundCards = (string[])find.Invoke(null, new object[] { !ownFallback });
                foreach (string card in foundCards)
                {
                    cards.Add(card);
                    if (!tries.Contains(card)) tries.Add(card);
                }
                if (foundCards.Length == 0)
                {
                    string[] all = (string[])deviceType.GetMethod("Devices").Invoke(null, null);
                    reasons.Add("no capture card found, video devices of this PC: "
                        + (all.Length == 0 ? "none" : string.Join(", ", all)));
                }
            }
            System.Drawing.Bitmap early = null;
            foreach (string name in tries)
            {
                try
                {
                    object opened = deviceType.GetMethod("Open").Invoke(null, new object[] { name });
                    deviceOpen = (IDisposable)opened;
                    deviceGrab = (Func<System.Drawing.Bitmap>)Delegate.CreateDelegate(
                        typeof(Func<System.Drawing.Bitmap>), opened, "Grab");
                    // A card found by itself must also show something, otherwise the next one is tried
                    if (cards.Contains(name))
                    {
                        for (int attempt = 0; attempt < 3 && early == null; attempt++) early = deviceGrab();
                        if (early == null)
                        {
                            closeDevice();
                            reasons.Add("\"" + name + "\": delivers no picture");
                            continue;
                        }
                    }
                    log("Capture device opened: " + deviceType.GetProperty("Name").GetValue(opened, null)
                        + ", " + deviceType.GetProperty("Info").GetValue(opened, null));
                    // Otherwise nobody learns why a card is not used while the next one or the OBS Virtual Camera works
                    if (reasons.Count > 0) log("Tried before it without success: " + string.Join("; ", reasons.ToArray()));
                    if (cards.Count > 1)
                        log("Capture cards found: " + string.Join(", ", cards.ToArray())
                            + " (to use another one, write \"device: part of its name\" into region.txt)");
                    break;
                }
                catch (System.Reflection.TargetInvocationException e)
                {
                    reasons.Add("\"" + name + "\": " + e.InnerException.Message);
                }
            }
            if (deviceOpen == null)
            {
                deviceNote = "Capture device not available (" + string.Join("; ", reasons.ToArray()) + ")";
                return null;
            }
            deviceOpenedAt = DateTime.UtcNow;
            if (early != null)
            {
                deviceWorked = true;
                return early;
            }
        }
        System.Drawing.Bitmap picture = fetched;
        fetched = null;
        if (picture == null) picture = deviceGrab();
        if (picture != null)
        {
            deviceMisses = 0;
            deviceWorked = true;
            return picture;
        }
        // No picture for a second, three times in a row: close and open again later. At once if it worked for two
        // minutes, otherwise after 10, 20 and then 40 s: opening a card can disturb other programs that show it
        deviceNote = "The capture device delivers no picture";
        if (++deviceMisses < 3) return null;
        deviceStallWait = DateTime.UtcNow - deviceOpenedAt > TimeSpan.FromMinutes(2) ? 0
            : Math.Min(40, Math.Max(10, deviceStallWait * 2));
        nextDeviceTry = DateTime.UtcNow.AddSeconds(deviceStallWait);
        System.Reflection.PropertyInfo delivery = deviceType.GetProperty("Delivery");   // since helper 2.5
        log("Capture device stopped" + (delivery == null ? "" : ": " + delivery.GetValue(deviceOpen, null)) + ". Opened again "
            + (deviceStallWait == 0 ? "now" : "in " + deviceStallWait + " s"));
        closeDevice();
        return null;
    };

    // region.txt is read again only when the file changes (not ten times a second). While it is missing (deleted, or an
    // editor is replacing it), the last one counts
    DateTime areaStamp = DateTime.MinValue;
    string areaProblem = null;
    Func<System.Drawing.Bitmap> grab = () =>
    {
        DateTime stamp = areaStamp != DateTime.MinValue && !System.IO.File.Exists(areaFile) ? areaStamp : System.IO.File.GetLastWriteTimeUtc(areaFile);
        if (stamp != areaStamp)
        {
            areaProblem = readArea();   // a file that cannot be read throws: it is read again on the next check
            areaStamp = stamp;
            windowHandle = IntPtr.Zero;
            nextWindowSearch = DateTime.MinValue;
            closeDevice();
            if (fetched != null) fetched.Dispose();   // of the card before
            fetched = null;
            nextDeviceTry = DateTime.MinValue;
            deviceStallWait = 0;
            deviceWorked = false;
        }
        if (areaProblem != null)
        {
            captureNote = areaProblem;
            return null;
        }
        if (deviceNames.Count > 0)
        {
            System.Drawing.Bitmap picture = grabDevice();
            if (picture != null)
            {
                captureNote = null;
                deviceNoteLogged = null;
                return picture;
            }
            // A device that has worked and stops: the example area would only show other windows
            if (areaWindow != null || !(areaRect.IsEmpty || areaRect == exampleArea && deviceWorked))
            {
                // A fallback is configured: say once that it is used (without it, the reason goes to captureNote)
                if (deviceNote != null && deviceNote != deviceNoteLogged)
                {
                    deviceNoteLogged = deviceNote;
                    log(deviceNote + ": using the " + (areaWindow != null ? "window" : "screen area") + " from region.txt");
                    // A new region.txt has this area for the Elgato 4K Capture Utility below "device: auto". With
                    // another program (or an OBS projector) it does not show the game picture, and nothing splits
                    if (areaWindow == null && areaRect == exampleArea)
                        log("Warning: 125,56,1669,933 is the example area of region.txt (Elgato 4K Capture Utility, maximized,"
                            + " 1920x1080). If the game picture is shown elsewhere, write its area into region.txt and check"
                            + " _current.png (setting \"Save preview image\"). With OBS: start its Virtual Camera (Output Type:"
                            + " Source, the game capture), it is then read instead of the card");
                }
            }
            else
            {
                captureNote = deviceNote;
                return null;
            }
        }
        if (areaWindow != null) return grabWindow();
        if (areaRect.IsEmpty)
        {
            // not configured: capture nothing
            captureNote = "region.txt is not set up: add a line x,y,width,height (or window: part of a window title)";
            return null;
        }
        captureNote = null;
        {
            System.Drawing.Rectangle r = areaRect;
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

    // A black border around the whole game picture (screen size of the console below 100 %, a source in OBS that is a bit too small) is
    // found by itself and cut off, see src/component/Borders.cs: black on all four sides, as wide left as right and above as below,
    // the rest 16:9, in 30 bright pictures that differ, and with a sharp edge
    System.Drawing.Size borderSize = System.Drawing.Size.Empty;
    System.Drawing.Rectangle borderInner = System.Drawing.Rectangle.Empty;
    DateTime borderNext = DateTime.MinValue;
    int borderCount = 0, borderWrong = 0;
    int[] borderLeast = new int[4], borderSharp = new int[4];   // left, right, top, bottom
    byte[] borderLast = null;
    Action borderRestart = () =>
    {
        borderCount = borderWrong = 0;
        borderLast = null;
        for (int side = 0; side < 4; side++)
        {
            borderLeast[side] = int.MaxValue;
            borderSharp[side] = 0;
        }
    };
    // Whether more than one point of a line is brighter. "line": counted from the edge of the picture
    Func<System.Drawing.Imaging.BitmapData, int, int, int, bool> borderAbove = (data, side, line, limit) =>
    {
        int bright = 0, points = side < 2 ? data.Height : data.Width;
        byte[] three = new byte[3];
        for (int p = 0; p < points; p += 4)
        {
            int x = side == 0 ? line : side == 1 ? data.Width - 1 - line : p, y = side == 2 ? line : side == 3 ? data.Height - 1 - line : p;
            System.Runtime.InteropServices.Marshal.Copy(new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride + x * 3), three, 0, 3);
            if (Math.Max(three[0], Math.Max(three[1], three[2])) > limit && ++bright > 1) return true;
        }
        return false;
    };
    Func<System.Drawing.Bitmap, bool> borderLook = shot =>
    {
        int width = shot.Width, height = shot.Height;
        if (width < 320 || height < 180) return false;
        System.Drawing.Imaging.BitmapData data = shot.LockBits(new System.Drawing.Rectangle(0, 0, width, height),
            System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
        try
        {
            int[] depth = new int[4];
            bool[] edge = new bool[4];
            for (int side = 0; side < 4; side++)
            {
                int most = (int)((side < 2 ? width : height) * 0.10);
                while (depth[side] < most && !borderAbove(data, side, depth[side], 24)) depth[side]++;
                for (int more = 0; more < 3 && !edge[side]; more++) edge[side] = borderAbove(data, side, depth[side] + more, 60);
            }
            if (!borderInner.IsEmpty)
            {
                // The border is gone or smaller: the whole picture counts again
                int[] now = { borderInner.Left, width - borderInner.Right, borderInner.Top, height - borderInner.Bottom };
                bool gone = false;
                for (int side = 0; side < 4; side++) if (depth[side] < now[side] - 2) gone = true;
                borderWrong = gone ? borderWrong + 1 : 0;
                if (borderWrong < 2) return false;
                log("The black border around the game is gone, the whole picture counts again");
                borderInner = System.Drawing.Rectangle.Empty;
                borderRestart();
                return false;
            }
            // Only bright pictures that differ from the one before say something: a menu that stands still is one picture
            byte[] points = new byte[32 * 18 * 3], three = new byte[3];
            long sum = 0;
            for (int y = 0; y < 18; y++)
                for (int x = 0; x < 32; x++)
                {
                    System.Runtime.InteropServices.Marshal.Copy(new IntPtr(data.Scan0.ToInt64() + (long)((2 * y + 1) * height / 36) * data.Stride + (2 * x + 1) * width / 64 * 3), three, 0, 3);
                    for (int c = 0; c < 3; c++)
                    {
                        points[(y * 32 + x) * 3 + c] = three[c];
                        sum += three[c];
                    }
                }
            if (sum < 30L * points.Length) return false;
            long differ = 0;
            if (borderLast != null) for (int p = 0; p < points.Length; p++) differ += Math.Abs(points[p] - borderLast[p]);
            if (borderLast != null && differ < 8L * points.Length) return false;
            borderLast = points;
            borderCount++;
            for (int side = 0; side < 4; side++)
            {
                if (depth[side] < borderLeast[side])
                {
                    if (depth[side] < borderLeast[side] - 2) borderSharp[side] = 0;
                    borderLeast[side] = depth[side];
                }
                if (edge[side] && depth[side] <= borderLeast[side] + 2) borderSharp[side]++;
            }
        }
        finally { shot.UnlockBits(data); }
        if (borderCount < 30) return false;
        bool some = true, clear = true;
        for (int side = 0; side < 4; side++)
        {
            if (borderLeast[side] < (side < 2 ? width : height) * 0.005) some = false;
            if (borderSharp[side] < 3) clear = false;
        }
        int[] l = borderLeast;
        System.Drawing.Rectangle inner = new System.Drawing.Rectangle(l[0], l[2], width - l[0] - l[1], height - l[2] - l[3]);
        if (some && clear && Math.Abs(l[0] - l[1]) <= width * 0.005 && Math.Abs(l[2] - l[3]) <= height * 0.005
            && Math.Abs(inner.Width * 9.0 / (inner.Height * 16.0) - 1) <= 0.01)
        {
            borderInner = inner;
            borderWrong = 0;
            log(string.Format("Black border around the game found and cut off: left {0}, right {1}, top {2}, bottom {3} of {4}x{5}. Better: screen size 100 % in the settings of the console, or the source as big as the picture in OBS",
                l[0], l[1], l[2], l[3], width, height));
        }
        else if (!some || borderCount >= 90) borderRestart();   // a border can come later
        return true;
    };
    // The picture without its border. A new picture replaces "shot", which is disposed then
    Func<System.Drawing.Bitmap, DateTime, System.Drawing.Bitmap> cutBorder = (shot, now) =>
    {
        if (shot == null) return null;
        if (shot.Size != borderSize)
        {
            borderSize = shot.Size;
            borderInner = System.Drawing.Rectangle.Empty;
            borderRestart();
        }
        if (now >= borderNext || borderNext > now.AddSeconds(2))
        {
            borderNext = now.AddSeconds(1);
            borderLook(shot);
        }
        if (borderInner.IsEmpty) return shot;
        using (shot)
        {
            System.Drawing.Rectangle part = borderInner;
            System.Drawing.Bitmap made = new System.Drawing.Bitmap(part.Width, part.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            System.Drawing.Imaging.BitmapData from = shot.LockBits(part, System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            try
            {
                System.Drawing.Imaging.BitmapData to = made.LockBits(new System.Drawing.Rectangle(0, 0, part.Width, part.Height),
                    System.Drawing.Imaging.ImageLockMode.WriteOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
                try
                {
                    byte[] row = new byte[part.Width * 3];
                    for (int y = 0; y < part.Height; y++)
                    {
                        System.Runtime.InteropServices.Marshal.Copy(new IntPtr(from.Scan0.ToInt64() + (long)y * from.Stride), row, 0, row.Length);
                        System.Runtime.InteropServices.Marshal.Copy(row, 0, new IntPtr(to.Scan0.ToInt64() + (long)y * to.Stride), row.Length);
                    }
                }
                finally { made.UnlockBits(to); }
            }
            finally { shot.UnlockBits(from); }
            return made;
        }
    };
    Func<System.Drawing.Bitmap> grabGame = () => cutBorder(grab(), DateTime.UtcNow);

    // Average colour of a part of the picture: red, green, blue
    Func<System.Drawing.Bitmap, System.Drawing.Rectangle, double[]> average = (image, area) =>
    {
        long[] sum = new long[3];
        System.Drawing.Imaging.BitmapData data = image.LockBits(area, System.Drawing.Imaging.ImageLockMode.ReadOnly,
            System.Drawing.Imaging.PixelFormat.Format24bppRgb);
        try
        {
            byte[] row = new byte[area.Width * 3];
            for (int y = 0; y < area.Height; y++)
            {
                System.Runtime.InteropServices.Marshal.Copy(new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride), row, 0, row.Length);
                for (int i = 0; i < row.Length; i++) sum[2 - i % 3] += row[i];
            }
        }
        finally { image.UnlockBits(data); }
        double count = area.Width * area.Height;
        return new double[] { sum[0] / count, sum[1] / count, sum[2] / count };
    };

    // A button of the menu: brightness of its upper frame (highlighted 250, plain 90)
    Func<System.Drawing.Bitmap, System.Drawing.Rectangle, double> frameLight = (image, button) =>
    {
        if (button.X < 0 || button.Y < 0 || button.Right > image.Width || button.Bottom > image.Height) return 0.0;
        double best = 0;
        for (int y = 0; y <= button.Height * 16 / 82; y++)
        {
            double[] row = average(image, new System.Drawing.Rectangle(button.X + button.Width * 40 / 310, button.Y + y,
                Math.Max(1, button.Width * 230 / 310), 1));
            best = Math.Max(best, (row[0] + row[1] + row[2]) / 3);
        }
        return best;
    };

    // Blue in relation to red inside of a button, left and right of the longest word
    Func<System.Drawing.Bitmap, System.Drawing.Rectangle, double> insideBlue = (image, button) =>
    {
        if (button.X < 0 || button.Y < 0 || button.Right > image.Width || button.Bottom > image.Height) return 0.0;
        int width = Math.Max(1, button.Width * 26 / 310), top = button.Y + button.Height * 22 / 82, height = Math.Max(1, button.Height * 38 / 82);
        double[] left = average(image, new System.Drawing.Rectangle(button.X + button.Width * 18 / 310, top, width, height));
        double[] right = average(image, new System.Drawing.Rectangle(button.X + button.Width * 266 / 310, top, width, height));
        return (left[2] + right[2]) / Math.Max(1.0, left[0] + right[0]);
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

    // The same for a part of a captured picture, but more than twice as fast: the pixels are added up here, with the weights GDI+ uses for
    // HighQualityBilinear (see src/component/Shrink.cs, the component does the same). Every pixel belongs to two neighbours, with the
    // shares 1-t and t. The pictures of the rules are shrunk by GDI+ as before
    Func<System.Drawing.Bitmap, System.Drawing.Rectangle, byte[]> shrinkPart = (image, part) =>
    {
        if (part.Width < 64 || part.Height < 36)   // nothing to shrink
        {
            using (System.Drawing.Bitmap cut = image.Clone(part, System.Drawing.Imaging.PixelFormat.Format24bppRgb)) return shrink(cut);
        }
        double scaleX = part.Width / 64.0, scaleY = part.Height / 36.0;
        int[] first = new int[65];
        double[] offset = new double[64], weight = new double[65];
        for (int i = 0; i <= 64; i++) first[i] = i == 64 ? part.Width : (int)Math.Ceiling(i * scaleX - 1e-9);
        for (int i = 0; i < 64; i++)
        {
            offset[i] = first[i] - i * scaleX;
            for (int p = first[i]; p < first[i + 1]; p++)
            {
                double share = (p - i * scaleX) / scaleX;
                weight[i] += 1 - share;
                weight[i + 1] += share;
            }
        }
        double[] sums = new double[37 * 192], weightRow = new double[37], strip = new double[195], stripFar = new double[195];
        int size = part.Width * 3;
        byte[] pixels = new byte[size];
        int[] sumOf = new int[size], farOf = new int[size];
        System.Drawing.Imaging.BitmapData data = image.LockBits(part, System.Drawing.Imaging.ImageLockMode.ReadOnly,
            System.Drawing.Imaging.PixelFormat.Format24bppRgb);
        try
        {
            for (int row = 0; row < 36; row++)
            {
                int begin = (int)Math.Ceiling(row * scaleY - 1e-9), end = row == 35 ? part.Height : (int)Math.Ceiling((row + 1) * scaleY - 1e-9);
                for (int y = begin; y < end; y++)
                {
                    double down = (y - row * scaleY) / scaleY;
                    weightRow[row] += 1 - down;
                    weightRow[row + 1] += down;
                }
                // First downwards, 22 lines at once as in Shrink.cs, then to the side. "sumOf" is the sum, "farOf" the sum weighed with the
                // distance, without a multiplication per pixel (counted from the last line)
                for (int block = begin; block < end; block += 22)
                {
                    Array.Clear(sumOf, 0, size);
                    Array.Clear(farOf, 0, size);
                    for (int y = Math.Min(end, block + 22) - 1; y >= block; y--)
                    {
                        System.Runtime.InteropServices.Marshal.Copy(new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride), pixels, 0, size);
                        for (int p = 0; p < pixels.Length && p < sumOf.Length && p < farOf.Length; p++)
                        {
                            farOf[p] += sumOf[p];
                            sumOf[p] += pixels[p];
                        }
                    }
                    for (int which = 0; which < 2; which++)
                    {
                        int[] values = which == 0 ? sumOf : farOf;
                        double[] line = which == 0 ? strip : stripFar;
                        Array.Clear(line, 0, line.Length);
                        for (int c = 0; c < 3; c++)
                            for (int i = 0; i < 64; i++)
                            {
                                int all = 0, far = 0;
                                for (int p = first[i + 1] * 3 - 3 + c; p >= first[i] * 3; p -= 3)
                                {
                                    far += all;
                                    all += values[p];
                                }
                                double side = (far + offset[i] * all) / scaleX;
                                line[i * 3 + c] += all - side;
                                line[i * 3 + 3 + c] += side;
                            }
                    }
                    int upper = row * 192, lower = upper + 192;
                    double begins = block - row * scaleY;
                    for (int i = 0; i < 192; i++)
                    {
                        double down = (begins * strip[i] + stripFar[i]) / scaleY;
                        sums[upper + i] += strip[i] - down;
                        sums[lower + i] += down;
                    }
                }
            }
        }
        finally { image.UnlockBits(data); }
        byte[] result = new byte[64 * 36 * 4];
        for (int y = 0; y < 36; y++)
            for (int x = 0; x < 64; x++)
            {
                double share = 1 / (weight[x] * weightRow[y]);
                int from = y * 192 + x * 3, to = (y * 64 + x) * 4;
                for (int c = 0; c < 3; c++)
                {
                    double value = sums[from + 2 - c] * share;   // the picture has blue, green, red
                    result[to + c] = value >= 255 ? (byte)255 : (byte)(value + 0.5);
                }
                result[to + 3] = 255;
            }
        return result;
    };
    // The same in the capture helper (since 2.7) takes less than half the time. Without it, or after an error, the script does it itself
    Func<System.Drawing.Bitmap, System.Drawing.Rectangle, byte[]> quickShrink = null;
    bool quickLooked = false;
    Func<System.Drawing.Bitmap, System.Drawing.Rectangle, byte[]> shrinkFast = (image, part) =>
    {
        if (!quickLooked)
        {
            quickLooked = true;
            try
            {
                string dll = System.IO.Path.Combine(baseDir, "oot26_capture.dll");
                System.Reflection.Assembly from = deviceType != null ? deviceType.Assembly
                    : System.IO.File.Exists(dll) ? System.Reflection.Assembly.Load(System.IO.File.ReadAllBytes(dll)) : null;
                System.Type type = from == null ? null : from.GetType("OoT26.PictureShrink");
                if (type != null) quickShrink = (Func<System.Drawing.Bitmap, System.Drawing.Rectangle, byte[]>)Delegate.CreateDelegate(
                    typeof(Func<System.Drawing.Bitmap, System.Drawing.Rectangle, byte[]>), type, "Part");
            }
            catch (Exception) { }
        }
        if (quickShrink != null)
        {
            try
            {
                byte[] made = quickShrink(image, part);
                if (made != null) return made;   // null: smaller than 64x36
            }
            catch (Exception) { quickShrink = null; }
        }
        return shrinkPart(image, part);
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

    // How similar the edges are, 0..1: where something begins and in which direction, not how bright or colourful it is
    // ("image:0.85~0.6" in a rule). Only pixels count that have no transparent one next to them
    Func<byte[], int[]> edgesOf = picture =>
    {
        int[] edgeLight = new int[2304];
        for (int p = 0; p < 2304; p++) edgeLight[p] = 299 * picture[p * 4] + 587 * picture[p * 4 + 1] + 114 * picture[p * 4 + 2];
        int[] edgeFound = new int[4608];
        for (int y = 1; y < 35; y++)
            for (int x = 1; x < 63; x++)
            {
                int p = y * 64 + x, edgeUp = p - 64, edgeDown = p + 64;
                edgeFound[p * 2] = edgeLight[edgeUp + 1] + 2 * edgeLight[p + 1] + edgeLight[edgeDown + 1] - edgeLight[edgeUp - 1] - 2 * edgeLight[p - 1] - edgeLight[edgeDown - 1];
                edgeFound[p * 2 + 1] = edgeLight[edgeDown - 1] + 2 * edgeLight[edgeDown] + edgeLight[edgeDown + 1] - edgeLight[edgeUp - 1] - 2 * edgeLight[edgeUp] - edgeLight[edgeUp + 1];
            }
        return edgeFound;
    };
    Func<byte[], byte[], double> compareEdges = (reference, live) =>
    {
        int[] a = edgesOf(reference), b = edgesOf(live);
        double edgeProduct = 0, edgeSizeA = 0, edgeSizeB = 0;
        int edgeCount = 0;
        for (int y = 2; y < 34; y++)
            for (int x = 2; x < 62; x++)
            {
                int p = y * 64 + x;
                bool edgeClear = true;
                for (int edgeUp = -64; edgeUp <= 64 && edgeClear; edgeUp += 64)
                    for (int edgeLeft = -1; edgeLeft <= 1; edgeLeft++)
                        if (reference[(p + edgeUp + edgeLeft) * 4 + 3] < 200) edgeClear = false;
                if (!edgeClear) continue;
                edgeCount++;
                double ax = a[p * 2], ay = a[p * 2 + 1], bx = b[p * 2], by = b[p * 2 + 1];
                edgeProduct += ax * bx + ay * by;
                edgeSizeA += ax * ax + ay * ay;
                edgeSizeB += bx * bx + by * by;
            }
        // A plain picture (black, white) has only noise, which could fit by chance
        if (edgeCount == 0 || edgeSizeA == 0 || edgeSizeB < edgeCount * 4000000.0) return 0.0;
        return Math.Max(0.0, edgeProduct / Math.Sqrt(edgeSizeA * edgeSizeB));
    };
    // Similarity of a picture whose edges must fit too: when they do not, it stays below the threshold by the same share
    Func<byte[], byte[], double, double, double> fitEdges = (reference, live, needed, edges) =>
    {
        double edgeValue = compare(reference, live);
        return edges <= 0 || edgeValue < needed ? edgeValue : Math.Min(edgeValue, needed * compareEdges(reference, live) / edges);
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
    var ruleQuick = new System.Collections.Generic.List<int[]>();   // matching checks in a row a step needs, 0 = two
    var ruleHolds = new System.Collections.Generic.List<double[]>(); // seconds a step must be seen without a break
    var ruleElseBlack = new System.Collections.Generic.List<bool>();  // "; black^, picture": the split gets the beginning of the black screen before that picture
    var ruleElseMinus = new System.Collections.Generic.List<double>();   // "; picture:0.80-0.83": the split belongs so many seconds before that picture
    var ruleTimes = new System.Collections.Generic.List<bool[]>();    // "black^": this black screen gives the time of the split
    var ruleDelays = new System.Collections.Generic.List<double[]>(); // seconds from the first moment a picture is seen to the split
    var ruleElse = new System.Collections.Generic.List<string[]>();   // pictures after ";": they split on their own
    var ruleElseHits = new System.Collections.Generic.List<int>();
    var refThreshold = new System.Collections.Generic.Dictionary<string, double>();
    var refEdges = new System.Collections.Generic.Dictionary<string, double>();
    // Rule files: one per category in "categories" and the general splits.txt. All are read now; which one is used
    // is decided when the splits are known
    var ruleImages = new System.Collections.Generic.List<string>();   // every picture named in any rule file
    var setNames = new System.Collections.Generic.List<string>();
    var sets = new System.Collections.Generic.List<object[]>();
    var ruleFiles = new System.Collections.Generic.List<string>();
    string categoryFolder = System.IO.Path.Combine(folder, "categories");
    if (System.IO.Directory.Exists(categoryFolder))
    {
        string[] categoryFiles = System.IO.Directory.GetFiles(categoryFolder, "*.txt");
        System.Array.Sort(categoryFiles, StringComparer.OrdinalIgnoreCase);
        ruleFiles.AddRange(categoryFiles);
    }
    string generalFile = System.IO.Path.Combine(folder, "splits.txt");
    if (System.IO.File.Exists(generalFile)) ruleFiles.Add(generalFile);
    else log("splits.txt not found: no rules for other categories");
    foreach (string rulesFile in ruleFiles)
    {
        string shortName = rulesFile == generalFile ? "splits.txt" : "categories/" + System.IO.Path.GetFileName(rulesFile);
        string[] ruleLines;
        try { ruleLines = System.IO.File.ReadAllLines(rulesFile); }
        catch (Exception e)   // held by another program: the other files still work
        {
            log(shortName + " could not be read: " + e.GetType().Name);
            continue;
        }
        var fileKeys = new System.Collections.Generic.List<string[]>();
        var fileSteps = new System.Collections.Generic.List<string[][]>();
        var fileLimits = new System.Collections.Generic.List<int[]>();
        var fileCancels = new System.Collections.Generic.List<string[]>();
        var fileQuick = new System.Collections.Generic.List<int[]>();
        var fileHolds = new System.Collections.Generic.List<double[]>();
        var fileDelays = new System.Collections.Generic.List<double[]>();
        var fileTimes = new System.Collections.Generic.List<bool[]>();
        var fileElse = new System.Collections.Generic.List<string[]>();
        var fileElseHits = new System.Collections.Generic.List<int>();
        var fileElseBlack = new System.Collections.Generic.List<bool>();
        var fileElseMinus = new System.Collections.Generic.List<double>();
        var fileThreshold = new System.Collections.Generic.Dictionary<string, double>();
        var fileEdges = new System.Collections.Generic.Dictionary<string, double>();
        // "image:0.85~0.6": takes the part after ~ off and keeps it, so well the edges must fit too
        Func<string, int, string> readEdges = (text, line) =>
        {
            int wave = text.IndexOf('~');
            double edges = 0;
            if (wave > 0)
            {
                if (!double.TryParse(text.Substring(wave + 1), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out edges) || !(edges > 0 && edges <= 1))
                {
                    log(shortName + " line " + line + ": the number after ~ (edges) must be between 0 and 1, ignored");
                    edges = 0;
                }
                text = text.Substring(0, wave).Trim();
            }
            string image = text.Split(':')[0];
            if (image.StartsWith("friedhofbanner")) image = "graveyardbanner" + image.Substring(14);
            if (edges > 0) fileEdges[image] = edges;
            else fileEdges.Remove(image);
            return text;
        };
        int lineNumber = 0;
        foreach (string ruleLine in ruleLines)
        {
            lineNumber++;
            string rule = ruleLine.Trim();
            if (rule == "" || rule.StartsWith("#")) continue;
            int eq = rule.IndexOf('=');
            if (eq <= 0)
            {
                log(shortName + " line " + lineNumber + " ignored: expected words = steps");
                continue;
            }
            string[] keys = rule.Substring(0, eq).Split('|');
            // "@3" stays as it is, "-iron" (names with this word do not fit) keeps its "-"
            for (int k = 0; k < keys.Length; k++)
            {
                string keyText = keys[k].Trim();
                keys[k] = keyText.StartsWith("@") ? keyText : keyText.StartsWith("-") ? "-" + norm(keyText.Substring(1))
                    : keyText.StartsWith("?") ? "?" + norm(keyText.Substring(1)) : norm(keyText);
            }
            // "steps ; image": a second way for the same split. The picture after ";" splits on its own at any step
            string right = rule.Substring(eq + 1);
            var otherWay = new System.Collections.Generic.List<string>();
            int otherHits = 2;
            bool otherBlack = false;
            double otherMinus = 0;
            int semicolon = right.IndexOf(';');
            if (semicolon >= 0)
            {
                string otherText = right.Substring(semicolon + 1);
                right = right.Substring(0, semicolon);
                var fromBlack = System.Text.RegularExpressions.Regex.Match(otherText, @"^\s*black\s*\^\s*,", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (fromBlack.Success)
                {
                    otherBlack = true;
                    otherText = otherText.Substring(fromBlack.Length);
                }
                // Only after a number (limit or *), a name can end with "-2" itself
                var minus = System.Text.RegularExpressions.Regex.Match(otherText, @"([:~*]\s*[0-9.]+\s*)-\s*([0-9]+(\.[0-9]+)?)\s*$");
                if (minus.Success)
                {
                    otherMinus = double.Parse(minus.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
                    otherText = otherText.Substring(0, minus.Index) + minus.Groups[1].Value;
                }
                var hits = System.Text.RegularExpressions.Regex.Match(otherText, @"\*\s*([1-9])");
                if (hits.Success)
                {
                    otherHits = int.Parse(hits.Groups[1].Value);
                    otherText = otherText.Remove(hits.Index, hits.Length);
                }
                foreach (string part in otherText.Split('/'))
                {
                    string token = readEdges(part.Trim().ToLowerInvariant(), lineNumber);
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
                            log(shortName + " line " + lineNumber + ": threshold must be between 0 and 1, using 0.85");
                        token = token.Substring(0, colon);
                    }
                    if (token.StartsWith("friedhofbanner")) token = "graveyardbanner" + token.Substring(14);
                    if (token == "") continue;
                    otherWay.Add(token);
                    fileThreshold[token] = threshold;
                }
            }
            // "steps ! image": seeing one of the images after "!" starts the rule over at step 1
            string[] parts = right.Split('!');
            var cancels = new System.Collections.Generic.List<string>();
            for (int c = 1; c < parts.Length; c++)
            {
                string token = readEdges(parts[c].Trim().ToLowerInvariant(), lineNumber);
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
                        log(shortName + " line " + lineNumber + ": threshold must be between 0 and 1, using 0.85");
                    token = token.Substring(0, colon);
                }
                if (token == "") continue;
                cancels.Add(token);
                fileThreshold[token] = threshold;
            }
            string[] stepTexts = parts[0].Split(',');
            string[][] steps = new string[stepTexts.Length][];
            int[] limits = new int[stepTexts.Length];
            int[] quick = new int[stepTexts.Length];
            double[] holds = new double[stepTexts.Length];
            double[] delays = new double[stepTexts.Length];
            bool[] times = new bool[stepTexts.Length];
            for (int n = 0; n < stepTexts.Length; n++)
            {
                // "step<20": the step must happen within 20 seconds after the step before it
                string stepText = stepTexts[n];
                // "step*1": one matching check is enough, "step*3": three in a row are needed (default: two)
                var hitMatch = System.Text.RegularExpressions.Regex.Match(stepText, @"\*\s*([1-9])");
                if (hitMatch.Success)
                {
                    quick[n] = int.Parse(hitMatch.Groups[1].Value);
                    stepText = stepText.Remove(hitMatch.Index, hitMatch.Length);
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
                    log(shortName + " line " + lineNumber + ": minimum time needs seconds after >, ignored");
                    stepText = stepText.Replace(">", "");
                }
                // "step+0.3": the split comes 0.3 seconds after the picture was seen for the first time, also when it is gone by then
                var delayMatch = System.Text.RegularExpressions.Regex.Match(stepText, @"\+\s*([0-9]+(\.[0-9]+)?)");
                if (delayMatch.Success)
                {
                    delays[n] = double.Parse(delayMatch.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                    stepText = stepText.Remove(delayMatch.Index, delayMatch.Length);
                }
                // "black^": the time of the split is the beginning of this black screen (the way in), also when the view behind it comes seconds later
                if (stepText.Contains("^"))
                {
                    stepText = stepText.Replace("^", "");
                    times[n] = n + 1 < stepTexts.Length && stepText.Split('<')[0].Trim().ToLowerInvariant() == "black";
                    if (!times[n]) log(shortName + " line " + lineNumber + ": ^ only works after the word black, and not in the last step, ignored");
                }
                int less = stepText.IndexOf('<');
                if (less >= 0)
                {
                    int seconds;
                    if (n > 0 && int.TryParse(stepText.Substring(less + 1).Trim(), out seconds) && seconds > 0)
                        limits[n] = seconds;
                    else
                        log(shortName + " line " + lineNumber + ": time limit needs whole seconds above 0 and a step before it, ignored");
                    stepText = stepText.Substring(0, less);
                }
                string[] alts = stepText.Split('/');
                for (int m = 0; m < alts.Length; m++)
                {
                    string token = readEdges(alts[m].Trim().ToLowerInvariant(), lineNumber);
                    double threshold = 0.80;
                    int colon = token.IndexOf(':');
                    if (token.StartsWith("warpblue:"))
                    {
                        // "warpblue:20": own limit of this rule instead of 55, "warpblue:45:50": also at most 50 % as bright as a
                        // white screen. Both stay in the word (see warpBlueNeeds)
                        int needs, light = 1;
                        string[] numbers = token.Split(':');
                        if (numbers.Length > 3 || !int.TryParse(numbers[1], out needs) || needs < 1 || needs > 255
                            || (numbers.Length == 3 && !int.TryParse(numbers[2], out light)) || light < 1 || light > 100)
                        {
                            log(shortName + " line " + lineNumber + ": warpblue needs a whole number from 1 to 255, using 55");
                            token = "warpblue";
                        }
                    }
                    else if (colon > 0)
                    {
                        double parsed;
                        if (double.TryParse(token.Substring(colon + 1),
                            System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out parsed) && parsed > 0 && parsed <= 1)
                            threshold = parsed;
                        else
                            log(shortName + " line " + lineNumber + ": threshold must be between 0 and 1, using 0.80");
                        token = token.Substring(0, colon);
                    }
                    if (token.StartsWith("friedhofbanner")) token = "graveyardbanner" + token.Substring(14);   // old name of the picture (until 2.8)
                    alts[m] = token;
                    if (token == "")
                        log(shortName + " line " + lineNumber + ": empty step, this rule cannot finish");
                    else if (token != "black" && token != "fullblack" && token != "white" && token != "blue" && !token.StartsWith("warpblue") && token != "warm" && token != "dark" && token != "death")
                    {
                        if (fileThreshold.ContainsKey(token) && fileThreshold[token] != threshold)
                            log(shortName + " line " + lineNumber + ": " + token + " has two thresholds, the last one counts");
                        fileThreshold[token] = threshold;
                    }
                }
                steps[n] = alts;
            }
            fileKeys.Add(keys);
            fileSteps.Add(steps);
            fileLimits.Add(limits);
            fileCancels.Add(cancels.ToArray());
            fileQuick.Add(quick);
            fileHolds.Add(holds);
            fileDelays.Add(delays);
            fileTimes.Add(times);
            fileElse.Add(otherWay.ToArray());
            fileElseHits.Add(otherHits);
            fileElseBlack.Add(otherBlack);
            fileElseMinus.Add(otherMinus);
        }
        foreach (string image in fileThreshold.Keys)
            if (!ruleImages.Contains(image)) ruleImages.Add(image);
        setNames.Add(shortName);
        sets.Add(new object[] { fileKeys, fileSteps, fileLimits, fileCancels, fileQuick, fileHolds, fileThreshold,
            fileElse, fileElseHits, fileEdges, fileDelays, fileTimes, fileElseBlack, fileElseMinus });
    }

    // Pictures with text come from the language folders: the button, the letterings and every area name (*Banner, *BannerBig)
    Func<string, bool> isTextPicture = name =>
    {
        string lower = name.ToLowerInvariant();
        return lower == "start" || lower == "gameover" || lower == "titleconfirm" || lower.EndsWith("banner") || lower.EndsWith("bannerbig");
    };

    var missingImages = new System.Collections.Generic.List<string>();   // for the setup check
    vars.missingImages = missingImages;
    Action<string> noteMissing = name => { if (!missingImages.Contains(name)) missingImages.Add(name); };
    // null = missing or damaged. One bad picture must not stop everything, only its own splits
    var loadedFiles = new System.Collections.Generic.Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
    Func<string, byte[]> load = file =>
    {
        byte[] picture;
        if (loadedFiles.TryGetValue(file, out picture)) return picture;
        if (System.IO.File.Exists(file))
        {
            try
            {
                using (System.IO.MemoryStream stream = new System.IO.MemoryStream(System.IO.File.ReadAllBytes(file)))
                using (System.Drawing.Bitmap image = new System.Drawing.Bitmap(stream))
                {
                    picture = shrink(image);
                }
            }
            catch (Exception e) { log("Image could not be read: " + file.Substring(folder.Length).TrimStart('\\') + " (" + e.GetType().Name + ")"); }
        }
        loadedFiles[file] = picture;
        return picture;
    };
    var refs = new System.Collections.Generic.Dictionary<string, byte[]>();
    if (!ruleImages.Contains("introown")) ruleImages.Add("introown");   // the beginning of the intro, see "Second way to start"
    foreach (string refName in ruleImages)
    {
        byte[] ownPicture = load(System.IO.Path.Combine(folder, refName + ".png"));
        if (ownPicture == null)
        {
            if (!isTextPicture(refName))   // text pictures: see "Language of the game text" below
            {
                log("Missing image: " + refName + ".png");
                noteMissing(refName);
            }
            continue;
        }
        refs[refName] = ownPicture;
    }
    var loaded = new System.Collections.Generic.List<string>();
    for (int i = 0; i < sets.Count; i++)
        loaded.Add(setNames[i] + " (" + ((System.Collections.Generic.List<string[]>)sets[i][0]).Count + " rules)");
    log("Loaded " + string.Join(", ", loaded.ToArray()) + " and " + refs.Count + " images");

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

    // Split name prepared for matching: letters and digits like norm, without the "-" and "{Section}" of subsplits
    // and without text in brackets like "(Minuet)". Second value: where a word starts (after a space or other sign,
    // at a capital letter after a small one like in "FairyBow", where letters and digits meet)
    Func<string, object[]> prepName = raw =>
    {
        string body = raw.Trim();
        if (body.StartsWith("-")) body = body.Substring(1);
        // Curly brackets as character codes: LiveSplit's script reader counts them even inside quotes
        string open = ((char)123).ToString(), close = ((char)125).ToString();
        if (body.StartsWith(open) && body.IndexOf(close) > 0) body = body.Substring(body.IndexOf(close) + 1);
        string outside = System.Text.RegularExpressions.Regex.Replace(body, @"\([^)]*\)?|\[[^\]]*\]?", " ");
        if (norm(outside) == "") outside = body;
        var letters = new System.Text.StringBuilder();
        var starts = new System.Collections.Generic.List<bool>();
        char previous = ' ';
        bool inWord = false;
        foreach (char ch in outside)
        {
            string add = norm(ch.ToString());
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
        return new object[] { letters.ToString(), starts.ToArray() };
    };

    // How well a word of a rule fits a prepared split name: 0 = not at all, else 100 and more (longer words and
    // fewer typos fit better, a word that is nearly the whole name a bit more). Words with up to 4 letters must be
    // found without typos at the start of a word ("bow" fits "Fairy Bow", not "Elbow"; "end" not "Tower Ascend")
    Func<string, string, bool[], int> fitScore = (word, letters, starts) =>
    {
        int whole = letters.Length <= word.Length + 1 ? 3 : 0;
        if (word.Length < 5)
        {
            for (int at = letters.IndexOf(word, StringComparison.Ordinal); at >= 0;
                at = letters.IndexOf(word, at + 1, StringComparison.Ordinal))
                if (starts[at]) return 100 + 2 * word.Length + whole;
            return 0;
        }
        int typos = approx(word, letters);
        if (typos > (word.Length >= 8 ? 2 : 1)) return 0;
        return 100 + 2 * word.Length - 3 * typos + whole;
    };

    // Assign rules to all splits of the loaded run. Every rule is used once. Keys like @3 fit the third split
    // regardless of its name. The other rules are matched in the order of the rule file (the order of the route),
    // so a name that fits two rules ("Escape": forest escape early, tower collapse late) gets the one that fits
    // its place. Splits in another order than the file still get a rule that is left over, if their name fits
    // no rule that is already used.
    // Words with "?" are left out while the rule file is chosen (choosing = true): other categories use the name too
    Func<System.Collections.Generic.List<string>, bool, int[]> mapRules = (names, choosing) =>
    {
        int splitCount = names.Count, ruleCount = ruleKeys.Count;
        int[] map = new int[splitCount];
        for (int q1 = 0; q1 < map.Length; q1++) map[q1] = -1;
        bool[] used = new bool[ruleCount];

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

        // How well every rule fits every split (0 = not at all, or a word with "-" is in the name)
        int[,] fit = new int[splitCount, ruleCount];
        for (int q3 = 0; q3 < splitCount; q3++)
        {
            if (map[q3] != -1) continue;
            object[] prepared = prepName(names[q3]);
            string letters = (string)prepared[0];
            bool[] starts = (bool[])prepared[1];
            for (int r3 = 0; r3 < ruleCount; r3++)
            {
                if (used[r3]) continue;
                bool excluded = false;
                int best = 0;
                foreach (string key in ruleKeys[r3])
                {
                    if (key == "" || key.StartsWith("@")) continue;
                    if (key.StartsWith("-"))
                    {
                        if (key.Length > 1 && letters.Contains(key.Substring(1))) excluded = true;
                        continue;
                    }
                    bool shared = key.StartsWith("?");
                    if (key == "?" || (shared && choosing)) continue;
                    best = Math.Max(best, fitScore(shared ? key.Substring(1) : key, letters, starts));
                }
                fit[q3, r3] = excluded ? 0 : best;
            }
        }

        // Best assignment in the order of the rules: most splits with a rule, then the best fitting words
        int[,] total = new int[splitCount + 1, ruleCount + 1];
        for (int q4 = 1; q4 <= splitCount; q4++)
            for (int r4 = 1; r4 <= ruleCount; r4++)
            {
                int value = Math.Max(total[q4 - 1, r4], total[q4, r4 - 1]);
                if (fit[q4 - 1, r4 - 1] > 0) value = Math.Max(value, total[q4 - 1, r4 - 1] + fit[q4 - 1, r4 - 1]);
                total[q4, r4] = value;
            }
        for (int q5 = splitCount, r5 = ruleCount; q5 > 0 && r5 > 0; )
        {
            if (fit[q5 - 1, r5 - 1] > 0 && total[q5, r5] == total[q5 - 1, r5 - 1] + fit[q5 - 1, r5 - 1])
            {
                map[q5 - 1] = r5 - 1;
                used[r5 - 1] = true;
                q5--;
                r5--;
            }
            else if (total[q5, r5] == total[q5 - 1, r5]) q5--;
            else r5--;
        }

        // Splits in another order than the rules: they may take a rule that is left over, unless their name also
        // fits a rule that is already used (then the order decided, and the other meaning of the name is meant)
        for (int q6 = 0; q6 < splitCount; q6++)
        {
            if (map[q6] != -1) continue;
            int pick = -1;
            bool taken = false;
            for (int r6 = 0; r6 < ruleCount; r6++)
            {
                if (fit[q6, r6] <= 0) continue;
                if (used[r6]) taken = true;
                else if (pick < 0 || fit[q6, r6] > fit[q6, pick]) pick = r6;
            }
            if (pick >= 0 && !taken)
            {
                map[q6] = pick;
                used[pick] = true;
            }
        }
        return map;
    };

    // The checks read the lists above: fill them with the rules of one file (-1 = none)
    Action<int> useRules = chosenSet =>
    {
        ruleKeys.Clear(); ruleSteps.Clear(); ruleLimits.Clear(); ruleCancels.Clear(); ruleQuick.Clear(); ruleHolds.Clear(); ruleDelays.Clear(); ruleTimes.Clear();
        ruleElse.Clear(); ruleElseHits.Clear(); ruleElseBlack.Clear(); ruleElseMinus.Clear();
        refThreshold.Clear(); refEdges.Clear();
        if (chosenSet >= 0)
        {
            object[] set = sets[chosenSet];
            ruleKeys.AddRange((System.Collections.Generic.List<string[]>)set[0]);
            ruleSteps.AddRange((System.Collections.Generic.List<string[][]>)set[1]);
            ruleLimits.AddRange((System.Collections.Generic.List<int[]>)set[2]);
            ruleCancels.AddRange((System.Collections.Generic.List<string[]>)set[3]);
            ruleQuick.AddRange((System.Collections.Generic.List<int[]>)set[4]);
            ruleElse.AddRange((System.Collections.Generic.List<string[]>)set[7]);
            ruleElseHits.AddRange((System.Collections.Generic.List<int>)set[8]);
            ruleHolds.AddRange((System.Collections.Generic.List<double[]>)set[5]);
            ruleDelays.AddRange((System.Collections.Generic.List<double[]>)set[10]);
            ruleTimes.AddRange((System.Collections.Generic.List<bool[]>)set[11]);
            ruleElseBlack.AddRange((System.Collections.Generic.List<bool>)set[12]);
            ruleElseMinus.AddRange((System.Collections.Generic.List<double>)set[13]);
            foreach (var pair in (System.Collections.Generic.Dictionary<string, double>)set[6])
                refThreshold[pair.Key] = pair.Value;
            foreach (var pair in (System.Collections.Generic.Dictionary<string, double>)set[9])
                refEdges[pair.Key] = pair.Value;
        }
    };

    // Words of a category name in a fixed order, without "all": "Any% Glitchless" and "Glitchless Any%" give the
    // same, "All Child Dungeons" fits child-dungeons
    Func<string, string> categoryWords = text =>
    {
        var wordList = new System.Collections.Generic.List<string>();
        var wordText = new System.Text.StringBuilder();
        foreach (char letter in text + " ")
        {
            if (char.IsLetterOrDigit(letter))
            {
                wordText.Append(letter);
                continue;
            }
            string oneWord = norm(wordText.ToString());
            wordText.Length = 0;
            if (oneWord != "" && oneWord != "all") wordList.Add(oneWord);
        }
        wordList.Sort(StringComparer.Ordinal);
        return string.Join(" ", wordList.ToArray());
    };

    // Since 2.10.0 a category can have several routes: categories/any.txt is the standard route of Any%,
    // categories/any--forest-escape.txt another route of it (category before "--", route after it).
    // Pick the rule file and match its rules to the splits:
    // 1. the Run Category names a category and route ("Any% Forest Escape") -> that file
    // 2. the Run Category names a category -> its routes: the "Route" variable of the splits if it is there and fits
    //    (LiveSplit deletes variables that speedrun.com does not know), else the best fitting route
    // 3. no Run Category fits -> the best fitting file, if it fits at least two thirds of the names and five
    // Best fitting: most split names; on a tie the file with the higher share of its own rules used (an All Dungeons
    // list fits the All Dungeons file better than the bigger Glitchless file), then the standard route
    // 4. else splits.txt
    var routeWanted = new string[] { "" };   // set by update from the "Route" variable before each choice
    vars.RouteWanted = routeWanted;
    var setCategory = new System.Collections.Generic.List<string>();   // per rule file: category
    var setRoute = new System.Collections.Generic.List<string>();      // per rule file: route, "" = standard route
    foreach (string setName in setNames)
    {
        string fileName = System.IO.Path.GetFileNameWithoutExtension(setName);
        int dash = fileName.IndexOf("--");
        setCategory.Add(dash >= 0 ? fileName.Substring(0, dash) : fileName);
        setRoute.Add(dash >= 0 ? fileName.Substring(dash + 2) : "");
    }
    Func<string, System.Collections.Generic.List<string>, int[]> chooseRules = (category, names) =>
    {
        int general = setNames.IndexOf("splits.txt");
        int chosen = -1;
        string how = "";
        string wanted = norm(category);
        string wantedWords = categoryWords(category);
        string route = norm(routeWanted[0] ?? "");
        // How many split names each file fits and how many rules it has
        var fitCounts = new int[setNames.Count];
        var setSizes = new int[setNames.Count];
        Action countFits = () =>
        {
            for (int i = 0; i < setNames.Count; i++)
            {
                if (i == general) continue;
                useRules(i);
                setSizes[i] = Math.Max(1, ruleKeys.Count);
                foreach (int rule in mapRules(names, true)) if (rule >= 0) fitCounts[i]++;
            }
        };
        // a is better than b: more names fit, then a higher share of its own rules, then the standard route
        Func<int, int, bool> better = (a, b) =>
        {
            if (b < 0) return true;
            if (fitCounts[a] != fitCounts[b]) return fitCounts[a] > fitCounts[b];
            int shareA = fitCounts[a] * setSizes[b], shareB = fitCounts[b] * setSizes[a];
            if (shareA != shareB) return shareA > shareB;
            return setRoute[a] == "" && setRoute[b] != "";
        };
        // 1. Category and route in the Run Category, words in any order
        if (wantedWords != "")
        {
            for (int i = 0; i < setNames.Count && chosen < 0; i++)
            {
                if (i == general || setRoute[i] == "") continue;
                if (categoryWords(setCategory[i] + " " + setRoute[i]) == wantedWords)
                {
                    chosen = i;
                    how = "Run Category \"" + category + "\", route " + setRoute[i];
                }
            }
        }
        // 2. The category: first the same name or the same words in another order, then names with one typo
        var candidates = new System.Collections.Generic.List<int>();
        for (int pass = 0; pass < 2 && chosen < 0 && candidates.Count == 0 && wanted != ""; pass++)
        {
            for (int i = 0; i < setNames.Count; i++)
            {
                if (i == general) continue;
                string have = norm(setCategory[i]);
                bool fits = pass == 0
                    ? have == wanted || (wantedWords != "" && categoryWords(setCategory[i]) == wantedWords)
                    : have.Length >= 5 && Math.Abs(have.Length - wanted.Length) <= 1 && approx(have, wanted) <= 1;
                if (fits) candidates.Add(i);
            }
        }
        if (chosen < 0 && candidates.Count == 1)
        {
            chosen = candidates[0];
            how = "Run Category \"" + category + "\"";
        }
        else if (chosen < 0 && candidates.Count > 1)
        {
            if (route != "")
            {
                foreach (int i in candidates)
                    if (chosen < 0 && (setRoute[i] == "" ? route == "standard" || route == "default" : norm(setRoute[i]) == route)) chosen = i;
                if (chosen >= 0) how = "Run Category \"" + category + "\", route variable \"" + routeWanted[0] + "\"";
                else log("Route \"" + routeWanted[0] + "\" not found for this category, the best fitting route is used");
            }
            if (chosen < 0)
            {
                countFits();
                foreach (int i in candidates) if (better(i, chosen)) chosen = i;
                how = "Run Category \"" + category + "\", " + (setRoute[chosen] == "" ? "standard route" : "route " + setRoute[chosen])
                    + ", " + fitCounts[chosen] + " of " + names.Count + " split names fit";
            }
        }
        // 3. By the split names alone
        if (chosen < 0)
        {
            countFits();
            int bestSet = -1;
            for (int i = 0; i < setNames.Count; i++) if (i != general && better(i, bestSet)) bestSet = i;
            if (bestSet >= 0 && fitCounts[bestSet] >= 5 && fitCounts[bestSet] * 3 >= names.Count * 2)
            {
                chosen = bestSet;
                how = fitCounts[bestSet] + " of " + names.Count + " split names fit";
            }
        }
        if (chosen < 0)
        {
            chosen = general;
            how = "no category file fits";
        }
        useRules(chosen);
        if (chosen < 0) log("No rule file fits: no automatic splits");
        else log("Rules: " + setNames[chosen] + " (" + how + ")"
            + (chosen != general && general >= 0 ? ", splits.txt is not used" : ""));
        return mapRules(names, false);
    };

    // Button and lettering areas were measured in a 1669x933 picture: scale them to the captured size
    Func<System.Drawing.Rectangle, int, int, System.Drawing.Rectangle> scale = (area, width, height) =>
        new System.Drawing.Rectangle(
            (int)Math.Round(area.X * width / 1669.0), (int)Math.Round(area.Y * height / 933.0),
            Math.Max(1, (int)Math.Round(area.Width * width / 1669.0)),
            Math.Max(1, (int)Math.Round(area.Height * height / 933.0)));

    // Grey values of a picture drawn at the given size. The pixel data is copied in one go (much faster than GetPixel)
    Func<System.Drawing.Image, int, int, double[]> grey = (image, width, height) =>
    {
        double[] result = new double[width * height];
        using (System.Drawing.Bitmap small = new System.Drawing.Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
        {
            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(small))
            using (System.Drawing.Imaging.ImageAttributes edges = new System.Drawing.Imaging.ImageAttributes())
            {
                edges.SetWrapMode(System.Drawing.Drawing2D.WrapMode.TileFlipXY);   // no dark rim at the borders
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                g.DrawImage(image, new System.Drawing.Rectangle(0, 0, width, height), 0, 0, image.Width, image.Height,
                    System.Drawing.GraphicsUnit.Pixel, edges);
            }
            System.Drawing.Imaging.BitmapData data = small.LockBits(new System.Drawing.Rectangle(0, 0, width, height),
                System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            try
            {
                byte[] bytes = new byte[data.Stride * height];
                System.Runtime.InteropServices.Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        int i = y * data.Stride + x * 3;
                        result[y * width + x] = (bytes[i] + bytes[i + 1] + bytes[i + 2]) / 3.0;
                    }
            }
            finally { small.UnlockBits(data); }
        }
        return result;
    };

    // Wider search for the Start button: a capture that crops, shifts or shrinks the picture shows the button at
    // another place or in another size than measured (4 % smaller or larger is enough to miss it). Its grey picture
    // is looked for up to 5 % of the picture width and 8 % of the picture height away from the measured place, in
    // sizes from 85 % to 115 %. Result: x, y, width, height of the best place in the picture and how well it fits
    // there (-1..1); null = no place could be compared
    var buttonShapes = new System.Collections.Generic.Dictionary<string, double[]>();   // the button in grey, per size
    Func<System.Drawing.Bitmap, string, System.Drawing.Rectangle, double[]> findButton = (shot, file, measured) =>
    {
        if (buttonShapes.Count > 300) buttonShapes.Clear();
        // The button in grey at a size: average 0 and length 1, so a product with the picture gives the fit
        Func<int, int, double[]> shapeFor = (w, h) =>
        {
            string key = file + "|" + w + "x" + h;
            double[] shape;
            if (buttonShapes.TryGetValue(key, out shape)) return shape;
            using (System.IO.MemoryStream stream = new System.IO.MemoryStream(System.IO.File.ReadAllBytes(file)))
            using (System.Drawing.Bitmap image = new System.Drawing.Bitmap(stream))
            {
                shape = grey(image, w, h);
            }
            double mean = 0, length = 0;
            for (int i = 0; i < shape.Length; i++) mean += shape[i];
            mean /= shape.Length;
            for (int i = 0; i < shape.Length; i++)
            {
                shape[i] -= mean;
                length += shape[i] * shape[i];
            }
            length = Math.Sqrt(length);
            for (int i = 0; i < shape.Length; i++) shape[i] = length > 0 ? shape[i] / length : 0;
            buttonShapes[key] = shape;
            return shape;
        };

        // The grey picture that is searched, with running totals of its values and their squares: the sum over any
        // area then takes four look-ups
        double[] picture = null, total = null, squares = null;
        int width = 0, height = 0, stride = 0;
        Action<System.Drawing.Image, int, int> use = (image, w, h) =>
        {
            width = w;
            height = h;
            stride = w + 1;
            picture = grey(image, w, h);
            total = new double[stride * (h + 1)];
            squares = new double[stride * (h + 1)];
            for (int y = 0; y < h; y++)
            {
                double rowTotal = 0, rowSquares = 0;
                for (int x = 0; x < w; x++)
                {
                    double value = picture[y * w + x];
                    rowTotal += value;
                    rowSquares += value * value;
                    total[(y + 1) * stride + x + 1] = total[y * stride + x + 1] + rowTotal;
                    squares[(y + 1) * stride + x + 1] = squares[y * stride + x + 1] + rowSquares;
                }
            }
        };
        Func<double[], int, int, int, int, double> fit = (shape, w, h, left, top) =>
        {
            if (left < 0 || top < 0 || left + w > width || top + h > height) return -1.0;
            double count = w * h;
            double sum = total[(top + h) * stride + left + w] - total[top * stride + left + w]
                - total[(top + h) * stride + left] + total[top * stride + left];
            double spread = squares[(top + h) * stride + left + w] - squares[top * stride + left + w]
                - squares[(top + h) * stride + left] + squares[top * stride + left] - sum * sum / count;
            if (spread < count) return -1.0;   // an even area (black screen) fits nothing
            double product = 0;
            for (int y = 0; y < h; y++)
            {
                int row = (top + y) * width + left, shapeRow = y * w;
                for (int x = 0; x < w; x++) product += shape[shapeRow + x] * picture[row + x];
            }
            return product / Math.Sqrt(spread);
        };
        // Every place around a centre for one size; the best one of all calls is kept
        double bestFit = -1.0;
        int bestW = 0, bestH = 0, bestLeft = 0, bestTop = 0;
        Action<int, int, double, double, int, int> scan = (w, h, centreX, centreY, rangeX, rangeY) =>
        {
            double[] shape = shapeFor(w, h);
            int left = (int)Math.Round(centreX - w / 2.0), top = (int)Math.Round(centreY - h / 2.0);
            for (int dy = -rangeY; dy <= rangeY; dy++)
                for (int dx = -rangeX; dx <= rangeX; dx++)
                {
                    double value = fit(shape, w, h, left + dx, top + dy);
                    if (value <= bestFit) continue;
                    bestFit = value;
                    bestW = w;
                    bestH = h;
                    bestLeft = left + dx;
                    bestTop = top + dy;
                }
        };

        // Step 1: a small copy of the picture (button about 62 pixels wide), 7 sizes, every place
        double by = Math.Min(1.0, 62.0 / measured.Width);
        use(shot, Math.Max(1, (int)Math.Round(shot.Width * by)), Math.Max(1, (int)Math.Round(shot.Height * by)));
        double fx = (double)width / shot.Width, fy = (double)height / shot.Height;
        for (int size = 85; size <= 115; size += 5)
            scan(Math.Max(4, (int)Math.Round(measured.Width * fx * size / 100.0)), Math.Max(3, (int)Math.Round(measured.Height * fy * size / 100.0)),
                (measured.X + measured.Width / 2.0) * fx, (measured.Y + measured.Height / 2.0) * fy,
                (int)Math.Round(width * 0.05), (int)Math.Round(height * 0.08));
        if (bestFit < 0) return null;
        double[] rough = new double[] { bestLeft / fx, bestTop / fy, bestW / fx, bestH / fy, bestFit };
        if (bestFit < 0.50) return rough;   // nothing like the button here: no need to look closer

        // Step 2: the surroundings of that place in a larger copy (button about 155 pixels wide). The thin frame of
        // the button only fits when place and size are right to the pixel: every width within 6 % with the height
        // in proportion, then the height on its own (a region that is too high or too wide changes only one of them)
        System.Drawing.Rectangle around = System.Drawing.Rectangle.FromLTRB((int)Math.Floor(rough[0]), (int)Math.Floor(rough[1]),
            (int)Math.Ceiling(rough[0] + rough[2]), (int)Math.Ceiling(rough[1] + rough[3]));
        around.Inflate(around.Width / 8, around.Height / 3);
        around.Intersect(new System.Drawing.Rectangle(0, 0, shot.Width, shot.Height));
        by = Math.Min(1.0, 155.0 / measured.Width);
        using (System.Drawing.Bitmap cut = shot.Clone(around, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
        {
            use(cut, Math.Max(1, (int)Math.Round(around.Width * by)), Math.Max(1, (int)Math.Round(around.Height * by)));
        }
        double gx = (double)width / around.Width, gy = (double)height / around.Height;
        double middleX = (rough[0] + rough[2] / 2.0 - around.X) * gx, middleY = (rough[1] + rough[3] / 2.0 - around.Y) * gy;
        double roughW = rough[2] * gx, roughH = rough[3] * gy;
        bestFit = -1.0;
        for (int w = (int)Math.Floor(roughW * 0.94); w <= (int)Math.Ceiling(roughW * 1.06); w++)
            scan(Math.Max(4, w), Math.Max(3, (int)Math.Round(w * roughH / roughW)), middleX, middleY, 4, 3);
        if (bestFit < 0) return rough;
        int fineW = bestW, fineH = bestH;
        double fineX = bestLeft + bestW / 2.0, fineY = bestTop + bestH / 2.0;
        for (int h = Math.Max(3, fineH - 3); h <= fineH + 3; h++)
            if (h != fineH) scan(fineW, h, fineX, fineY, 1, 2);
        return new double[] { around.X + bestLeft / gx, around.Y + bestTop / gy, bestW / gx, bestH / gy, bestFit };
    };

    // Reset from the update block (needed for a finished run)
    Action<LiveSplit.Model.LiveSplitState> resetTimer = state =>
        new LiveSplit.Model.TimerModel { CurrentState = state }.Reset();

    vars.ResetTimer = resetTimer;
    vars.Scale = scale;
    vars.Log = log;
    vars.Grab = grabGame;
    vars.CutBorder = cutBorder;
    vars.CloseCapture = closeDevice;
    vars.CaptureProblem = captureProblem;
    vars.captureLogged = loadProblem;   // capture problem as last written to the log
    vars.FindButton = findButton;
    vars.Shrink = shrink;
    vars.ShrinkPart = shrinkFast;
    vars.FetchPicture = fetchPicture;
    Func<bool> fromCard = () => deviceOpen != null;
    vars.FromCard = fromCard;
    // Every picture of the capture card is looked at (up to 60 a second), as long as the PC is quick enough. Then the time counts
    // instead of the number of checks, as in RuleRunner.cs of the component
    vars.everyPicture = false;
    vars.workTime = 50.0;                    // milliseconds of work for one check, average
    vars.missSince = DateTime.MinValue;      // the step is not visible since, MinValue = visible
    vars.elseMissSince = DateTime.MinValue;  // the same for the second way of the rule
    vars.FrameLight = frameLight;
    vars.InsideBlue = insideBlue;
    vars.Compare = compare;
    vars.Fit = fitEdges;
    vars.ChooseRules = chooseRules;
    vars.RuleKeys = ruleKeys;
    vars.RuleSteps = ruleSteps;
    vars.RuleLimits = ruleLimits;
    vars.RuleCancels = ruleCancels;
    vars.RuleQuick = ruleQuick;
    vars.RuleHolds = ruleHolds;
    vars.RuleDelays = ruleDelays;
    vars.RuleTimes = ruleTimes;
    vars.RuleElse = ruleElse;
    vars.RuleElseHits = ruleElseHits;
    vars.RuleElseBlack = ruleElseBlack;
    vars.RuleElseMinus = ruleElseMinus;
    vars.elseLit = false;                       // "; black^, picture": something else than black was seen, so the beginning of the next black screen is known
    vars.elseMaybeSince = DateTime.MinValue;    // that black screen, not yet black for long enough
    vars.elseMaybeSeen = DateTime.MinValue;
    vars.elseBlackSince = DateTime.MinValue;    // the last one that was
    vars.elseBlackSeen = DateTime.MinValue;
    vars.elseIndex = -1;    // split the two values below belong to
    vars.elseHits = 0;
    vars.elseArmed = false;
    vars.matchSince = DateTime.MinValue;      // first check of the current unbroken match
    vars.Refs = refs;
    // Images that are only compared in one area (measured in a 1669x933 picture), not with the whole picture
    var refAreas = new System.Collections.Generic.Dictionary<string, System.Drawing.Rectangle>();
    refAreas["graveyardbanner"] = new System.Drawing.Rectangle(40, 745, 500, 116);   // was 48,753,384,88 until 2.9.0: too small for long words and the ornament
    // The big framed area name of the first visit (text in the middle at the bottom; the frame itself is the same everywhere)
    refAreas["graveyardbannerbig"] = new System.Drawing.Rectangle(634, 740, 400, 90);
    refAreas["firetemplebannerbig"] = new System.Drawing.Rectangle(609, 734, 461, 95);   // "Fire Temple" / "Feuertempel" in the big frame of the first visit (since 2.10.0; wider than the graveyard area for the long German word)
    // Fire Temple (Any%): Link's hands with the blue glowing ocarina (Bolero learned), and the small triforce of the loading screen (lower right)
    refAreas["boleroglow"] = new System.Drawing.Rectangle(680, 300, 360, 300);
    refAreas["bolerofairy"] = new System.Drawing.Rectangle(600, 60, 500, 560);   // Link with the brown Fairy Ocarina after the Bolero (it does not glow); cut above the subtitle (since 2.10.0)
    refAreas["requiemglow"] = new System.Drawing.Rectangle(680, 300, 360, 300);   // same area: Link's hands with the glowing ocarina
    refAreas["loadingtriforce"] = new System.Drawing.Rectangle(1570, 840, 80, 60);
    // Cave exit after the forest escape: the right part of the picture (taken from a stream with splits on the left)
    refAreas["forestescapeexit"] = new System.Drawing.Rectangle(460, 0, 1209, 780);
    // The held-up crystal of Din's Fire and Farore's Wind (the pictures are cuts of that area): the whole pictures look alike (0.96)
    // and differ only by the colour of the crystal
    refAreas["dinsfireown2"] = new System.Drawing.Rectangle(600, 0, 470, 560);
    refAreas["faroreswindown2"] = new System.Drawing.Rectangle(600, 0, 470, 560);
    // The held-up bottle with the letter (Ruto's Letter): only the bottle and Link, without the subtitle text
    refAreas["rutoletterown"] = new System.Drawing.Rectangle(600, 100, 470, 520);
    vars.RefAreas = refAreas;
    vars.loadingSince = DateTime.MinValue;    // "black^" of the rule: when that black screen began, MinValue = none
    vars.loadingSeen = DateTime.MinValue;     // and when it was seen last
    vars.stepStarted = DateTime.MinValue;     // when the current step of a rule began
    vars.RefThreshold = refThreshold;
    vars.RefEdges = refEdges;                 // picture -> so well its edges must fit too, only pictures with ~ in the rule
    vars.currentPath = System.IO.Path.Combine(logFolder, "_current.png");
    vars.startAreaPath = System.IO.Path.Combine(logFolder, "_start_area.png");
    vars.ruleMap = null;
    vars.startRule = -1;             // rule "@start" that starts the timer (runs of one dungeon), -1 = only the Start button
    vars.startWaited = false;        // it was followed in the last check
    vars.runSig = "";
    vars.step = 0;
    vars.due = DateTime.MinValue;
    vars.lastIndex = -1;
    vars.armed = false;
    vars.hits = 0;
    vars.hit = false;
    vars.fired = false;       // the current split was triggered by the script
    vars.needs = 0.0;         // threshold of the picture with the highest value below, 0 = not a picture
    vars.firedText = "";      // what triggered the automatic split
    // Run summary: split index -> { "automatic", "by hand" or "skipped", name, time, detail }
    vars.runNotes = new System.Collections.Generic.SortedDictionary<int, string[]>();
    vars.runUndone = new System.Collections.Generic.List<string>();   // automatic splits that were undone
    vars.runAttempt = 0;      // attempt counter of LiveSplit when the run began
    vars.runWritten = false;  // the summary of this run is in the log
    vars.runPause = 0.0;      // longest pause between two checks in this run
    // Setup check
    vars.setupText = "";                      // result as last written to the log
    vars.pictureAt = DateTime.MinValue;       // last picture of the capture
    vars.flatSince = DateTime.MinValue;       // the picture has only one colour since
    vars.edges = new int[4];                  // brightest pixel seen at the left, right, upper and lower edge
    vars.edgeCount = 0;                       // pictures looked at for it
    vars.matchHigh = 0.0;     // highest value of the current unbroken match (since matchSince)
    vars.elseSince = DateTime.MinValue;   // the same for the second way of the rule
    vars.elseHigh = 0.0;
    vars.mostHits = 0;        // most matching checks in a row of the step below, and how many it needs
    vars.neededHits = 0;
    // How long the picture of the last split could be seen, null = nothing to watch
    vars.seenPictures = null;
    vars.seenName = "";
    vars.seenSince = DateTime.MinValue;
    vars.seenLast = DateTime.MinValue;
    vars.seenChecks = 0;
    vars.seenHigh = 0.0;
    vars.seenNeeds = 0.0;
    vars.rangeText = "";      // step the value range below belongs to, empty = nothing measured
    vars.low = 0.0;
    vars.high = 0.0;
    vars.nextCheck = DateTime.MinValue;
    vars.nextStartCheck = DateTime.MinValue;
    vars.checkEvery = 100.0;         // milliseconds between two checks, 50 in the own thread
    vars.nextSlow = DateTime.MinValue;
    vars.hitMoment = DateTime.MinValue;     // without the own thread: the moment for the start and split blocks below
    vars.hitSplit = -1;
    vars.moment = DateTime.MinValue;        // for the next Act: when it really happened on the screen, MinValue = now
    vars.splitMoment = DateTime.MinValue;   // the same of the last automatic split
    // "@entrance" in a rule, the last entry counts: the rule that is followed on after its split, -1 = none
    vars.againRule = -1;
    vars.againSplit = -1;
    vars.againState = new System.Collections.Generic.Dictionary<string, object>();   // its values of the variables below
    vars.againEntered = DateTime.MinValue;       // the last entry
    vars.againLoadingBegan = DateTime.MinValue;  // the last loading screen with the small triforce
    vars.againLoadingSeen = DateTime.MinValue;
    vars.againNotBefore = DateTime.MinValue;     // after Game Over and the title screen
    vars.againCount = 1;
    vars.enteredAgain = false;                   // for the test tools
    // "@end" in a rule: the last hit ends the run, whatever split is due (see FinalHit.cs of the component)
    vars.endRule = -1;
    vars.endSplit = -2;                          // the split the values below belong to
    vars.endArmed = false;                       // the hit was not visible once
    vars.endFrames = 0;
    vars.endCalm = 0;
    vars.endSince = DateTime.MinValue;
    vars.endHit = DateTime.MinValue;             // MinValue = not seen
    vars.finishedByHit = false;
    vars.finishNow = false;                      // for the test tools
    // The intro of a new game starts the timer when the press of Start was not recognised (see IntroStart.cs)
    vars.introIdle = DateTime.MinValue;
    vars.introArmed = false;
    vars.introFrames = 0;
    vars.introSince = DateTime.MinValue;
    vars.checkLock = new object();   // the check thread and the update block take turns
    vars.Check = null;               // one check, made in the first update (it needs the timer)
    vars.Act = null;                 // start, split or restart the timer
    vars.workerRunning = false;      // the check thread is running
    vars.stopWorker = false;         // asks the check thread to end (script unloaded)
    vars.noThread = false;           // test tools: check in the update block only
    vars.checkMode = "";             // where the checks ran last, for the log
    vars.nextReport = DateTime.MinValue;
    vars.cooldownUntil = DateTime.MinValue;   // no rule is checked shortly after an automatic split
    vars.inScene = false;                     // that pause is longer now: a boss split, and the next split is a boss too
    vars.checkTime = 0.0;                     // performance: milliseconds spent in checks since the last report
    vars.checkMax = 0.0;
    vars.checkCount = 0;
    // Window: last update, longest standstill (ms) and updates since the last report, longest standstill of the run
    vars.windowTimes = new int[] { Environment.TickCount, 0, 0, 0 };
    vars.windowSince = DateTime.UtcNow;          // start of the current report, and the processor time of LiveSplit then
    vars.windowCpu = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime;
    vars.lastCheckAt = DateTime.MinValue;     // pauses between checks while the timer runs
    vars.longestPause = 0.0;
    vars.nextPauseWarning = DateTime.MinValue;
    vars.nextPerformance = DateTime.UtcNow.AddSeconds(60);
    vars.lastError = "";
    vars.options = "";        // script settings as last written to the log
    vars.blackChecks = 0;     // black level check: evenly dark pictures in a row
    vars.blackLow = 255.0;    // darkest value of the current black screen
    vars.blackBest = 255.0;   // darkest black screen seen so far
    vars.blackCount = 0;      // black screens measured
    vars.blackWarned = false;
    vars.whiteSince = DateTime.MinValue;   // white level check: since when the picture is evenly white and steady
    vars.whiteFirst = 0.0;    // its brightness then
    vars.whiteBest = 0.0;     // brightest white screen so far
    vars.whiteCard = false;   // it was measured with a capture card
    vars.bossBefore = false;  // the split before the current one is a boss
    // Death protection: the "GAME OVER" lettering, area measured in a 1669x933 game picture
    vars.deathRef = null;
    // Pictures with text: oot26_images\en first, then de, the old place (next to the .asl data) last
    Func<string, string> findPicture = pictureName =>
    {
        foreach (string place in new string[] { "en", "de", "" })
        {
            string candidate = System.IO.Path.Combine(System.IO.Path.Combine(folder, place), pictureName + ".png");
            if (load(candidate) != null) return candidate;
        }
        return System.IO.Path.Combine(folder, pictureName + ".png");
    };
    byte[] deathPicture = load(findPicture("GameOver"));
    vars.deathRef = deathPicture;
    if (deathPicture == null)
    {
        log("Missing image: GameOver.png (death protection off)");
        noteMissing("GameOver");
    }
    vars.deathRoi = new System.Drawing.Rectangle(420, 260, 835, 200);
    vars.deathState = 0;      // 0 = alive, 1 = Game Over screen seen, 2 = loading screen after it
    vars.deathHits = 0;
    vars.aliveHits = 0;
    vars.deathSeen = DateTime.MinValue;
    vars.startPath = findPicture("start");
    vars.startRef = null;
    vars.startWordRef = null;
    vars.startSize = new System.Drawing.Size(310, 82);   // size of start.png
    vars.startHit = false;
    // Menu with the Start button: when it was seen last (MinValue = not open), the last check with the highlight on Start,
    // since when that is gone again, and whether this menu was counted already
    vars.menuSeen = DateTime.MinValue;
    vars.startLitAt = DateTime.MinValue;
    vars.startPlainSince = DateTime.MinValue;
    vars.startPressed = false;
    vars.restartPending = false;
    vars.restartAfterReset = false;
    vars.endedSince = DateTime.MinValue;
    // Area of the Start button, measured in a 1669x933 game picture; scaled to the captured size
    vars.startRoi = new System.Drawing.Rectangle(680, 525, 310, 82);
    // Place where the wider search found the button (setting "widestart"), also in a 1669x933 picture; empty = none
    vars.startPlace = System.Drawing.Rectangle.Empty;
    vars.startSeenAt = System.Drawing.Rectangle.Empty;   // where the Start button was seen last
    vars.nextStartSearch = DateTime.MinValue;

    // Language of the game text. Pictures with text are in a folder per language (oot26_images/en, /de, /fr, /es ...)
    // under the same name. English is the base: its picture is the main one, the others are kept as more pictures.
    // All are compared and the best one counts. Without a picture in the English folder the next language that has one
    // takes its place. A picture next to the images (the place of the German pictures before 2.9.0) still counts as
    // German when de/ has none
    string englishPictures = System.IO.Path.Combine(folder, "en");
    // Folder name -> language name for the log. Only these folders count; "es-419" or "pt_br" style names count as their
    // first part ("Spanish (es-419)"), so two versions of one language can sit next to each other
    var languageNames = new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "en", "English" }, { "de", "German" }, { "fr", "French" }, { "es", "Spanish" }, { "it", "Italian" }, { "nl", "Dutch" },
        { "pt", "Portuguese" }, { "ru", "Russian" }, { "ja", "Japanese" }, { "zh", "Chinese" }, { "ko", "Korean" },
        { "pl", "Polish" }, { "th", "Thai" }
    };
    // Language folders found next to the pictures, as { folder path, language name }; English first
    var languageFolders = new System.Collections.Generic.List<string[]>();
    if (System.IO.Directory.Exists(folder))
    {
        var folderPaths = new System.Collections.Generic.List<string>(System.IO.Directory.GetDirectories(folder));
        folderPaths.Sort(StringComparer.OrdinalIgnoreCase);
        foreach (string folderPath in folderPaths)
        {
            string folderName = System.IO.Path.GetFileName(folderPath);
            string firstPart = folderName.Split('-', '_')[0];
            string languageName;
            if (!languageNames.TryGetValue(firstPart, out languageName)) continue;
            if (!firstPart.Equals(folderName, StringComparison.OrdinalIgnoreCase)) languageName += " (" + folderName + ")";
            string[] entry = new string[] { folderPath, languageName };
            if (folderName.Equals("en", StringComparison.OrdinalIgnoreCase)) languageFolders.Insert(0, entry);
            else languageFolders.Add(entry);
        }
    }
    // German right after English
    for (int g = 0; g < languageFolders.Count; g++)
    {
        if (!System.IO.Path.GetFileName(languageFolders[g][0]).Equals("de", StringComparison.OrdinalIgnoreCase)) continue;
        string[] germanEntry = languageFolders[g];
        languageFolders.RemoveAt(g);
        bool englishFirst = languageFolders.Count > 0 && System.IO.Path.GetFileName(languageFolders[0][0]).Equals("en", StringComparison.OrdinalIgnoreCase);
        languageFolders.Insert(englishFirst ? 1 : 0, germanEntry);
        break;
    }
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
    // Pictures of the other languages: picture name -> list of { language, picture }
    var otherRefs = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<object[]>>();
    vars.OtherRefs = otherRefs;
    var deathOthers = new System.Collections.Generic.List<object[]>();   // { language, Game Over picture }
    vars.DeathOthers = deathOthers;
    var startOthers = new System.Collections.Generic.List<object[]>();   // { language, button, word in the middle }
    vars.StartOthers = startOthers;
    var mainOf = new System.Collections.Generic.Dictionary<string, string>();   // picture name -> language of its main picture
    var available = new System.Collections.Generic.List<string>();
    // The picture to use as the main one; the ones of other languages are kept as more pictures
    Func<string, string> pickLanguage = name =>
    {
        string legacy = System.IO.Path.Combine(folder, name + ".png");   // where the German pictures were before 2.9.0
        string germanFile = System.IO.Path.Combine(folder, "de", name + ".png");
        // { file, language }: English, German, ... in the order of the language folders; the old place counts as German
        var candidates = new System.Collections.Generic.List<string[]>();
        foreach (string[] language in languageFolders)
            candidates.Add(new string[] { System.IO.Path.Combine(language[0], name + ".png"), language[1], System.IO.Path.GetFileName(language[0]) + "/" + name });
        // Pictures without text (items ...) are the same in every language: the one next to the images is the main one
        if (!isTextPicture(name)) candidates.Insert(0, new string[] { legacy, "", "" });
        else if (!System.IO.File.Exists(germanFile))
        {
            bool englishFirst = languageFolders.Count > 0 && System.IO.Path.GetFileName(languageFolders[0][0]).Equals("en", StringComparison.OrdinalIgnoreCase);
            candidates.Insert(englishFirst ? 1 : 0, new string[] { legacy, "German", name });
        }
        string main = "";
        foreach (string[] candidate in candidates)
        {
            if (load(candidate[0]) == null) continue;
            if (candidate[2] != "") available.Add(candidate[2]);
            if (main == "")
            {
                main = candidate[0];   // the first language with a picture is the main one
                mainOf[name] = candidate[1];
                continue;
            }
            if (name == "GameOver") deathOthers.Add(new object[] { candidate[1], load(candidate[0]) });
            else if (name == "start") startOthers.Add(new object[] { candidate[1], load(candidate[0]), loadWord(candidate[0]) });
            else
            {
                if (!otherRefs.ContainsKey(name)) otherRefs[name] = new System.Collections.Generic.List<object[]>();
                otherRefs[name].Add(new object[] { candidate[1], load(candidate[0]) });
            }
        }
        return main == "" ? legacy : main;
    };
    foreach (string refName in ruleImages)
    {
        string file = pickLanguage(refName);
        if (load(file) != null) refs[refName] = load(file);
        else
        {
            refs.Remove(refName);
            if (isTextPicture(refName))
            {
                log("Missing image: " + refName + ".png (in no language folder)");
                noteMissing(refName);
            }
        }
    }
    string gameOver = pickLanguage("GameOver");
    vars.deathRef = load(gameOver);
    vars.startPath = pickLanguage("start");
    if (load((string)vars.startPath) == null)
    {
        vars.startPath = "";   // also when it is there but damaged: no look for the button then
        noteMissing("start");
    }
    vars.startRef = null;
    vars.startWordRef = null;
    vars.menuSeen = DateTime.MinValue;
    vars.startLitAt = DateTime.MinValue;
    vars.startPlainSince = DateTime.MinValue;
    vars.startPressed = false;
    vars.language = "";   // last recognised language
    var languageList = new System.Collections.Generic.List<string>();
    bool germanFolder = false;
    foreach (string[] language in languageFolders) if (language[1] == "German") germanFolder = true;
    if (!germanFolder) languageList.Add("German");
    foreach (string[] language in languageFolders) languageList.Add(language[1]);
    log("Game text: automatic (" + string.Join(" / ", languageList.ToArray()) + "), pictures in language folders: "
        + (available.Count == 0 ? "none" : string.Join(", ", available.ToArray())));
    foreach (string textPicture in new string[] { "start", "GraveyardBanner", "TitleConfirm" })
        if (!System.IO.File.Exists(System.IO.Path.Combine(englishPictures, textPicture + ".png")))
            log("Missing image: en/" + textPicture + ".png, the picture of another language is the main one");
    // Log the language once a picture matches clearly better in one of them: the value of the main picture
    // against the best of the other languages
    Action<string, double, string, double, double> noteLanguage = (pictureName, mainScore, otherLanguage, otherScore, needed) =>
    {
        string seen = "";
        string mainLabel;
        if (!mainOf.TryGetValue(pictureName, out mainLabel)) mainLabel = "English";
        if (otherScore >= needed && otherScore > mainScore + 0.05) seen = otherLanguage;
        else if (mainScore >= needed && mainScore > otherScore + 0.05) seen = mainLabel;
        if (seen != "" && seen != (string)vars.language)
        {
            vars.language = seen;
            log("Game language recognised: " + seen);
        }
    };
    // The best of a list of { language, picture, ... } for a live picture: { language, value }, or null for none
    Func<System.Collections.Generic.List<object[]>, int, byte[], object[]> bestOther = (list, slot, picture) =>
    {
        object[] best = null;
        if (list == null) return null;
        foreach (object[] other in list)
        {
            double value = compare((byte[])other[slot], picture);
            if (best == null || value > (double)best[1]) best = new object[] { other[0], value, other };
        }
        return best;
    };
    vars.BestOther = bestOther;
    vars.NoteLanguage = noteLanguage;

    log("Script loaded");
}

update
{
    // The checks run in their own thread (setting "background", on by default), so a busy LiveSplit window cannot
    // delay them. Settings can only be read here: the checks use these copies
    object gate = vars.checkLock;   // the check thread and this block never change vars at the same time
    // How long the LiveSplit window stood still, for the log (only this block writes the first value)
    int[] windowTimes = vars.windowTimes;
    int windowNow = Environment.TickCount;
    windowTimes[1] = Math.Max(windowTimes[1], windowNow - windowTimes[0]);
    windowTimes[3] = Math.Max(windowTimes[3], windowNow - windowTimes[0]);
    windowTimes[0] = windowNow;
    windowTimes[2]++;
    bool optPreview = settings["preview"], optDebug = settings["debug"];
    bool optAutoreset = settings["autoreset"], optBackground = settings["background"];
    bool optWideStart = settings["widestart"];
    bool optStart = settings.StartEnabled, optSplit = settings.SplitEnabled, optReset = settings.ResetEnabled;
    // A check takes 15 to 50 ms. Never wait for it here: this block runs in the LiveSplit window, which would stand still
    // that long, many times a second. Everything below can wait for the next update, about 15 ms later
    if (!System.Threading.Monitor.TryEnter(gate)) return false;
    try
    {
        vars.optPreview = optPreview;
        vars.optDebug = optDebug;
        vars.optAutoreset = optAutoreset;
        vars.optBackground = optBackground;
        vars.optWideStart = optWideStart;
        vars.optStart = optStart;
        vars.optSplit = optSplit;
        vars.optReset = optReset;
        vars.hit = false;
        vars.startHit = false;
    }
    finally { System.Threading.Monitor.Exit(gate); }

    if (vars.Check == null)
    {
        // Timer actions: from the check thread they are handed to the LiveSplit window as a message. Such messages
        // are handled at once, unlike LiveSplit's own update timer, which waits while the window is busy drawing.
        // Without the thread (setting off) the start, split and reset blocks below act as before
        int windowThread = System.Threading.Thread.CurrentThread.ManagedThreadId;
        System.Windows.Forms.Control window = new System.Windows.Forms.Control();
        IntPtr windowHandle = window.Handle;   // created on the LiveSplit window thread
        // The timer gets the moment it happened on the screen, not the moment it was sure. "Before" is the split before it: never earlier
        Func<string, DateTime, TimeSpan> timeSince = (what, moment) =>
        {
            TimeSpan ago = moment == DateTime.MinValue ? TimeSpan.Zero : DateTime.UtcNow - moment;
            if (ago <= TimeSpan.Zero || ago > TimeSpan.FromSeconds(20)) return TimeSpan.Zero;
            if (ago.TotalMilliseconds >= 10) vars.Log(string.Format("{0}: time put back by {1:0.000} s, to the moment it happened on the screen", what, ago.TotalSeconds));
            return ago;
        };
        Func<DateTime, bool> startAt = moment =>
        {
            new LiveSplit.Model.TimerModel { CurrentState = timer }.Start();
            dynamic livesplit = timer;
            if (timer.CurrentPhase != TimerPhase.Running) return false;
            // The clock of LiveSplit is "now minus start": an earlier start. "With offset" is used again when pauses are undone
            TimeSpan ago = timeSince("Start", moment);
            livesplit.StartTime = livesplit.StartTime - ago;
            livesplit.StartTimeWithOffset = livesplit.StartTimeWithOffset - ago;
            livesplit.AdjustedStartTime = livesplit.AdjustedStartTime - ago;
            return true;
        };
        Func<int, DateTime, bool> splitMomentAt = (number, moment) =>
        {
            var model = new LiveSplit.Model.TimerModel { CurrentState = timer };
            dynamic livesplit = timer;
            object now = livesplit.CurrentTime.RealTime;
            // Never before the split before it
            for (int i = number - 1; now != null && i >= 0; i--)
            {
                object before = livesplit.Run[i].SplitTime.RealTime;
                if (before == null) continue;
                DateTime earliest = DateTime.UtcNow - ((TimeSpan)now - (TimeSpan)before - TimeSpan.FromMilliseconds(1));
                if (moment != DateTime.MinValue && moment < earliest) moment = earliest;
                break;
            }
            TimeSpan ago = now == null ? TimeSpan.Zero : timeSince("Split " + (number + 1), moment);
            if (ago == TimeSpan.Zero || ago >= (TimeSpan)now)
            {
                model.Split();
                return true;
            }
            // LiveSplit writes down the time its clock shows: it is put back for this one moment
            dynamic begin = livesplit.AdjustedStartTime;
            livesplit.AdjustedStartTime = begin - ago.Negate();
            try { model.Split(); }
            finally { livesplit.AdjustedStartTime = begin; }
            return true;
        };
        // Entered again: the split before the current one gets the time of the new entry
        Func<int, DateTime, bool> moveEntrance = (number, moment) =>
        {
            dynamic livesplit = timer;
            var segment = livesplit.Run[number];
            object now = livesplit.CurrentTime.RealTime, formerEntry = segment.SplitTime.RealTime;
            TimeSpan ago = DateTime.UtcNow - moment;
            if (ago < TimeSpan.Zero) ago = TimeSpan.Zero;
            if (now == null || formerEntry == null || ago > TimeSpan.FromSeconds(20) || (TimeSpan)now - ago <= (TimeSpan)formerEntry) return false;
            object gameEntry = segment.SplitTime.GameTime, gameNow = livesplit.CurrentTime.GameTime;
            if (gameEntry != null && gameNow != null) gameEntry = (TimeSpan)gameNow - ago;
            segment.SplitTime = new LiveSplit.Model.Time((TimeSpan?)((TimeSpan)now - ago), (TimeSpan?)gameEntry);
            vars.Log(string.Format(@"Split {0}: entered again, the last entry counts: {1:h\:mm\:ss\.ff} instead of {2:h\:mm\:ss\.ff}",
                number + 1, (TimeSpan)now - ago, (TimeSpan)formerEntry));
            return true;
        };
        // The last hit: the splits that are still open have no time, the last one gets the moment of the hit
        Action<DateTime> finishRun = moment =>
        {
            var model = new LiveSplit.Model.TimerModel { CurrentState = timer };
            for (int open = timer.Run.Count - 1 - timer.CurrentSplitIndex; open > 0; open--) model.SkipSplit();
            splitMomentAt(timer.Run.Count - 1, moment);
        };
        Action<string, int> act = (what, expected) =>
        {
            DateTime moment = vars.moment;
            vars.moment = DateTime.MinValue;
            vars.hitMoment = moment;
            vars.hitSplit = expected;
            if (System.Threading.Thread.CurrentThread.ManagedThreadId == windowThread)
            {
                if (what == "split") vars.hit = true;
                else if (what == "start") vars.startHit = true;
                else if (what == "again")
                {
                    vars.enteredAgain = true;
                    try { if ((bool)vars.optSplit) moveEntrance(expected - 1, moment); }
                    catch (Exception) { }
                }
                else if (what == "finish")
                {
                    vars.finishNow = true;
                    try { if ((bool)vars.optSplit && timer.CurrentPhase == TimerPhase.Running) finishRun(moment); }
                    catch (Exception) { }
                }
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
                                if (what == "split" || what == "again" || what == "finish")
                                {
                                    // Only the split it was meant for (a manual split in between is not split again)
                                    if (!(bool)vars.optSplit || timer.CurrentPhase != TimerPhase.Running || timer.CurrentSplitIndex != expected) { }
                                    else if (what == "split") splitMomentAt(expected, moment);
                                    else if (what == "finish") finishRun(moment);
                                    else moveEntrance(expected - 1, moment);
                                }
                                else if (what == "start")
                                {
                                    if ((bool)vars.optStart && timer.CurrentPhase == TimerPhase.NotRunning) startAt(moment);
                                }
                                else if ((bool)vars.optReset)
                                {
                                    // Restart: reset, then start again. Without reset the wish to restart is dropped
                                    model.Reset();
                                    if ((bool)vars.optStart && timer.CurrentPhase == TimerPhase.NotRunning) startAt(moment);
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
        vars.StartAt = startAt;
        vars.SplitAt = splitMomentAt;

        // One check of the picture: 20 times a second in the own thread (with a capture card up to 60), 10 times without it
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
                        if (last >= 0 && !(bool)vars.fired && (string)vars.rangeText != "")
                            vars.Log(string.Format("Split {0} left without automatic split{4}: {1}, lowest {2:0.00}, highest {3:0.00}",
                                last + 1, (string)vars.rangeText, (double)vars.low, (double)vars.high, index > last ? runTime() : ""));
                        if (last < 0 && index == 0) vars.Log("Timer started");
                        else if (last >= 0 && index < 0) vars.Log("Timer reset");
                        else if (index >= 0 && index >= timer.Run.Count) vars.Log("Run finished");

                        // Run summary: note every split that was left, write all of them when the run ends or is reset
                        var notes = (System.Collections.Generic.SortedDictionary<int, string[]>)vars.runNotes;
                        var undone = (System.Collections.Generic.List<string>)vars.runUndone;
                        dynamic state = timer;   // the test tools have a simpler timer without some of the values
                        int attempt = 0;
                        try { attempt = state.Run.AttemptCount; }
                        catch (Exception) { }
                        // Another attempt: a reset and restart between two checks jumps from any split straight to the first
                        bool otherRun = last >= 0 && index >= 0 && attempt != (int)vars.runAttempt;
                        Func<string, bool> writeSummary = how =>   // no Action: LiveSplit changes "return;" in the script
                        {
                            if ((bool)vars.runWritten || (notes.Count == 0 && undone.Count == 0)) return false;
                            vars.runWritten = true;
                            int automatic = 0, byHand = 0, skipped = 0;
                            foreach (string[] note in notes.Values)
                            {
                                if (note[0] == "automatic") automatic++;
                                else if (note[0] == "skipped") skipped++;
                                else byHand++;
                            }
                            vars.Log(string.Format("Run summary ({0}): {1} automatic, {2} by hand, {3} skipped, {4} splits in the list",
                                how, automatic, byHand, skipped, timer.Run.Count));
                            foreach (var note in notes)
                                vars.Log(string.Format("  {0} \"{1}\"{2}: {3}{4}", note.Key + 1, note.Value[1], note.Value[2],
                                    note.Value[0], note.Value[3] == "" ? "" : ", " + note.Value[3]));
                            if (undone.Count > 0)
                                vars.Log("  Automatic splits that were undone (too early?): " + string.Join(", ", undone.ToArray()));
                            vars.Log(string.Format("  Longest pause of the checks {0:0.0} s, longest standstill of the LiveSplit window {1:0.00} s",
                                (double)vars.runPause, windowTimes[3] / 1000.0));
                            return true;
                        };
                        if (last >= 0 && (index < 0 || otherRun))
                            writeSummary("reset at split " + (last + 1) + (last < timer.Run.Count ? " \"" + timer.Run[last].Name + "\"" : ""));
                        else if (last >= 0 && index > last)
                        {
                            for (int left = last; left < index && left < timer.Run.Count; left++)
                            {
                                string time = left == index - 1 ? runTime() : "";
                                string kind = "by hand";
                                try
                                {
                                    object splitTime = state.Run[left].SplitTime.RealTime;
                                    if (splitTime == null) kind = "skipped";
                                    else time = " at " + ((TimeSpan)splitTime).ToString(@"h\:mm\:ss");
                                }
                                catch (Exception) { }
                                int[] map = (int[])vars.ruleMap;
                                double high = vars.high, needs = vars.needs;
                                string detail;
                                if (map == null || left >= map.Length || map[left] < 0) detail = "no rule";
                                else if (left != last || (!(bool)vars.fired && (string)vars.rangeText == "")) detail = "nothing measured";
                                else if ((bool)vars.fired)
                                {
                                    detail = vars.firedText;
                                    if (kind == "by hand" && (bool)vars.optSplit) kind = "automatic";
                                    else detail += ", recognised but not split (setting \"Split\" off?)";
                                }
                                else
                                {
                                    detail = string.Format("{0}, highest {1:0.00}", (string)vars.rangeText, high);
                                    int most = vars.mostHits, neededHits = vars.neededHits;
                                    if (needs > 0) detail += string.Format(", needs {0:0.00}{1}", needs, high >= needs
                                        ? most == 0 ? " (reached, but already there when the step began)"
                                        : most < neededHits ? string.Format(" (reached, but too short: {0} check{1} in a row, needs {2})",
                                            most, most == 1 ? "" : "s", neededHits) : " (reached)"
                                        : high >= needs - 0.05 ? " (almost)" : "");
                                }
                                if ((bool)vars.finishedByHit && left == timer.Run.Count - 1 && kind != "skipped")
                                {
                                    kind = "automatic";
                                    detail = "the last hit was seen, an earlier split was still open";
                                }
                                if (kind == "skipped") time = detail = "";
                                notes[left] = new string[] { kind, timer.Run[left].Name, time, detail };
                            }
                            if (index >= timer.Run.Count) writeSummary("finished" + runTime());
                        }
                        else if (last >= 0)
                        {
                            // Undone splits: an automatic one was probably too early
                            for (int back = last - 1; back >= index; back--)
                            {
                                string[] note;
                                if (!notes.TryGetValue(back, out note)) continue;
                                if (note[0] == "automatic") undone.Add((back + 1) + " \"" + note[1] + "\"" + note[2]);
                                notes.Remove(back);
                            }
                            vars.runWritten = false;
                        }
                        if (last < 0 || index < 0 || otherRun)
                        {
                            notes.Clear();
                            undone.Clear();
                            vars.runWritten = false;
                            vars.finishedByHit = false;
                            vars.runPause = 0.0;
                            windowTimes[3] = 0;
                        }
                        vars.runAttempt = attempt;
                        // "@entrance" in the rule of the split that was just made: it is followed on until the next split, the last entry
                        // counts. Not when the next split waits for the same place (for example "Enter Fire 2")
                        vars.againRule = -1;
                        int[] rulesNow = (int[])vars.ruleMap;
                        if ((bool)vars.fired && last >= 0 && index == last + 1 && index < timer.Run.Count && rulesNow != null && index < rulesNow.Length && rulesNow[last] >= 0
                            && Array.Exists(((System.Collections.Generic.List<string[]>)vars.RuleKeys)[rulesNow[last]], key => key.Equals("@entrance", StringComparison.OrdinalIgnoreCase)))
                        {
                            var limits = (System.Collections.Generic.Dictionary<string, double>)vars.RefThreshold;
                            Func<int, System.Collections.Generic.List<string>> picturesOf = number =>
                            {
                                var found = new System.Collections.Generic.List<string>(((System.Collections.Generic.List<string[]>)vars.RuleElse)[number]);
                                foreach (string[] alternatives in ((System.Collections.Generic.List<string[][]>)vars.RuleSteps)[number])
                                    foreach (string name in alternatives) if (limits.ContainsKey(name)) found.Add(name);
                                return found;
                            };
                            var entrancePictures = picturesOf(rulesNow[last]);
                            if (rulesNow[index] < 0 || !picturesOf(rulesNow[index]).Exists(name => entrancePictures.Contains(name)))
                            {
                                vars.againRule = rulesNow[last];
                                vars.againSplit = last;
                                vars.againEntered = vars.splitMoment;
                                vars.againLoadingBegan = DateTime.MinValue;
                                vars.againLoadingSeen = DateTime.MinValue;
                                vars.againNotBefore = DateTime.MinValue;
                                vars.againCount = 1;
                                ((System.Collections.Generic.Dictionary<string, object>)vars.againState).Clear();
                            }
                        }
                        if (index < 0) vars.cooldownUntil = DateTime.MinValue;
                        // Boss after boss: the medallion scene behind the warp is blue and ends white too, that is not the next warp.
                        // The next boss is only looked for 40 s after the split, an undo ends that
                        Func<int, bool> isWarp = number =>
                        {
                            if (rulesNow == null || number < 0 || number >= rulesNow.Length || rulesNow[number] < 0) return false;
                            string[][] steps = ((System.Collections.Generic.List<string[][]>)vars.RuleSteps)[rulesNow[number]];
                            return steps.Length > 1 && Array.Exists(steps[0], word => word.StartsWith("warpblue")) && Array.IndexOf(steps[steps.Length - 1], "white") >= 0;
                        };
                        vars.bossBefore = isWarp(index - 1);
                        bool inScene = (bool)vars.fired && last >= 0 && index == last + 1 && index < timer.Run.Count && isWarp(last) && isWarp(index);
                        if (inScene) vars.cooldownUntil = ((DateTime)vars.cooldownUntil).AddSeconds(37);
                        else if ((bool)vars.inScene) vars.cooldownUntil = DateTime.MinValue;
                        vars.inScene = inScene;
                        vars.fired = false;
                        vars.firedText = "";
                        vars.rangeText = "";
                        vars.step = 0;
                        vars.due = DateTime.MinValue;
                        vars.armed = false;
                        vars.hits = 0;
                        vars.missSince = DateTime.MinValue;
                        vars.elseHits = 0;   // also when the same split begins again
                        vars.elseArmed = false;
                        vars.elseMissSince = DateTime.MinValue;
                        vars.elseLit = false;
                        vars.elseMaybeSince = vars.elseBlackSince = DateTime.MinValue;
                        if (index < 0 || last < 0) vars.deathState = 0;   // timer reset or new run: an earlier death does not count
                    }

                    // While the menu with the Start button is open, the button is also checked in between: the light of a press
                    // is short. The steps of the splits count checks, so they stay out of these
                    bool startOnly = DateTime.UtcNow < (DateTime)vars.nextCheck;
                    if (startOnly)
                    {
                        if ((DateTime)vars.menuSeen == DateTime.MinValue || (bool)vars.startPressed || DateTime.UtcNow < (DateTime)vars.nextStartCheck) return true;
                        vars.nextStartCheck = vars.nextCheck;
                    }
                    else
                    {
                        vars.nextCheck = DateTime.UtcNow.AddMilliseconds((double)vars.checkEvery);
                        vars.nextStartCheck = DateTime.UtcNow.AddMilliseconds(50);
                    }

                    // Pauses between checks while the timer runs: LiveSplit or the PC was busy, a picture can be missed
                    if (timer.CurrentPhase == TimerPhase.Running)
                    {
                        if ((DateTime)vars.lastCheckAt != DateTime.MinValue)
                        {
                            double pause = (DateTime.UtcNow - (DateTime)vars.lastCheckAt).TotalSeconds;
                            vars.longestPause = Math.Max((double)vars.longestPause, pause);
                            vars.runPause = Math.Max((double)vars.runPause, pause);
                            if (pause >= 1.5 && DateTime.UtcNow >= (DateTime)vars.nextPauseWarning)
                            {
                                vars.Log(string.Format("Warning: no check for {0:0.0} s (LiveSplit or the PC was busy), a split can be missed", pause));
                                vars.nextPauseWarning = DateTime.UtcNow.AddSeconds(10);
                            }
                        }
                        vars.lastCheckAt = DateTime.UtcNow;
                    }
                    else vars.lastCheckAt = DateTime.MinValue;

                    bool report = !startOnly && DateTime.UtcNow >= (DateTime)vars.nextReport;
                    if (report) vars.nextReport = DateTime.UtcNow.AddSeconds(1);
                    // The death and the black level count their checks: they stay at ten a second
                    bool slow = !startOnly && (report || DateTime.UtcNow >= (DateTime)vars.nextSlow);
                    if (slow) vars.nextSlow = DateTime.UtcNow.AddMilliseconds(95);

                    bool preview = vars.optPreview;
                    if (!preview && report && System.IO.File.Exists((string)vars.currentPath))
                    {
                        try { System.IO.File.Delete((string)vars.currentPath); }
                        catch (Exception) { }   // still open in another program: try again later
                    }
                    if (!preview && report && System.IO.File.Exists((string)vars.startAreaPath))
                    {
                        try { System.IO.File.Delete((string)vars.startAreaPath); }
                        catch (Exception) { }
                    }

                    bool running = timer.CurrentPhase == TimerPhase.Running;
                    bool debug = vars.optDebug;

                    // Log the settings once and after every change, so a log sent by someone else shows how it was set up
                    string options = "Settings: start " + ((bool)vars.optStart ? "on" : "off")
                        + ", split " + ((bool)vars.optSplit ? "on" : "off") + ", reset " + ((bool)vars.optReset ? "on" : "off")
                        + ", reset after finished run " + ((bool)vars.optAutoreset ? "on" : "off") + ", own thread " + ((bool)vars.optBackground ? "on" : "off")
                        + ", wider start search " + ((bool)vars.optWideStart ? "on" : "off")
                        + ", debug " + (debug ? "on" : "off") + ", preview " + (preview ? "on" : "off");
                    if (options != (string)vars.options)
                    {
                        vars.options = options;
                        vars.Log(options);
                    }
                    System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
                    double grabTime = 0;   // until the picture was there

                    // Match the rules to the split names whenever the loaded splits change (typos are tolerated)
                    System.Collections.Generic.List<string> segmentNames = new System.Collections.Generic.List<string>();
                    for (int q = 0; q < timer.Run.Count; q++) segmentNames.Add(timer.Run[q].Name);
                    string category = "";
                    try { category = (string)timer.Run.CategoryName ?? ""; }
                    catch (Exception) { }
                    // Optional variable "Route" of the splits, since 2.10.0
                    string routeName = "";
                    try
                    {
                        foreach (var variable in timer.Run.Metadata.VariableValueNames)
                            if (variable.Key != null && variable.Key.Trim().Equals("Route", StringComparison.OrdinalIgnoreCase))
                                routeName = (variable.Value ?? "").Trim();
                    }
                    catch (Exception) { }
                    ((string[])vars.RouteWanted)[0] = routeName;
                    string signature = category + "||" + routeName + "||" + string.Join("|", segmentNames.ToArray());
                    if (signature != (string)vars.runSig)
                    {
                        vars.runSig = signature;
                        // Splits changed: the current split may have another rule now, so start it at step 1
                        vars.againRule = -1;
                        vars.step = 0;
                        vars.due = DateTime.MinValue;
                        vars.armed = false;
                        vars.hits = 0;
                        vars.missSince = DateTime.MinValue;
                        int[] newMap = vars.ChooseRules(category, segmentNames);
                        vars.ruleMap = newMap;
                        vars.seenPictures = null;
                        var allKeys = (System.Collections.Generic.List<string[]>)vars.RuleKeys;
                        for (int w = 0; w < segmentNames.Count; w++)
                        {
                            string label = "no rule, split manually";
                            if (newMap[w] >= 0) label = "rule \"" + allKeys[newMap[w]][0] + "\"";
                            vars.Log(string.Format("Split {0} \"{1}\": {2}", w + 1, segmentNames[w], label));
                        }
                        // "@start = steps" in the rule file starts the timer
                        vars.elseHits = 0;
                        vars.elseArmed = false;
                        vars.elseMissSince = DateTime.MinValue;
                        vars.elseLit = false;
                        vars.elseMaybeSince = vars.elseBlackSince = DateTime.MinValue;
                        vars.startRule = allKeys.FindIndex(keys => Array.Exists(keys, key => key.Equals("@start", StringComparison.OrdinalIgnoreCase)));
                        if ((int)vars.startRule >= 0) vars.Log("Timer start: rule \"@start\"");
                        vars.endRule = allKeys.FindIndex(keys => Array.Exists(keys, key => key.Equals("@end", StringComparison.OrdinalIgnoreCase)));
                        vars.endSplit = -2;
                    }

                    // Setup check: one line in the log when everything is ready, otherwise what to look at. Written again
                    // only when the result changes. The argument is the problem of the picture, "" for none
                    Action<string, string> setupCheck = (pictureSize, pictureProblem) =>
                    {
                        var points = new System.Collections.Generic.List<string>();
                        if (pictureProblem != "") points.Add(pictureProblem);
                        int withRule = 0;
                        foreach (int mapped in (int[])vars.ruleMap) if (mapped >= 0) withRule++;
                        if (withRule == 0) points.Add("no split name fits a rule: check the split names and the Run Category");
                        int missing = ((System.Collections.Generic.List<string>)vars.missingImages).Count;
                        if (missing > 0) points.Add(missing + " image(s) missing, see \"Missing image\" above: copy the whole oot26_images folder of the ZIP");
                        if (!(bool)vars.optStart) points.Add("\"Start\" is off in the settings: the timer is started by hand");
                        if (!(bool)vars.optSplit) points.Add("\"Split\" is off in the settings: all splits are made by hand");
                        string result = points.Count == 0
                            ? string.Format("Setup check: OK, game picture {0}, {1} of {2} splits with a rule", pictureSize, withRule, timer.Run.Count)
                            : "Setup check: " + points.Count + " point(s) to look at\n" + string.Join("\n", points.ToArray());
                        if (result != (string)vars.setupText)
                        {
                            vars.setupText = result;
                            string[] lines = result.Split('\n');
                            for (int n = 0; n < lines.Length; n++) vars.Log((n == 0 ? "" : "  - ") + lines[n]);
                        }
                    };
                    if ((DateTime)vars.pictureAt == DateTime.MinValue) vars.pictureAt = DateTime.UtcNow;

                    using (System.Drawing.Bitmap shot = vars.Grab())
                    {
                        grabTime = watch.Elapsed.TotalMilliseconds;
                        if (shot == null)
                        {
                            vars.everyPicture = false;
                            // A single missing picture is no problem
                            if (report && DateTime.UtcNow - (DateTime)vars.pictureAt >= TimeSpan.FromSeconds(5))
                                setupCheck("", "no game picture for 5 s: see the lines about the capture above");
                            // Not set up, window closed or minimized: say why once, and again when the reason changes
                            string why = vars.CaptureProblem();
                            if (why == null) why = "Nothing captured";
                            if (report && why != (string)vars.captureLogged)
                            {
                                vars.captureLogged = why;
                                vars.Log(why);
                            }
                            return true;
                        }
                        if ((string)vars.captureLogged != "")
                        {
                            vars.captureLogged = "";
                            vars.Log("The game picture is captured again");
                        }

                        if (preview && report)
                        {
                            try { shot.Save((string)vars.currentPath, System.Drawing.Imaging.ImageFormat.Png); }
                            catch (Exception) { }   // file locked by another program: the detection goes on
                        }

                        DateTime seenAt = DateTime.UtcNow;   // when this picture was on the screen
                        vars.pictureAt = seenAt;
                        byte[] live = vars.ShrinkPart(shot, new System.Drawing.Rectangle(0, 0, shot.Width, shot.Height));

                        // Setup check, once per second
                        if (report)
                        {
                            int darkest = 255, brightest = 0;
                            long sum = 0;
                            int[] edge = new int[4];   // brightest pixel at the left, right, upper and lower edge
                            for (int y = 0; y < 36; y++)
                                for (int x = 0; x < 64; x++)
                                {
                                    int p = (y * 64 + x) * 4;
                                    int value = (live[p] + live[p + 1] + live[p + 2]) / 3;
                                    darkest = Math.Min(darkest, value);
                                    brightest = Math.Max(brightest, value);
                                    sum += value;
                                    if (x == 0) edge[0] = Math.Max(edge[0], value);
                                    if (x == 63) edge[1] = Math.Max(edge[1], value);
                                    if (y == 0) edge[2] = Math.Max(edge[2], value);
                                    if (y == 35) edge[3] = Math.Max(edge[3], value);
                                }
                            // Black borders: an edge that stays black in 90 bright pictures of a run. The area then shows more
                            // than the game, and all pictures are compared a bit shifted
                            int[] edges = vars.edges;
                            if (running && sum / (64 * 36) >= 30)
                            {
                                for (int e = 0; e < 4; e++) edges[e] = Math.Max(edges[e], edge[e]);
                                vars.edgeCount = (int)vars.edgeCount + 1;
                            }
                            string border = "";
                            if ((int)vars.edgeCount >= 90)
                                for (int e = 0; e < 4; e++)
                                    if (edges[e] <= 20) border += (border == "" ? "" : ", ") + new string[] { "left", "right", "top", "bottom" }[e];

                            bool flat = brightest - darkest <= 6;
                            if (!flat) vars.flatSince = DateTime.MinValue;
                            else if ((DateTime)vars.flatSince == DateTime.MinValue) vars.flatSince = DateTime.UtcNow;
                            string pictureSize = shot.Width + "x" + shot.Height;
                            if (!flat)
                                setupCheck(pictureSize, border != "" ? "the picture has a black border (" + border + "): check the area in region.txt with _current.png"
                                    : Math.Abs((double)shot.Width / shot.Height - 16.0 / 9.0) > 0.09 ? "the picture is " + pictureSize + ", not 16:9: it may include borders" : "");
                            // Loading screens are black too, so only a longer time counts
                            else if (DateTime.UtcNow - (DateTime)vars.flatSince >= TimeSpan.FromSeconds(running ? 30 : 10))
                                setupCheck(pictureSize, "the picture is only " + (brightest <= 20 ? "black" : "one colour")
                                    + ": console off, wrong card or area, or a protected picture");
                        }

                        // Black level check: how dark does a black screen get on this capture? Only evenly dark pictures
                        // count (98 % of the pixels alike), so a night scene is not taken for a black screen
                        bool evenlyDark = false;
                        double level = 0;
                        if (!startOnly)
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
                        // The rule "@start" is followed while the timer stands at zero. It never restarts
                        bool waits = (bool)vars.optStart && timer.CurrentPhase == TimerPhase.NotRunning && index < 0 && (int)vars.startRule >= 0;
                        if (!startOnly)
                        {
                            if (waits && !(bool)vars.startWaited)
                            {
                                // Switched on again: nothing that was seen before counts
                                vars.step = 0;
                                vars.due = DateTime.MinValue;
                                vars.armed = false;
                                vars.hits = 0;
                                vars.missSince = DateTime.MinValue;
                                vars.elseHits = 0;
                                vars.elseArmed = false;
                                vars.elseMissSince = DateTime.MinValue;
                                vars.elseLit = false;
                                vars.elseMaybeSince = vars.elseBlackSince = DateTime.MinValue;
                                vars.rangeText = "";
                            }
                            vars.startWaited = waits;
                        }
                        if (!slow) { }
                        else if (evenlyDark && (running || waits))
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
                                    vars.Log(string.Format("Warning: black screens only reach {0:0.00} on this capture. Steps with"
                                        + " \"black\" and \"fullblack\" count from this level. If splits at black screens come late or"
                                        + " not at all, check colour range and brightness of the capture", (double)vars.blackBest));
                                }
                            }
                            vars.blackChecks = 0;
                            vars.blackLow = 255.0;
                        }

                        // White level check: how bright does a white screen get on this capture? 205 fits a white of 226 (measured
                        // on three captures, a fourth had 209); on a darker one no boss would ever split. Measured the first time in
                        // the intro of the game; "white" then counts from the same share of it, at most from 205.
                        // White: one brightness in the upper right part (95 % of the pixels and more, in other bright pictures
                        // 57 % at most), no colour, and steady for 0.15 s
                        bool evenlyWhite = false;
                        if (!startOnly && (running || waits) && level >= 165.0)
                        {
                            double partRed = 0, partGreen = 0, partBlue = 0;
                            for (int y = 0; y < 30; y++)
                                for (int x = 18; x < 64; x++)
                                {
                                    int p = (y * 64 + x) * 4;
                                    partRed += live[p];
                                    partGreen += live[p + 1];
                                    partBlue += live[p + 2];
                                }
                            double part = (partRed + partGreen + partBlue) / (30 * 46 * 3);
                            if (part >= 140.0 && Math.Abs(partBlue - partRed) <= 12.0 * 30 * 46 && Math.Abs(partBlue - partGreen) <= 12.0 * 30 * 46)
                            {
                                int alike = 0;
                                for (int y = 0; y < 30; y++)
                                    for (int x = 18; x < 64; x++)
                                    {
                                        int p = (y * 64 + x) * 4;
                                        if (Math.Abs((live[p] + live[p + 1] + live[p + 2]) / 3.0 - part) <= 8.0) alike++;
                                    }
                                evenlyWhite = alike >= 30 * 46 * 85 / 100;
                            }
                        }
                        // The picture comes from somewhere else now: its white is another one
                        if ((bool)vars.whiteCard != (bool)vars.FromCard())
                        {
                            vars.whiteCard = !(bool)vars.whiteCard;
                            vars.whiteBest = 0.0;
                            vars.whiteSince = DateTime.MinValue;
                        }
                        if (startOnly) { }
                        else if (!evenlyWhite) vars.whiteSince = DateTime.MinValue;
                        else
                        {
                            if ((DateTime)vars.whiteSince == DateTime.MinValue || Math.Abs(level - (double)vars.whiteFirst) > 1.5)
                            {
                                vars.whiteSince = seenAt;
                                vars.whiteFirst = level;
                            }
                            double known = vars.whiteBest;
                            if ((seenAt - (DateTime)vars.whiteSince).TotalMilliseconds >= 150 && level > known)
                            {
                                vars.whiteBest = level;
                                if (level >= known + 3) vars.Log(string.Format("White level: white screen measured {0:0}, \"white\" counts from {1:0}",
                                    level, Math.Min(205.0, level * 205.0 / 226.0)));
                            }
                        }
                        double whiteNeeds = (double)vars.whiteBest == 0 ? 205.0 : Math.Min(205.0, (double)vars.whiteBest * 205.0 / 226.0);

                        // Start button of the menu "Previous autosave data will be overwritten". Measured at 60 pictures per
                        // second: the highlight is a white frame that moves between Start and Cancel in about 0.08 s. A press
                        // fills the button inside with lilac light for about 0.12 s, then the frame goes out and both buttons
                        // stay plain for about a second (after Cancel the menu is gone within 0.2 s)
                        if (System.IO.File.Exists((string)vars.startPath))
                        {
                            if (vars.startRef == null)
                            {
                                using (System.IO.MemoryStream stream = new System.IO.MemoryStream(System.IO.File.ReadAllBytes((string)vars.startPath)))
                                using (System.Drawing.Bitmap image = new System.Drawing.Bitmap(stream))
                                {
                                    vars.startRef = vars.Shrink(image);
                                    vars.startSize = image.Size;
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
                            System.Drawing.Rectangle measured = roi;
                            // The thin frame of the button makes the value drop a lot when region.txt (or the capture) is a
                            // few pixels off. When the button looks close, nearby positions are tried and the best one counts
                            Func<System.Drawing.Rectangle, double> buttonAt = area =>
                            {
                                if (area.X < 0 || area.Y < 0 || shot.Width < area.Right || shot.Height < area.Bottom) return 0.0;
                                using (System.Drawing.Bitmap cut = shot.Clone(area, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                                {
                                    byte[] small = vars.Shrink(cut);
                                    double value = vars.Compare((byte[])vars.startRef, small);
                                    object[] otherButton = vars.BestOther(vars.StartOthers, 1, small);
                                    if (otherButton != null) value = Math.Max(value, (double)otherButton[1]);
                                    return value;
                                }
                            };
                            double nearValue = 0;   // value at the place "near" gave back last
                            Func<System.Drawing.Rectangle, double, System.Drawing.Rectangle> near = (area, value) =>
                            {
                                int stepX = Math.Max(1, area.Width / 100), stepY = Math.Max(1, area.Height / 30);
                                System.Drawing.Rectangle bestArea = area;
                                double bestValue = value;
                                for (int dy = -2; dy <= 2; dy++)
                                    for (int dx = -2; dx <= 2; dx++)
                                    {
                                        if (dx == 0 && dy == 0) continue;
                                        System.Drawing.Rectangle moved = new System.Drawing.Rectangle(
                                            area.X + dx * stepX, area.Y + dy * stepY, area.Width, area.Height);
                                        double movedValue = buttonAt(moved);
                                        if (movedValue > bestValue) { bestValue = movedValue; bestArea = moved; }
                                    }
                                nearValue = bestValue;
                                return bestArea;
                            };
                            // Values at a place: the button, the word in its middle, and 1 if the English picture fits
                            // better, and the best word of all languages. null = the place is not inside the picture
                            Func<System.Drawing.Rectangle, double[]> valuesAt = area =>
                            {
                                if (area.X < 0 || area.Y < 0 || shot.Width < area.Right || shot.Height < area.Bottom) return null;
                                using (System.Drawing.Bitmap button = shot.Clone(area, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                                {
                                    byte[] buttonLive = vars.Shrink(button);
                                    double startScore = vars.Compare((byte[])vars.startRef, buttonLive);
                                    byte[] wordLive;
                                    System.Drawing.Size startSize = (System.Drawing.Size)vars.startSize;
                                    if (area.Size == startSize)
                                    {
                                        System.Drawing.Rectangle wordArea = new System.Drawing.Rectangle(
                                            area.X + area.Width * 60 / 310, area.Y + area.Height * 22 / 82, area.Width * 190 / 310, area.Height * 40 / 82);
                                        using (System.Drawing.Bitmap middle = shot.Clone(wordArea, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                                        {
                                            wordLive = vars.Shrink(middle);
                                        }
                                    }
                                    else
                                    {
                                        // The button has another size than start.png (smaller or larger capture): bring it to
                                        // that size first and cut the word out there. Cut out of the capture directly, the
                                        // word area is rounded to whole pixels, which moves and stretches the thin letters
                                        // (made-up frames: word 0.62 at a 960 pixels wide capture, where 0.65 is needed)
                                        using (System.Drawing.Bitmap sized = new System.Drawing.Bitmap(
                                            startSize.Width, startSize.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                                        {
                                            using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(sized))
                                            {
                                                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                                                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
                                                g.DrawImage(button, new System.Drawing.Rectangle(0, 0, startSize.Width, startSize.Height));
                                            }
                                            System.Drawing.Rectangle wordArea = new System.Drawing.Rectangle(startSize.Width * 60 / 310,
                                                startSize.Height * 22 / 82, startSize.Width * 190 / 310, startSize.Height * 40 / 82);
                                            using (System.Drawing.Bitmap middle = sized.Clone(wordArea, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                                            {
                                                wordLive = vars.Shrink(middle);
                                            }
                                        }
                                    }
                                    double wordScore = vars.Compare((byte[])vars.startWordRef, wordLive);
                                    // Other languages: the one whose button and word fit best together; the third
                                    // value is its place in the list plus 1 (0 = the main picture)
                                    double chosenLanguage = 0;
                                    double anyWord = wordScore;
                                    var startOthers = (System.Collections.Generic.List<object[]>)vars.StartOthers;
                                    double bestOtherScore = -1, bestOtherWord = -1;
                                    int bestOtherIndex = -1;
                                    for (int o = 0; o < startOthers.Count; o++)
                                    {
                                        double otherScore = vars.Compare((byte[])startOthers[o][1], buttonLive);
                                        double otherWord = vars.Compare((byte[])startOthers[o][2], wordLive);
                                        anyWord = Math.Max(anyWord, otherWord);
                                        if (bestOtherIndex < 0 || otherScore + otherWord > bestOtherScore + bestOtherWord)
                                        {
                                            bestOtherScore = otherScore;
                                            bestOtherWord = otherWord;
                                            bestOtherIndex = o;
                                        }
                                    }
                                    if (bestOtherIndex >= 0)
                                    {
                                        if (startScore >= 0.90 || bestOtherScore >= 0.90)
                                            vars.NoteLanguage("start", wordScore, (string)startOthers[bestOtherIndex][0], bestOtherWord, 0.65);
                                        if (bestOtherScore + bestOtherWord > startScore + wordScore)
                                        {
                                            startScore = bestOtherScore;
                                            wordScore = bestOtherWord;
                                            chosenLanguage = bestOtherIndex + 1;
                                        }
                                    }
                                    return new double[] { startScore, wordScore, chosenLanguage, anyWord };
                                }
                            };
                            double centred = buttonAt(roi);
                            // Setting "widestart": a place the wider search found before is checked as well
                            bool wideStart = vars.optWideStart;
                            System.Drawing.Rectangle learned = (System.Drawing.Rectangle)vars.startPlace;
                            if (wideStart && !learned.IsEmpty)
                            {
                                System.Drawing.Rectangle other = vars.Scale(learned, shot.Width, shot.Height);
                                double value = buttonAt(other);
                                if (value > centred)
                                {
                                    centred = value;
                                    roi = other;
                                }
                            }
                            if (centred >= 0.50 && centred < 0.90) roi = near(roi, centred);
                            double[] values = valuesAt(roi);
                            bool startSeen = values != null && values[0] >= 0.90 && values[1] >= 0.65;
                            // Not seen at a known place: look in a wider area, also a bit smaller and larger. With the
                            // setting the result is used for the start; in debug mode it is only written to the log
                            bool searched = false;
                            string wideText = "";
                            if (!startSeen && ((wideStart && DateTime.UtcNow >= (DateTime)vars.nextStartSearch) || (debug && report)))
                            {
                                vars.nextStartSearch = DateTime.UtcNow.AddMilliseconds(running || !learned.IsEmpty ? 1000 : 300);
                                double[] place = null;
                                try { place = vars.FindButton(shot, (string)vars.startPath, measured); }
                                catch (Exception) { }   // the extra search must never stop the checks of the splits
                                wideText = string.Format(", wider area: nothing (fit {0:0.00})", place == null ? 0.0 : place[4]);
                                if (place != null && place[4] >= 0.60)
                                {
                                    System.Drawing.Rectangle found = new System.Drawing.Rectangle(
                                        (int)Math.Round(place[0]), (int)Math.Round(place[1]),
                                        Math.Max(1, (int)Math.Round(place[2])), Math.Max(1, (int)Math.Round(place[3])));
                                    // The last pixel: move and resize the place by one pixel as long as the value rises
                                    double value = buttonAt(found);
                                    for (int round = 0; round < 4 && value < 0.97; round++)
                                    {
                                        System.Drawing.Rectangle bestArea = found;
                                        double bestValue = value;
                                        for (int change = 0; change < 8; change++)
                                        {
                                            int sign = change % 2 == 0 ? 1 : -1;
                                            System.Drawing.Rectangle changed = new System.Drawing.Rectangle(
                                                found.X + (change < 2 ? sign : 0), found.Y + (change / 2 == 1 ? sign : 0),
                                                found.Width + (change / 2 == 2 ? sign : 0), found.Height + (change / 2 == 3 ? sign : 0));
                                            if (changed.Width < 4 || changed.Height < 4) continue;
                                            double changedValue = buttonAt(changed);
                                            if (changedValue > bestValue) { bestValue = changedValue; bestArea = changed; }
                                        }
                                        if (bestValue <= value) break;
                                        found = bestArea;
                                        value = bestValue;
                                    }
                                    double[] foundValues = valuesAt(found);
                                    if (foundValues != null)
                                    {
                                        bool foundSeen = foundValues[0] >= 0.90 && foundValues[1] >= 0.65;
                                        // Place and size as in a 1669x933 picture, so logs of different captures can be compared
                                        wideText = string.Format(", wider area: {0:0.00}, word {1:0.00} at {2:+0;-0;0},{3:+0;-0;0} px, size {4:0}x{5:0} %{6}",
                                            foundValues[0], foundValues[1], (found.X - measured.X) * 1669.0 / shot.Width,
                                            (found.Y - measured.Y) * 933.0 / shot.Height,
                                            100.0 * found.Width / measured.Width, 100.0 * found.Height / measured.Height,
                                            wideStart || !foundSeen ? "" : " (not used: the setting for the wider search is off)");
                                        if (wideStart && foundSeen)
                                        {
                                            roi = found;
                                            values = foundValues;
                                            startSeen = true;
                                            searched = true;
                                        }
                                    }
                                }
                            }
                            if (values != null)
                            {
                                using (System.Drawing.Bitmap button = shot.Clone(roi, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                                {
                                    double startScore = values[0], wordScore = values[1];
                                    if (debug && report) vars.Log(string.Format(
                                        "Debug: start button {0:0.00} (needs 0.90), word {1:0.00} (needs 0.65){2}", startScore, wordScore, wideText));
                                    // The preview also shows where the button is looked for: with the Start button highlighted
                                    // it can replace start.png, if the button looks different on this capture
                                    if (preview && report)
                                    {
                                        try { button.Save((string)vars.startAreaPath, System.Drawing.Imaging.ImageFormat.Png); }
                                        catch (Exception) { }   // file locked by another program: the detection goes on
                                    }
                                    if (searched)
                                    {
                                        // Found by the wider search: remember the place (in a 1669x933 picture)
                                        System.Drawing.Rectangle place = new System.Drawing.Rectangle(
                                            (int)Math.Round(roi.X * 1669.0 / shot.Width), (int)Math.Round(roi.Y * 933.0 / shot.Height),
                                            (int)Math.Round(roi.Width * 1669.0 / shot.Width), (int)Math.Round(roi.Height * 933.0 / shot.Height));
                                        System.Drawing.Rectangle normal = (System.Drawing.Rectangle)vars.startRoi;
                                        vars.startPlace = place;
                                        vars.Log(string.Format("Start button found at another place than measured: {0:+0;-0;0},{1:+0;-0;0} px, size {2:0}x{3:0} % "
                                            + "(in a 1669x933 picture). It is checked there too from now on. If region.txt does not show exactly the "
                                            + "game picture (borders, cut edges), correct it: other checks use measured places too",
                                            place.X - normal.X, place.Y - normal.Y, 100.0 * place.Width / normal.Width, 100.0 * place.Height / normal.Height));
                                    }
                                    // The Start button with its word is there, highlighted or not. Without highlight only the
                                    // word tells where the button is: the place where it was before may fit better
                                    double anyWord = values[3];
                                    if ((DateTime)vars.menuSeen != DateTime.MinValue && roi != (System.Drawing.Rectangle)vars.startSeenAt)
                                    {
                                        double[] before = valuesAt((System.Drawing.Rectangle)vars.startSeenAt);
                                        if (before != null && before[3] > anyWord)
                                        {
                                            anyWord = before[3];
                                            roi = (System.Drawing.Rectangle)vars.startSeenAt;
                                        }
                                    }
                                    bool wordSeen = anyWord >= ((DateTime)vars.menuSeen == DateTime.MinValue ? 0.65 : 0.55);
                                    if (wordSeen)
                                    {
                                        vars.startSeenAt = roi;
                                        vars.menuSeen = seenAt;
                                    }
                                    if ((DateTime)vars.menuSeen != DateTime.MinValue)
                                    {
                                        // While the light covers the word, the place where the button was before counts
                                        System.Drawing.Rectangle wordPlace = (System.Drawing.Rectangle)vars.startSeenAt;
                                        System.Drawing.Rectangle below = new System.Drawing.Rectangle(
                                            wordPlace.X, wordPlace.Y + wordPlace.Height, wordPlace.Width, wordPlace.Height);
                                        bool lit = vars.FrameLight(shot, wordPlace) >= 170.0;
                                        bool gone = !wordSeen && (!lit || (DateTime.UtcNow - (DateTime)vars.menuSeen).TotalSeconds >= 1.0);
                                        bool counts = false;
                                        // When A was really pressed: the light, or 0.2 s before both buttons were plain, or the last time before a gap
                                        DateTime pressedAt = seenAt;
                                        if ((bool)vars.startPressed) { }   // nothing more until the menu is gone
                                        else if (lit && !gone)
                                        {
                                            vars.startPlainSince = DateTime.MinValue;
                                            vars.startLitAt = seenAt;
                                            // More blue inside of Start than of Cancel: plain 0.00, pressed up to 0.60
                                            counts = vars.InsideBlue(shot, wordPlace) - vars.InsideBlue(shot, below) >= 0.12;
                                        }
                                        else if ((DateTime)vars.startLitAt != DateTime.MinValue)
                                        {
                                            if (!gone && vars.FrameLight(shot, below) >= 105.0)
                                            {
                                                vars.startLitAt = DateTime.MinValue;
                                                vars.startPlainSince = DateTime.MinValue;
                                                vars.Log("Cursor moved from Start to the button below: no timer start");
                                            }
                                            else
                                            {
                                                // The light was missed. After a press the menu stays, after "back" it is gone at once
                                                if ((DateTime)vars.startPlainSince == DateTime.MinValue) vars.startPlainSince = seenAt;
                                                pressedAt = gone ? (DateTime)vars.startLitAt : ((DateTime)vars.startPlainSince).AddSeconds(-0.2);
                                                counts = gone ? (DateTime.UtcNow - (DateTime)vars.startLitAt).TotalSeconds >= 0.5
                                                    : (DateTime.UtcNow - (DateTime)vars.startPlainSince).TotalSeconds >= 0.3;
                                            }
                                        }
                                        if (counts)
                                        {
                                            vars.startPressed = true;
                                            vars.moment = pressedAt;
                                        }
                                        if (gone)
                                        {
                                            vars.menuSeen = DateTime.MinValue;
                                            vars.startLitAt = DateTime.MinValue;
                                            vars.startPlainSince = DateTime.MinValue;
                                            vars.startPressed = false;
                                        }
                                        if (counts && timer.CurrentPhase == TimerPhase.NotRunning)
                                        {
                                            vars.Act("start", -1);
                                            vars.Log("Start button pressed -> TIMER START");
                                        }
                                        else if (counts)
                                        {
                                            vars.Act("restart", -1);
                                            vars.Log("Start button pressed while running -> RESET AND RESTART");
                                        }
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
                        if (startOnly) return true;

                        // Death protection: from the Game Over screen until the loading screen after it is over,
                        // no split step counts, so that black screen is not taken for a loading zone
                        System.Drawing.Rectangle deathArea = vars.Scale((System.Drawing.Rectangle)vars.deathRoi, shot.Width, shot.Height);
                        if (slow && vars.deathRef != null && shot.Width >= deathArea.Right && shot.Height >= deathArea.Bottom)
                        {
                            byte[] letteringSmall = vars.ShrinkPart(shot, deathArea);
                            double deathScore = vars.Compare((byte[])vars.deathRef, letteringSmall);
                            object[] otherDeath = vars.BestOther(vars.DeathOthers, 1, letteringSmall);
                            if (otherDeath != null)
                            {
                                vars.NoteLanguage("GameOver", deathScore, (string)otherDeath[0], (double)otherDeath[1], 0.75);
                                deathScore = Math.Max(deathScore, (double)otherDeath[1]);
                            }
                            double total = 0;
                            for (int p = 0; p < live.Length; p += 4)
                                total += live[p] + live[p + 1] + live[p + 2];
                            // The loading screen after it. Also on a capture whose black is not 0 (as for the word black below)
                            bool dark = total / (live.Length / 4 * 3) < 6.0 || (evenlyDark && (int)vars.blackCount >= 1
                                && (double)vars.blackBest >= 1.0 && level < (double)vars.blackBest + 6.0);
                            if (debug && report)
                                vars.Log(string.Format("Debug: game over {0:0.00} (needs 0.75), brightness {1:0.00}, death state {2}",
                                    deathScore, total / (live.Length / 4 * 3), (int)vars.deathState));

                            if (deathScore >= 0.75)
                            {
                                vars.deathHits = (int)vars.deathHits + 1;
                                vars.deathSeen = DateTime.UtcNow;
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
                                else if ((int)vars.deathState == 1 && DateTime.UtcNow - (DateTime)vars.deathSeen > TimeSpan.FromSeconds(15))
                                {
                                    vars.deathState = 0;
                                    vars.armed = false;
                                    vars.Log("No loading screen after Game Over: splits active again");
                                }
                            }
                        }

                        var refs = (System.Collections.Generic.Dictionary<string, byte[]>)vars.Refs;
                        var thresholds = (System.Collections.Generic.Dictionary<string, double>)vars.RefThreshold;
                        var areas = (System.Collections.Generic.Dictionary<string, System.Drawing.Rectangle>)vars.RefAreas;

                        // Similarity of a reference image with the picture, or with its area for images that have one
                        Func<string, double, double> scoreWith = (name, limitOfIt) =>
                        {
                            byte[] reference;
                            if (!refs.TryGetValue(name, out reference)) return 0.0;
                            byte[] picture = live;
                            System.Drawing.Rectangle measured;
                            if (areas.TryGetValue(name, out measured))
                            {
                                System.Drawing.Rectangle part = vars.Scale(measured, shot.Width, shot.Height);
                                if (shot.Width < part.Right || shot.Height < part.Bottom) return 0.0;
                                picture = (byte[])vars.ShrinkPart(shot, part);
                            }
                            double edges = 0;
                            ((System.Collections.Generic.Dictionary<string, double>)vars.RefEdges).TryGetValue(name, out edges);
                            double score = (double)vars.Fit(reference, picture, limitOfIt, edges);
                            System.Collections.Generic.List<object[]> others;
                            if (!((System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<object[]>>)vars.OtherRefs)
                                .TryGetValue(name, out others)) return score;
                            object[] second = vars.BestOther(others, 1, picture);
                            if (second == null) return score;
                            string secondLanguage = (string)second[0];
                            double secondScore = (double)second[1];
                            if (edges > 0)
                            {
                                secondScore = -1;
                                foreach (object[] other in others)
                                {
                                    double otherFit = (double)vars.Fit((byte[])other[1], picture, limitOfIt, edges);
                                    if (otherFit <= secondScore) continue;
                                    secondScore = otherFit;
                                    secondLanguage = (string)other[0];
                                }
                            }
                            vars.NoteLanguage(name, score, secondLanguage, secondScore, limitOfIt);
                            return Math.Max(score, secondScore);
                        };
                        Func<string, double> imageScore = name => scoreWith(name, thresholds[name]);

                        // For tuning: how long the picture that triggered a split could be seen. It is watched until it is gone, also
                        // while the next split has begun or the run is finished. Only for the log, nothing else depends on it
                        if (vars.seenPictures != null)
                        {
                            bool stillSeen = false;
                            foreach (string name in (string[])vars.seenPictures)
                            {
                                if (!refs.ContainsKey(name)) continue;
                                double score = imageScore(name);
                                if (score < thresholds[name]) continue;
                                stillSeen = true;
                                if (score <= (double)vars.seenHigh) continue;
                                vars.seenHigh = score;
                                vars.seenNeeds = thresholds[name];
                            }
                            bool tooLong = (DateTime.UtcNow - (DateTime)vars.seenSince).TotalSeconds >= 10;
                            if (stillSeen && !tooLong)
                            {
                                vars.seenLast = DateTime.UtcNow;
                                vars.seenChecks = (int)vars.seenChecks + 1;
                            }
                            else
                            {
                                vars.seenPictures = null;
                                vars.Log(string.Format("{0}: the picture was seen for {1} ({2} {6}{3}), highest {4:0.00}, needs {5:0.00}", (string)vars.seenName,
                                    tooLong ? "10 s or longer" : string.Format((bool)vars.everyPicture ? "about {0:0.00} s" : "about {0:0.0} s", ((DateTime)vars.seenLast - (DateTime)vars.seenSince).TotalSeconds + ((bool)vars.everyPicture ? 0.017 : (double)vars.checkEvery / 1000)),
                                    (int)vars.seenChecks, (int)vars.seenChecks == 1 ? "" : "s", (double)vars.seenHigh, (double)vars.seenNeeds, (bool)vars.everyPicture ? "frame" : "check"));
                            }
                        }
                        // Begins it, when a split was triggered. Words like white and black have no threshold: only steps made of
                        // pictures are watched
                        Func<string, string[], DateTime, int, double, double, bool> beginSeen = (what, names, since, checks, highest, limitOfIt) =>
                        {
                            vars.seenName = what;
                            vars.seenSince = since;
                            vars.seenLast = DateTime.UtcNow;
                            vars.seenChecks = checks;
                            vars.seenHigh = highest;
                            vars.seenNeeds = limitOfIt;
                            vars.seenPictures = Array.TrueForAll(names, name => thresholds.ContainsKey(name)) ? names : null;
                            return true;
                        };

                        // Split rule of the current split: steps must happen in order
                        int ruleIndex = waits ? (int)vars.startRule : -1;
                        string ruleName = waits ? "Start" : "Split " + (index + 1);
                        string done = waits ? " -> TIMER START" : " -> SPLIT";
                        int[] ruleMap = (int[])vars.ruleMap;
                        if (ruleMap != null && index >= 0 && index < ruleMap.Length) ruleIndex = ruleMap[index];
                        // A rule with a "death" step expects the death: it is not paused
                        bool expectsDeath = false;
                        if (ruleIndex >= 0)
                        {
                            foreach (string[] alternatives in ((System.Collections.Generic.List<string[][]>)vars.RuleSteps)[ruleIndex])
                                if (System.Array.IndexOf(alternatives, "death") >= 0) expectsDeath = true;
                        }
                        if ((int)vars.deathState != 0)
                        {
                            // The black screens of a Game Over are no entrance
                            vars.elseLit = false;
                            vars.elseMaybeSince = vars.elseBlackSince = DateTime.MinValue;
                        }
                        bool mayRun = (running || waits) && ruleIndex >= 0 && ((int)vars.deathState == 0 || expectsDeath)
                            && DateTime.UtcNow >= (DateTime)vars.cooldownUntil;
                        // Follows the rule for one check. "quiet": an entrance that is looked for again, nothing is split or logged
                        bool quiet = false, splitNow = false, otherWay = false;
                        DateTime quietMoment = DateTime.MinValue;
                        Action<string> say = text => { if (!quiet) vars.Log(text); };
                        Action<DateTime> hitNow = moment =>
                        {
                            if (quiet) quietMoment = moment;
                            else
                            {
                                vars.moment = moment;
                                vars.splitMoment = moment;
                                vars.Act(waits ? "start" : "split", index);
                                vars.fired = true;
                                vars.cooldownUntil = DateTime.UtcNow.AddSeconds(3);
                                splitNow = true;
                            }
                        };
                        Func<bool> follow = () =>
                        {
                            // "+0.3": the picture was seen, the split waits for its moment. The check that is closest to it counts
                            bool splitFollows = (DateTime)vars.due != DateTime.MinValue;
                            if (splitFollows)
                            {
                                if (DateTime.UtcNow < ((DateTime)vars.due).AddMilliseconds((bool)vars.everyPicture ? 0 : -(double)vars.checkEvery)) return false;
                                DateTime reached = vars.due;
                                vars.due = DateTime.MinValue;
                                hitNow(reached);
                                say(string.Format("{0}: the moment is reached{1}{2}", ruleName, done, runTime()));
                                return true;
                            }
                            var allRules = (System.Collections.Generic.List<string[][]>)vars.RuleSteps;
                            string[][] rule = allRules[ruleIndex];
                            int step = vars.step;

                            // Strong blue of the boss warp (the blue light beam): blue minus red in the upper right part of the
                            // picture. Measured: 100 to 120 in a normal room, 55 to 73 in the red Fire Temple boss room. A blue room
                            // stays lower (Zora's Domain: 45 in the last 3 seconds), the white flash of Farore's Wind, which would
                            // else pass for the white screen of the warp, comes after a grey or red picture (13 or less)
                            Func<double> warpBlueValue = () =>
                            {
                                double blue = 0, red = 0;
                                for (int y = 0; y < 30; y++)
                                    for (int x = 18; x < 64; x++)
                                    {
                                        int p = (y * 64 + x) * 4;
                                        blue += live[p + 2];
                                        red += live[p];
                                    }
                                blue /= 30 * 46;
                                red /= 30 * 46;
                                return blue >= 25 ? blue - red : 0.0;
                            };

                            // Limit of a warp blue word: 55, or the number of the rule ("warpblue:20"), 0 = another word.
                            // King Dodongo needs less: over his brown room the beam only reaches 28 (issue #15)
                            Func<string, double> warpBlueNeeds = word =>
                                word == "warpblue" ? 55.0 : word.StartsWith("warpblue:") ? int.Parse(word.Split(':')[1]) : 0.0;
                            // "warpblue:45:50": the picture is at most 50 % as bright as a white screen, 0 = any brightness. The room of a
                            // boss is dark; the flight of a warp song, the ice cavern and the sky are as blue in front of their white
                            // screens, but bright. A dark capture shows less blue
                            Func<string, double> warpBlueLight = word => word.Split(':').Length > 2 ? int.Parse(word.Split(':')[2]) : 0.0;
                            double whiteFull = (double)vars.whiteBest == 0 ? 226.0 : (double)vars.whiteBest;
                            Func<string, bool> isWarpBlue = word => warpBlueLight(word) == 0 ? warpBlueValue() >= warpBlueNeeds(word)
                                : warpBlueValue() >= warpBlueNeeds(word) * Math.Min(1.0, whiteFull / 226.0) && level <= whiteFull * warpBlueLight(word) / 100.0;
                            // Almost black, something may still be seen: the moment before Ganondorf's white screen
                            Func<bool> isDark = () => level < ((int)vars.blackCount >= 1 ? Math.Max(12.0, (double)vars.blackBest + 12.0) : 12.0);

                            // Warm picture (fire, orange light): red minus blue of the whole picture. The explosion fading into
                            // the white screen after Ganondorf is up to 62; the cool castle before the white screen of Farore's Wind
                            // stays below 0 (measured, clean feed)
                            Func<double> warmValue = () =>
                            {
                                double blue = 0, red = 0;
                                for (int p = 0; p < live.Length; p += 4)
                                {
                                    red += live[p];
                                    blue += live[p + 2];
                                }
                                return (red - blue) / (live.Length / 4);
                            };

                            // The same as the word "black" below
                            bool isLoading = level < 6.0 || (evenlyDark && (int)vars.blackCount >= 1 && (double)vars.blackBest >= 1.0 && level < (double)vars.blackBest + 6.0);
                            // Time limit of this step: it counts from the last moment the picture of the step before was seen
                            int limit = ((System.Collections.Generic.List<int[]>)vars.RuleLimits)[ruleIndex][step];
                            if (limit > 0)
                            {
                                foreach (string before in rule[step - 1])
                                {
                                    if (refs.ContainsKey(before) && imageScore(before) >= thresholds[before]) vars.stepStarted = DateTime.UtcNow;
                                    if (warpBlueNeeds(before) > 0 && isWarpBlue(before)) vars.stepStarted = DateTime.UtcNow;
                                    if (before == "warm" && warmValue() >= 25.0) vars.stepStarted = DateTime.UtcNow;
                                    if (before == "dark" && isDark()) vars.stepStarted = DateTime.UtcNow;
                                }
                                // "black^": a slow console loads longer
                                if (((System.Collections.Generic.List<bool[]>)vars.RuleTimes)[ruleIndex][step - 1] && isLoading) vars.stepStarted = DateTime.UtcNow;
                                if (DateTime.UtcNow - (DateTime)vars.stepStarted > TimeSpan.FromSeconds(limit))
                                {
                                    say(string.Format("{0}: step {1} not seen within {2} s, back to step 1", ruleName, step + 1, limit));
                                    step = 0;
                                    limit = 0;
                                    vars.step = 0;
                                    vars.due = DateTime.MinValue;
                                    vars.armed = false;
                                    vars.hits = 0;
                                    vars.missSince = DateTime.MinValue;
                                }
                            }

                            // A picture after "!" in the rule (for example the way back to the title screen) starts it over
                            if (step > 0)
                            {
                                foreach (string cancel in ((System.Collections.Generic.List<string[]>)vars.RuleCancels)[ruleIndex])
                                {
                                    if (!refs.ContainsKey(cancel) || imageScore(cancel) < thresholds[cancel]) continue;
                                    say(string.Format("{0}: {1} seen, back to step 1", ruleName, cancel));
                                    step = 0;
                                    vars.step = 0;
                                    vars.due = DateTime.MinValue;
                                    vars.armed = false;
                                    vars.hits = 0;
                                    vars.missSince = DateTime.MinValue;
                                    break;
                                }
                            }

                            // After the blue view the picture only fades to black. A bright picture that is not blue means
                            // that the view was turned away: the next black screen is something else
                            if (step > 0 && Array.IndexOf(rule[step - 1], "blue") >= 0 && Array.IndexOf(rule[step], "black") >= 0)
                            {
                                double total = 0, bluish = 0;
                                for (int p = 0; p < live.Length; p += 4)
                                    total += live[p] + live[p + 1] + live[p + 2];
                                for (int y = 0; y < 30; y++)
                                    for (int x = 18; x < 64; x++)
                                        bluish += live[(y * 64 + x) * 4 + 2] - live[(y * 64 + x) * 4];
                                if (total / (live.Length / 4 * 3) >= 45.0 && bluish / (30 * 46) < 15.0)
                                {
                                    say(string.Format("{0}: bright picture after the blue one, back to step 1", ruleName));
                                    step = 0;
                                    vars.step = 0;
                                    vars.due = DateTime.MinValue;
                                    vars.armed = false;
                                    vars.hits = 0;
                                    vars.missSince = DateTime.MinValue;
                                }
                            }

                            bool everyPicture = vars.everyPicture;
                            // "black^": the black screen that gives the time goes on, or another one came after a break. The last one before the view counts
                            if (step == 0) vars.loadingSince = DateTime.MinValue;
                            else if ((DateTime)vars.loadingSince != DateTime.MinValue && isLoading)
                            {
                                if ((seenAt - (DateTime)vars.loadingSeen).TotalSeconds > 1) vars.loadingSince = seenAt;
                                vars.loadingSeen = seenAt;
                            }
                            bool matched = false;
                            bool isBrightness = false;
                            bool isBlue = false;
                            string blueDetail = "";
                            double best = 0;
                            double bestNeeds = 0;   // threshold of the picture with that value
                            foreach (string alt in rule[step])
                            {
                                if (alt == "blue")
                                {
                                    // Blue picture (the view into a shaft). The left edge and the bottom are left out,
                                    // where streams often show a camera
                                    double blue = 0, green = 0, red = 0;
                                    for (int y = 0; y < 30; y++)
                                        for (int x = 18; x < 64; x++)
                                        {
                                            int p = (y * 64 + x) * 4;
                                            blue += live[p + 2];
                                            green += live[p + 1];
                                            red += live[p];
                                        }
                                    blue /= 30 * 46;
                                    green /= 30 * 46;
                                    red /= 30 * 46;
                                    isBlue = true;
                                    best = blue - red;
                                    if (blue >= 25 && blue - red >= 15 && blue - green >= 5) matched = true;
                                    // All three parts for the log, so a log shows which one is missing
                                    blueDetail = string.Format(" (blue {0:0} needs 25, minus green {1:0} needs 5)", blue, blue - green);
                                }
                                else if (warpBlueNeeds(alt) > 0)
                                {
                                    // Blue light beam of the boss warp, in front of its white screen (see warpBlueValue above)
                                    isBlue = true;
                                    best = warpBlueValue();
                                    if (isWarpBlue(alt)) matched = true;
                                    blueDetail = string.Format(warpBlueLight(alt) == 0 ? " (needs {0:0})" : " (needs {0:0}, brightness {1:0} of at most {2:0} %)",
                                        warpBlueNeeds(alt), level * 100 / whiteFull, warpBlueLight(alt));
                                }
                                else if (alt == "warm")
                                {
                                    // Warm picture in front of the white screen (see warmValue above)
                                    best = warmValue();
                                    if (best >= 25.0) matched = true;
                                }
                                else if (alt == "black" || alt == "fullblack" || alt == "dark" || alt == "white")
                                {
                                    // Black screen: average brightness almost 0. White screen: average brightness very high.
                                    isBrightness = true;
                                    double sum = 0;
                                    for (int p = 0; p < live.Length; p += 4)
                                        sum += live[p] + live[p + 1] + live[p + 2];
                                    double mean = sum / (live.Length / 4 * 3);
                                    best = mean;
                                    // A capture whose black is not 0 (colour range, brightness): the black level check
                                    // above measured how dark its black screens get (blackBest). There an evenly dark
                                    // picture counts as black up to the same distance above that level. Captures with
                                    // a black below 1 are checked as before
                                    bool raised = evenlyDark && (int)vars.blackCount >= 1 && (double)vars.blackBest >= 1.0;
                                    if (alt == "black" && (mean < 6.0 || (raised && mean < (double)vars.blackBest + 6.0))) matched = true;
                                    // the fade to black is over
                                    if (alt == "fullblack" && (mean < 1.0 || (everyPicture && evenlyDark && mean < 2.0) || (raised && mean < (double)vars.blackBest + 1.5))) matched = true;
                                    if (alt == "dark" && isDark()) matched = true;
                                    // 205, or less on a dark capture (see the white level check above)
                                    if (alt == "white" && mean >= whiteNeeds) matched = true;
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
                                    if (score > best)
                                    {
                                        best = score;
                                        bestNeeds = thresholds[alt];
                                    }
                                    bool counts = score >= thresholds[alt];
                                    // The question "Load / Cancel" for Trials Skip: the small picture of the save shows the purple sky
                                    // outside of the castle. A load inside of the castle before it, for the way up, has none
                                    if (counts && alt == "trialsskipown")
                                    {
                                        int purple = 0;
                                        for (int y = 12; y < 20; y++)
                                            for (int x = 14; x < 25; x++)
                                            {
                                                int p = (y * 64 + x) * 4;
                                                if (live[p] - live[p + 1] >= 40 && live[p + 2] - live[p + 1] >= 40) purple++;
                                            }
                                        counts = purple >= 4;
                                    }
                                    if (counts) matched = true;
                                }
                            }

                            // Every step: must be NOT visible once before it counts (armed), then 2 hits in a row (another number with "*N").
                            // This makes several black screens in a row (loading zones) count one by one.
                            // With every picture: gone for 45 ms before it can count again, single pictures in between do not matter
                            if (matched) vars.missSince = DateTime.MinValue;
                            else if ((DateTime)vars.missSince == DateTime.MinValue) vars.missSince = seenAt;
                            // The colour of a boss (before a white screen) may already be there when the split becomes due, because
                            // the one before was done late by hand: it counts. After another boss it can be the light of that one
                            if (matched && !(bool)vars.armed && step == 0 && !(bool)vars.bossBefore && rule.Length > 1 && ((System.Collections.Generic.List<int[]>)vars.RuleLimits)[ruleIndex][1] > 0 && Array.Exists(rule[1], word => word == "white" || word == "dark")
                                && Array.TrueForAll(rule[0], word => word == "warm" || warpBlueNeeds(word) > 0) && level < 150.0) vars.armed = true;
                            if (matched)
                            {
                                if ((bool)vars.armed)
                                {
                                    if ((int)vars.hits == 0)
                                    {
                                        vars.matchSince = seenAt;
                                        vars.matchHigh = 0.0;
                                    }
                                    vars.hits = (int)vars.hits + 1;
                                    vars.matchHigh = Math.Max((double)vars.matchHigh, best);
                                }
                            }
                            else if (!everyPicture || (seenAt - (DateTime)vars.missSince).TotalMilliseconds >= 45)
                            {
                                vars.armed = true;
                                vars.hits = 0;
                            }
                            // Seen for long enough: "*1" needs two pictures, "*3" and more, white and black a longer time than the others
                            Func<int, int, DateTime, bool> seenEnough = (quick, count, since) => count >= 2
                                && (quick == 1 || (seenAt - since).TotalMilliseconds >= (quick >= 3 ? 145 : 45));
                            // Checks in a row, as if there were ten a second: more checks do not make a picture count sooner
                            int inRow = (int)vars.hits == 0 ? 0
                                : Math.Min((int)vars.hits, 1 + (int)((seenAt - (DateTime)vars.matchSince).TotalMilliseconds / 95));

                            // Value range of the current step over every check (the log lines below are only once per second)
                            string rangeText = string.Format("step {0}/{1} {2}",
                                step + 1, rule.Length, isBlue ? "blue" : isBrightness ? "brightness" : "similarity");
                            if ((string)vars.rangeText != rangeText)
                            {
                                vars.rangeText = rangeText;
                                vars.low = best;
                                vars.high = best;
                                vars.needs = bestNeeds;
                                vars.mostHits = inRow;
                            }
                            else
                            {
                                if (best > (double)vars.high) vars.needs = bestNeeds;
                                vars.low = Math.Min((double)vars.low, best);
                                vars.high = Math.Max((double)vars.high, best);
                                vars.mostHits = Math.Max((int)vars.mostHits, inRow);
                            }

                            int needed = ((System.Collections.Generic.List<int[]>)vars.RuleQuick)[ruleIndex][step];
                            if (needed == 0) needed = 2;
                            vars.neededHits = needed;
                            // "step>1.5": the match must also have lasted that long (short fades in cutscenes do not count)
                            double hold = ((System.Collections.Generic.List<double[]>)vars.RuleHolds)[ruleIndex][step];
                            int quickHits = ((System.Collections.Generic.List<int[]>)vars.RuleQuick)[ruleIndex][step];
                            if (quickHits == 0 && Array.Exists(rule[step], word => word == "white" || word == "black" || word == "fullblack")) quickHits = 3;
                            bool advance = (everyPicture ? matched && seenEnough(quickHits, (int)vars.hits, (DateTime)vars.matchSince) : inRow >= needed)
                                && (hold <= 0 || (seenAt - (DateTime)vars.matchSince).TotalSeconds >= hold);
                            bool fire = false, follows = false;
                            if (advance)
                            {
                                int counted = (int)vars.hits;
                                vars.hits = 0;
                                if (step + 1 >= rule.Length)
                                {
                                    double delay = ((System.Collections.Generic.List<double[]>)vars.RuleDelays)[ruleIndex][step];
                                    bool fromLoading = delay <= 0 && (DateTime)vars.loadingSince != DateTime.MinValue
                                        && ((DateTime)vars.matchSince - (DateTime)vars.loadingSeen).TotalSeconds <= 15;
                                    DateTime splitAt = fromLoading ? (DateTime)vars.loadingSince : ((DateTime)vars.matchSince).AddSeconds(delay);
                                    follows = delay > 0 && DateTime.UtcNow < splitAt.AddMilliseconds(everyPicture ? 0 : -(double)vars.checkEvery);
                                    fire = !follows;
                                    if (follows) vars.due = splitAt;
                                    else hitNow(splitAt);
                                    vars.firedText = string.Format("{0} {1:0.00}{2}", isBlue ? "blue" : isBrightness ? "brightness"
                                        : bestNeeds > 0 ? "similarity" : "value", best, bestNeeds > 0 ? string.Format(", needs {0:0.00}", bestNeeds) : "");
                                    if (!quiet) beginSeen(ruleName, rule[step], (DateTime)vars.matchSince, counted, (double)vars.matchHigh, bestNeeds);
                                }
                                else
                                {
                                    if (((System.Collections.Generic.List<bool[]>)vars.RuleTimes)[ruleIndex][step])
                                    {
                                        vars.loadingSince = vars.matchSince;
                                        vars.loadingSeen = seenAt;
                                    }
                                    vars.step = step + 1;
                                    vars.stepStarted = DateTime.UtcNow;
                                    vars.armed = false;
                                }
                            }

                            // The second way of the rule (after ";"): not visible once, then enough hits in a row
                            string[] other = ((System.Collections.Generic.List<string[]>)vars.RuleElse)[ruleIndex];
                            int elseOf = quiet ? -9 : index;
                            if ((int)vars.elseIndex != elseOf)
                            {
                                vars.elseIndex = elseOf;
                                vars.elseHits = 0;
                                vars.elseArmed = false;
                                vars.elseMissSince = DateTime.MinValue;
                                vars.elseLit = false;
                                vars.elseMaybeSince = vars.elseBlackSince = DateTime.MinValue;
                            }
                            // "; black^, picture": the last black screen since the split is due. Only when something else was seen before it, and not a flicker
                            if (((System.Collections.Generic.List<bool>)vars.RuleElseBlack)[ruleIndex])
                            {
                                if (!isLoading) vars.elseLit = true;
                                else if ((bool)vars.elseLit)
                                {
                                    if ((DateTime)vars.elseMaybeSince == DateTime.MinValue || (seenAt - (DateTime)vars.elseMaybeSeen).TotalSeconds > 1) vars.elseMaybeSince = seenAt;
                                    vars.elseMaybeSeen = seenAt;
                                    if ((seenAt - (DateTime)vars.elseMaybeSince).TotalMilliseconds >= (everyPicture ? 145 : 95))
                                    {
                                        vars.elseBlackSince = vars.elseMaybeSince;
                                        vars.elseBlackSeen = seenAt;
                                    }
                                }
                            }
                            if (!fire && !follows && other.Length > 0)
                            {
                                double otherBest = 0, otherNeeds = 0;
                                bool seen = false;
                                foreach (string name in other)
                                {
                                    if (!refs.ContainsKey(name)) continue;
                                    double score = imageScore(name);
                                    if (score > otherBest)
                                    {
                                        otherBest = score;
                                        otherNeeds = thresholds[name];
                                    }
                                    if (score >= thresholds[name]) seen = true;
                                }
                                if (seen) vars.elseMissSince = DateTime.MinValue;
                                else if ((DateTime)vars.elseMissSince == DateTime.MinValue) vars.elseMissSince = seenAt;
                                if (!seen)
                                {
                                    if (!everyPicture || (seenAt - (DateTime)vars.elseMissSince).TotalMilliseconds >= 45)
                                    {
                                        vars.elseArmed = true;
                                        vars.elseHits = 0;
                                    }
                                }
                                else if ((bool)vars.elseArmed)
                                {
                                    if ((int)vars.elseHits == 0)
                                    {
                                        vars.elseSince = seenAt;
                                        vars.elseHigh = 0.0;
                                    }
                                    vars.elseHigh = Math.Max((double)vars.elseHigh, otherBest);
                                    vars.elseHits = (int)vars.elseHits + 1;
                                    int elseInRow = Math.Min((int)vars.elseHits, 1 + (int)((seenAt - (DateTime)vars.elseSince).TotalMilliseconds / 95));
                                    int elseNeeds = ((System.Collections.Generic.List<int>)vars.RuleElseHits)[ruleIndex];
                                    if (everyPicture ? seenEnough(elseNeeds, (int)vars.elseHits, (DateTime)vars.elseSince) : elseInRow >= elseNeeds)
                                    {
                                        if (!quiet) beginSeen(ruleName, other, (DateTime)vars.elseSince, (int)vars.elseHits, (double)vars.elseHigh, otherNeeds);
                                        vars.elseHits = 0;
                                        vars.elseArmed = false;
                                        otherWay = true;
                                        bool fromBlack = (DateTime)vars.elseBlackSince != DateTime.MinValue
                                            && ((DateTime)vars.elseSince - (DateTime)vars.elseBlackSeen).TotalSeconds <= 10;
                                        hitNow(fromBlack ? (DateTime)vars.elseBlackSince
                                            : ((DateTime)vars.elseSince).AddSeconds(-((System.Collections.Generic.List<double>)vars.RuleElseMinus)[ruleIndex]));
                                        vars.firedText = string.Format("second way, similarity {0:0.00}, needs {1:0.00}", otherBest, otherNeeds);
                                        say(string.Format("{0}, second way: similarity {1:0.00}{2}{3}{4}",
                                            ruleName, otherBest, fromBlack ? string.Format(", black {0:0.0} s before", ((DateTime)vars.elseSince - (DateTime)vars.elseBlackSince).TotalSeconds) : "",
                                            done, runTime()));
                                    }
                                }
                            }

                            if ((report && !quiet && (running || debug)) || advance)
                                say(string.Format("{0}, step {1}/{2}: {3} {4:0.00}{5}{6}",
                                    ruleName, step + 1, rule.Length, isBlue ? (Array.Exists(rule[step], word => warpBlueNeeds(word) > 0) ? "warp blue minus red" : "blue minus red (needs 15)") : isBrightness ? "brightness" : "similarity", best,
                                    blueDetail, advance ? (fire ? done : follows ? " -> split follows" : " -> next step") + runTime() : ""));
                            return true;
                        };

                        // "@entrance": the entrance of the split before is looked for again (see Reentry.cs of the component)
                        bool enteredNow = false;
                        if (running && (int)vars.againRule >= 0)
                        {
                            int entrance = vars.againRule;
                            string[][] entranceSteps = ((System.Collections.Generic.List<string[][]>)vars.RuleSteps)[entrance];
                            string[] entranceOther = ((System.Collections.Generic.List<string[]>)vars.RuleElse)[entrance];
                            var state = (System.Collections.Generic.Dictionary<string, object>)vars.againState;
                            Func<string, double, bool> sees = (name, needs) => refs.ContainsKey(name) && scoreWith(name, needs) >= needs;
                            // Forest escape: the way itself is only colours, which come again later. The cave behind it is seen: the trick has worked
                            bool coloursOnly = entranceOther.Length > 0
                                && !Array.Exists(entranceSteps, words => Array.Exists(words, word => thresholds.ContainsKey(word)));
                            if ((int)vars.deathState != 0)
                            {
                                // After Game Over the game goes on at the entrance, that is no new entry
                                vars.againNotBefore = seenAt.AddSeconds(20);
                                state.Clear();
                            }
                            else if (coloursOnly && Array.Exists(entranceOther, name => sees(name, thresholds.ContainsKey(name) ? thresholds[name] : 1.0))) vars.againRule = -1;
                            else
                            {
                                if (sees("titleconfirm", 0.85)) vars.againNotBefore = seenAt.AddSeconds(90);
                                if (sees("loadingtriforce", 0.65))
                                {
                                    if ((seenAt - (DateTime)vars.againLoadingSeen).TotalSeconds > 3) vars.againLoadingBegan = seenAt;
                                    vars.againLoadingSeen = seenAt;
                                }
                                // The rule goes on with its own values: change them with those of the current split, and back afterwards
                                string[] own = { "step", "due", "armed", "hits", "missSince", "matchSince", "matchHigh", "stepStarted", "loadingSince", "loadingSeen", "elseIndex", "elseArmed", "elseHits", "elseMissSince", "elseSince",
                                    "elseLit", "elseMaybeSince", "elseMaybeSeen", "elseBlackSince", "elseBlackSeen", "elseHigh", "rangeText", "low", "high", "needs", "mostHits", "neededHits", "firedText" };
                                object[] fresh = { 0, DateTime.MinValue, false, 0, DateTime.MinValue, DateTime.MinValue, 0.0, DateTime.MinValue, DateTime.MinValue, DateTime.MinValue, -1, false, 0, DateTime.MinValue, DateTime.MinValue,
                                    false, DateTime.MinValue, DateTime.MinValue, DateTime.MinValue, DateTime.MinValue, 0.0, "", 0.0, 0.0, 0.0, 0, 0, "" };
                                var all = (System.Collections.Generic.IDictionary<string, object>)vars;
                                object[] swapped = new object[own.Length];
                                int currentRule = ruleIndex;
                                for (int v = 0; v < own.Length; v++)
                                {
                                    swapped[v] = all[own[v]];
                                    all[own[v]] = state.ContainsKey(own[v]) ? state[own[v]] : fresh[v];
                                }
                                quiet = true;
                                ruleIndex = entrance;
                                try { follow(); }
                                finally
                                {
                                    quiet = false;
                                    ruleIndex = currentRule;
                                    for (int v = 0; v < own.Length; v++)
                                    {
                                        state[own[v]] = all[own[v]];
                                        all[own[v]] = swapped[v];
                                    }
                                }
                                if (quietMoment != DateTime.MinValue)
                                {
                                    state.Clear();
                                    // Only black and the view behind it: a fall into a hole of the first room looks the same, but has no loading
                                    // symbol. The area name can come long after the entry, but has no loading screen of its own
                                    bool inside = otherWay || Array.Exists(entranceSteps[entranceSteps.Length - 1], word => thresholds.ContainsKey(word));
                                    for (int n = 0; n < entranceSteps.Length - 1 && !otherWay; n++)
                                        if (Array.Exists(entranceSteps[n], word => word != "black")) inside = false;
                                    // Sooner than 10 s it is still the same entry
                                    DateTime before = vars.againEntered;
                                    // Trials Skip: the question "Load / Cancel" itself is seen. After "Save and exit" it is the next try, not the game going on
                                    bool asksToLoad = Array.Exists(entranceSteps[0], word => word.Equals("trialsskipown", StringComparison.OrdinalIgnoreCase));
                                    if ((quietMoment - before).TotalSeconds >= 10 && (seenAt >= (DateTime)vars.againNotBefore || asksToLoad)
                                        && (!inside || (((DateTime)vars.againLoadingBegan - before).TotalSeconds >= 5
                                            && (quietMoment - (DateTime)vars.againLoadingSeen).TotalSeconds <= 15)))
                                    {
                                        vars.againEntered = quietMoment;
                                        enteredNow = true;
                                    }
                                }
                                otherWay = false;
                            }
                        }
                        // Second way to start, when the press was not recognised: the wall hanging at the beginning of the intro. It fades in
                        // the same time after every press. Not after a run that was just reset by hand, and not with a rule "@start"
                        bool introStart = false;
                        if (!(bool)vars.optStart || timer.CurrentPhase != TimerPhase.NotRunning || index >= 0 || (int)vars.startRule >= 0 || !refs.ContainsKey("introown"))
                        {
                            vars.introIdle = DateTime.MinValue;
                            vars.introArmed = false;
                            vars.introFrames = 0;
                        }
                        else
                        {
                            if ((DateTime)vars.introIdle == DateTime.MinValue) vars.introIdle = seenAt;
                            double intro = scoreWith("introown", 0.93);
                            if (intro < 0.50) vars.introArmed = (seenAt - (DateTime)vars.introIdle).TotalSeconds >= 8;
                            if (!(bool)vars.introArmed || intro < 0.93) vars.introFrames = 0;
                            else
                            {
                                if ((int)vars.introFrames == 0) vars.introSince = seenAt;
                                vars.introFrames = (int)vars.introFrames + 1;
                                introStart = (int)vars.introFrames >= 2;
                            }
                        }
                        if (introStart)
                        {
                            vars.introArmed = false;
                            vars.introFrames = 0;
                            vars.moment = ((DateTime)vars.introSince).AddSeconds(-4.65);
                            vars.Log("The press of Start was not recognised, but the intro of a new game -> TIMER START");
                            vars.Act("start", -1);
                        }

                        // "@end": the last hit on Ganon ends the run, also when a split before it is still open. Stricter than the rule itself:
                        // the hit, and within 3 seconds the calm view after it (the picture behind ";")
                        bool endNow = false;
                        int endRule = vars.endRule;
                        // Only when the list ends with it: after a split for the credits, for example, the hit is not the end
                        int[] endMap = (int[])vars.ruleMap;
                        if (endMap == null || endMap.Length == 0 || endMap[endMap.Length - 1] != endRule) endRule = -1;
                        if ((int)vars.endSplit != index || (int)vars.deathState != 0)
                        {
                            vars.endSplit = index;
                            vars.endArmed = false;
                            vars.endFrames = 0;
                            vars.endCalm = 0;
                            vars.endHit = DateTime.MinValue;
                        }
                        else if (running && endRule >= 0 && endRule != ruleIndex && ((System.Collections.Generic.List<string[]>)vars.RuleElse)[endRule].Length > 0)
                        {
                            string[][] endSteps = ((System.Collections.Generic.List<string[][]>)vars.RuleSteps)[endRule];
                            Func<string[], bool> anyOf = list => Array.Exists(list, name => refs.ContainsKey(name) && thresholds.ContainsKey(name) && imageScore(name) >= thresholds[name]);
                            if (!anyOf(endSteps[endSteps.Length - 1]))
                            {
                                vars.endArmed = true;
                                vars.endFrames = 0;
                            }
                            else if ((bool)vars.endArmed)
                            {
                                if ((int)vars.endFrames == 0) vars.endSince = seenAt;
                                vars.endFrames = (int)vars.endFrames + 1;
                                DateTime over = ((DateTime)vars.endSince).AddSeconds(((System.Collections.Generic.List<double[]>)vars.RuleDelays)[endRule][endSteps.Length - 1]);
                                // The hit is seen in two pictures one after the other: the first one counts
                                if ((int)vars.endFrames >= ((bool)vars.everyPicture ? 2 : 1) && ((DateTime)vars.endHit == DateTime.MinValue
                                    || (over - (DateTime)vars.endHit).TotalSeconds > 1)) vars.endHit = over;
                            }
                            if ((DateTime)vars.endHit != DateTime.MinValue)
                            {
                                if ((seenAt - (DateTime)vars.endHit).TotalSeconds > 3)
                                {
                                    vars.endHit = DateTime.MinValue;
                                    vars.endCalm = 0;
                                }
                                else if (!anyOf(((System.Collections.Generic.List<string[]>)vars.RuleElse)[endRule])) vars.endCalm = 0;
                                else
                                {
                                    vars.endCalm = (int)vars.endCalm + 1;
                                    endNow = (int)vars.endCalm >= 2;
                                }
                            }
                        }
                        if (endNow)
                        {
                            vars.moment = vars.endHit;
                            vars.endHit = DateTime.MinValue;
                            vars.endArmed = false;
                            vars.endCalm = 0;
                            if ((bool)vars.optSplit) vars.finishedByHit = true;
                            vars.Log(string.Format("The last hit was seen while split {0} was still open -> RUN FINISHED{1}", index + 1, runTime()));
                            vars.Act("finish", index);
                            enteredNow = false;
                        }
                        else if (mayRun) follow();
                        if (enteredNow && !splitNow)
                        {
                            vars.moment = quietMoment;
                            vars.Act("again", index);
                            vars.againCount = (int)vars.againCount + 1;
                            string[] note;
                            if ((bool)vars.optSplit && ((System.Collections.Generic.SortedDictionary<int, string[]>)vars.runNotes).TryGetValue(index - 1, out note) && note[0] == "automatic")
                            {
                                int already = note[3].IndexOf(", entered ");
                                note[3] = (already < 0 ? note[3] : note[3].Substring(0, already))
                                    + string.Format(", entered {0} times, the last entry{1} counts", (int)vars.againCount, runTime());
                            }
                        }
                    }

                    // Performance: how long a check takes, reported once per minute while the timer runs
                    double elapsed = watch.Elapsed.TotalMilliseconds;
                    // In the own thread a check begins every 50 ms. When it takes longer than 25 ms (slow PC, large area) less often, down
                    // to ten times a second as before 3.2: the thread rests at least as long as it works
                    // With a capture card every picture is looked at. The 9 ms leave time to fetch the next one; with less room 20 a second again
                    vars.workTime = (double)vars.workTime * 0.95 + (elapsed - grabTime) * 0.05;
                    if (!(bool)vars.noThread) vars.everyPicture = (bool)vars.workerRunning && (bool)vars.FromCard() && (double)vars.workTime < ((bool)vars.everyPicture ? 9.0 : 7.0);
                    if ((bool)vars.everyPicture)
                    {
                        vars.checkEvery = 1000.0 / 60;
                        vars.nextCheck = DateTime.MinValue;   // the next picture sets the pace
                    }
                    else if ((bool)vars.workerRunning)
                    {
                        double every = Math.Max(50.0, Math.Min(100.0, elapsed * 2));
                        vars.nextCheck = ((DateTime)vars.nextCheck).AddMilliseconds(every - (double)vars.checkEvery);
                        vars.checkEvery = every;
                    }
                    else if (!(bool)vars.noThread) vars.checkEvery = 100.0;
                    vars.checkTime = (double)vars.checkTime + elapsed;
                    vars.checkMax = Math.Max((double)vars.checkMax, elapsed);
                    vars.checkCount = (int)vars.checkCount + 1;
                    if (DateTime.UtcNow >= (DateTime)vars.nextPerformance)
                    {
                        // The LiveSplit window: normal are about 50 updates per second. While LiveSplit is busy drawing the layout
                        // it updates the script less often, although the timer display can still run smoothly
                        TimeSpan cpu = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime;
                        double windowSeconds = Math.Max(1, (DateTime.UtcNow - (DateTime)vars.windowSince).TotalSeconds);
                        double standstill = windowTimes[1] / 1000.0;
                        if (running || debug)
                        {
                            vars.Log(string.Format("Performance: {0} checks, average {1:0} ms, slowest {2:0} ms, longest pause {3:0.0} s",
                                (int)vars.checkCount, (double)vars.checkTime / (int)vars.checkCount, (double)vars.checkMax,
                                (double)vars.longestPause));
                            vars.Log(string.Format("LiveSplit window: {0:0} updates per second, longest standstill {1:0.00} s, processor {2:0} % of one core",
                                windowTimes[2] / windowSeconds, standstill,
                                (cpu - (TimeSpan)vars.windowCpu).TotalSeconds / windowSeconds * 100));
                            if (standstill >= 0.5)
                                vars.Log(string.Format("Warning: LiveSplit did not update the script for {0:0.0} s (busy drawing), the checks and splits go on", standstill));
                        }
                        windowTimes[1] = 0;
                        windowTimes[2] = 0;
                        vars.windowSince = DateTime.UtcNow;
                        vars.windowCpu = cpu;
                        // Normal are 550 to 1100 checks per minute, with every picture of a card up to 3600
                        if (running && (int)vars.checkCount < 300)
                            vars.Log("Warning: far fewer checks than normal (550 to 1100 per minute), splits can be missed");
                        vars.longestPause = 0.0;
                        vars.checkTime = 0.0;
                        vars.checkMax = 0.0;
                        vars.checkCount = 0;
                        vars.nextPerformance = DateTime.UtcNow.AddSeconds(60);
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

    if (!System.Threading.Monitor.TryEnter(gate)) return false;
    try
    {
        try
        {
            // Finished run: LiveSplit does not run the reset block then, so the reset happens here. At once if Start is
            // pressed for a new run, or after 10 seconds if that setting is switched on (off by default)
            if (timer.CurrentPhase == TimerPhase.Ended)
            {
                bool restart = vars.restartPending;
                vars.restartPending = false;
                if ((DateTime)vars.endedSince == DateTime.MinValue) vars.endedSince = DateTime.UtcNow;
                bool timeUp = (bool)vars.optAutoreset && DateTime.UtcNow - (DateTime)vars.endedSince >= TimeSpan.FromSeconds(10);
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
                        bool every = vars.everyPicture;
                        if (every) vars.FetchPicture();   // waits for the next picture of the card, not in the lock: LiveSplit goes on
                        run();
                        if (!every) System.Threading.Thread.Sleep(10);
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
    finally { System.Threading.Monitor.Exit(gate); }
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
        lock (gate)
        {
            vars.stopWorker = true;
            vars.CloseCapture();   // give the capture device back
        }
    }
    catch (Exception) { }
    try { vars.BackupSplits(); }   // times of this session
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
    if (!(bool)vars.startHit || !(bool)vars.optStart) return false;
    // Without the own thread: started here, so that the time counts from the moment on the screen
    vars.startHit = false;
    try { vars.StartAt(vars.hitMoment); }
    catch (Exception) { }
    return timer.CurrentPhase == TimerPhase.NotRunning;
}

split
{
    if (!(bool)vars.hit || !(bool)vars.optSplit) return false;     // LiveSplit asks here also with "Split" off
    vars.hit = false;
    int number = timer.CurrentSplitIndex;
    if (number != (int)vars.hitSplit) return true;
    try { vars.SplitAt(number, vars.hitMoment); }
    catch (Exception) { }
    return timer.CurrentSplitIndex == number;
}
