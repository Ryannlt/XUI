using System;
using System.Collections.Generic;

namespace Xui.Features.Core
{
    // Finds the catalog rule for a run text, the way the game reads it: commands split on ';', then words on spaces, names ignoring case.
    // A text of several commands gets the strictest of their rules, and anything the catalog doesn't know gets Unknown.
    public sealed class CommandRules
    {
        private const char CommandSeparator = ';';
        private static readonly char[] WordSeparators = { ' ', '\t' };

        private readonly Dictionary<string, CommandRule> _byWords = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ArgSlot> _slots = new(StringComparer.OrdinalIgnoreCase);

        public CommandRules(IEnumerable<CommandRule> rules, IEnumerable<ArgSlot> slots = null)
        {
            foreach (CommandRule rule in rules) _byWords[rule.Words] = rule;
            foreach (ArgSlot slot in slots ?? Array.Empty<ArgSlot>()) _slots[SlotKey(slot.Words, slot.Option)] = slot;
        }

        public List<string> SlotOptionsOf(string words)
        {
            var options = new List<string>();
            foreach (ArgSlot slot in _slots.Values)
            {
                if (string.Equals(slot.Words, words, StringComparison.OrdinalIgnoreCase)) options.Add(slot.Option);
            }
            return options;
        }

        // Null when the command has no such number or choice.
        public ArgSlot SlotOf(string words, string option) => _slots.TryGetValue(SlotKey(words, option), out ArgSlot slot) ? slot : null;

        private static string SlotKey(string words, string option) => words + "\n" + option;

        public CommandRule For(string text)
        {
            CommandRule strictest = null;
            foreach (RunPart part in Parts(text)) strictest = strictest == null ? part.Rule : Stricter(strictest, part.Rule);
            return strictest ?? CommandRule.Unknown;
        }

        // Each command of a run text with its own rule, for checks that need the words, such as who it targets.
        public List<RunPart> Parts(string text)
        {
            var parts = new List<RunPart>();
            foreach (string command in (text ?? string.Empty).Split(CommandSeparator))
            {
                string[] words = command.Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length > 0) parts.Add(new RunPart(Find(words), words));
            }
            return parts;
        }

        public CommandRule ForWords(string words) => _byWords.TryGetValue(words, out CommandRule rule) ? rule : CommandRule.Unknown;

        // A command's word is tried first; the bare command only has a rule when its words are free values, as in removeShips 3.
        private CommandRule Find(string[] words)
        {
            if (words.Length > 1 && _byWords.TryGetValue($"{words[0]} {words[1]}", out CommandRule worded)) return worded;
            return _byWords.TryGetValue(words[0], out CommandRule bare) ? bare : CommandRule.Unknown;
        }

        private static CommandRule Stricter(CommandRule a, CommandRule b)
        {
            if (a.Flags == b.Flags) return a;
            return new CommandRule($"{a.Words}; {b.Words}", a.Category == b.Category ? a.Category : CommandRule.OtherCategory, a.Flags & b.Flags);
        }
    }

    public readonly struct RunPart
    {
        public RunPart(CommandRule rule, string[] words)
        {
            Rule = rule;
            Words = words;
        }

        public CommandRule Rule { get; }

        public string[] Words { get; }
    }
}
