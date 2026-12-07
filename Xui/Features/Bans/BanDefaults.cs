using System;
using Xui.Shared.Access;

namespace Xui.Features.Bans
{
    // The Bans grants XUI gives the seeded groups the first time it runs with bans: moderator and up see the tab and the record (Ryan, 2026-12-01).
    // A moderator bans and mutes for a day at most, which the admin group lifts for itself.
    public static class BanDefaults
    {
        public const string Moderator = "moderator";
        public const string Admin = "admin";
        private const string BanAccess = "core.admin.ban";
        private const string MuteAccess = "core.admin.mute";
        private static readonly string[] Grants =
        {
            "core.admin.warn", "core.admin.kick", MuteAccess, BanAccess, "core.admin.unban", "core.admin.unmute", "core.admin.unwarn", "core.admin.bans", "core.admin.record",
        };
        private static readonly string[] DayAtMost = { "only", "length", "10m,30m,1h,6h,1d" };
        // An empty restriction isn't kept in the cfg, so the admin group's own one excludes a length nobody gives, which is written and shadows the moderator's.
        private static readonly string[] AnyLength = { "except", "length", "none" };

        // Leaves a server without a moderator group, or one that already has Bans grants, as it is.
        public static bool TryApply(AccessBook book, out string error)
        {
            error = string.Empty;
            AccessGroup moderator = book.Find(Moderator);
            if (moderator == null || moderator.Grants.Exists(grant => grant.StartsWith("core.admin.", StringComparison.OrdinalIgnoreCase))) return false;

            foreach (string grant in Grants) moderator.Grants.Add(grant);
            Restrict(moderator, DayAtMost);
            AccessGroup admin = book.Find(Admin);
            if (admin != null && admin.Parent == Moderator) Restrict(admin, AnyLength);
            return true;
        }

        private static void Restrict(AccessGroup group, string[] words)
        {
            foreach (string access in new[] { BanAccess, MuteAccess })
            {
                if (!group.Restrictions.TryGetValue(access, out AccessRestriction restriction)) group.Restrictions[access] = restriction = new AccessRestriction();
                restriction.TryApply(words, out _);
            }
        }
    }
}
