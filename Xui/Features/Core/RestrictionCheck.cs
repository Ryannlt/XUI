using System;
using System.Collections.Generic;
using System.Globalization;
using Xui.Shared.Access;
using Xui.Shared.Players;

namespace Xui.Features.Core
{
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
                if (hasSlot && IsAlias(restriction, option, value)) return $"Give {option} by its name.";
                if (hasSlot && (value.Length == 0 || !restriction.Allows(option, value))) return $"Your group may not use {(value.Length > 0 ? value : "the default")} for {option}.";
            }
            return string.Empty;
        }

        // The game also reads a choice as its number, or as several joined with commas, which would slip past a list of excluded names.
        private static bool IsAlias(AccessRestriction restriction, string option, string value)
        {
            if (!restriction.Excluded.TryGetValue(option, out List<string> excluded)) return false;
            return value.Contains(AccessRestriction.ValueSeparator) || (IsNumber(value) && !excluded.Exists(IsNumber));
        }

        private static bool IsNumber(string value) => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _);

        private static List<string> ChoiceOptions(AccessRestriction restriction)
        {
            var options = new List<string>(restriction.Allowed.Keys);
            options.AddRange(restriction.Excluded.Keys);
            return options;
        }

        private bool IsSelf(int playerId, RunPart part)
        {
            if (part.Rule.TargetWords.Length == 0) return true;

            int at = part.Rule.TargetWords[0];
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
