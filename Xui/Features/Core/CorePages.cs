using System;
using System.Collections.Generic;
using Xui.Features.Modules;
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

        private readonly PlayerRegistry _players;
        private readonly AccessGate _gate;
        private readonly CoreAccess _access;
        private readonly PanelPage _commands;
        private readonly RoundChoices _choices;
        private readonly ModuleRegistry _modules;
        private readonly Dictionary<string, EntryCover> _covers = new();

        public CorePages(ModContext context, CoreAccess access, ModuleRegistry modules)
        {
            _modules = modules;
            _players = context.Players;
            _gate = context.Access;
            _access = access;
            _choices = new RoundChoices(context.Round, context.Players);
            PlayersTab = new PlayersPages(context.Players, access);
            PanelCodec.TryRead(CommandsCatalog.PageJson, out _commands);
            foreach (EntryCover cover in CommandsCatalog.Covers()) _covers[Key(cover.Category, cover.Label)] = cover;
        }

        public PlayersPages PlayersTab { get; }

        // A list, not an iterator: a yield in an IEnumerable method fails the build's code security scan.
        public List<PanelPage> For(int playerId)
        {
            _choices.Apply(_commands);
            var pages = new List<PanelPage> { _gate.IsAdmin(playerId) ? AllCommands() : CommandsFor(playerId) };
            pages.AddRange(PlayersTab.For(playerId));
            return pages;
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
            if (page.Groups.Count == 0) return NoCommands();

            page.Players = PlayerList(player => _access.MayTarget(playerId, player.PlayerId));
            return page;
        }

        // A mod may still have a command for this player, and its Player options need names to pick from, so those come along with no side or class.
        private PanelPage NoCommands()
        {
            PanelPage denied = PanelPages.Denied(Module, _commands.Tab, _commands.Icon, _commands.Order);
            if (_modules.Modules.Count == 0) return denied;

            foreach (IPlayer player in _players.All) denied.Players.Add(new PanelPlayer { Id = player.PlayerId, Name = player.Name, Tag = player.RegimentTag });
            return denied;
        }

        private bool MayUse(int playerId, string category, PanelEntry entry) =>
            _covers.TryGetValue(Key(category, entry.Label), out EntryCover cover) && _access.MayUse(playerId, cover);

        private List<PanelPlayer> PlayerList(Predicate<IPlayer> shown)
        {
            var list = new List<PanelPlayer>();
            foreach (IPlayer player in _players.All)
            {
                if (shown(player)) list.Add(PlayerRow.Describe(player));
            }
            return list;
        }

        private static string Key(string category, string label) => category + "\n" + label;
    }
}
