using System;
using System.Collections.Generic;

namespace Xui.Features.Bans
{
    // Every ban, mute and warning XUI keeps, with the rules, answering what is in force for a player at a given time.
    // Ended bans and mutes stay for a while so the Bans tab can show them, then Prune drops them.
    public sealed class BanBook
    {
        public static readonly TimeSpan KeepEnded = TimeSpan.FromDays(30);

        public List<Sanction> Sanctions { get; } = new();

        public BanRules Rules { get; set; } = new();

        public Sanction ActiveBan(string backendId, DateTime now) =>
            Sanctions.Find(s => s.Kind == SanctionKind.Ban && Is(s, backendId) && s.IsActive(now));

        public List<Sanction> ActiveMutes(string backendId, DateTime now) =>
            Sanctions.FindAll(s => s.Kind == SanctionKind.Mute && Is(s, backendId) && s.IsActive(now));

        // What the player is muted from right now, every mute in force joined.
        public MuteScope MutedFrom(string backendId, DateTime now)
        {
            MuteScope scope = MuteScope.None;
            foreach (Sanction mute in ActiveMutes(backendId, now)) scope |= mute.Scope;
            return scope;
        }

        // A warning counts for the rules' warning days from when it was given, unless it was taken back.
        public List<Sanction> ActiveWarnings(string backendId, DateTime now) =>
            Sanctions.FindAll(s => s.Kind == SanctionKind.Warning && Is(s, backendId) && s.LiftedAt == null && now < s.At + Rules.WarningLife);

        // Every warning on record for the player, oldest first, taken back or not, which is how rc admin unwarn counts them.
        public List<Sanction> Warnings(string backendId) =>
            Sanctions.FindAll(s => s.Kind == SanctionKind.Warning && Is(s, backendId));

        public List<Sanction> Of(SanctionKind kind) => Sanctions.FindAll(s => s.Kind == kind);

        public void Add(Sanction sanction) => Sanctions.Add(sanction);

        // Drops what ended over KeepEnded ago, and warnings past their days; returns whether anything went.
        public bool Prune(DateTime now) =>
            Sanctions.RemoveAll(s => s.Kind == SanctionKind.Warning ? now >= s.At + Rules.WarningLife + KeepEnded : !s.IsActive(now) && now >= s.EndedAt + KeepEnded) > 0;

        private static bool Is(Sanction sanction, string backendId) => string.Equals(sanction.Target.BackendId, backendId, StringComparison.OrdinalIgnoreCase);
    }
}
