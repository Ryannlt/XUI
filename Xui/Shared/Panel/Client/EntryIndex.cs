using System.Collections.Generic;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.Client
{
    // Names every entry on a page, children included, so picks, folds and typed values survive the page being sent again.
    // A top-level entry goes by its group and its id, or its label without one, which stay while its settings change: the Settings page repeats labels such as "Line distance" in each drill's group.
    // A child goes by its place under its parent, since a drill's label changes when it is edited.
    public sealed class EntryIndex
    {
        private const string Separator = "/";

        private readonly Dictionary<PanelEntry, string> _keys = new();
        private readonly Dictionary<string, PanelEntry> _entries = new();
        private readonly Dictionary<PanelEntry, PanelEntry> _parents = new();
        private readonly List<PanelEntry> _order = new();

        private EntryIndex(PanelPage page)
        {
            Page = page;
        }

        public PanelPage Page { get; }

        public static EntryIndex Of(PanelPage page)
        {
            var index = new EntryIndex(page);
            if (page == null) return index;

            foreach (PanelGroup group in page.Groups)
            {
                foreach (PanelEntry entry in group.Entries) index.Add(entry, null, group.Name + Separator + NameOf(entry));
            }
            return index;
        }

        public static string NameOf(PanelEntry entry) => entry.Id.Length > 0 ? entry.Id : entry.Label;

        public string KeyOf(PanelEntry entry) => _keys.TryGetValue(entry, out string key) ? key : entry.Label;

        public PanelEntry Find(string key) => _entries.TryGetValue(key, out PanelEntry entry) ? entry : null;

        // An entry's place in the list as drawn, for following an item whose label its own save changed.
        public int PlaceOf(string key) => _entries.TryGetValue(key, out PanelEntry entry) ? _order.IndexOf(entry) : -1;

        public string KeyAt(int place) => place >= 0 && place < _order.Count ? KeyOf(_order[place]) : string.Empty;

        public PanelEntry ParentOf(PanelEntry entry) => _parents.TryGetValue(entry, out PanelEntry parent) ? parent : null;

        // A stored item the server holds (a program, its drills, a "+" row), not a command run again with the same values.
        public bool IsStoredItem(PanelEntry entry) => entry.Kind == EntryKinds.Add || entry.Children.Count > 0 || _parents.ContainsKey(entry);

        private void Add(PanelEntry entry, PanelEntry parent, string key)
        {
            if (_entries.ContainsKey(key)) return;

            _keys[entry] = key;
            _entries[key] = entry;
            _order.Add(entry);
            if (parent != null) _parents[entry] = parent;
            for (int i = 0; i < entry.Children.Count; i++) Add(entry.Children[i], entry, key + Separator + i);
        }
    }
}
