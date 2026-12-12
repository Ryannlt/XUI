using System;
using System.Collections.Generic;
using System.Linq;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.Client
{
    // Pages of mods without a tab of their own (2.2), merged into XUI's Commands and Settings tabs as one group per mod after XUI's own.
    public sealed class SharedPlaces
    {
        public const string Host = "xui";
        public const string CommandsTab = "Commands";
        public const string SettingsTab = "Settings";
        public const string ModsSection = "Mods";

        // The Mods section's view, which XUI registers by this name.
        public const string ModSettingsLayout = "modsettings";

        // Server, Mods, Appearance.
        private const int ModsIndex = 1;

        private readonly Dictionary<string, PanelPage> _commands = new();
        private readonly Dictionary<string, PanelPage> _settings = new();
        private readonly Dictionary<PanelEntry, PanelPage> _pageOf = new();

        // Mod pages that came without players and pick from XUI's, which are newer each time XUI sends its own page.
        private readonly HashSet<PanelPage> _borrowers = new();

        // XUI sends these even to a player who may run none of its own commands.
        public List<PanelPlayer> Players { get; set; } = new();

        public static bool IsPlaced(PanelPage page) => page.Place == PagePlaces.Commands || page.Place == PagePlaces.Settings;

        public static bool TakesMods(PanelTab tab) => tab.Module == Host && (tab.Name == CommandsTab || tab.Name == SettingsTab);

        // A denied page, or one with nothing on it, takes the mod's group away again.
        public void Accept(PanelPage page)
        {
            Dictionary<string, PanelPage> pages = page.Place == PagePlaces.Commands ? _commands : _settings;
            if (page.Denied || page.Groups.Count == 0) pages.Remove(page.Module);
            else pages[page.Module] = page;
            DropOld();
            _borrowers.RemoveWhere(borrower => !_commands.ContainsValue(borrower) && !_settings.ContainsValue(borrower));
        }

        public void Clear()
        {
            _commands.Clear();
            _settings.Clear();
            _pageOf.Clear();
            _borrowers.Clear();
            Players = new List<PanelPlayer>();
        }

        // XUI's own tab with the mods' groups in it. A Commands tab XUI has nothing in still shows for a mod's.
        public PanelTab Merge(PanelTab own) => own.Name == CommandsTab ? WithCommands(own) : WithSettings(own);

        // The page a mod's entry came on, or null for an entry of XUI's or of a tab's own.
        public PanelPage PageOf(PanelEntry entry) => entry != null && _pageOf.TryGetValue(entry, out PanelPage page) ? page : null;

        public bool IsMod(PanelGroup group) => group.Entries.Count > 0 && PageOf(group.Entries[0]) != null;

        private PanelTab WithCommands(PanelTab own)
        {
            if (_commands.Count == 0) return own;

            PanelPage xui = own.IsReady ? own.PageAt(0) : new PanelPage { Players = Players };
            var merged = new PanelPage { Module = Host, Tab = CommandsTab, Page = xui.Page, Empty = xui.Empty, Players = xui.Players, Arenas = xui.Arenas };
            merged.Groups.AddRange(xui.Groups);
            AddMods(merged, _commands.Values);
            PanelTab tab = Like(own);
            tab.Put(merged);
            return tab;
        }

        private PanelTab WithSettings(PanelTab own)
        {
            if (_settings.Count == 0 || !own.IsReady) return own;

            var mods = new PanelPage { Module = Host, Tab = SettingsTab, Page = ModsSection, Layout = ModSettingsLayout, Staged = true };
            AddMods(mods, _settings.Values);
            PanelTab tab = Like(own);
            tab.Pages.AddRange(own.Pages);
            tab.Pages.Insert(Math.Min(ModsIndex, tab.Pages.Count), mods);
            return tab;
        }

        private static PanelTab Like(PanelTab own) => new(own.Module, own.Name) { Icon = own.Icon, Order = own.Order };

        // A mod's groups join into one named after the mod; a name already on the page gets the mod's key added, since a group is known by its name.
        private void AddMods(PanelPage merged, IEnumerable<PanelPage> pages)
        {
            foreach (PanelPage page in pages.OrderBy(p => p.Tab, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Module, StringComparer.Ordinal))
            {
                bool isTaken = merged.Groups.Exists(g => string.Equals(g.Name, page.Tab, StringComparison.OrdinalIgnoreCase));
                var group = new PanelGroup { Name = isTaken ? $"{page.Tab} ({page.Module})" : page.Tab };
                foreach (PanelGroup part in page.Groups) group.Entries.AddRange(part.Entries);
                foreach (PanelEntry entry in group.Entries) Own(entry, page);
                if (page.Players.Count == 0) _borrowers.Add(page);
                if (_borrowers.Contains(page)) page.Players = merged.Players;
                merged.Groups.Add(group);
            }
        }

        private void Own(PanelEntry entry, PanelPage page)
        {
            _pageOf[entry] = page;
            foreach (PanelEntry child in entry.Children) Own(child, page);
        }

        // Entries of a page that has been sent again since, or taken away.
        private void DropOld()
        {
            foreach (PanelEntry entry in new List<PanelEntry>(_pageOf.Keys))
            {
                PanelPage page = _pageOf[entry];
                Dictionary<string, PanelPage> pages = page.Place == PagePlaces.Commands ? _commands : _settings;
                if (!pages.TryGetValue(page.Module, out PanelPage now) || now != page) _pageOf.Remove(entry);
            }
        }
    }
}
