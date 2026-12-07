using System.Collections.Generic;

namespace Xui.Features.Maps
{
    // Nothing else from the file is ever kept, so passwords, webhooks and mod variables can't reach a page or a log.
    public sealed class MapRotation
    {
        // 1-based, as mapRotation and the P menu count.
        public int Number { get; set; }

        public string Map { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string Mode { get; set; } = string.Empty;

        public string Attacking { get; set; } = string.Empty;

        public string Defending { get; set; } = string.Empty;

        // Empty when the config never set it; -1 means no round clock.
        public string RoundMinutes { get; set; } = string.Empty;

        public string Weather { get; set; } = string.Empty;

        public string GameType { get; set; } = string.Empty;

        public List<string> Mods { get; } = new();
    }
}
