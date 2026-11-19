using System;
using System.Collections.Generic;
using System.Globalization;

namespace Xui.Shared.Panel.Client
{
    // An arenas value as the rc takes it ("4,5,6,7"), kept in number order so arena 10 never sorts before arena 2.
    public static class ArenaList
    {
        private const string Comma = ",";
        private const string ListSeparator = ", ";
        private const string RangeMark = "-";

        public static SortedSet<int> Parse(string value)
        {
            var arenas = new SortedSet<int>();
            foreach (string part in value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (int.TryParse(part.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int arena)) arenas.Add(arena);
            }
            return arenas;
        }

        public static string Join(IEnumerable<int> arenas)
        {
            var parts = new List<string>();
            foreach (int arena in arenas) parts.Add(Text(arena));
            return string.Join(Comma, parts);
        }

        // Runs of neighbors shorten to their ends: 1, 4-7, 9.
        public static string Ranges(IEnumerable<int> arenas)
        {
            var parts = new List<string>();
            int start = 0, previous = 0;
            bool open = false;
            foreach (int arena in arenas)
            {
                if (open && arena == previous + 1)
                {
                    previous = arena;
                    continue;
                }
                if (open) parts.Add(Range(start, previous));
                start = previous = arena;
                open = true;
            }
            if (open) parts.Add(Range(start, previous));
            return string.Join(ListSeparator, parts);
        }

        private static string Range(int start, int end) => start == end ? Text(start) : Text(start) + RangeMark + Text(end);

        private static string Text(int arena) => arena.ToString(CultureInfo.InvariantCulture);
    }
}
