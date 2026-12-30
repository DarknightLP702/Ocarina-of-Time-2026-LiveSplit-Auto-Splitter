// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;

namespace OoT26
{
    // Capture cards and the OBS Virtual Camera, read by CaptureDevice (src\capture-helper, built in). A device that
    // cannot be opened is tried again every 10 s; after three checks without a picture it is closed. Opening a card can
    // disturb other programs that show it, so one that stops again and again is opened less and less often
    public sealed class DeviceCapture : IDisposable
    {
        private readonly ILog log;
        private CaptureDevice deviceOpen;
        private DateTime nextDeviceTry = DateTime.MinValue;
        private DateTime openedAt;
        private int deviceMisses;
        private int stallWait;   // seconds until a device that stopped is opened again
        private Lookup lookup;   // of the open device

        private sealed class Lookup { public volatile Connection Found; }

        public DeviceCapture(ILog log)
        {
            this.log = log;
        }

        // Why the device is not used (of the last attempt)
        public string Note { get; private set; }

        // It has delivered pictures since region.txt was read
        public bool Worked { get; private set; }

        // The open device, null = none
        public CaptureDevice Device { get { return deviceOpen; } }

        public string Name { get { return deviceOpen == null ? "" : deviceOpen.Name; } }

        // What to do about the connection of the open device, null = nothing
        public string Point { get { return lookup == null || lookup.Found == null ? null : lookup.Found.Point; } }

        // Writes how the card is connected. In a thread of its own: Windows may take its time
        private void LookUpConnection()
        {
            var own = lookup = new Lookup();
            string name = deviceOpen.Name, path = deviceOpen.DevicePath;
            ThreadPool.QueueUserWorkItem(unused =>
            {
                try
                {
                    Connection found = Connection.Find(name, path);
                    if (found == null) return;
                    log.Write(found.Line);
                    own.Found = found;
                }
                catch (Exception) { }   // an error in this thread would end LiveSplit
            });
        }

        // region.txt has changed: open the device again, without waiting
        public void Reset()
        {
            Close();
            nextDeviceTry = DateTime.MinValue;
            stallWait = 0;
            Worked = false;
        }

        private void Close()
        {
            if (deviceOpen != null) deviceOpen.Dispose();
            deviceOpen = null;
            lookup = null;
            deviceMisses = 0;
        }

        public void Dispose()
        {
            Close();
        }

        // names: the "device:" lines. ownFallback: region.txt has an area or window of the user's own
        public Bitmap Grab(IList<string> names, bool ownFallback)
        {
            if (deviceOpen == null)
            {
                if (DateTime.UtcNow < nextDeviceTry) return null;
                nextDeviceTry = DateTime.UtcNow.AddSeconds(Math.Max(10, stallWait));
                var reasons = new List<string>();
                // "auto" stands for every capture card that is found
                var tries = new List<string>();
                var cards = new List<string>();   // those found by "auto"
                foreach (string wanted in names)
                {
                    if (!wanted.Equals("auto", StringComparison.OrdinalIgnoreCase))
                    {
                        if (!tries.Contains(wanted)) tries.Add(wanted);
                        continue;
                    }
                    // The OBS Virtual Camera counts when region.txt has no area or window of the user's own to fall
                    // back to: none at all, or still the example area. An own area or window is the user's
                    // choice and wins. The camera is left out while it is not started in OBS
                    string[] foundCards = CaptureDevice.AutoDevices(!ownFallback);
                    foreach (string card in foundCards)
                    {
                        cards.Add(card);
                        if (!tries.Contains(card)) tries.Add(card);
                    }
                    if (foundCards.Length == 0)
                    {
                        string[] all = CaptureDevice.Devices();
                        reasons.Add("no capture card found, video devices of this PC: "
                            + (all.Length == 0 ? "none" : string.Join(", ", all)));
                    }
                }
                Bitmap early = null;
                foreach (string name in tries)
                {
                    try
                    {
                        deviceOpen = CaptureDevice.Open(name);
                    }
                    catch (InvalidOperationException e)   // the reasons of Open itself
                    {
                        reasons.Add("\"" + name + "\": " + e.Message);
                        continue;
                    }
                    catch (Exception e)
                    {
                        reasons.Add("\"" + name + "\": " + e.GetType().Name);
                        continue;
                    }
                    // A card found by itself must also show something, otherwise the next one is tried
                    if (cards.Contains(name))
                    {
                        for (int attempt = 0; attempt < 3 && early == null; attempt++) early = deviceOpen.Grab();
                        if (early == null)
                        {
                            Close();
                            reasons.Add("\"" + name + "\": delivers no picture");
                            continue;
                        }
                    }
                    log.Write("Capture device opened: " + deviceOpen.Name + ", " + deviceOpen.Info);
                    // Otherwise nobody learns why a card is not used while the next one or the OBS Virtual Camera works
                    if (reasons.Count > 0) log.Write("Tried before it without success: " + string.Join("; ", reasons.ToArray()));
                    if (cards.Count > 1)
                        log.Write("Capture cards found: " + string.Join(", ", cards.ToArray())
                            + " (to use another one, write \"device: part of its name\" into region.txt)");
                    LookUpConnection();
                    break;
                }
                if (deviceOpen == null)
                {
                    Note = "Capture device not available (" + string.Join("; ", reasons.ToArray()) + ")";
                    return null;
                }
                openedAt = DateTime.UtcNow;
                if (early != null)
                {
                    Worked = true;
                    return early;
                }
            }
            Bitmap picture = deviceOpen.Grab();
            if (picture != null)
            {
                deviceMisses = 0;
                Worked = true;
                return picture;
            }
            // No picture for a second, three times in a row: close and open again later. At once if it worked for two
            // minutes, otherwise after 10, 20 and then 40 s
            Note = "The capture device delivers no picture";
            if (++deviceMisses < 3) return null;
            stallWait = DateTime.UtcNow - openedAt > TimeSpan.FromMinutes(2) ? 0 : Math.Min(40, Math.Max(10, stallWait * 2));
            nextDeviceTry = DateTime.UtcNow.AddSeconds(stallWait);
            log.Write("Capture device stopped: " + deviceOpen.Delivery + ". Opened again "
                + (stallWait == 0 ? "now" : "in " + stallWait + " s"));
            Close();
            return null;
        }
    }
}
