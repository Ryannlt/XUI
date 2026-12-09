using System.Collections.Generic;
using Holdfast.Modding;
using Xui.Features.Players;
using Xui.Shared.Panel;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;

namespace Xui.Features.Core
{
    // The Players tab: one page drawn by the client's RosterView from RosterData, built per viewer so each row carries only what that viewer may run on that player.
    // No row carries a position, so a group member learns nothing about where the enemy is.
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
            RosterData data = Data(viewerId);
            if (!_access.IsAdmin(viewerId) && !data.Players.Exists(player => player.Allowed.Count > 0))
            {
                return new List<PanelPage> { PanelPages.Denied(CorePages.Module, Tab, Icon, Order) };
            }

            var page = new PanelPage
            {
                Module = CorePages.Module, Tab = Tab, Icon = Icon, Order = Order, Layout = RosterData.Layout, Data = RosterCodec.Write(data),
                Empty = "Nobody is on the server.",
            };
            return new List<PanelPage> { page };
        }

        private RosterData Data(int viewerId)
        {
            var data = new RosterData { Actions = _actions };
            var sides = new[] { (_players.Attacking, PlayerSide.Attacking), (_players.Defending, PlayerSide.Defending), (_players.Spectating, PlayerSide.None) };
            foreach ((IReadOnlyList<IPlayer> players, PlayerSide side) in sides)
            {
                foreach (IPlayer player in players) data.Players.Add(Describe(player, side, viewerId));
            }
            return data;
        }

        private RosterPlayer Describe(IPlayer player, PlayerSide side, int viewerId)
        {
            var row = new RosterPlayer
            {
                PlayerId = player.PlayerId, Name = PlayerName.WithoutTag(player.Name, player.RegimentTag), RegimentTag = player.RegimentTag?.Trim() ?? string.Empty, IsBot = player.IsBot,
                IsAlive = player.IsAlive, Spawn = player.Spawn, Side = side, Platform = player is Player human ? Mark(human.Platform) : BotMark,
            };
            for (int i = 0; i < _actions.Count; i++)
            {
                if (Offers(_actions[i], player, viewerId)) row.Allowed.Add(i);
            }
            return row;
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
