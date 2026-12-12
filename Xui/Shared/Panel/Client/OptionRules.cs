using System;
using System.Collections.Generic;
using System.Text;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.Client
{
    // Which options and choices an entry shows: a When rule shows its option or choice only while each named option's value is one of those listed.
    // A hidden option counts as empty and is never sent, so rules can chain; the depth cap stops a loop in a careless page.
    public sealed class OptionRules
    {
        private const int MaxDepth = 4;
        private const char Shown = '1';
        private const char Hidden = '0';
        private const char OptionEnd = '|';

        private readonly Func<PanelEntry, PanelOption, string> _stored;

        // The stored value is what was typed, or the server's, before any rule is applied.
        public OptionRules(Func<PanelEntry, PanelOption, string> stored)
        {
            _stored = stored;
        }

        public bool Shows(PanelEntry entry, PanelOption option) => Passes(entry, option.When, 0);

        public bool Shows(PanelEntry entry, PanelChoice choice) => Passes(entry, choice.When, 0);

        public string ValueOf(PanelEntry entry, PanelOption option) => Value(entry, option, 0);

        // Whether two values of an option say the same: a switch is off whatever isn't On, and 5 is 5.0.
        public static bool Same(PanelOption option, string a, string b)
        {
            if (option.Type == OptionTypes.Flag) return a == CommandText.On == (b == CommandText.On);
            if (option.Type != OptionTypes.Number) return string.Equals(a, b, StringComparison.Ordinal);
            return NumberText.TryRead(a, out double left) && NumberText.TryRead(b, out double right) ? left.Equals(right) : a == b;
        }

        // Changes whenever an option or choice of the entry appears or disappears, so the view knows to draw the entry again.
        public string Signature(PanelEntry entry)
        {
            var text = new StringBuilder();
            foreach (PanelOption option in entry.Options)
            {
                text.Append(Shows(entry, option) ? Shown : Hidden);
                foreach (PanelChoice choice in option.Values) text.Append(Shows(entry, choice) ? Shown : Hidden);
                text.Append(OptionEnd);
            }
            return text.ToString();
        }

        private bool Passes(PanelEntry entry, Dictionary<string, List<string>> when, int depth)
        {
            if (when.Count == 0 || depth >= MaxDepth) return true;

            foreach (KeyValuePair<string, List<string>> rule in when)
            {
                PanelOption named = entry.Options.Find(o => o.Name == rule.Key);
                string value = named == null ? string.Empty : Value(entry, named, depth + 1);
                if (!rule.Value.Exists(v => string.Equals(v, value, StringComparison.OrdinalIgnoreCase))) return false;
            }
            return true;
        }

        // A value whose choice is now hidden gives way to the first choice still shown, which is what the face shows and a Run sends.
        private string Value(PanelEntry entry, PanelOption option, int depth)
        {
            if (!Passes(entry, option.When, depth)) return string.Empty;

            string value = _stored(entry, option);
            PanelChoice picked = option.Values.Find(c => string.Equals(c.Value, value, StringComparison.OrdinalIgnoreCase));
            if (picked == null || Passes(entry, picked.When, depth)) return value;

            PanelChoice first = option.Values.Find(c => Passes(entry, c.When, depth));
            return first != null ? first.Value : string.Empty;
        }
    }
}
