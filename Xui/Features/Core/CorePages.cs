using System.Collections.Generic;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;

namespace Xui.Features.Core
{
    // XUI's own tabs, built per player like any module's pages, so one renderer draws everything.
    // Phase 1 shows them to admins only; a player who isn't one gets the tabs denied and the panel shows its Locked view.
    public sealed class CorePages
    {
        public const string Module = "xui";
        private const string PlayersTab = "Players";
        private const string PlayersIcon = "P";
        private const int PlayersOrder = 2;

        private readonly PlayerRegistry _players;
        private readonly AdminRegistry _admins;
        private readonly PanelPage _commands;

        public CorePages(PlayerRegistry players, AdminRegistry admins)
        {
            _players = players;
            _admins = admins;
            PanelCodec.TryRead(CommandsCatalog.PageJson, out _commands);
        }

        // A list, not an iterator: a yield in an IEnumerable method fails the build's code security scan.
        public List<PanelPage> For(int playerId)
        {
            bool admin = _admins.IsAdmin(playerId);
            return new List<PanelPage>
            {
                admin ? Commands() : Denied(_commands.Tab, _commands.Icon, _commands.Order),
                admin ? Players() : Denied(PlayersTab, PlayersIcon, PlayersOrder),
            };
        }

        public PanelPage Players()
        {
            var page = new PanelPage { Module = Module, Tab = PlayersTab, Icon = PlayersIcon, Order = PlayersOrder, Empty = "Nobody is on the server." };
            AddGroup(page, "Attacking", _players.Attacking);
            AddGroup(page, "Defending", _players.Defending);
            AddGroup(page, "Spectating", _players.Spectating);
            return page;
        }

        private PanelPage Commands()
        {
            _commands.Players = PlayerList();
            return _commands;
        }

        private static PanelPage Denied(string tab, string icon, int order) =>
            new() { Module = Module, Tab = tab, Icon = icon, Order = order, Denied = true };

        private List<PanelPlayer> PlayerList()
        {
            var list = new List<PanelPlayer>();
            foreach (IPlayer player in _players.All) list.Add(PlayerRow.Describe(player));
            return list;
        }

        private static void AddGroup(PanelPage page, string side, IReadOnlyList<IPlayer> players)
        {
            if (players.Count == 0) return;

            var group = new PanelGroup { Name = $"{side} ({players.Count})" };
            foreach (IPlayer player in players) group.Entries.Add(PlayerRow.Entry(player));
            page.Groups.Add(group);
        }
    }
}
