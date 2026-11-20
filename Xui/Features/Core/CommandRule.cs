using System;

namespace Xui.Features.Core
{
    [Flags]
    public enum RuleFlags
    {
        None = 0,
        Delegable = 1,
        SafeOutput = 2,
    }

    // What the catalog says about one rc command or one of its words: its category, whether a group may ever be given it, and whether a non-admin may read what it prints.
    public sealed class CommandRule
    {
        public const string OtherCategory = "Other";

        public static readonly CommandRule Unknown = new(string.Empty, OtherCategory, RuleFlags.None);

        public CommandRule(string words, string category, RuleFlags flags)
        {
            Words = words;
            Category = category;
            Flags = flags;
        }

        public string Words { get; }
        public string Category { get; }
        public RuleFlags Flags { get; }
        public bool IsDelegable => (Flags & RuleFlags.Delegable) != 0;
        public bool IsOutputSafe => (Flags & RuleFlags.SafeOutput) != 0;
    }
}
