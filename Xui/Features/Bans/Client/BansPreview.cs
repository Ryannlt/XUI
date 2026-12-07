using System;

namespace Xui.Features.Bans.Client
{
    // What a player will see, in BanMessages' own words, so the tab's preview never drifts from what the server sends.
    public static class BansPreview
    {
        public static string Banned(BanRow row, BansRulesData rules)
        {
            var ban = new Sanction { At = BansTime.At(row.At), Length = TimeSpan.FromSeconds(row.Length), Reason = row.Reason, Details = row.Details };
            return BanMessages.Banned(ban, new BanRules { Appeal = rules.Appeal });
        }

        public static string Scope(string word) => BanText.TryScope(word, out MuteScope scope) ? BanMessages.ScopeText(scope) : word;

        public static string Of(BansForm form, BansRulesData rules, DateTime now)
        {
            string reason = form.Reason.Length == 0 ? "<reason>" : form.Details.Length > 0 ? $"{form.Reason}: {form.Details}" : form.Reason;
            SanctionLength.TryParse(form.Length, out TimeSpan length);
            return form.Kind switch
            {
                OrderKind.Warn => $"In chat: {BanMessages.Warned(reason, 1, new BanRules { KickAt = rules.KickAt, BanAt = rules.BanAt })}",
                OrderKind.Kick => $"You have been kicked by an administrator. Reason: {reason}",
                OrderKind.Mute => "In chat: " + BanMessages.Muted(new Sanction { Scope = BanText.TryScope(form.Scope, out MuteScope scope) ? scope : MuteScope.Chat, Length = length, Reason = reason }),
                _ => "Kicked now, and at each join until it ends: " + BanMessages.Banned(new Sanction { At = now, Length = length, Reason = reason }, new BanRules { Appeal = rules.Appeal }),
            };
        }
    }
}
