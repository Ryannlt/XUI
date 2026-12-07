using System;

namespace Xui.Features.Maps
{
    // The one free-text value the tab keeps (map_name_override) is dropped when it looks like a link, a key or a password, the same tests as the config linter's.
    public static class SecretText
    {
        private const int KeyLength = 32;
        private static readonly string[] Words = { "http://", "https://", "webhook", "token", "password", "secret" };

        public static bool IsSecret(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;

            foreach (string word in Words)
            {
                if (value.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return HasLongHex(value);
        }

        private static bool HasLongHex(string value)
        {
            int run = 0;
            foreach (char c in value)
            {
                run = Uri.IsHexDigit(c) ? run + 1 : 0;
                if (run >= KeyLength) return true;
            }
            return false;
        }
    }
}
