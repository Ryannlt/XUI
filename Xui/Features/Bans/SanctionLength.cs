using System;

namespace Xui.Features.Bans
{
    // How long a ban or mute lasts, written as rc takes it: 10m, 6h, 1d, 1w, or perm for good.
    public static class SanctionLength
    {
        public const string Forever = "perm";
        public static readonly string[] Common = { "10m", "30m", "1h", "6h", "1d", "3d", "1w", "30d", Forever };
        private const int DaysInWeek = 7;

        // Well past any real ban, and short enough that a date plus a length is still a date.
        private static readonly TimeSpan Longest = TimeSpan.FromDays(1000000);
        // A count and its unit letter.
        private const int MinWord = 2;

        public static bool TryParse(string text, out TimeSpan length)
        {
            length = TimeSpan.Zero;
            string word = (text ?? string.Empty).Trim().ToLowerInvariant();
            if (word == Forever || word == "0") return true;
            if (word.Length < MinWord || !int.TryParse(word.Substring(0, word.Length - 1), out int count) || count <= 0) return false;

            TimeSpan unit = word[word.Length - 1] switch
            {
                'm' => TimeSpan.FromMinutes(1),
                'h' => TimeSpan.FromHours(1),
                'd' => TimeSpan.FromDays(1),
                'w' => TimeSpan.FromDays(DaysInWeek),
                _ => TimeSpan.Zero,
            };
            if (unit == TimeSpan.Zero || count > Longest.Ticks / unit.Ticks) return false;

            length = TimeSpan.FromTicks(unit.Ticks * count);
            return true;
        }

        public static string Word(TimeSpan length)
        {
            if (length <= TimeSpan.Zero) return Forever;
            if (IsWhole(length, TimeSpan.FromDays(DaysInWeek))) return $"{(int)length.TotalDays / DaysInWeek}w";
            if (IsWhole(length, TimeSpan.FromDays(1))) return $"{(int)length.TotalDays}d";
            if (IsWhole(length, TimeSpan.FromHours(1))) return $"{(int)length.TotalHours}h";
            return $"{(int)Math.Ceiling(length.TotalMinutes)}m";
        }

        public static string Text(TimeSpan length)
        {
            if (length <= TimeSpan.Zero) return "Permanent";
            if (IsWhole(length, TimeSpan.FromDays(DaysInWeek))) return Count((int)length.TotalDays / DaysInWeek, "week");
            if (length.TotalDays >= 1) return Count(length.Days, "day") + Rest(length.Hours, "hour");
            if (length.TotalHours >= 1) return Count(length.Hours, "hour") + Rest(length.Minutes, "minute");
            return Count(Math.Max(1, (int)Math.Ceiling(length.TotalMinutes)), "minute");
        }

        // "for good" or "for 1 day", to follow a verb.
        public static string For(TimeSpan length) => length <= TimeSpan.Zero ? "for good" : "for " + Text(length);

        private static bool IsWhole(TimeSpan length, TimeSpan unit) => length >= unit && length.Ticks % unit.Ticks == 0;

        private static string Count(int count, string unit) => $"{count} {unit}{(count == 1 ? string.Empty : "s")}";

        private static string Rest(int count, string unit) => count > 0 ? " " + Count(count, unit) : string.Empty;
    }
}
