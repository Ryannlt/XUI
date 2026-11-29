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
        public const string AccessPrefix = "core.";
        public const int NoTarget = -1;

        public static readonly CommandRule Unknown = new(string.Empty, OtherCategory, RuleFlags.None);

        public CommandRule(string words, string category, RuleFlags flags, int targetWord = NoTarget)
        {
            Words = words;
            Category = category;
            Flags = flags;
            TargetWord = targetWord;
        }

        public string Words { get; }
        public string Category { get; }
        public RuleFlags Flags { get; }

        // Which word of the run text, counted from 0, names the player it acts on: an id, or a group word such as all.
        public int TargetWord { get; }

        public bool IsDelegable => (Flags & RuleFlags.Delegable) != 0;
        public bool IsOutputSafe => (Flags & RuleFlags.SafeOutput) != 0;

        // The grant that allows it, as core.serverAdmin.kick.
        public string Access => AccessPrefix + Words.Replace(' ', '.');
    }

    public enum SlotKind
    {
        Number,
        Choice,
    }

    // A number or choice of an rc command that a group's restriction can narrow, and which word of the run text, counted from 0, holds it.
    public sealed class ArgSlot
    {
        public ArgSlot(string words, string option, int word, SlotKind kind)
        {
            Words = words;
            Option = option;
            Word = word;
            Kind = kind;
        }

        public string Words { get; }
        public string Option { get; }
        public int Word { get; }
        public SlotKind Kind { get; }
    }

    // One entry of the Commands page and the rc words it runs, so a group is shown only the entries it may use.
    public sealed class EntryCover
    {
        public EntryCover(string category, string label, params string[] words)
        {
            Category = category;
            Label = label;
            Words = words;
        }

        public string Category { get; }
        public string Label { get; }
        public string[] Words { get; }
    }
}
