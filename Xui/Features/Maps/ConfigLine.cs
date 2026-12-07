using System;

namespace Xui.Features.Maps
{
    // One line of a server config as the game reads it: a '#' anywhere cuts the line unless a backslash comes right before it.
    public readonly struct ConfigLine
    {
        public const string RotationStart = "!map_rotation start";
        public const string RotationEnd = "!map_rotation end";

        private ConfigLine(string text)
        {
            Text = text;
            int space = text.IndexOf(' ');
            Key = space < 0 ? text : text.Substring(0, space);
            Value = space < 0 ? string.Empty : text.Substring(space + 1).Trim();
        }

        public string Text { get; }

        public string Key { get; }

        public string Value { get; }

        public bool IsEmpty => Text.Length == 0;

        public static ConfigLine Read(string raw) => new(StripComment(raw ?? string.Empty).Trim());

        public bool Is(string key) => string.Equals(Key, key, StringComparison.OrdinalIgnoreCase);

        private static string StripComment(string raw)
        {
            int at = raw.IndexOf('#');
            while (at > 0 && raw[at - 1] == '\\')
            {
                raw = raw.Remove(at - 1, 1);
                at = raw.IndexOf('#', at);
            }
            return at < 0 ? raw : raw.Substring(0, at);
        }
    }
}
