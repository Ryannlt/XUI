using System;
using System.Collections.Generic;

namespace Xui.Shared.Panel.Client
{
    // Changes waiting for Apply on a tab that draws itself, by name, as the panel keeps them for module pages.
    // An Apply takes them out, and the ones the server refuses are put back.
    public sealed class StagedChanges
    {
        private readonly Dictionary<string, string> _changes = new(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyDictionary<string, string> All => _changes;

        public int Count => _changes.Count;

        public void Set(string name, string value) => _changes[name] = value;

        public void Remove(string name) => _changes.Remove(name);

        public void Clear() => _changes.Clear();

        public List<KeyValuePair<string, string>> Take()
        {
            var taken = new List<KeyValuePair<string, string>>(_changes);
            _changes.Clear();
            return taken;
        }

        // A change made again while the answer was on its way is newer, so it stays.
        public void PutBack(IEnumerable<KeyValuePair<string, string>> taken)
        {
            foreach (KeyValuePair<string, string> change in taken) _changes.TryAdd(change.Key, change.Value);
        }

        // An Apply of several changes can be refused for one of them, so the ones the server has by now are dropped when its next page comes.
        public void Settle(Func<string, string, bool> isCurrent)
        {
            foreach (KeyValuePair<string, string> change in new List<KeyValuePair<string, string>>(_changes))
            {
                if (isCurrent(change.Key, change.Value)) _changes.Remove(change.Key);
            }
        }
    }
}
