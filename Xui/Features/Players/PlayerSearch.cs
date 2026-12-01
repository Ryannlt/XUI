using System;
using Xui.Shared.Players;

namespace Xui.Features.Players
{
    // Turns what a player types into a PlayerQuery: words the search knows narrow by class, faction, side or state, and every other word must be in the name or the regiment tag.
    // A word in double quotes is always a name, for the player called Guard.
    public static class PlayerSearch
    {
        private const char Quote = '"';
        private static readonly char[] Separators = { ' ', ',' };

        public static PlayerQuery Parse(string text)
        {
            var query = new PlayerQuery(text?.Trim() ?? string.Empty);
            bool quoted = false;
            foreach (string part in query.Text.Split(Quote))
            {
                if (quoted) AddName(query, part);
                else AddWords(query, part);
                quoted = !quoted;
            }
            return query;
        }

        private static void AddWords(PlayerQuery query, string part)
        {
            foreach (string word in part.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
            {
                string folded = TextFold.Fold(word);
                if (folded.Length > 0 && !SearchWords.TryApply(folded, query)) query.AddName(folded);
            }
        }

        private static void AddName(PlayerQuery query, string quoted)
        {
            string folded = TextFold.Fold(quoted);
            if (folded.Length > 0) query.AddName(folded);
        }
    }
}
