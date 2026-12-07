using System;

namespace Xui.Features.Bans
{
    public enum SanctionKind
    {
        Ban,
        Mute,
        Warning,
    }

    [Flags]
    public enum MuteScope
    {
        None = 0,
        Chat = 1,
        Voice = 2,
        Both = Chat | Voice,
    }

    // Who a sanction is on: kept by AGS id, which every platform has, with the Steam id and name as they were for people reading the cfg.
    public sealed class SanctionTarget
    {
        public string BackendId { get; set; } = string.Empty;

        // 0 for console players.
        public ulong SteamId { get; set; }

        public string Name { get; set; } = string.Empty;
    }

    // Who gave it, and the rank they had, which decides who may lift it later.
    public sealed class SanctionIssuer
    {
        public string Name { get; set; } = string.Empty;

        public string BackendId { get; set; } = string.Empty;

        // superadmin, rcadmin, a group name, or empty when the game's ban list is the only source.
        public string Group { get; set; } = string.Empty;
    }

    // One ban, mute or warning, as kept in the XUI folder's bans.cfg.
    public sealed class Sanction
    {
        public SanctionKind Kind { get; set; }

        public MuteScope Scope { get; set; }

        public SanctionTarget Target { get; set; } = new();

        public SanctionIssuer Issuer { get; set; } = new();

        public DateTime At { get; set; }

        // Zero is for good; warnings count from At for the rules' warning days instead.
        public TimeSpan Length { get; set; }

        public string Reason { get; set; } = string.Empty;

        public string Details { get; set; } = string.Empty;

        // Also a line in the game's ban list.
        public bool InGameList { get; set; }

        // Set when lifted early; a sanction that ran out has none.
        public DateTime? LiftedAt { get; set; }

        public string LiftedBy { get; set; } = string.Empty;

        public bool IsForever => Length <= TimeSpan.Zero;

        public DateTime Ends => IsForever ? DateTime.MaxValue : At + Length;

        public bool IsActive(DateTime now) => LiftedAt == null && now < Ends;

        public DateTime EndedAt => LiftedAt ?? Ends;

        public string ReasonText => Details.Length > 0 ? $"{Reason}: {Details}" : Reason;
    }
}
