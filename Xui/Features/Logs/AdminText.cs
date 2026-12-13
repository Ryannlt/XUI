using System;
using System.Globalization;

namespace Xui.Features.Logs
{
    // What of a command the Admin log keeps, since moderators read it.
    public static class AdminText
    {
        public const string HiddenValue = "(hidden)";
        public const string HiddenPlace = "(position hidden)";

        // serverTransfer takes the senior password right after it, with no word that says so.
        private static readonly string[] SecretWords = { "password", "serverTransfer" };

        // Their x,y,z is where a player was put, which only an admin may see.
        private static readonly string[] PlaceCommands = { "teleport", "spawnAt" };
        private const int Axes = 3;
        private const string LoginWord = "login";

        // The Logs tab's own browsing runs these on every click, so they would bury real admin use.
        private static readonly string[] Browsing = { "admin logs view", "admin logfiles", "admin chatlog" };
        private const string LogsWord = "admin logs";

        // The command as the log shows it, with secrets, IPs and places hidden, or null to leave out an rc login and the tab's own browsing.
        public static string Shown(string command)
        {
            string text = (command ?? string.Empty).Trim();
            if (text.Length == 0 || IsLogin(text) || IsBrowsing(text)) return null;

            string[] words = text.Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                if (IsSecret(words[i])) return string.Join(" ", words, 0, i + 1) + " " + HiddenValue;
            }

            bool namesPlace = Array.Exists(PlaceCommands, command => command.Equals(words[0], StringComparison.OrdinalIgnoreCase));
            return IpMask.Hide(namesPlace ? WithoutPlaces(text) : text);
        }

        // An x,y,z as a command takes it, or as "(x, y, z)" in what the game says.
        public static string WithoutPlaces(string text)
        {
            string[] words = (text ?? string.Empty).Replace(", ", ",").Split(' ');
            for (int i = 0; i < words.Length; i++)
            {
                if (IsPlace(words[i].Trim('(', ')', '.'))) words[i] = HiddenPlace;
            }

            return string.Join(" ", words);
        }

        private static bool IsSecret(string word) => Array.Exists(SecretWords, secret => word.IndexOf(secret, StringComparison.OrdinalIgnoreCase) >= 0);

        private static bool IsPlace(string word)
        {
            string[] axes = word.Split(',');
            return axes.Length == Axes && Array.TrueForAll(axes, axis => double.TryParse(axis, NumberStyles.Float, CultureInfo.InvariantCulture, out _));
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
