// OoT26 capture helper: reads a video capture device (capture card or virtual camera) directly with DirectShow,
// which is part of Windows. The autosplitter loads the built DLL; build it with build.ps1 in this folder.
// Part of the OoT26 Autosplitter, see LICENSE. C# 5 (the compiler that comes with Windows).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text.RegularExpressions;
using System.Threading;

#if !OOT26_COMPONENT   // the component (src/component) has this file built in
[assembly: System.Reflection.AssemblyVersion("2.8.0.0")]
[assembly: System.Reflection.AssemblyTitle("OoT26 capture helper")]
#endif

namespace OoT26
{
#if !OOT26_COMPONENT
    /// <summary>Shrinks a part of a picture to 64x36 for the script, as the script does it itself, but more than twice as fast.</summary>
    public static class PictureShrink
    {
        public static unsafe byte[] Part(Bitmap image, Rectangle part)
        {
            BitmapData data = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                byte[] result = Shrink.Make((byte*)data.Scan0, image.Width, image.Height, RawFormat.Bgr24, part.X, part.Y, part.Width, part.Height);
                // Blue, green, red there, but red, green, blue in the script
                for (int i = 0; result != null && i < result.Length; i += 4) { byte blue = result[i]; result[i] = result[i + 2]; result[i + 2] = blue; }
                return result;
            }
            finally { image.UnlockBits(data); }
        }
    }
