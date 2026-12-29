// Copyright (c) 2026 ui_2506.
// Licensed under the ui_2506 Non-Commercial License.
// See LICENSE.md in the repository root for full license terms.

using System.ComponentModel;

namespace AntiSLCrush
{
    public sealed class Config
    {
        [Description("Write additional messages to the log.")]
        public bool Debug { get; set; } = true;

        [Description("How long an IP address is banned for data that a real client never sends, in seconds. 0 disables these bans, the data is still rejected.")]
        public int AttackBanSeconds { get; set; } = 180;

        [Description("How long an IP address is banned for data of an unknown connection, in seconds. This can also happen to normal players, so keep it short. 0 disables these bans.")]
        public int UnknownConnectionBanSeconds { get; set; } = 10;

        public static Config Instance { get; private set; }
        public Config() => Instance = this;
    }
}
