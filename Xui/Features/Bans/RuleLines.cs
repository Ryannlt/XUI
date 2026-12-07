using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Xui.Features.Bans
{
    // The rules as bans.cfg lines (rule <name> <value>) and as rc admin bans set <name> <value>, one reader for both.
    public static class RuleLines
    {
        public const string KickAt = "kickat";
        public const string BanAt = "banat";
        public const string LadderBan = "ladderban";
        public const string WarningDays = "warndays";
        public const string Mirror = "mirror";
        public const string Appeal = "appeal";
        public const string GameList = "gamefile";
        public const string Reasons = "reasons";
        public static readonly string[] Names = { KickAt, BanAt, LadderBan, WarningDays, Mirror, Appeal, GameList, Reasons };
        private const string RuleWord = "rule ";
        private const int MaxWarnings = 20;
        private const int MaxWarningDays = 365;

        public static void Write(StringBuilder text, BanRules rules)
        {
            Line(text, KickAt, rules.KickAt.ToString(CultureInfo.InvariantCulture));
            Line(text, BanAt, rules.BanAt.ToString(CultureInfo.InvariantCulture));
            Line(text, LadderBan, SanctionLength.Word(rules.LadderBan));
            Line(text, WarningDays, rules.WarningDays.ToString(CultureInfo.InvariantCulture));
            Line(text, Mirror, rules.MirrorPermanent ? "on" : "off");
            Line(text, Appeal, rules.Appeal);
            Line(text, GameList, rules.GameList);
            Line(text, Reasons, string.Join(", ", rules.Reasons));
        }

        public static bool TryRead(BanRules rules, string line)
        {
            if (!line.StartsWith(RuleWord, StringComparison.OrdinalIgnoreCase)) return false;

            string rest = line.Substring(RuleWord.Length).Trim();
            int space = rest.IndexOf(' ');
            string name = space < 0 ? rest : rest.Substring(0, space);
            return Set(rules, name, space < 0 ? string.Empty : rest.Substring(space + 1)).Length == 0;
        }

        // Empty once set, else what is wrong with the value.
        public static string Set(BanRules rules, string name, string value)
        {
            value = BanText.Clean(value);
            switch (name.ToLowerInvariant())
            {
                case KickAt: return Count(value, MaxWarnings, n => rules.KickAt = n);
                case BanAt: return Count(value, MaxWarnings, n => rules.BanAt = n);
                case WarningDays: return Count(value, MaxWarningDays, n => rules.WarningDays = Math.Max(1, n));
                case LadderBan: return Length(value, rules);
                case Mirror: return OnOff(value, rules);
                case Appeal: rules.Appeal = value; return string.Empty;
                case GameList: rules.GameList = value.Replace('\\', '/'); return string.Empty;
                case Reasons: rules.Reasons = SplitReasons(value); return string.Empty;
                default: return $"No rule named {name}. Rules: {string.Join(", ", Names)}.";
            }
        }

        public static List<string> SplitReasons(string value)
        {
            var reasons = new List<string>();
            foreach (string part in value.Split(','))
            {
                string reason = part.Trim();
                if (reason.Length > 0 && !reasons.Contains(reason)) reasons.Add(reason);
            }
            return reasons;
        }

        private static string Count(string value, int max, Action<int> set)
        {
            bool valid = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int count) && count >= 0 && count <= max;
            if (valid) set(count);
            return valid ? string.Empty : $"Give a whole number from 0 to {max}.";
        }

        private static string Length(string value, BanRules rules)
        {
            bool valid = SanctionLength.TryParse(value, out TimeSpan length);
            if (valid) rules.LadderBan = length;
            return valid ? string.Empty : "Give a length such as 6h, 1d, 1w or perm.";
        }

        private static string OnOff(string value, BanRules rules)
        {
            bool on = string.Equals(value, "on", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
            bool valid = on || string.Equals(value, "off", StringComparison.OrdinalIgnoreCase) || string.Equals(value, "false", StringComparison.OrdinalIgnoreCase);
            if (valid) rules.MirrorPermanent = on;
            return valid ? string.Empty : "Give on or off.";
        }

        private static void Line(StringBuilder text, string name, string value) => text.Append(RuleWord).Append(name).Append(' ').Append(value).Append('\n');
    }
}
