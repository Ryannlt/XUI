using System.Collections.Generic;
using System.Text;

namespace Xui.Shared.Players
{
    // Names and tags as a player would type them: lower case, letters and digits only, accents dropped, so [45e] finds 45e and 7.Fuß finds 7fus.
    public static class TextFold
    {
        private static readonly string[] Letters =
        {
            "aàáâãäåāăą", "cçćč", "dďđ", "eèéêëēėęě", "iìíîïīį", "lłľ", "nñńň", "oòóôõöøōő", "rřŕ", "sśšş", "tţť",
            "uùúûüūůűų", "yýÿ", "zźżž",
        };

        private static readonly Dictionary<char, string> Plain = Build();

        public static string Fold(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            var folded = new StringBuilder(text.Length);
            foreach (char letter in text.ToLowerInvariant())
            {
                if (Plain.TryGetValue(letter, out string plain)) folded.Append(plain);
                else if (char.IsLetterOrDigit(letter)) folded.Append(letter);
            }
            return folded.ToString();
        }

        private static Dictionary<char, string> Build()
        {
            var plain = new Dictionary<char, string> { { 'ß', "ss" }, { 'æ', "ae" }, { 'œ', "oe" } };
            foreach (string group in Letters)
            {
                for (int i = 1; i < group.Length; i++) plain[group[i]] = group[0].ToString();
            }
            return plain;
        }
    }
}
