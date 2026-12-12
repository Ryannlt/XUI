using System;
using System.Collections.Generic;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.Client
{
    // One top tab of the panel: a module's tab with its pages, as the server last sent them.
    public sealed class PanelTab
    {
        public PanelTab(string module, string name)
        {
            Module = module;
            Name = name;
        }

        public string Module { get; }
        public string Name { get; }
        public string Icon { get; set; } = string.Empty;
        public int Order { get; set; }
        public bool Denied { get; set; }
        public List<PanelPage> Pages { get; } = new();

        public string Key => KeyOf(Module, Name);

        public bool HasPageSections => Pages.Count > 1;

        public static string KeyOf(string module, string tab) => $"{module}|{tab}";

        public PanelPage PageAt(int index) => Pages.Count == 0 ? null : Pages[Math.Max(0, Math.Min(index, Pages.Count - 1))];

        // Pages arrive one per message and in any order; a slot not yet filled stays null until its page comes.
        public void Put(PanelPage page)
        {
            while (Pages.Count < page.PageCount) Pages.Add(null);
            while (Pages.Count > page.PageCount) Pages.RemoveAt(Pages.Count - 1);
            Pages[Math.Max(0, Math.Min(page.PageIndex, Pages.Count - 1))] = page;
        }

        public bool IsReady => !Denied && Pages.Count > 0 && !Pages.Contains(null);
    }

    // Every tab the server has described to this player.
    public sealed class PanelBook
    {
        private readonly Dictionary<string, PanelTab> _tabs = new();
        private readonly SharedPlaces _places = new();

        private readonly Dictionary<string, ModuleManifest> _manifests = new(StringComparer.OrdinalIgnoreCase);

        // XUI's tabs with the mods' groups in them, drawn in place of the plain ones.
        private readonly Dictionary<string, PanelTab> _merged = new();

        public bool HasAnswer { get; private set; }

        public void Accept(PanelPage page)
        {
            HasAnswer = true;
            if (SharedPlaces.IsPlaced(page))
            {
                _places.Accept(page);
                foreach (PanelTab own in _tabs.Values) MergeMods(own);
                return;
            }

            string key = PanelTab.KeyOf(page.Module, page.Tab);
            if (!_tabs.TryGetValue(key, out PanelTab tab)) _tabs[key] = tab = new PanelTab(page.Module, page.Tab);

            tab.Icon = page.Icon;
            tab.Order = page.Order;
            tab.Denied = page.Denied;
            if (!page.Denied) tab.Put(page);
            if (page.Module == SharedPlaces.Host && page.Tab == SharedPlaces.CommandsTab) _places.Players = page.Players;
            MergeMods(tab);
        }

        // The page a mod's entry in one of XUI's tabs came on; null for any other entry.
        public PanelPage PageOf(PanelEntry entry) => _places.PageOf(entry);

        public bool IsMod(PanelGroup group) => _places.IsMod(group);

        // What a module said about itself, by its key; null for one that said nothing.
        public ModuleManifest ManifestOf(string module) => _manifests.TryGetValue(module, out ModuleManifest manifest) ? manifest : null;

        public void Learn(string module, ModuleManifest manifest) => _manifests[module] = manifest;

        // Merged once per page that arrives, since the presenter tells a new page from an old one by its object.
        private void MergeMods(PanelTab own)
        {
            if (SharedPlaces.TakesMods(own)) _merged[own.Key] = _places.Merge(own);
        }

        // XUI's own tabs first, then each module's by its order.
        public List<PanelTab> Visible()
        {
            var visible = new List<PanelTab>();
            foreach (PanelTab own in _tabs.Values)
            {
                PanelTab tab = _merged.TryGetValue(own.Key, out PanelTab merged) ? merged : own;
                if (tab.IsReady) visible.Add(tab);
            }
            visible.Sort(Compare);
            return visible;
        }

        public void Clear()
        {
            _tabs.Clear();
            _merged.Clear();
            _places.Clear();
            HasAnswer = false;
        }

        private static int Compare(PanelTab a, PanelTab b)
        {
            int byModule = ModuleRank(a).CompareTo(ModuleRank(b));
            if (byModule != 0) return byModule;
            int byName = string.CompareOrdinal(a.Module, b.Module);
            return byName != 0 ? byName : a.Order.CompareTo(b.Order);
        }

        private static int ModuleRank(PanelTab tab) => tab.Module == SharedPlaces.Host ? 0 : 1;
    }
}
