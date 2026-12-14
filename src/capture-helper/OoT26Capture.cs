// OoT26 capture helper: reads a video capture device (capture card or virtual camera) directly with DirectShow,
// which is part of Windows. The autosplitter loads the built DLL; build it with build.ps1 in this folder.
// Part of the OoT26 Autosplitter, see LICENSE. C# 5 (the compiler that comes with Windows).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Threading;

[assembly: System.Reflection.AssemblyVersion("2.1.0.0")]
[assembly: System.Reflection.AssemblyTitle("OoT26 capture helper")]

namespace OoT26
{
    /// <summary>One opened video device. Open, then Grab() as often as needed, then Dispose.</summary>
    public sealed class CaptureDevice : IDisposable
    {
        private readonly object gate = new object();
        private readonly Thread thread;
        private readonly ManualResetEvent opened = new ManualResetEvent(false);
        private readonly ManualResetEvent stop = new ManualResetEvent(false);
        private readonly ManualResetEvent frameReady = new ManualResetEvent(false);
        private readonly Grabber grabber = new Grabber();
        private string error;
        private int width, height;
        private bool yuy2, bottomUp;

        /// <summary>Name of the device as Windows shows it.</summary>
        public string Name { get; private set; }

        /// <summary>For the log: size and format of the picture.</summary>
        public string Info { get { return string.Format("{0}x{1} {2}", width, height, yuy2 ? "YUY2" : "RGB24"); } }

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

