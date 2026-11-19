using System.Collections.Generic;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.Client
{
    // Turns an entry and the values picked for its options into the text an admin would type after rc.
    // The same rules as the agreed mockup (D:\Holdfast\Mockups\XUI), so the panel sends what the mockup showed.
    public static class CommandText
    {
        public const string On = "true";

        public static string Build(PanelEntry entry, IReadOnlyDictionary<string, string> values)
        {
            return entry.Template.Length > 0 ? FromTemplate(entry, values) : FromOptions(entry, values);
        }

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

        private static string FillPart(string part, Dictionary<string, string> filled)
        {
            string result = part;
            foreach (KeyValuePair<string, string> pair in filled)
            {
                string placeholder = "{" + pair.Key + "}";
                if (!result.Contains(placeholder)) continue;
                if (pair.Value.Length == 0) return string.Empty;
                result = result.Replace(placeholder, pair.Value);
            }
            return HasPlaceholder(result) ? string.Empty : result;
        }

        // A placeholder no option fills drops out, so a module's slip never reaches the rc as "{name}".
        private static bool HasPlaceholder(string text)
        {
            int open = text.IndexOf('{');
            return open >= 0 && text.IndexOf('}', open) > open;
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
