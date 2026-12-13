using System.Collections.Generic;
using System.Text;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.Client
{
    public static class CommandText
    {
        public const string On = "true";

        public static string Build(PanelEntry entry, IReadOnlyDictionary<string, string> values)
        {
            return entry.Template.Length > 0 ? FromTemplate(entry, values) : FromOptions(entry, values);
        }

        // The server splits a run on ";", so a reason or message typed with one would lose its end and be refused.
        public static string OneCommand(string typed) => typed.Replace(';', ',');

        // Any command's own field is the run itself, where ";" between commands is meant.
        public static bool IsWholeCommand(PanelEntry entry, PanelOption option) => entry.Template == $"{{{option.Name}}}";

        public static string WithPrefix(string prefix, string command) => $"{prefix} {command}";

        // A template keeps the rc's own shape: {name} placeholders, and a comma part whose placeholder is empty drops out, as does a word left empty.
        private static string FromTemplate(PanelEntry entry, IReadOnlyDictionary<string, string> values)
        {
            var filled = new Dictionary<string, string>();
            foreach (PanelOption option in entry.Options) filled[option.Name] = TemplateValue(option, ValueOf(values, option));

            var words = new List<string>();
            foreach (string word in entry.Template.Split(' '))
            {
                string text = FillWord(word, filled);
                if (text.Length > 0) words.Add(text);
            }
            return string.Join(" ", words);
        }

        private static string FillWord(string word, Dictionary<string, string> filled)
        {
            var parts = new List<string>();
            foreach (string part in word.Split(','))
            {
                string text = FillPart(part, filled);
                if (text.Length > 0) parts.Add(text);
            }
            return string.Join(",", parts);
        }

        // Filled from left to right, so braces inside a typed value are never taken for a placeholder.
        // A placeholder no option fills drops the whole part, so a module's slip never reaches the rc as "{name}".
        private static string FillPart(string part, Dictionary<string, string> filled)
        {
            var text = new StringBuilder();
            int at = 0;
            while (TryPlaceholder(part, at, out int open, out int close))
            {
                if (!filled.TryGetValue(part.Substring(open + 1, close - open - 1), out string value) || value.Length == 0) return string.Empty;

                text.Append(part, at, open - at).Append(value);
                at = close + 1;
            }
            return text.Append(part, at, part.Length - at).ToString();
        }

        private static bool TryPlaceholder(string part, int from, out int open, out int close)
        {
            open = part.IndexOf('{', from);
            close = open < 0 ? -1 : part.IndexOf('}', open);
            return close > open;
        }

        private static string FromOptions(PanelEntry entry, IReadOnlyDictionary<string, string> values)
        {
            var words = new List<string> { entry.Command };
            foreach (PanelOption option in entry.Options)
            {
                string value = ValueOf(values, option);
                if (value.Length == 0 || (option.Type == OptionTypes.Flag && value != On)) continue;

                if (option.Type == OptionTypes.Flag) words.Add(option.Name);
                else if (option.Positional || option.Word) words.Add(value);
                else words.Add($"{option.Name}={value}");
            }
            return string.Join(" ", words);
        }

        // A flag that is on stands for its own name in the rc, as mirror does.
        private static string TemplateValue(PanelOption option, string value)
        {
            if (option.Type != OptionTypes.Flag) return value;
            return value == On ? option.Name : string.Empty;
        }

        private static string ValueOf(IReadOnlyDictionary<string, string> values, PanelOption option) =>
            values.TryGetValue(option.Name, out string value) && value != null ? value.Trim() : string.Empty;
    }
}
