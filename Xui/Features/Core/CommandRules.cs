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

        public CommandRules(IEnumerable<CommandRule> rules)
        {
            foreach (CommandRule rule in rules) _byWords[rule.Words] = rule;
        }

        public CommandRule For(string text)
        {
            CommandRule strictest = null;
            foreach (string command in (text ?? string.Empty).Split(CommandSeparator))
            {
                string[] words = command.Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0) continue;

                CommandRule rule = Find(words);
                strictest = strictest == null ? rule : Stricter(strictest, rule);
            }
            return strictest ?? CommandRule.Unknown;
        }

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
}
