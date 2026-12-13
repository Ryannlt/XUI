using System;
using System.Collections.Generic;
using System.Text;

namespace Xui.Features.Settings
{
    // Until the next map loads, or the game's own way, until a restart.
    // A rotation whose config sets the variable gets the config's value either way, since its lines run after each map load.
    public enum SettingKeep
    {
        Rotation,
        Keep,
    }

    public sealed class SetRequest
    {
        public SettingKeep Keep { get; set; }

        public List<KeyValuePair<string, string>> Pairs { get; } = new();
    }

    // rc admin set <rotation|keep> <name> <value> [<name> <value> ...], a value of several words in double quotes.
    // The panel's Apply sends its staged changes this way, as few runs as the 512 byte cap allows, so the rate cap never sees a burst.
    public static class SetLine
    {
        public const string Word = "set";
        public const string Usage = "set <rotation|keep> <name> <value> [<name> <value> ...]";
        public const string RotationWord = "rotation";
        public const string KeepWord = "keep";
        private const string Prefix = "admin " + Word + " ";
        private const char Quote = '"';
        private const int PairSize = 2;
        private const int Shortest = 1 + PairSize;

        public static bool TryParse(string[] words, out SetRequest request, out string error)
        {
            request = new SetRequest();
            List<string> tokens = Tokens(string.Join(" ", words));
            error = $"Usage: rc admin {Usage}";
            if (tokens.Count < Shortest || tokens.Count % PairSize == 0 || !TryKeep(tokens[0], out SettingKeep keep)) return false;

            request.Keep = keep;
            for (int i = 1; i < tokens.Count; i += PairSize) request.Pairs.Add(new KeyValuePair<string, string>(tokens[i], tokens[i + 1]));
            error = string.Empty;
            return true;
        }

        // The run texts for these changes, each within maxBytes, in order, with how many changes each one carries.
        public static List<(string Text, int Count)> Write(SettingKeep keep, IEnumerable<KeyValuePair<string, string>> pairs, int maxBytes)
        {
            var runs = new List<(string, int)>();
            int count = 0;
            string head = Prefix + (keep == SettingKeep.Keep ? KeepWord : RotationWord);
            var run = new StringBuilder(head);
            foreach (KeyValuePair<string, string> pair in pairs)
            {
                string part = $" {pair.Key} {Quoted(pair.Value)}";
                if (run.Length > head.Length && Encoding.UTF8.GetByteCount(run + part) > maxBytes)
                {
                    runs.Add((run.ToString(), count));
                    run = new StringBuilder(head);
                    count = 0;
                }
                run.Append(part);
                count++;
            }
            if (count > 0) runs.Add((run.ToString(), count));
            return runs;
        }

        public static string Quoted(string value) => value.IndexOf(' ') >= 0 || value.Length == 0 ? Quote + value + Quote : value;

        // Words split on spaces, except inside double quotes, which are dropped.
        public static List<string> Tokens(string text)
        {
            var tokens = new List<string>();
            var word = new StringBuilder();
            bool quoted = false, started = false;
            foreach (char c in text ?? string.Empty)
            {
                if (c == ' ' && !quoted)
                {
                    Flush(tokens, word, ref started);
                    continue;
                }
                if (c == Quote) quoted = !quoted;
                else word.Append(c);
                started = true;
            }
            Flush(tokens, word, ref started);
            return tokens;
        }

        private static void Flush(List<string> tokens, StringBuilder word, ref bool started)
        {
            if (started) tokens.Add(word.ToString());
            word.Clear();
            started = false;
        }

        private static bool TryKeep(string word, out SettingKeep keep)
        {
            keep = string.Equals(word, KeepWord, StringComparison.OrdinalIgnoreCase) ? SettingKeep.Keep : SettingKeep.Rotation;
            return keep == SettingKeep.Keep || string.Equals(word, RotationWord, StringComparison.OrdinalIgnoreCase);
        }
    }
}
