using System.Collections.Generic;
using Xui.Shared.Panel;
using Xui.Shared.Access;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;

namespace Xui.Features.Core
{
    // XUI's own tabs, built per player like any module's pages, so one renderer draws everything.
    // A group member gets the Commands entries their group may use, with only the players they may act on; a tab with nothing for them is denied and the panel hides it.
    public sealed class CorePages : IPageSource
    {
        public const string Module = "xui";
        private const string PlayersTab = "Players";
        private const string PlayersIcon = "P";
        private const int PlayersOrder = 2;

        private readonly PlayerRegistry _players;
        private readonly AccessGate _gate;
        private readonly CoreAccess _access;
        private readonly PanelPage _commands;
        private readonly Dictionary<string, EntryCover> _covers = new();

        public CorePages(PlayerRegistry players, AccessGate gate, CoreAccess access)
        {
            _players = players;
            _gate = gate;
            _access = access;
            PanelCodec.TryRead(CommandsCatalog.PageJson, out _commands);
            foreach (EntryCover cover in CommandsCatalog.Covers()) _covers[Key(cover.Category, cover.Label)] = cover;
        }

        // A list, not an iterator: a yield in an IEnumerable method fails the build's code security scan.
        public List<PanelPage> For(int playerId)
        {
            bool admin = _gate.IsAdmin(playerId);
            return new List<PanelPage>
            {
                admin ? AllCommands() : CommandsFor(playerId),
                admin ? Players() : PanelPages.Denied(Module, PlayersTab, PlayersIcon, PlayersOrder),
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

        private PanelPage AllCommands()
        {
            _commands.Players = PlayerList(player => true);
            return _commands;
        }

        private PanelPage CommandsFor(int playerId)
        {
            PanelPage page = PanelPages.Header(_commands);
            foreach (PanelGroup group in _commands.Groups)
            {
                var allowed = new PanelGroup { Name = group.Name };
                allowed.Entries.AddRange(group.Entries.FindAll(entry => MayUse(playerId, group.Name, entry)));
                if (allowed.Entries.Count > 0) page.Groups.Add(allowed);
            }
            if (page.Groups.Count == 0) return PanelPages.Denied(Module, _commands.Tab, _commands.Icon, _commands.Order);

            page.Players = PlayerList(player => _access.MayTarget(playerId, player.PlayerId));
            return page;
        }

        private bool MayUse(int playerId, string category, PanelEntry entry) =>
            _covers.TryGetValue(Key(category, entry.Label), out EntryCover cover) && _access.MayUse(playerId, cover);

        private List<PanelPlayer> PlayerList(System.Predicate<IPlayer> shown)
        {
            var list = new List<PanelPlayer>();
            foreach (IPlayer player in _players.All)
            {
                if (shown(player)) list.Add(PlayerRow.Describe(player));
            }
            return list;
        }

        private static string Key(string category, string label) => category + "\n" + label;

        private static void AddGroup(PanelPage page, string side, IReadOnlyList<IPlayer> players)
        {
            if (players.Count == 0) return;

            var group = new PanelGroup { Name = $"{side} ({players.Count})" };
            foreach (IPlayer player in players) group.Entries.Add(PlayerRow.Entry(player));
            page.Groups.Add(group);
        }
    }
}
