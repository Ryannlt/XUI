using System;
using System.Collections.Generic;
using System.Globalization;
using Xui.Shared.Access;
using Xui.Shared.Players;

namespace Xui.Features.Core
{
    // Reads a run's own words against the group's restriction on that command: only on themselves, a number's cap, the choices allowed.
    // A missing value is refused, since the game's own default may be beyond what the group was allowed.
    // Bots belong to nobody, so only on themselves still lets a member use the command on a bot, as a drill needs.
    public sealed class RestrictionCheck
    {
        private const string Me = "me";

        private readonly CommandRules _rules;
        private readonly PlayerRegistry _players;

        public RestrictionCheck(CommandRules rules, PlayerRegistry players)
        {
            _rules = rules;
            _players = players;
        }

        public string RefusalFor(int playerId, RunPart part, AccessRestriction restriction)
        {
            if (restriction.SelfOnly && !IsSelf(playerId, part)) return "Your group may only use this on yourself.";

            foreach (KeyValuePair<string, double> max in restriction.Maximums)
            {
                string value = ValueOf(part, max.Key, out bool hasSlot);
                if (hasSlot && !IsAtMost(value, max.Value)) return $"Your group may give {max.Key} at most {Text(max.Value)}.";
            }
            foreach (string option in ChoiceOptions(restriction))
            {
                string value = ValueOf(part, option, out bool hasSlot);
                if (hasSlot && (value.Length == 0 || !restriction.Allows(option, value))) return $"Your group may not use {(value.Length > 0 ? value : "the default")} for {option}.";
            }
            return string.Empty;
        }

        private static List<string> ChoiceOptions(AccessRestriction restriction)
        {
            var options = new List<string>(restriction.Allowed.Keys);
            options.AddRange(restriction.Excluded.Keys);
            return options;
        }

        private bool IsSelf(int playerId, RunPart part)
        {
            int at = part.Rule.TargetWord;
            if (at < 0) return true;
            if (at >= part.Words.Length) return false;

            string target = part.Words[at];
            if (string.Equals(target, Me, StringComparison.OrdinalIgnoreCase) || target == playerId.ToString(CultureInfo.InvariantCulture)) return true;

            return int.TryParse(target, out int id) && _players.Find(id) is Bot;
        }

        private string ValueOf(RunPart part, string option, out bool hasSlot)
        {
            ArgSlot slot = _rules.SlotOf(part.Rule.Words, option);
            hasSlot = slot != null;
            return hasSlot && slot.Word < part.Words.Length ? part.Words[slot.Word] : string.Empty;
        }

        private static bool IsAtMost(string value, double max) =>
            double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && number <= max;

        private static string Text(double value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
