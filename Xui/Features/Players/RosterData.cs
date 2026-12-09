using System.Collections.Generic;
using Holdfast.Modding;
using Xui.Shared.Players;

namespace Xui.Features.Players
{
    // The Players tab's page data (mockup Mockups\XUI\players.html): every player with what this viewer may run on each, and the action list once.
    // Nothing here is a position, so it may go to any group member.
    public sealed class RosterData
    {
        public const string Layout = "players";

        public List<RosterAction> Actions { get; set; } = new();

        public List<RosterPlayer> Players { get; set; } = new();
    }

    public enum RosterTargets
    {
        Everyone,
        Humans,
        Bots,
    }

    // One button of a picked player's dropdown: {id} becomes the player's id, and {text} asks for a message first.
    public sealed class RosterAction
    {
        public const string IdSlot = "{id}";
        public const string TextSlot = "{text}";

        public string Label { get; set; } = string.Empty;

        public string Category { get; set; } = string.Empty;

        public string Template { get; set; } = string.Empty;

        // One line on what it does, for the dropdown's caption.
        public string Help { get; set; } = string.Empty;

        public bool Confirm { get; set; }

        // Also on the row itself, not only in its dropdown.
        public bool Quick { get; set; }

        // warn, kick or ban: opens the Bans tab's form for the player instead of running; the template is what the server checks.
        public string Form { get; set; } = string.Empty;

        // Who it is offered on; the server reads it and the client never sees it.
        public RosterTargets Targets { get; set; } = RosterTargets.Everyone;

        public bool NeedsText => Template.Contains(TextSlot);

        public string For(int playerId, string text) => Template.Replace(IdSlot, playerId.ToString()).Replace(TextSlot, text);
    }

    public sealed class RosterPlayer : IPlayer
    {
        public int PlayerId { get; set; }

        public string Name { get; set; } = string.Empty;

        public string RegimentTag { get; set; } = string.Empty;

        public bool IsBot { get; set; }

        public bool IsAlive { get; set; }

        // Null until the first spawn.
        public SpawnState Spawn { get; set; }

        public FactionCountry? Faction => Spawn?.Faction;

        public PlayerSide Side { get; set; }

        // PC, PS, XB or BOT, shown as the row's platform mark.
        public string Platform { get; set; } = string.Empty;

        // Places in RosterData.Actions this viewer may run on this player.
        public List<int> Allowed { get; set; } = new();
    }
}
