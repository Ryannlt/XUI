using System;
using System.Collections.Generic;
using Xui.Shared.Panel.Client;
using Xui.Shared.Storage;

namespace Xui.Features.Panel
{
    // The settings or commands a player marked, pinned in a Favorites pill at the top of their tab (Ryan, 2026-12-03).
    // Kept on the player's own machine in PlayerPrefs (mod-storage-rule); Settings and Commands keep separate lists.
    public sealed class FavoriteList : IFavorites
    {
        private const char Separator = '\n';

        private readonly ISettingsStore _store;
        private readonly string _name;
        private readonly HashSet<string> _keys = new(StringComparer.Ordinal);

        public FavoriteList(ISettingsStore store, string name)
        {
            _store = store;
            _name = name;
            store.Read(name, Load);
        }

        public int Count => _keys.Count;

        public bool Has(string key) => key != null && _keys.Contains(key);

        public void Toggle(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (!_keys.Remove(key)) _keys.Add(key);

            var sorted = new List<string>(_keys);
            sorted.Sort(StringComparer.Ordinal);
            _store.Write(_name, string.Join(Separator.ToString(), sorted));
        }

        private void Load(string text)
        {
            if (string.IsNullOrEmpty(text)) return;

            foreach (string key in text.Split(Separator))
            {
                if (key.Trim().Length > 0) _keys.Add(key.Trim());
            }
        }
    }
}
