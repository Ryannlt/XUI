using System.Collections.Generic;

namespace Xui.Features.Bans.Client
{
    // The rc admin lines the Bans tab sends, in rc's positional order, so the panel and a typed rc are one path.
    public static class BansRunText
    {
        public static string Order(BansForm form)
        {
            string reason = Clean(form.Details.Length > 0 ? $"{form.Reason}: {form.Details}" : form.Reason);
            string who = form.Player.Target;
            return form.Kind switch
            {
                OrderKind.Warn => $"admin warn {who} {reason}",
                OrderKind.Kick => $"admin kick {who} {reason}",
                OrderKind.Mute => $"admin mute {who} {form.Scope} {form.Length} {reason}",
                _ => $"admin ban {who} {form.Length} {reason}",
            };
        }

        public static string Lift(BanRow row) => row.Kind switch
        {
            BanRowKind.Mute => $"admin unmute {row.BackendId} {row.Scope}",
            BanRowKind.Warning => $"admin unwarn {row.BackendId} {row.Number}",
            _ => $"admin unban {row.BackendId}",
        };

        // One rc admin bans set per staged rule, split by ; as the panel's run text allows.
        public static string Rules(IEnumerable<KeyValuePair<string, string>> staged)
        {
            var lines = new List<string>();
            foreach (KeyValuePair<string, string> rule in staged) lines.Add($"admin bans set {rule.Key} {Clean(rule.Value)}");
            return string.Join("; ", lines);
        }

        // The panel splits a run on ;, and bans.cfg its fields on |.
        public static string Clean(string text) => (text ?? string.Empty).Replace(';', ',').Replace('|', '/').Trim();
    }
}