        /// <summary>Opens the device with this name, or else the first whose name contains the text.</summary>
        public static CaptureDevice Open(string text)
        {
            var device = new CaptureDevice(text);
            if (!device.opened.WaitOne(10000)) device.error = "the device did not answer within 10 s";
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
                frameReady.Reset();
                grabber.Wanted = true;
                if (!frameReady.WaitOne(1000)) return null;
                byte[] raw = grabber.Frame;
                int stride = yuy2 ? width * 2 : (width * 3 + 3) / 4 * 4;
                if (raw == null || raw.Length < stride * height) return null;
                var picture = new Bitmap(width, height, PixelFormat.Format24bppRgb);
                BitmapData data = picture.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly,
                    PixelFormat.Format24bppRgb);
                try
                {
                    byte[] row = new byte[width * 3];
                    for (int y = 0; y < height; y++)
                    {
                        if (yuy2) ConvertRow(raw, y * stride, row);
                        else Buffer.BlockCopy(raw, (bottomUp ? height - 1 - y : y) * stride, row, 0, row.Length);
                        Marshal.Copy(row, 0, new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride), row.Length);
                    }
                }
                finally { picture.UnlockBits(data); }
                return picture;
            }
        }

        // YUY2 to BGR. HD video from HDMI uses the BT.709 colours with black at 16 and white at 235
        private void ConvertRow(byte[] raw, int at, byte[] row)
        {
            bool hd = height >= 720;
            int rv = hd ? 459 : 409, gu = hd ? 55 : 100, gv = hd ? 136 : 208, bu = hd ? 541 : 516;
            for (int x = 0; x + 1 < width; x += 2)
            {
                int i = at + x * 2;
                int u = raw[i + 1] - 128, v = raw[i + 3] - 128;
                int red = rv * v + 128, green = -gu * u - gv * v + 128, blue = bu * u + 128;
                for (int k = 0; k < 2; k++)
                {
                    int c = 298 * (raw[i + 2 * k] - 16);
                    int o = (x + k) * 3;
                    row[o] = Clamp((c + blue) >> 8);
                    row[o + 1] = Clamp((c + green) >> 8);
                    row[o + 2] = Clamp((c + red) >> 8);
                }
            }
        }

        private static byte Clamp(int value)
        {
            return value < 0 ? (byte)0 : value > 255 ? (byte)255 : (byte)value;
        }

        public void Dispose()
        {
            stop.Set();
            if (thread != null && thread != Thread.CurrentThread) thread.Join(5000);
        }

        private void Run(string text)
        {
            object graphObject = null, builderObject = null, source = null, grabberObject = null, nullObject = null;
            IMediaControl control = null;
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

                Guid baseFilterId = typeof(IBaseFilter).GUID;
                found.BindToObject(null, null, ref baseFilterId, out source);

                graphObject = Create("e436ebb3-524f-11ce-9f53-0020af0ba770");       // FilterGraph
                builderObject = Create("BF87B6E1-8C27-11d0-B3F0-00AA003761C5");     // CaptureGraphBuilder2
                grabberObject = Create("C1F400A0-3F08-11d3-9F0B-006008039E37");     // SampleGrabber
                nullObject = Create("C1F400A4-3F08-11d3-9F0B-006008039E37");        // NullRenderer
                var graph = (IFilterGraph)graphObject;
                var builder = (ICaptureGraphBuilder2)builderObject;
                Check(builder.SetFiltergraph(graph), "set up the capture");
                // Casting asks the object for its filter interface; DirectShow needs exactly that pointer
                var sourceFilter = (IBaseFilter)source;
                var grabberFilter = (IBaseFilter)grabberObject;
                var endFilter = (IBaseFilter)nullObject;
                Check(graph.AddFilter(sourceFilter, "source"), "add the device");
                Check(graph.AddFilter(grabberFilter, "grabber"), "add the frame reader");
                Check(graph.AddFilter(endFilter, "null"), "add the end of the capture");

                Guid capture = new Guid("fb6c4281-0353-11d1-905f-0000c0cc16ba");    // PIN_CATEGORY_CAPTURE
                Guid video = new Guid("73646976-0000-0010-8000-00AA00389B71");      // MEDIATYPE_Video
                Guid yuy2Type = new Guid("32595559-0000-0010-8000-00AA00389B71");
                Guid rgbType = new Guid("e436eb7d-524f-11ce-9f53-0020af0ba770");
                ChooseMode(builder, sourceFilter, capture, video, yuy2Type);

                var sampleGrabber = (ISampleGrabber)grabberObject;
                int result = -1;
                foreach (Guid subtype in new[] { yuy2Type, rgbType })
                {
                    var wanted = new MediaType { majorType = video, subType = subtype };
                    Check(sampleGrabber.SetMediaType(wanted), "set the picture format");
                    result = builder.RenderStream(ref capture, ref video, source, grabberFilter, endFilter);
                    if (result >= 0) { yuy2 = subtype == yuy2Type; break; }
                }
                Check(result, "start the video (is it in use by a program that does not share it?)");

                var connected = new MediaType();
                Check(sampleGrabber.GetConnectedMediaType(connected), "read the picture format");
                if (connected.formatPtr == IntPtr.Zero || connected.formatSize < 60)
                    throw new InvalidOperationException("unknown picture format");
                width = Marshal.ReadInt32(connected.formatPtr, 52);
                int signedHeight = Marshal.ReadInt32(connected.formatPtr, 56);
                height = Math.Abs(signedHeight);
                bottomUp = !yuy2 && signedHeight > 0;
                Marshal.FreeCoTaskMem(connected.formatPtr);

                Check(sampleGrabber.SetOneShot(false), "set up the frame reader");
                Check(sampleGrabber.SetCallback(grabber, 1), "set up the frame reader");
                control = (IMediaControl)graphObject;
                Check(control.Run(), "start the capture");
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
                if (control != null) control.Stop();
                foreach (object item in new[] { nullObject, grabberObject, source, builderObject, graphObject })
                    if (item != null && Marshal.IsComObject(item)) Marshal.ReleaseComObject(item);
            }
        }

        // Picks a 1920x1080 YUY2 mode if the device has one (a 4K mode would only cost time)
        private static void ChooseMode(ICaptureGraphBuilder2 builder, IBaseFilter source, Guid capture, Guid video, Guid yuy2Type)
        {
            object found;
            Guid configId = typeof(IAMStreamConfig).GUID;
            if (builder.FindInterface(ref capture, ref video, source, ref configId, out found) < 0 || found == null) return;
            var config = (IAMStreamConfig)found;
            int count, size;
            if (config.GetNumberOfCapabilities(out count, out size) < 0) return;
            IntPtr limits = Marshal.AllocCoTaskMem(size);
            try
            {
                for (int i = 0; i < count; i++)
                {
                    IntPtr pointer;
                    if (config.GetStreamCaps(i, out pointer, limits) < 0) continue;
                    var type = (MediaType)Marshal.PtrToStructure(pointer, typeof(MediaType));
                    bool fits = type.subType == yuy2Type && type.formatPtr != IntPtr.Zero && type.formatSize >= 60
                        && Marshal.ReadInt32(type.formatPtr, 52) == 1920 && Math.Abs(Marshal.ReadInt32(type.formatPtr, 56)) == 1080;
                    if (fits) config.SetFormat(pointer);
                    if (type.formatPtr != IntPtr.Zero) Marshal.FreeCoTaskMem(type.formatPtr);
                    Marshal.FreeCoTaskMem(pointer);
                    if (fits) break;
                }
            }
            finally { Marshal.FreeCoTaskMem(limits); }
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

            public int SampleCB(double time, IntPtr sample) { return 0; }

            public int BufferCB(double time, IntPtr buffer, int length)
            {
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
