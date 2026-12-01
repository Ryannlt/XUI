using System;

namespace Xui.Shared.Players
{
    // The game hands over a name that already starts with the regiment tag ("[45e] Ryan" with tag "[45e]"), so the panel would show the tag twice.
    public static class PlayerName
    {
        private const string Open = "[";
        private const string Close = "]";

        // The name with a leading copy of the tag taken off, bracketed or bare; a name that only looks like it starts with the tag stays whole.
        public static string WithoutTag(string name, string tag)
        {
            if (string.IsNullOrEmpty(name) || string.IsNullOrWhiteSpace(tag)) return name ?? string.Empty;

            string bare = tag.Trim();
            foreach (string prefix in new[] { bare, Open + bare + Close })
            {
                if (!name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || name.Length == prefix.Length) continue;
                string rest = name.Substring(prefix.Length);
                if (prefix.EndsWith(Close, StringComparison.Ordinal) || char.IsWhiteSpace(rest[0])) return rest.TrimStart();
            }
            return name;
        }
    }
}