#endif

    /// <summary>One opened video device. Open, then Grab() as often as needed, then Dispose.</summary>
    public sealed class CaptureDevice : IDisposable
    {
        private readonly object gate = new object();
        private readonly Thread thread;
        private readonly ManualResetEvent opened = new ManualResetEvent(false);
        private readonly ManualResetEvent stop = new ManualResetEvent(false);
        private readonly ManualResetEvent frameReady = new ManualResetEvent(false);
        private readonly System.Diagnostics.Stopwatch sinceStart = new System.Diagnostics.Stopwatch();
        private readonly Grabber grabber = new Grabber();
        private string error;
        private int width, height;
        private bool yuy2, nv12, bottomUp;
        private bool virtualCamera;   // the OBS Virtual Camera: it only counts while OBS sends its picture

        /// <summary>Name of the device as Windows shows it.</summary>
        public string Name { get; private set; }

#if OOT26_COMPONENT
        // For the component: every frame as it comes from the card, in the thread of the card. null = not wanted
        public Action<IntPtr, int> Tap { set { grabber.Tap = value; } }

        public int Width { get { return width; } }
        public int Height { get { return height; } }
        public RawFormat Format { get { return yuy2 ? RawFormat.Yuy2 : nv12 ? RawFormat.Nv12 : bottomUp ? RawFormat.Bgr24BottomUp : RawFormat.Bgr24; } }

        /// <summary>Bytes of a whole frame.</summary>
        public int Needed { get { return Stride * height * (nv12 ? 3 : 2) / 2; } }

        /// <summary>A part of a frame in full size, null = not possible.</summary>
        public unsafe Bitmap Piece(IntPtr buffer, int length, Rectangle area)
        {
            return ToPicture((byte*)buffer, length, area);
        }

        /// <summary>The DirectShow name of the device with its path, "" = not known. Never for the log.</summary>
        public string DevicePath { get; private set; }
#endif

        /// <summary>For the log: size and format of the picture.</summary>
        public string Info
        {
            get
            {
                string read = string.Format("{0}x{1} {2}", width, height, yuy2 ? "YUY2" : nv12 ? "NV12" : "RGB24");
                return mode == null ? read : read + " (card set to " + mode + ")";
            }
        }

        /// <summary>For the log when no more pictures come: how many came since the start, and the time stamp of the
        /// last one. Without a problem the stamp goes on as fast as the time.</summary>
        public string Delivery
        {
            get
            {
                double open = sinceStart.Elapsed.TotalSeconds;
                if (grabber.Count == 0) return string.Format(CultureInfo.InvariantCulture, "no picture in {0:0.0} s", open);
                return string.Format(CultureInfo.InvariantCulture,
                    "{0} pictures in {1:0.0} s, the last one {2:0.0} s ago, time stamps from {3:0.0} to {4:0.0} s", grabber.Count,
                    open, open - grabber.LastAt, grabber.FirstStamp, grabber.LastStamp);
            }
        }

        /// <summary>Names of all video devices.</summary>
        public static string[] Devices()
        {
            var names = new List<string>();
            var thread = new Thread(() =>
            {
                try { Enumerate((name, moniker) => { names.Add(name); return false; }); }
                catch (Exception) { }
            });
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
            thread.Join(5000);
            return names.ToArray();
        }

        // Names of capture cards. Webcams must never be opened on their own, so only known names count: words that only
        // capture cards have, then Elgato, AVerMedia ("LGP Stream Engine", numbers like GC573), EVGA, Genki, Blackmagic,
        // Hauppauge, NZXT and makers of HDMI sticks. Makers with webcams of their own stand here only with a model.
        // tools/component-test/cards.ps1 checks the list
        private static readonly Regex cardName = new Regex(@"capture|cam ?link|live ?gamer|ripsaw|magewell|hdmi|elgato|"
            + @"4k ?60|4k ?pro|4k ?[sx]\b|hd ?60|signal (4k|hd)|\blgp|\bgc ?[35]\d\d|live streamer cap\b|evga x[rl]1|shadow ?cast|"
            + @"deck ?link|intensity (pro|shuttle)|hauppauge|hd ?pvr|colossus|ezcap|mirabox|guermok|acasis|hagibis|\bav\.io\b|"
            + @"^usb ?3?(\.0)? (hd )?video$", RegexOptions.IgnoreCase);
        private static readonly Regex notACard = new Regex(@"web ?cam|face ?cam|epoc ?cam|kiyo|brio|\bcamera\b|virtual|"
            + @"\blogi|screen[ -]?(link|capture)", RegexOptions.IgnoreCase);

        /// <summary>The capture cards among these names, the ones OBS uses first. The OBS Virtual Camera is added
        /// last, only on request and not while it is known to be off (it then shows its logo, not the game).</summary>
        public static string[] Cards(string[] names, string[] usedByObs, bool virtualCameraToo)
        {
            return Cards(names, usedByObs, virtualCameraToo, VirtualCameraState());
        }

        internal static string[] Cards(string[] names, string[] usedByObs, bool virtualCameraToo, int virtualCameraState)
        {
            var first = new List<string>();
            var others = new List<string>();
            foreach (string name in names)
            {
                if (!cardName.IsMatch(name) || notACard.IsMatch(name)) continue;
                if (Array.IndexOf(usedByObs, name) >= 0) first.Add(name); else others.Add(name);
            }
            first.AddRange(others);
            if (virtualCameraToo && virtualCameraState != 0)
                foreach (string name in names)
                    if (IsVirtualCamera(name)) first.Add(name);
            return first.ToArray();
        }

        private static bool IsVirtualCamera(string name)
        {
            return name != null && name.IndexOf("OBS Virtual Camera", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Whether OBS sends its picture to the OBS Virtual Camera: 1 = yes, 0 = no (the camera is not started
        /// in OBS and shows its logo), -1 = cannot be told. OBS keeps the pictures in shared memory with this name
        /// while its virtual camera runs (shared-memory-queue.c of OBS); the third number in it is 2 when pictures
        /// are sent. Any number of programs may read it.</summary>
        public static int VirtualCameraState()
        {
            try
            {
                IntPtr handle = OpenFileMapping(FileMapRead, false, "OBSVirtualCamVideo");
                if (handle == IntPtr.Zero) return Marshal.GetLastWin32Error() == 2 ? 0 : -1;   // 2 = there is none
                try
                {
                    IntPtr view = MapViewOfFile(handle, FileMapRead, 0, 0, new UIntPtr(12));
                    if (view == IntPtr.Zero) return -1;
                    try { return Marshal.ReadInt32(view, 8) == 2 ? 1 : 0; }
                    finally { UnmapViewOfFile(view); }
                }
                finally { CloseHandle(handle); }
            }
            catch (Exception) { return -1; }
        }

        private const uint FileMapRead = 4;

        [DllImport("kernel32.dll", EntryPoint = "OpenFileMappingW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr OpenFileMapping(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, string name);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr MapViewOfFile(IntPtr mapping, uint access, uint offsetHigh, uint offsetLow, UIntPtr bytes);

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnmapViewOfFile(IntPtr view);

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr handle);

        /// <summary>Names of the video devices in the OBS scene files of this PC (newest file first).</summary>
        public static string[] ObsDevices(string sceneFolder)
        {
            var names = new List<string>();
            try
            {
                if (!Directory.Exists(sceneFolder)) return names.ToArray();
                var files = new DirectoryInfo(sceneFolder).GetFiles("*.json");
                Array.Sort(files, (a, b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));
                foreach (FileInfo file in files)
                    foreach (Match match in Regex.Matches(File.ReadAllText(file.FullName), "\"video_device_id\"\\s*:\\s*\"([^\":]+):"))
                    {
                        // OBS writes ':' and '#' inside the name as #3A and #22
                        string name = match.Groups[1].Value.Replace("#3A", ":").Replace("#22", "#");
                        if (!names.Contains(name)) names.Add(name);
                    }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return names.ToArray();
        }

        /// <summary>The devices to try when the capture card is to be found automatically.</summary>
        public static string[] AutoDevices(bool virtualCameraToo)
        {
            string scenes = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                @"obs-studio\basic\scenes");
            return Cards(Devices(), ObsDevices(scenes), virtualCameraToo);
        }

        /// <summary>Opens the device with this name, or else the first whose name contains the text.</summary>
        public static CaptureDevice Open(string text)
        {
            var device = new CaptureDevice(text);
            if (!device.opened.WaitOne(20000)) device.error = "the device did not answer within 20 s";
            if (device.error != null)
            {
                string why = device.error;
                device.Dispose();
                throw new InvalidOperationException(why);
            }
            return device;
        }

        private CaptureDevice(string text)
        {
            grabber.Ready = frameReady;
            grabber.Clock = sinceStart;
            // The graph lives on its own thread, so it does not matter which thread opens, reads or closes it
            thread = new Thread(() => Run(text));
            thread.IsBackground = true;
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
        }

        /// <summary>The newest picture, or null when the device delivers none within a second.</summary>
        public Bitmap Grab()
        {
            lock (gate)
            {
                if (stop.WaitOne(0)) return null;
                // The virtual camera was stopped in OBS: what it delivers now is its logo
                if (virtualCamera && VirtualCameraState() == 0) return null;
                frameReady.Reset();
                grabber.Wanted = true;
                if (!frameReady.WaitOne(1000))
                {
                    grabber.Wanted = false;   // a late one must not be written while the next one is read
                    return null;
                }
                return ToPicture(grabber.Frame);
            }
        }

        private int Stride { get { return yuy2 ? width * 2 : nv12 ? width : (width * 3 + 3) / 4 * 4; } }

        private unsafe Bitmap ToPicture(byte[] raw)
        {
            if (raw == null) return null;
            fixed (byte* from = raw) return ToPicture(from, raw.Length, new Rectangle(0, 0, width, height));
        }

        private unsafe Bitmap ToPicture(byte* from, int length, Rectangle area)
        {
            int stride = Stride;
            if (length < (nv12 ? stride * height * 3 / 2 : stride * height)) return null;
            if (area.X < 0 || area.Y < 0 || area.Width < 1 || area.Height < 1 || area.Right > width || area.Bottom > height) return null;
            int odd = area.X & 1;   // two pixels share their colour: a line is read from an even place on
            if (odd == 1 || ((area.Width & 1) == 1 && area.Right < width))
            {
                var even = new Rectangle(area.X - odd, area.Y, area.Width + odd, area.Height);
                if ((even.Width & 1) == 1 && even.Right < width) even.Width++;
                using (Bitmap wide = ToPicture(from, length, even))
                    return wide.Clone(new Rectangle(odd, 0, area.Width, area.Height), PixelFormat.Format24bppRgb);
            }
            var picture = new Bitmap(area.Width, area.Height, PixelFormat.Format24bppRgb);
            BitmapData data = picture.LockBits(new Rectangle(0, 0, area.Width, area.Height), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
            try
            {
                Colours colours = height >= 720 ? Colours.Hd : Colours.Sd;
                var line = new byte[area.Width * 3];
                for (int i = 0; i < area.Height; i++)
                {
                    int y = area.Y + i;
                    byte* to = (byte*)data.Scan0 + (long)i * data.Stride, row = from + (long)y * stride + area.X * (yuy2 ? 2 : 1);
                    if (yuy2) ConvertRow(row, 2, row + 1, 2, 4, to, area.Width, colours);
                    else if (nv12) ConvertRow(row, 1, from + (long)(height + y / 2) * width + area.X, 1, 2, to, area.Width, colours);   // U and V for 2x2 pixels, below the picture
                    else
                    {
                        Marshal.Copy((IntPtr)(from + (long)(bottomUp ? height - 1 - y : y) * stride + area.X * 3), line, 0, line.Length);
                        Marshal.Copy(line, 0, (IntPtr)to, line.Length);
                    }
                }
            }
            finally { picture.UnlockBits(data); }
            return picture;
        }

        // One row of YUY2 or NV12 to BGR. Two pixels share their colour. luma: a brightness value every lumaStep bytes;
        // colour: the U of a pair every colourStep bytes, its V vAt bytes later
        private static unsafe void ConvertRow(byte* luma, int lumaStep, byte* colour, int vAt, int colourStep, byte* to, int width, Colours colours)
        {
            fixed (int* light = colours.Light, redV = colours.RedV, greenU = colours.GreenU, greenV = colours.GreenV, blueU = colours.BlueU)
            fixed (byte* limitStart = Colours.Limit)
            {
                byte* limit = limitStart + Colours.Below;
                for (int x = 0; x + 1 < width; x += 2)
                {
                    int u = colour[0], v = colour[vAt];
                    int red = redV[v], green = greenU[u] + greenV[v], blue = blueU[u];
                    int first = light[luma[0]], second = light[luma[lumaStep]];
                    to[0] = limit[(first + blue) >> 8];
                    to[1] = limit[(first + green) >> 8];
                    to[2] = limit[(first + red) >> 8];
                    to[3] = limit[(second + blue) >> 8];
                    to[4] = limit[(second + green) >> 8];
                    to[5] = limit[(second + red) >> 8];
                    luma += 2 * lumaStep;
                    colour += colourStep;
                    to += 6;
                }
            }
        }

        // What every value adds to red, green and blue (times 256). HD video from HDMI uses the BT.709 colours, smaller
        // pictures BT.601; black is 16 and white 235
        private sealed class Colours
        {
            public const int Below = 384;
            public static readonly byte[] Limit = new byte[1024];   // -384..639 to 0..255
            public static readonly Colours Hd = new Colours(459, 55, 136, 541), Sd = new Colours(409, 100, 208, 516);
            public readonly int[] Light = new int[256], RedV = new int[256], GreenU = new int[256], GreenV = new int[256], BlueU = new int[256];

            static Colours()
            {
                for (int i = 0; i < Limit.Length; i++) Limit[i] = (byte)Math.Max(0, Math.Min(255, i - Below));
            }

            private Colours(int redV, int greenU, int greenV, int blueU)
            {
                for (int i = 0; i < 256; i++)
                {
                    Light[i] = 298 * (i - 16) + 128;
                    RedV[i] = redV * (i - 128);
                    GreenU[i] = -greenU * (i - 128);
                    GreenV[i] = -greenV * (i - 128);
                    BlueU[i] = blueU * (i - 128);
                }
            }
        }

        public void Dispose()
        {
            stop.Set();
            if (thread != null && thread != Thread.CurrentThread) thread.Join(5000);
        }

        private static readonly Guid CaptureCategory = new Guid("fb6c4281-0353-11d1-905f-0000c0cc16ba");   // PIN_CATEGORY_CAPTURE
        private static readonly Guid VideoType = new Guid("73646976-0000-0010-8000-00AA00389B71");         // MEDIATYPE_Video
        private static readonly Guid Yuy2Type = new Guid("32595559-0000-0010-8000-00AA00389B71");
        private static readonly Guid RgbType = new Guid("e436eb7d-524f-11ce-9f53-0020af0ba770");           // RGB24
        private static readonly Guid Rgb32Type = new Guid("e436eb7e-524f-11ce-9f53-0020af0ba770");
        private static readonly Guid Nv12Type = new Guid("3231564E-0000-0010-8000-00AA00389B71");
        private const long ThirtyFps = 333333;   // time per frame in 100 ns

        // One way to start the card. Height 0 = the picture the device chooses itself, read in Format
        private sealed class Stage
        {
            public int Height;
            public bool Slow;          // at most 30 frames per second (half the data of 60)
            public bool Compressed;    // MJPG and the like: little data over USB, decoded by Windows
            public Guid Format;        // only for Height 0
        }

        // Largest picture first. Less data per second, step by step: a card can refuse a picture with error 0x800705AA
        // ("insufficient system resources") when its USB connection cannot carry it. The autosplitter checks about
        // ten pictures a second, so 30 fps loses nothing
        private static readonly Stage[] Stages =
        {
            new Stage { Height = 1080 },
            new Stage { Height = 1080, Slow = true },
            new Stage { Height = 1080, Slow = true, Compressed = true },
            new Stage { Height = 720 },
            new Stage { Height = 720, Slow = true },
            new Stage { Height = 720, Slow = true, Compressed = true },
            new Stage { Format = Yuy2Type },
            new Stage { Format = RgbType },
            new Stage { Format = Nv12Type },
        };

        // Per device name: the stage that worked last time, or -n when none did (n = the stage to try next). All stages are only
        // tried at once on the first opening; it is opened again every 10 s while it fails, and that must stay quick
        private static readonly Dictionary<string, int> knownStage = new Dictionary<string, int>();

        /// <summary>The stages for the next opening. After a failure of all of them the largest picture and one more, a
        /// different one every time: OBS may have been closed, and this card may need less data.</summary>
        public static int[] StagesFor(int? known, int count)
        {
            if (known < 0) return new[] { 0, -known.Value };
            var all = new List<int>();
            for (int i = known ?? 0; i < count; i++) all.Add(i);   // start where it worked, the ones after it stay as fallback
            return all.ToArray();
        }

        /// <summary>What is remembered after a failure.</summary>
        public static int AfterFailure(int? known, int count)
        {
            return known < 0 && -known.Value < count - 1 ? known.Value - 1 : -1;
        }

        // A stage that would ask for the same as the one before (the card sends 30 fps or less anyway)
        private sealed class SameAsBefore : Exception { }

        private string mode;   // for Info: the picture as started

        private void Run(string text)
        {
            Graph running = null;
            try
            {
                IMoniker found = null, partly = null;
                string foundName = null, partlyName = null;
                var names = new List<string>();
                Enumerate((name, moniker) =>
                {
                    names.Add(name);
                    if (string.Equals(name, text, StringComparison.OrdinalIgnoreCase)) { found = moniker; foundName = name; return true; }
                    if (partly == null && name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0) { partly = moniker; partlyName = name; }
                    return false;
                });
                if (found == null) { found = partly; foundName = partlyName; }
                if (found == null)
                    throw new InvalidOperationException("no video device with this name. Found: " + string.Join(", ", names.ToArray()));
                Name = foundName;
#if OOT26_COMPONENT
                try
                {
                    string path;
                    found.GetDisplayName(null, null, out path);
                    DevicePath = path;
                }
                catch (Exception) { }   // the connection is then looked up by the name
#endif
                virtualCamera = IsVirtualCamera(foundName);
                if (virtualCamera && VirtualCameraState() == 0)
                    throw new InvalidOperationException("the virtual camera is not started in OBS (Start Virtual Camera)");

                running = StartAny(found, foundName);
                opened.Set();
                stop.WaitOne();
            }
            catch (Exception ex)
            {
                error = ex.Message;
                opened.Set();
            }
            finally
            {
                if (running != null) running.Release();
            }
        }

        // Starts the first stage the card accepts. Every try builds its own graph: a graph that failed to start is not
        // reliable to reuse
        private Graph StartAny(IMoniker found, string name)
        {
            int? known = null;
            lock (knownStage)
            {
                int value;
                if (knownStage.TryGetValue(name, out value)) known = value;
            }
            var problems = new List<string>();
            foreach (int i in StagesFor(known, Stages.Length))
            {
                if (stop.WaitOne(0)) throw new InvalidOperationException("closed while opening");
                var graph = new Graph();
                try
                {
                    StartGraph(found, Stages[i], graph);
                    lock (knownStage) knownStage[name] = i;
                    return graph;
                }
                catch (SameAsBefore) { graph.Release(); }
                catch (Exception e)
                {
                    graph.Release();
                    if (!problems.Contains(e.Message)) problems.Add(e.Message);
                }
            }
            lock (knownStage) knownStage[name] = AfterFailure(known, Stages.Length);
            string all = string.Join("; ", problems.ToArray());
            string hint = all.Contains("800705AA")
                ? " (0x800705AA: the card is in use by a program that does not share it, for example OBS: start the"
                  + " Virtual Camera in OBS and it is read instead. Or its USB connection is too slow: connect it directly"
                  + " to a USB 3 port of the PC)"
                : " (is it in use by a program that does not share it?)";
            throw new InvalidOperationException(all + hint);
        }

        // Builds a graph for one stage and starts it. Throws when the card refuses; the caller releases the graph then
        private void StartGraph(IMoniker found, Stage stage, Graph graph)
        {
            Guid baseFilterId = typeof(IBaseFilter).GUID;
            object source;
            found.BindToObject(null, null, ref baseFilterId, out source);
            graph.Source = source;

            graph.GraphObject = Create("e436ebb3-524f-11ce-9f53-0020af0ba770");       // FilterGraph
            graph.BuilderObject = Create("BF87B6E1-8C27-11d0-B3F0-00AA003761C5");     // CaptureGraphBuilder2
            graph.GrabberObject = Create("C1F400A0-3F08-11d3-9F0B-006008039E37");     // SampleGrabber
            graph.NullObject = Create("C1F400A4-3F08-11d3-9F0B-006008039E37");        // NullRenderer
            var filterGraph = (IFilterGraph)graph.GraphObject;
            var builder = (ICaptureGraphBuilder2)graph.BuilderObject;
            Check(builder.SetFiltergraph(filterGraph), "set up the capture");
            // Casting asks the object for its filter interface; DirectShow needs exactly that pointer
            var sourceFilter = (IBaseFilter)graph.Source;
            var grabberFilter = (IBaseFilter)graph.GrabberObject;
            var endFilter = (IBaseFilter)graph.NullObject;
            Check(filterGraph.AddFilter(sourceFilter, "source"), "add the device");
            Check(filterGraph.AddFilter(grabberFilter, "grabber"), "add the frame reader");
            Check(filterGraph.AddFilter(endFilter, "null"), "add the end of the capture");

            // The format the frame reader asks for: YUY2 and NV12 are read as they come, everything else as RGB24
            // (Windows puts a decoder or converter in between)
            Guid readAs = stage.Format;
            string what = "the picture the device chooses";
            if (stage.Height > 0) what = ChooseMode(builder, sourceFilter, stage, out readAs);

            var sampleGrabber = (ISampleGrabber)graph.GrabberObject;
            var wanted = new MediaType { majorType = VideoType, subType = readAs };
            Check(sampleGrabber.SetMediaType(wanted), "set the picture format");
            Guid capture = CaptureCategory, video = VideoType;
            Check(builder.RenderStream(ref capture, ref video, graph.Source, grabberFilter, endFilter),
                "connect the video with " + what);

            var connected = new MediaType();
            Check(sampleGrabber.GetConnectedMediaType(connected), "read the picture format");
            if (connected.formatPtr == IntPtr.Zero || connected.formatSize < 60)
                throw new InvalidOperationException("unknown picture format");
            int newWidth = Marshal.ReadInt32(connected.formatPtr, 52);
            int signedHeight = Marshal.ReadInt32(connected.formatPtr, 56);
            Marshal.FreeCoTaskMem(connected.formatPtr);

            Check(sampleGrabber.SetOneShot(false), "set up the frame reader");
            Check(sampleGrabber.SetCallback(grabber, 1), "set up the frame reader");
            graph.Control = (IMediaControl)graph.GraphObject;
            // No clock: the end of the graph would wait for the time on every picture. The OBS Virtual Camera stamps its
            // pictures with the time of day, so the first one would be held for good. The driver of a card can give wrong
            // stamps too (seen with an Elgato 4K60 Pro MK.2: one second per picture at 60 fps). Without a clock every
            // picture is passed on as it comes
            ((IMediaFilter)graph.GraphObject).SetSyncSource(IntPtr.Zero);
            grabber.Count = 0;   // of a start that failed
            sinceStart.Restart();
            Check(graph.Control.Run(), "start the capture with " + what);

            width = newWidth;
            height = Math.Abs(signedHeight);
            yuy2 = readAs == Yuy2Type;
            nv12 = readAs == Nv12Type;
            bottomUp = !yuy2 && !nv12 && signedHeight > 0;
            mode = stage.Height > 0 ? what : null;
        }

        // The COM objects of one DirectShow graph
        private sealed class Graph
        {
            public object Source, GraphObject, BuilderObject, GrabberObject, NullObject;
            public IMediaControl Control;

            public void Release()
            {
                if (Control != null) Control.Stop();
                Control = null;
                foreach (object item in new[] { NullObject, GrabberObject, Source, BuilderObject, GraphObject })
                    if (item != null && Marshal.IsComObject(item)) Marshal.ReleaseComObject(item);
                NullObject = GrabberObject = Source = BuilderObject = GraphObject = null;
            }
        }

        private static bool Uncompressed(Guid format)
        {
            return format == Yuy2Type || format == Nv12Type || format == RgbType || format == Rgb32Type;
        }

        // Only formats known to be compressed count as such. Others that are not in the list above (P010, UYVY, ...)
        // are not chosen at all: Windows often has no converter for them
        private static bool Compressed(Guid format)
        {
            string name = FormatName(format).ToUpperInvariant();
            return name == "MJPG" || name == "H264" || name == "HEVC" || name == "H265";
        }

        private static string FormatName(Guid format)
        {
            if (format == Yuy2Type) return "YUY2";
            if (format == Nv12Type) return "NV12";
            if (format == RgbType) return "RGB24";
            if (format == Rgb32Type) return "RGB32";
            // FourCC formats keep their four letters in the first bytes of the GUID (MJPG, H264, ...)
            byte[] bytes = format.ToByteArray();
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < 4; i++) text.Append(bytes[i] >= 32 && bytes[i] < 127 ? (char)bytes[i] : '?');
            return text.ToString();
        }

        // Sets the card to the largest picture of the stage (at most 1920 wide): among equal sizes YUY2, then NV12, then
        // RGB; in a compressed stage only compressed formats. Gives back the format to read and a text for the log.
        // Throws when the card has no such picture or does not take it
        private static string ChooseMode(ICaptureGraphBuilder2 builder, IBaseFilter source, Stage stage, out Guid readAs)
        {
            readAs = RgbType;
            string kind = stage.Compressed ? "a compressed picture" : "a picture";
            object found;
            Guid configId = typeof(IAMStreamConfig).GUID;
            Guid capture = CaptureCategory, video = VideoType;
            if (builder.FindInterface(ref capture, ref video, source, ref configId, out found) < 0 || found == null)
                throw new InvalidOperationException("the card does not let its picture be chosen");
            var config = (IAMStreamConfig)found;
            int count, size;
            if (config.GetNumberOfCapabilities(out count, out size) < 0)
                throw new InvalidOperationException("the card does not list its pictures");
            IntPtr limits = Marshal.AllocCoTaskMem(size);
            IntPtr best = IntPtr.Zero;
            long bestRank = 0;
            Guid bestFormat = Guid.Empty;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    IntPtr pointer;
                    if (config.GetStreamCaps(i, out pointer, limits) < 0) continue;
                    var type = (MediaType)Marshal.PtrToStructure(pointer, typeof(MediaType));
                    long rank = 0;
                    if (type.formatPtr != IntPtr.Zero && type.formatSize >= 60
                        && (stage.Compressed ? Compressed(type.subType) : Uncompressed(type.subType)))
                    {
                        int w = Marshal.ReadInt32(type.formatPtr, 52), h = Math.Abs(Marshal.ReadInt32(type.formatPtr, 56));
                        // The area counts first, so 1920x1080 beats 1280x720; the format only breaks ties
                        if (w > 0 && w <= 1920 && h > 0 && h <= stage.Height)
                            rank = (long)w * h * 4 + (type.subType == Yuy2Type ? 3 : type.subType == Nv12Type ? 2 : 1);
                    }
                    if (rank > bestRank)
                    {
                        FreeType(best);
                        best = pointer;
                        bestRank = rank;
                        bestFormat = type.subType;
                    }
                    else FreeType(pointer);
                }
                if (best == IntPtr.Zero)
                    throw new InvalidOperationException("the card offers no " + kind.Substring(2) + " of up to " + stage.Height + " lines");

                var chosen = (MediaType)Marshal.PtrToStructure(best, typeof(MediaType));
                int width = Marshal.ReadInt32(chosen.formatPtr, 52), height = Math.Abs(Marshal.ReadInt32(chosen.formatPtr, 56));
                // VIDEOINFOHEADER: time per frame (100 ns) at byte 40
                long perFrame = Marshal.ReadInt64(chosen.formatPtr, 40);
                if (stage.Slow)
                {
                    // An uncompressed stage that already gets 30 fps or less would only repeat the stage before
                    if (perFrame >= ThirtyFps - 1000 && !stage.Compressed) throw new SameAsBefore();
                    if (perFrame < ThirtyFps) Marshal.WriteInt64(chosen.formatPtr, 40, ThirtyFps);
                    perFrame = Math.Max(perFrame, ThirtyFps);
                }
                string what = string.Format("{0}x{1} {2}{3}", width, height, FormatName(bestFormat),
                    perFrame > 0 ? string.Format(" {0:0} fps", 10000000.0 / perFrame) : "");
                Check(config.SetFormat(best), "choose " + what);
                readAs = bestFormat == Yuy2Type || bestFormat == Nv12Type ? bestFormat : RgbType;
                return what;
            }
            finally
            {
                FreeType(best);
                Marshal.FreeCoTaskMem(limits);
            }
        }

        private static void FreeType(IntPtr pointer)
        {
            if (pointer == IntPtr.Zero) return;
            var type = (MediaType)Marshal.PtrToStructure(pointer, typeof(MediaType));
            if (type.formatPtr != IntPtr.Zero) Marshal.FreeCoTaskMem(type.formatPtr);
            Marshal.FreeCoTaskMem(pointer);
        }

        private static object Create(string classId)
        {
            return Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(classId), true));
        }

        private static void Check(int result, string what)
        {
            if (result < 0) throw new InvalidOperationException(string.Format("could not {0} (error 0x{1:X8})", what, result));
        }

        // Calls "visit" for every video device until it returns true
        private static void Enumerate(Func<string, IMoniker, bool> visit)
        {
            var devices = (ICreateDevEnum)Create("62BE5D10-60EB-11d0-BD3B-00A0C911CE86");   // SystemDeviceEnum
            Guid category = new Guid("860BB310-5D01-11d0-BD3B-00A0C911CE86");               // video input devices
            IEnumMoniker list;
            if (devices.CreateClassEnumerator(ref category, out list, 0) != 0 || list == null) return;
            var one = new IMoniker[1];
            while (list.Next(1, one, IntPtr.Zero) == 0)
            {
                string name = null;
                try
                {
                    object bagObject;
                    Guid bagId = typeof(IPropertyBag).GUID;
                    one[0].BindToStorage(null, null, ref bagId, out bagObject);
                    object value;
                    if (((IPropertyBag)bagObject).Read("FriendlyName", out value, IntPtr.Zero) >= 0) name = value as string;
                    Marshal.ReleaseComObject(bagObject);
                }
                catch (Exception) { }
                if (name != null && visit(name, one[0])) return;
            }
        }

        // Receives the frames from DirectShow; a frame is only copied when one is asked for
        private sealed class Grabber : ISampleGrabberCB
        {
            public volatile bool Wanted;
            public byte[] Frame;
            public ManualResetEvent Ready;
            public System.Diagnostics.Stopwatch Clock;
            public volatile int Count;   // for Delivery
            public double LastAt, FirstStamp, LastStamp;
#if OOT26_COMPONENT
            public volatile Action<IntPtr, int> Tap;
#endif

            public int SampleCB(double time, IntPtr sample) { return 0; }

            public int BufferCB(double time, IntPtr buffer, int length)
            {
                LastAt = Clock.Elapsed.TotalSeconds;
                LastStamp = time;
                if (Count == 0) FirstStamp = time;
                Count++;
#if OOT26_COMPONENT
                Action<IntPtr, int> tap = Tap;
                if (tap != null) tap(buffer, length);
#endif
                if (!Wanted || length <= 0) return 0;
                if (Frame == null || Frame.Length != length) Frame = new byte[length];
                Marshal.Copy(buffer, Frame, 0, length);
                Wanted = false;
                Ready.Set();
                return 0;
            }
        }
    }

    // ---- DirectShow interfaces (only the order of the methods matters; unused ones are placeholders) ----

    [StructLayout(LayoutKind.Sequential)]
    internal class MediaType
    {
        public Guid majorType;
        public Guid subType;
        public int fixedSizeSamples;
        public int temporalCompression;
        public int sampleSize;
        public Guid formatType;
        public IntPtr unknown;
        public int formatSize;
        public IntPtr formatPtr;
    }

    [ComImport, Guid("29840822-5B84-11D0-BD3B-00A0C911CE86"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ICreateDevEnum
    {
        [PreserveSig] int CreateClassEnumerator(ref Guid category, out IEnumMoniker list, int flags);
    }

    [ComImport, Guid("55272A00-42CB-11CE-8135-00AA004BB851"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyBag
    {
        [PreserveSig] int Read([MarshalAs(UnmanagedType.LPWStr)] string name, [MarshalAs(UnmanagedType.Struct)] out object value, IntPtr errorLog);
    }

    [ComImport, Guid("56a86895-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IBaseFilter
    {
    }

    [ComImport, Guid("56a8689f-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IFilterGraph
    {
        [PreserveSig] int AddFilter(IBaseFilter filter, [MarshalAs(UnmanagedType.LPWStr)] string name);
    }

    [ComImport, Guid("56a868b1-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    internal interface IMediaControl
    {
        [PreserveSig] int Run();
        [PreserveSig] int Pause();
        [PreserveSig] int Stop();
    }

    [ComImport, Guid("56a86899-0ad4-11ce-b03a-0020af0ba770"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMediaFilter
    {
        [PreserveSig] int GetClassID(out Guid classId);
        [PreserveSig] int Stop();
        [PreserveSig] int Pause();
        [PreserveSig] int Run(long start);
        [PreserveSig] int GetState(int milliseconds, out int state);
        [PreserveSig] int SetSyncSource(IntPtr clock);
    }

    [ComImport, Guid("93E5A4E0-2D50-11d2-ABFA-00A0C9C6E38D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ICaptureGraphBuilder2
    {
        [PreserveSig] int SetFiltergraph(IFilterGraph graph);
        [PreserveSig] int GetFiltergraph(out IFilterGraph graph);
        [PreserveSig] int SetOutputFileName(IntPtr type, IntPtr fileName, IntPtr filter, IntPtr sink);
        [PreserveSig] int FindInterface(ref Guid category, ref Guid type, IBaseFilter filter,
            ref Guid interfaceId, [MarshalAs(UnmanagedType.IUnknown)] out object found);
        [PreserveSig] int RenderStream(ref Guid category, ref Guid type, [MarshalAs(UnmanagedType.IUnknown)] object source,
            IBaseFilter middle, IBaseFilter renderer);
    }

    [ComImport, Guid("6B652FFF-11FE-4fce-92AD-0266B5D7C78F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ISampleGrabber
    {
        [PreserveSig] int SetOneShot([MarshalAs(UnmanagedType.Bool)] bool oneShot);
        [PreserveSig] int SetMediaType([In] MediaType type);
        [PreserveSig] int GetConnectedMediaType([In, Out] MediaType type);
        [PreserveSig] int SetBufferSamples([MarshalAs(UnmanagedType.Bool)] bool buffer);
        [PreserveSig] int GetCurrentBuffer(ref int size, IntPtr buffer);
        [PreserveSig] int GetCurrentSample(IntPtr sample);
        [PreserveSig] int SetCallback(ISampleGrabberCB callback, int method);
    }

    [ComImport, Guid("0579154A-2B53-4994-B0D0-E773148EFF85"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ISampleGrabberCB
    {
        [PreserveSig] int SampleCB(double time, IntPtr sample);
        [PreserveSig] int BufferCB(double time, IntPtr buffer, int length);
    }

    [ComImport, Guid("C6E13340-30AC-11d0-A18C-00A0C9118956"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAMStreamConfig
    {
        [PreserveSig] int SetFormat(IntPtr type);
        [PreserveSig] int GetFormat(out IntPtr type);
        [PreserveSig] int GetNumberOfCapabilities(out int count, out int size);
        [PreserveSig] int GetStreamCaps(int index, out IntPtr type, IntPtr limits);
    }
}
