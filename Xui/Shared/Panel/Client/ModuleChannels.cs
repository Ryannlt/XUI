using System;
using System.Collections.Generic;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.Client
{
    // Which module speaks on which channel, as XUI's server lists them, so one mod can't replace another's tab or XUI's with a page in its name.
    public sealed class ModuleChannels
    {
        private readonly Dictionary<uint, string> _keys = new();

        // False when the channel was already known.
        public bool TryLearn(uint id, string key) => _keys.TryAdd(id, key);

        // A client hears its own channel and the ones it asked for, so any other id is XUI's own.
        public string OwnerOf(uint id) => _keys.TryGetValue(id, out string key) ? key : SharedPlaces.Host;

        public bool MaySend(uint id, PanelPage page) => string.Equals(page.Module, OwnerOf(id), StringComparison.OrdinalIgnoreCase);
    }
}
