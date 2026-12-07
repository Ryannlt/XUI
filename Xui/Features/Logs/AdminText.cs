using System;

namespace Xui.Features.Logs
{
    // What of a command the Admin log keeps, since moderators read it.
    public static class AdminText
    {
        public const string HiddenValue = "(hidden)";
        private const string SecretWord = "password";
        private const string LoginWord = "login";

        // The Logs tab's own browsing runs these on every click, so they would bury real admin use.
        private static readonly string[] Browsing = { "admin logs view", "admin logfiles", "admin chatlog" };
        private const string LogsWord = "admin logs";

        // The command as the log shows it, or null to leave it out: an rc login, the tab's own browsing, and any value after a password word.
        public static string Shown(string command)
        {
            string text = (command ?? string.Empty).Trim();
            if (text.Length == 0 || IsLogin(text) || IsBrowsing(text)) return null;

            string[] words = text.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i].IndexOf(SecretWord, StringComparison.OrdinalIgnoreCase) >= 0) return string.Join(" ", words, 0, i + 1) + " " + HiddenValue;
            }
            return text;
        }

        public static bool IsHidden(string shown) => shown.EndsWith(HiddenValue, StringComparison.Ordinal);

        private static bool IsLogin(string text) => text.Equals(LoginWord, StringComparison.OrdinalIgnoreCase) || text.StartsWith(LoginWord + " ", StringComparison.OrdinalIgnoreCase);

        private static bool IsBrowsing(string text)
        {
            if (text.Equals(LogsWord, StringComparison.OrdinalIgnoreCase)) return true;

            foreach (string start in Browsing)
            {
                if (text.Equals(start, StringComparison.OrdinalIgnoreCase) || text.StartsWith(start + " ", StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
