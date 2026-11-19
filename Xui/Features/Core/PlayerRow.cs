using System.Collections.Generic;
using Xui.Shared.Panel.Protocol;
using Xui.Shared.Players;

namespace Xui.Features.Core
{
    // A player as the panel shows them: name, side and class, alive or dead, and never where they are.
    public static class PlayerRow
    {
        private const string NoClass = "Not spawned";

        public static PanelPlayer Describe(IPlayer player) => new()
        {
            Id = player.PlayerId, Name = player.Name, Faction = FactionOf(player), PlayerClass = ClassOf(player),
        };

        public static PanelEntry Entry(IPlayer player)
        {
            int id = player.PlayerId;
            string life = player.IsAlive ? "Alive" : "Dead";
            return new PanelEntry
            {
                Label = player.Name, Meta = ClassOf(player), Run = "Message",
                Help = $"Player {id}, {FactionOf(player)}, {ClassOf(player)}. {life}.",
                Template = $"serverAdmin privateMessage {id} {{message}}",
                Options = new List<PanelOption>
                {
                    new() { Name = "message", Label = "Message", Description = "A private message only this player sees.", Type = OptionTypes.Text, Placeholder = "Message" },
                },
                More = Actions(id),
            };
        }

        private static List<PanelAction> Actions(int id) => new()
        {
            new() { Label = "Slay", Text = $"serverAdmin slay {id}" },
            new() { Label = "Revive", Text = $"serverAdmin revive {id}" },
            new() { Label = "Kick", Text = $"serverAdmin kick {id}", Confirm = true },
        };

        private static string FactionOf(IPlayer player) => player.Faction.HasValue ? FactionResolver.DisplayName(player.Faction.Value) : "No side";

        private static string ClassOf(IPlayer player) => player.Spawn != null ? player.Spawn.PlayerClass.ToString() : NoClass;
    }
}
