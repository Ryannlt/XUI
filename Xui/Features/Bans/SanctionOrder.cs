using System;

namespace Xui.Features.Bans
{
    public enum OrderKind
    {
        Warn,
        Kick,
        Mute,
        Ban,
    }

    // One warn, kick, mute or ban as asked for, before it is checked and given.
    public sealed class SanctionOrder
    {
        public OrderKind Kind { get; set; }

        public MuteScope Scope { get; set; }

        public TimeSpan Length { get; set; }

        public string Reason { get; set; } = string.Empty;

        public string Details { get; set; } = string.Empty;

        public SanctionTarget Target { get; set; } = new();

        // The target's player id while they are on the server, else -1.
        public int OnlineId { get; set; } = -1;

        public bool IsOnline => OnlineId >= 0;

        public string Word => Kind.ToString().ToLowerInvariant();

        // The words between the target and the reason, as the rc takes them.
        public string Options => Kind switch
        {
            OrderKind.Mute => $"{BanText.ScopeWord(Scope)} {SanctionLength.Word(Length)}",
            OrderKind.Ban => SanctionLength.Word(Length),
            _ => string.Empty,
        };

        public string ReasonText => Details.Length > 0 ? $"{Reason}: {Details}" : Reason;
    }
}
