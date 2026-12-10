namespace Xui.Shared.Panel.Kit
{
    // The node names the pad reads to know what a control is, after the window's prefix; the kit is the only place that gives them.
    // They are the names the views used before the kit, so the pad's remembered spots keep their keys (memory xui-pad).
    public static class KitNames
    {
        public const string Group = "Group";
        public const string Pill = "Pill";
        public const string Entry = "Entry";
        public const string Row = "Row";
        public const string Pin = "Pin";

        // A marker under a list row that is picked, so the pad never picks it again (which would fold its options away).
        public const string Picked = "Picked";

        // The bar of a tab's modes, for L2 and R2 to find in phase 13.
        public const string ModeBar = "ModeBar";
    }
}
