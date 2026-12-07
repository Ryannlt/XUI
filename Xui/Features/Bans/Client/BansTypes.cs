using System.Collections.Generic;

namespace Xui.Features.Bans.Client
{
    public enum BansMode
    {
        Bans,
        Mutes,
        Warnings,
        Record,
        Rules,
    }

    public enum BansChip
    {
        Xui,
        GameList,
        Ended,
    }

    // The Act on a player form while it is open.
    public sealed class BansForm
    {
        public FormPlayer Player { get; set; }

        public OrderKind Kind { get; set; } = OrderKind.Warn;

        public string Scope { get; set; } = "chat";

        public string Length { get; set; } = string.Empty;

        public string Reason { get; set; } = string.Empty;

        public string Details { get; set; } = string.Empty;

        // What was typed in Find a player, with its matches shown under it.
        public string Find { get; set; } = string.Empty;

        // Change length on a ban: the player and the reason stay as they were.
        public bool ChangesBan { get; set; }
    }

    // One player's warnings, as the Warnings mode lists them.
    public sealed class WarningGroup
    {
        public WarningGroup(string backendId, string name)
        {
            BackendId = backendId;
            Name = name;
        }

        public string BackendId { get; }

        public string Name { get; }

        public List<BanRow> Warnings { get; } = new();

        public int Active => Warnings.FindAll(w => w.IsActive).Count;

        public BanRow Last => Warnings[Warnings.Count - 1];
    }
}
