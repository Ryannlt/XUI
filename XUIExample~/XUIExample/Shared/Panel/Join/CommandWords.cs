using System;
using System.Collections.Generic;
using XUIExample.Shared.Panel.Protocol;

namespace XUIExample.Shared.Panel.Join
{
    // Reads the words after a command's name into its options: in the order they were declared, or by name as count=5 in any order.
    // A text option takes the rest of the line, so a command has one at most and it comes last.
    public static class CommandWords
    {
        private const char Space = ' ';

        public static bool TryRead(List<PanelOption> options, string line, out Dictionary<string, string> values, out string error)
        {
            values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            error = string.Empty;
            string rest = line.Trim();
            while (rest.Length > 0)
            {
                (PanelOption option, string text) = Next(options, values, rest);
                if (option == null) return Fail($"'{FirstWord(rest)}' is a word too many.", out error);

                string taken = option.Type == OptionTypes.Text ? text : FirstWord(text);
                if (!OptionReader.TryRead(option, taken, out string value, out error)) return false;

                values[option.Name] = value;
                rest = text.Substring(taken.Length).Trim();
            }
            return AllThere(options, values, out error);
        }

        // Which option the line goes on with, and the line from its value on.
        private static (PanelOption Option, string Text) Next(List<PanelOption> options, Dictionary<string, string> values, string rest)
        {
            string word = FirstWord(rest);
            int equals = word.IndexOf('=');
            PanelOption named = options.Find(o => !values.ContainsKey(o.Name) && (equals > 0 ? Is(o.Name, word.Substring(0, equals)) : o.Type == OptionTypes.Flag && Is(o.Name, word)));
            if (named != null) return (named, equals > 0 ? rest.Substring(equals + 1) : rest);

            return (options.Find(o => o.Type != OptionTypes.Flag && !values.ContainsKey(o.Name)), rest);
        }

        // What was left out takes its default; an option with neither a default nor leave to be empty is asked for.
        private static bool AllThere(List<PanelOption> options, Dictionary<string, string> values, out string error)
        {
            foreach (PanelOption option in options)
            {
                if (values.ContainsKey(option.Name)) continue;
                if (option.Value.Length == 0 && !option.Optional && option.Type != OptionTypes.Flag) return Fail($"{OptionReader.NameOf(option)} is missing.", out error);

                values[option.Name] = option.Type == OptionTypes.Flag ? OptionReader.Off : option.Value;
            }
            error = string.Empty;
            return true;
        }

        private static string FirstWord(string text)
        {
            int space = text.IndexOf(Space);
            return space < 0 ? text : text.Substring(0, space);
        }

        private static bool Is(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}
