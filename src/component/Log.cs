// OoT26 Autosplitter component
// Copyright (c) 2026 Marc. SPDX-License-Identifier: GPL-3.0-only

namespace OoT26
{
    // Where messages go. The rule logic never writes files itself.
    public interface ILog
    {
        void Write(string text);
    }
}
