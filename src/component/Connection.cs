// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace OoT26
{
    public enum DeviceNumber { LinkSpeed, LinkWidth, MostWidth, Address }

    // What Windows knows about its devices, "" or -1 = no answer
    public interface IDeviceTree
    {
        string[] Cameras();                        // ids of the cameras and video devices that are there
        string Name(string id);
        string Parent(string id);
        int Number(string id, DeviceNumber what);
        int[] Port(string hub, int port);          // { flags of the speed, flags of the port }
    }

    // How a capture card is connected: PCIe link, or USB port type and speed (as tools\capture\connections.ps1).
    // Only asks Windows: no card is opened, nothing is changed. The line has no serial number and no device path
    public sealed class Connection
    {
        public const string SlowPoint = "The capture card runs only with USB 2: use another port or cable";

        public static IDeviceTree Tree = new WindowsDevices();   // tests put their own here

        public string Line;    // for the log
        public string Point;   // for the settings page, null = nothing to do

        // name: as DirectShow shows the device. path: its DirectShow name, "" = not known. null = nothing to say
        public static Connection Find(string name, string path)
        {
            try
            {
                string id = IdOf(path);
                if (id != "")
                {
                    Connection byPath = Of(id);
                    if (byPath != null) return byPath;
                }
                // By the name: only when all devices with this name say the same
                Connection found = null;
                foreach (string camera in Tree.Cameras())
                {
                    if (!string.Equals(Tree.Name(camera), name, StringComparison.OrdinalIgnoreCase)) continue;
                    Connection one = Of(camera);
                    if (one == null) continue;
                    if (found != null && found.Line != one.Line) return null;
                    found = one;
                }
                return found;
            }
            catch (Exception) { return null; }   // only a line of the log: never worth a problem
        }

        // "@device:pnp:\\?\usb#vid_1&pid_2#3&4#{...}\global" is the device "usb\vid_1&pid_2\3&4"
        private static string IdOf(string path)
        {
            int start = (path ?? "").IndexOf(@"\\?\", StringComparison.Ordinal);
            if (start < 0) return "";
            string[] parts = path.Substring(start + 4).Split('#');
            return parts.Length < 4 ? "" : parts[0] + "\\" + parts[1] + "\\" + parts[2];
        }

        private static bool Is(string id, string start)
        {
            return id.StartsWith(start, StringComparison.OrdinalIgnoreCase);
        }

        private static Connection Of(string id)
        {
            // Some cards have a device of their own below the one in the slot or at the port
            for (int n = 0; n < 4 && id != "" && !Is(id, @"PCI\") && !Is(id, @"USB\"); n++) id = Tree.Parent(id);
            if (Is(id, @"PCI\")) return Pcie(id);
            return Is(id, @"USB\") ? Usb(id) : null;   // for example a virtual camera
        }

        private static Connection Pcie(string id)
        {
            int speed = Tree.Number(id, DeviceNumber.LinkSpeed), width = Tree.Number(id, DeviceNumber.LinkWidth),
                most = Tree.Number(id, DeviceNumber.MostWidth);
            string link = speed > 0 && width > 0 && most > 0 ? ", generation " + speed + ", x" + width + " of x" + most : "";
            return new Connection { Line = "Capture card connection: PCIe" + link };
        }

        private static Connection Usb(string id)
        {
            // A part of a device with several functions
            if (id.IndexOf("&MI_", StringComparison.OrdinalIgnoreCase) >= 0) id = Tree.Parent(id);
            string hub = Tree.Parent(id);
            if (hub == "") return null;
            int[] flags = Tree.Port(hub, Tree.Number(id, DeviceNumber.Address));
            int speed = flags[0], port = flags[1];
            // Speed: 1 = runs with 5 Gbit/s or more, 2 = the device can, 4 = runs with 10 Gbit/s or more
            bool slow = speed >= 0 && (speed & 5) == 0 && (speed & 2) != 0;
            string runs = speed < 0 ? "speed unknown" : (speed & 4) != 0 ? "10 Gbit/s or more (USB 3)"
                : (speed & 1) != 0 ? "5 Gbit/s (USB 3)" : slow ? "only USB 2 although the card can do USB 3" : "USB 2";
            // The port type is what the maker of the PC entered: type A is never certain
            string type = hub.IndexOf("ROOT_HUB", StringComparison.OrdinalIgnoreCase) < 0 ? "behind a USB hub"
                : port < 0 ? "port type unknown" : (port & 8) != 0 ? "port type C" : "port not reported as type C";
            return new Connection { Line = "Capture card connection: USB, " + type + ", " + runs, Point = slow ? SlowPoint : null };
        }
    }

    public sealed class WindowsDevices : IDeviceTree
    {
        private const int Present = 0x100, OfClass = 0x200;
        private static readonly string[] classes = {
            "{ca3e7ab9-b4c3-4ae6-8251-579ef933890f}",     // Camera
            "{4d36e96c-e325-11ce-bfc1-08002be10318}",     // Media
            "{6bdd1fc6-810f-11d0-bec7-08002be2092f}" };   // Image

        [StructLayout(LayoutKind.Sequential)]
        private struct Key
        {
            public Guid Group;
            public int Number;

            public Key(string group, int number)
            {
                Group = new Guid(group);
                Number = number;
            }
        }

        private const string Device = "a45c254e-df1c-4efd-8020-67d146a850e0", Pci = "3ab22e31-8264-4b4e-9af5-a8d2d8e33e62";

        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern int CM_Get_Device_ID_List_SizeW(out int size, string filter, int flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern int CM_Get_Device_ID_ListW(string filter, [Out] char[] buffer, int size, int flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern int CM_Locate_DevNodeW(out int node, string id, int flags);
        [DllImport("cfgmgr32.dll")]
        private static extern int CM_Get_Parent(out int parent, int node, int flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern int CM_Get_Device_IDW(int node, [Out] char[] buffer, int size, int flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern int CM_Get_DevNode_PropertyW(int node, ref Key key, out int type, [Out] byte[] buffer, ref int size, int flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern int CM_Get_Device_Interface_List_SizeW(out int size, ref Guid group, string id, int flags);
        [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
        private static extern int CM_Get_Device_Interface_ListW(ref Guid group, string id, [Out] char[] buffer, int size, int flags);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFileW(string name, uint access, int share, IntPtr security, int how, int flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DeviceIoControl(SafeFileHandle handle, uint code, byte[] input, int inputSize, [Out] byte[] output,
            int outputSize, out int got, IntPtr overlapped);

        public string[] Cameras()
        {
            var all = new System.Collections.Generic.List<string>();
            foreach (string group in classes)
            {
                int size;
                if (CM_Get_Device_ID_List_SizeW(out size, group, Present | OfClass) != 0 || size < 2) continue;
                var buffer = new char[size];
                if (CM_Get_Device_ID_ListW(group, buffer, size, Present | OfClass) != 0) continue;
                all.AddRange(new string(buffer).Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries));
            }
            return all.ToArray();
        }

        private static byte[] Property(string id, Key key)
        {
            int node, type, size = 1024;
            var buffer = new byte[size];
            if (CM_Locate_DevNodeW(out node, id, 0) != 0 || CM_Get_DevNode_PropertyW(node, ref key, out type, buffer, ref size, 0) != 0)
                return null;
            Array.Resize(ref buffer, size);
            return buffer;
        }

        public string Name(string id)
        {
            byte[] name = Property(id, new Key(Device, 14)) ?? Property(id, new Key(Device, 2));   // friendly name, else description
            return name == null ? "" : Encoding.Unicode.GetString(name).TrimEnd('\0');
        }

        public string Parent(string id)
        {
            int node, parent;
            var buffer = new char[512];
            if (CM_Locate_DevNodeW(out node, id, 0) != 0 || CM_Get_Parent(out parent, node, 0) != 0
                || CM_Get_Device_IDW(parent, buffer, buffer.Length, 0) != 0) return "";
            return new string(buffer).Split('\0')[0];
        }

        public int Number(string id, DeviceNumber what)
        {
            byte[] value = Property(id, what == DeviceNumber.LinkSpeed ? new Key(Pci, 9) : what == DeviceNumber.LinkWidth ? new Key(Pci, 10)
                : what == DeviceNumber.MostWidth ? new Key(Pci, 12) : new Key(Device, 30));
            return value == null || value.Length < 4 ? -1 : BitConverter.ToInt32(value, 0);
        }

        // Asks the USB hub, not the card
        public int[] Port(string hub, int port)
        {
            var none = new[] { -1, -1 };
            var group = new Guid("f18a0e88-c30c-11d0-8815-00a0c906bed8");   // USB hubs
            int size;
            if (port < 0 || CM_Get_Device_Interface_List_SizeW(out size, ref group, hub, 0) != 0 || size < 2) return none;
            var buffer = new char[size];
            if (CM_Get_Device_Interface_ListW(ref group, hub, buffer, size, 0) != 0) return none;
            string path = new string(buffer).Split('\0')[0];
            if (path == "") return none;
            using (SafeFileHandle handle = CreateFileW(path, 0x40000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            {
                if (handle.IsInvalid) return none;
                // USB_NODE_CONNECTION_INFORMATION_EX_V2 and USB_PORT_CONNECTOR_PROPERTIES
                return new[] { Ask(handle, 0x22045C, new[] { port, 16, 4, 0 }, 16, 12), Ask(handle, 0x220458, new[] { port, 0, 0, 0 }, 18, 8) };
            }
        }

        private static int Ask(SafeFileHandle handle, uint code, int[] start, int size, int at)
        {
            var data = new byte[size];
            Buffer.BlockCopy(start, 0, data, 0, 16);
            int got;
            return DeviceIoControl(handle, code, data, size, data, size, out got, IntPtr.Zero) ? BitConverter.ToInt32(data, at) : -1;
        }
    }
}
