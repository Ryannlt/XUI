using System;
using Xui.Features.Core;

namespace Xui.Features.Settings
{
    // The game's console text for variables: what get prints back, and a set line heard from the config or an rc.
    public static class ConsoleText
    {
        private const string Arrow = "=>";
        private const string SetWord = "set";
        private const string RcWord = "rc";
        private const int NameAfterSet = 1;
        private const int ValueAfterSet = 2;

        // get prints '<#hex>name</color> => value'; an unknown name lists every variable instead, with no arrow on its first line.
        public static bool TryReadGet(string output, string name, out string value)
        {
            value = string.Empty;
            string plain = CoreRunner.WithoutTags(output ?? string.Empty).Trim();
            int arrow = plain.IndexOf(Arrow, StringComparison.Ordinal);
            if (arrow <= 0 || plain.IndexOf('\n') >= 0 && plain.IndexOf('\n') < arrow) return false;
            if (!string.Equals(plain.Substring(0, arrow).Trim(), name, StringComparison.OrdinalIgnoreCase)) return false;

            int end = plain.IndexOf('\n', arrow);
            value = (end < 0 ? plain.Substring(arrow + Arrow.Length) : plain.Substring(arrow + Arrow.Length, end - arrow - Arrow.Length)).Trim();
            return true;
        }

        // 'set name value...', also with rc in front, as the config and typed rc send it.
        public static bool TryReadSet(string input, out string name, out string value)
        {
            name = value = string.Empty;
            string[] words = (input ?? string.Empty).Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int at = words.Length > 0 && string.Equals(words[0], RcWord, StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            int first = at + ValueAfterSet;
            if (words.Length <= first || !string.Equals(words[at], SetWord, StringComparison.OrdinalIgnoreCase)) return false;

            name = words[at + NameAfterSet];
            value = string.Join(" ", words, first, words.Length - first);
            return true;
        }
    }
}
