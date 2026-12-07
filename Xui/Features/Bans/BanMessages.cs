namespace Xui.Features.Bans
{
    // What a player is told, the same words the Bans tab previews.
    public static class BanMessages
    {
        public static string Banned(Sanction ban, BanRules rules) =>
            Join(ban.IsForever ? "Banned for good." : $"Banned until {BanText.Time(ban.Ends)} UTC.", ban.ReasonText, rules.Appeal);

        public static string Warned(string reason, int count, BanRules rules)
        {
            string next = rules.KickAt > count ? $" Warning {count} of {rules.KickAt} before a kick." : rules.BanAt > count ? $" Warning {count} of {rules.BanAt} before a ban." : string.Empty;
            return $"Warning from an admin: {reason}.{next}";
        }

        public static string Muted(Sanction mute) =>
            $"You are {ScopeText(mute.Scope)} muted {SanctionLength.For(mute.Length)}: {mute.ReasonText}.";

        public static string Unmuted(MuteScope scope) => $"Your {ScopeText(scope)} mute has ended.";

        public static string ScopeText(MuteScope scope) => scope switch
        {
            MuteScope.Chat => "chat",
            MuteScope.Voice => "voice",
            _ => "chat and voice",
        };

        private static string Join(params string[] parts)
        {
            string text = string.Empty;
            foreach (string part in parts)
            {
                string trimmed = part?.Trim().TrimEnd('.') ?? string.Empty;
                if (trimmed.Length > 0) text += (text.Length > 0 ? " " : string.Empty) + trimmed + ".";
            }
            return text;
        }
    }
}
