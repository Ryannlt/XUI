using System;
using System.Collections.Generic;

namespace Xui.Features.Modules
{
    // Which module holds which key. The first one to announce a key keeps it, since a key names tabs, grants and runs.
    public sealed class ModuleBook
    {
        // Grants start with the module's key, and these starts are XUI's own.
        private static readonly string[] Reserved = { "xui", "core", "settings", "admin" };

        private readonly Dictionary<string, uint> _ids = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _refused = new();

        public IReadOnlyDictionary<string, uint> Ids => _ids;

        // False when there is nothing new; problem is filled the first time a module is turned away, so the once-a-second search logs it once.
        public bool TryTake(string key, uint id, out string problem)
        {
            problem = string.Empty;
            if (_ids.TryGetValue(key, out uint holder) && holder == id) return false;

            string reason = ReasonToRefuse(key, holder);
            if (reason.Length > 0)
            {
                if (_refused.Add($"{key} {id}")) problem = $"The mod on channel {id} can't join as '{key}': {reason}";
                return false;
            }
            _ids[key] = id;
            return true;
        }

        private static string ReasonToRefuse(string key, uint holder)
        {
            if (holder != 0) return $"the mod on channel {holder} already has that key. One of the two has to change its key.";
            if (Array.Exists(Reserved, word => string.Equals(word, key, StringComparison.OrdinalIgnoreCase))) return "XUI keeps that key for itself.";

            foreach (char c in key)
            {
                if (!char.IsLetterOrDigit(c) && c != '_' && c != '-') return "a key is letters, digits, - and _ only.";
            }
            return string.Empty;
        }
    }
}
