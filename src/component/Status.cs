// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

namespace OoT26
{
    public enum SplitKind { ByHand, Shipped, Own }

    public enum StatusKind { Waiting, Ready, Attention, Off }

    // What the settings page shows about the autosplitter. Made once per second and never changed afterwards, so the
    // window and the check thread can share it
    public sealed class Status
    {
        public StatusKind Kind = StatusKind.Waiting;
        public string Title = "Starting ...";
        public string[] Points = new string[0];   // what to look at
        public bool NoData;                      // the data folder has to be chosen first
        public bool StartByRule;                 // the timer starts at the entrance of the dungeon
        public string Picture = "", Rules = "", Language = "", Split = "";   // "" = not known yet
        public string[] Splits = new string[0];  // the names of the loaded splits, for the tab "My splits"
        public SplitKind[] Kinds = new SplitKind[0];
        public string RuleFile = "";             // the one in use, for a problem report
    }
}
