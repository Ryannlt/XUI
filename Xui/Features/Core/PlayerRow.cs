using Xui.Features.Players;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;

namespace Xui.Features.Core
{
    // A player as a command's player finder shows them: name, tag, side and class, and never where they are.
    public static class PlayerRow
    {
        private const string NoClass = "Not spawned";

        public static PanelPlayer Describe(IPlayer player) => new()
        {
            Id = player.PlayerId, Name = PlayerName.WithoutTag(player.Name, player.RegimentTag), Tag = player.RegimentTag ?? string.Empty, Faction = FactionOf(player), PlayerClass = ClassOf(player),
        };

        public static string FactionOf(IPlayer player) => player.Faction.HasValue ? FactionResolver.DisplayName(player.Faction.Value) : "No side";

        private static string ClassOf(IPlayer player) => player.Spawn != null ? SearchWords.ClassName(player.Spawn.PlayerClass) : NoClass;
    }
}
