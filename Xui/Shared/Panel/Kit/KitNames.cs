namespace Xui.Shared.Panel.Kit
{
    // The node names the pad reads to know what a control is, after the window's prefix; the kit is the only place that gives them.
    // They are the names the views used before the kit, so the pad's remembered spots keep their keys.
    public static class KitNames
    {
        public const string Group = "Group";
        public const string Pill = "Pill";
        public const string Entry = "Entry";
        public const string Row = "Row";
        public const string Pin = "Pin";

        // A heading between pills, which belongs to no group.
        public const string Divider = "Divider";

        // A marker under a list row that is picked, so the pad never picks it again (which would fold its options away).
        public const string Picked = "Picked";

        // The bar holding a tab's sections.
        public const string ModeBar = "ModeBar";

        // A tab's sections, one per tab, which L2 and R2 step through: the group and each of its buttons.
        public const string Sections = "Sections";
        public const string Section = "Section";
    }
}
