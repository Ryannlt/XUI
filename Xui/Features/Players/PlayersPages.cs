using System.Collections.Generic;
using Holdfast.Modding;
using Xui.Features.Core;
using Xui.Shared.Panel;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;

namespace Xui.Features.Players
{
    // Built per viewer, so each row carries only what that viewer may run on that player.
    // Everyone gets the list, so no row may ever carry a position.
    public sealed class PlayersPages : IPageSource
    {
        private const string Tab = "Players";
        private const string Icon = "P";
        private const int Order = 3;
        private const string SampleText = "hi";
        private const string BotMark = "BOT";

        private readonly PlayerRegistry _players;
        private readonly CoreAccess _access;
        private readonly List<RosterAction> _actions = RosterActions.All();

        public PlayersPages(PlayerRegistry players, CoreAccess access)
        {
            _players = players;
            _access = access;
        }

        public List<PanelPage> For(int viewerId)
        {
            var page = new PanelPage
            {
                Module = CorePages.Module, Tab = Tab, Icon = Icon, Order = Order, Layout = RosterData.Layout, Data = RosterCodec.Write(Data(viewerId)),
                Empty = "Nobody is on the server.",
            };
            return new List<PanelPage> { page };
        }

        private RosterData Data(int viewerId)
        {
            bool mayAct = _access.MayRunAny(viewerId);
            var data = new RosterData { Actions = mayAct ? _actions : new List<RosterAction>() };
            var sides = new[] { (_players.Attacking, PlayerSide.Attacking), (_players.Defending, PlayerSide.Defending), (_players.Spectating, PlayerSide.None) };
            foreach ((IReadOnlyList<IPlayer> players, PlayerSide side) in sides)
            {
                foreach (IPlayer player in players)
                {
                    RosterPlayer row = Describe(player, side);
                    if (mayAct) row.Allowed = AllowedOn(player, viewerId);
                    data.Players.Add(row);
                }
            }
            return data;
        }

        private static RosterPlayer Describe(IPlayer player, PlayerSide side) => new()
        {
            PlayerId = player.PlayerId, Name = PlayerName.WithoutTag(player.Name, player.RegimentTag), RegimentTag = player.RegimentTag?.Trim() ?? string.Empty, IsBot = player.IsBot,
            IsAlive = player.IsAlive, Spawn = player.Spawn, Side = side, Platform = player is Player human ? Mark(human.Platform) : BotMark,
        };

        private List<int> AllowedOn(IPlayer player, int viewerId)
        {
            var allowed = new List<int>();
            for (int i = 0; i < _actions.Count; i++)
            {
                if (Offers(_actions[i], player, viewerId)) allowed.Add(i);
            }
            return allowed;
        }

        // Warn, Kick and Ban open the Bans form, which refuses yourself.
        private bool Offers(RosterAction action, IPlayer player, int viewerId)
        {
            RosterTargets targets = player.IsBot ? RosterTargets.Bots : RosterTargets.Humans;
            if (action.Targets != RosterTargets.Everyone && action.Targets != targets) return false;
            if (action.Form.Length > 0 && player.PlayerId == viewerId) return false;
            return _access.Check(viewerId, action.For(player.PlayerId, SampleText)).IsAllowed;
        }

        private static string Mark(PlayerPlatform platform) => platform switch
        {
            PlayerPlatform.PSN => "PS",
            PlayerPlatform.Xbox => "XB",
            PlayerPlatform.None => "?",
            _ => "PC",
        };
    }
}
