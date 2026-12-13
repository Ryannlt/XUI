namespace Xui.Shared.Panel.Kit
{
    // The node names the pad reads to know what a control is, after the window's prefix; the kit is the only place that gives them.
    // The pad remembers its spots by these names, so renaming one loses them.
    public static class KitNames
    {
        public const string Group = "Group";
        public const string Pill = "Pill";
        public const string Entry = "Entry";
        public const string Row = "Row";
        public const string Pin = "Pin";

        // A block of a long list's rows, which the pad looks inside.
        public const string Rows = "Rows";

        // A heading between pills, which belongs to no group.
        public const string Divider = "Divider";

        // A marker under a list row that is picked, so the pad never picks it again (which would fold its options away).
        public const string Picked = "Picked";

        // The bar holding a tab's sections.
        public const string ModeBar = "ModeBar";

        // A tab's sections, one per tab, which L2 and R2 step through: the group and each of its buttons.
        public const string Sections = "Sections";
        public const string Section = "Section";

        // What a shoulder button, the back button or a click beside a list already does, so the pad never stops on them.
        public const string Tab = "Tab";
        public const string Close = "Close";
        public const string Catcher = "Catcher";
    }
}
