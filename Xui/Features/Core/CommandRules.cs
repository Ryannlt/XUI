using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Xui.Features.Core
{
    // Finds the catalog rule for a run text, the way the game reads it: commands split on ';', then words on spaces outside double quotes, names ignoring case.
    // A text of several commands gets the strictest of their rules, and anything the catalog doesn't know gets Unknown.
    public sealed class CommandRules
    {
        private const char CommandSeparator = ';';
        private const string Delayed = "delayed";
        private const int AfterSeconds = 2;
        private const string Teleport = "teleport";
        private const int TeleportTo = 2;
        private const string Quotes = "\"\u201C\u201D\u201E";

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

        public List<RunPart> Parts(string text)
        {
            var parts = new List<RunPart>();
            foreach (string command in (text ?? string.Empty).Split(CommandSeparator))
            {
                string[] words = WordsOf(command);
                if (words.Length == 0) continue;

                parts.Add(new RunPart(Find(words), words));
                if (string.Equals(words[0], Delayed, StringComparison.OrdinalIgnoreCase)) parts.AddRange(Parts(QueuedBy(words)));
            }
            return parts;
        }

        // delayed <seconds> <command> runs any command later, so the command in it is a part of its own.
        private static string QueuedBy(string[] words)
        {
            int from = words.Length > 1 && double.TryParse(words[1], NumberStyles.Float, CultureInfo.InvariantCulture, out _) ? AfterSeconds : 1;
            return string.Join(" ", words, from, words.Length - from);
        }

        private static string[] WordsOf(string command)
        {
            var words = new List<string>();
            var word = new StringBuilder();
            bool quoted = false;
            foreach (char c in command)
            {
                if (Quotes.IndexOf(c) >= 0) quoted = !quoted;
                else if (quoted || (c != ' ' && c != '\t')) word.Append(c);
                else Take(words, word);
            }

            Take(words, word);
            return words.ToArray();
        }

        private static void Take(List<string> words, StringBuilder word)
        {
            if (word.Length > 0) words.Add(word.ToString());
            word.Clear();
        }

        public CommandRule ForWords(string words) => _byWords.TryGetValue(words, out CommandRule rule) ? rule : CommandRule.Unknown;

        // A command's word is tried first; the bare command only has a rule when its words are free values, as in removeShips 3.
        private CommandRule Find(string[] words)
        {
            if (words.Length > TeleportTo && string.Equals(words[0], Teleport, StringComparison.OrdinalIgnoreCase)) return ForWords(TeleportForm(words));
            if (words.Length > 1 && _byWords.TryGetValue($"{words[0]} {words[1]}", out CommandRule worded)) return worded;
            return _byWords.TryGetValue(words[0], out CommandRule bare) ? bare : CommandRule.Unknown;
        }

        // One command in the game, but going to a player and bringing one are different things to let a group do, so each has a rule.
        private static string TeleportForm(string[] words)
        {
            if (words[TeleportTo].IndexOf(',') >= 0) return Teleport + " position";
            if (IsMe(words[TeleportTo])) return Teleport + " bring";
            return IsMe(words[1]) ? Teleport + " goto" : Teleport + " send";
        }

        private static bool IsMe(string word) => string.Equals(word, "me", StringComparison.OrdinalIgnoreCase);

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
