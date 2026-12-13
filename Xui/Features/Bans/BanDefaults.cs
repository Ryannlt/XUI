using System;
using Xui.Shared.Access;

namespace Xui.Features.Bans
{
    // Given once, on the first run with bans, so what a server changes later stands.
    // A moderator mutes for a day at most and never bans; the admin group lifts that for itself.
    public static class BanDefaults
    {
        public const string Moderator = "moderator";
        public const string Admin = "admin";
        private const string MuteAccess = "core.admin.mute";
        private static readonly string[] Grants =
        {
            "core.admin.warn", "core.admin.kick", MuteAccess, "core.admin.unmute", "core.admin.unwarn", "core.admin.bans", "core.admin.record",
        };
        private static readonly string[] DayAtMost = { "only", "length", "10m,30m,1h,6h,1d" };
        // An empty restriction isn't kept in the cfg, so the admin group's own one excludes a length nobody gives, which is written and shadows the moderator's.
        private static readonly string[] AnyLength = { "except", "length", "none" };

        // Leaves a server without a moderator group, or one that already has Bans grants, as it is.
        public static bool TryApply(AccessBook book, out string error)
        {
            error = string.Empty;
            AccessGroup moderator = book.Find(Moderator);
            if (moderator == null || moderator.Grants.Exists(IsBansGrant)) return false;

            foreach (string grant in Grants) moderator.Grants.Add(grant);
            Restrict(moderator, DayAtMost);
            AccessGroup admin = book.Find(Admin);
            if (admin != null && admin.Parent == Moderator) Restrict(admin, AnyLength);
            return true;
        }

        private static void Restrict(AccessGroup group, string[] words)
        {
            if (!group.Restrictions.TryGetValue(MuteAccess, out AccessRestriction restriction)) group.Restrictions[MuteAccess] = restriction = new AccessRestriction();
            restriction.TryApply(words, out _);
        }

        private static bool IsBansGrant(string grant) => Array.Exists(Grants, g => string.Equals(g, grant, StringComparison.OrdinalIgnoreCase));
    }
}
