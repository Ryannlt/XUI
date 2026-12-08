using System;
using System.Collections.Generic;

namespace Xui.Shared.Panel.Pad
{
    [Flags]
    public enum NavFlags
    {
        None = 0,

        // Scrolled out of its column's view: never reached from another zone.
        OutOfView = 1,

        // The rows of an open group: the d-pad leaves them only to the right (Ryan, 2026-12-07).
        GroupZone = 2,
    }

    // A control as the pad sees it: where it is, the zone it belongs to (a column, a bar, an open group), and the group zone it heads if it is an open group's pill.
    public readonly struct NavItem
    {
        public NavItem(NavBox box, string zone, NavFlags flags, string opens)
        {
            Box = box;
            Zone = zone;
            Flags = flags;
            Opens = opens ?? string.Empty;
        }

        public NavBox Box { get; }
        public string Zone { get; }
        public NavFlags Flags { get; }
        public string Opens { get; }

        public bool Has(NavFlags flag) => (Flags & flag) != 0;
    }

    // One press of the d-pad: the selection's index and the way pushed, each part -1, 0 or 1 with y up.
    public readonly struct NavStep
    {
        public NavStep(int from, (int X, int Y) way)
        {
            From = from;
            Way = way;
        }

        public int From { get; }
        public (int X, int Y) Way { get; }
    }

    // Every tab moves by the same rule: inside the selection's zone first, and only past its edge into another zone, landing where that zone was left.
    // An open group counts its pill as its own, so down from the pill goes in and up from its first row comes back out.
    public static class NavMove
    {
        // The index to go to, or -1 to stay; remembered gives a zone's last selection, or -1.
        public static int Next(IReadOnlyList<NavItem> items, NavStep step, Func<string, int> remembered)
        {
            NavItem start = items[step.From];
            int near = Nearest(items, step, i => SameArea(start, items[i]));
            if (near >= 0) return near;
            if (start.Has(NavFlags.GroupZone) && step.Way.X <= 0) return -1;

            int cross = Nearest(items, step, i => items[i].Zone != start.Zone && !items[i].Has(NavFlags.OutOfView));
            if (cross < 0) return -1;
            int back = remembered(items[cross].Zone);
            return back >= 0 ? back : cross;
        }

        public static bool SameArea(NavItem a, NavItem b) =>
            b.Zone == a.Zone || (a.Opens.Length > 0 && b.Zone == a.Opens) || (b.Opens.Length > 0 && b.Opens == a.Zone);

        private static int Nearest(IReadOnlyList<NavItem> items, NavStep step, Predicate<int> wanted)
        {
            var boxes = new List<NavBox>();
            var indexes = new List<int>();
            for (int i = 0; i < items.Count; i++)
            {
                if (i == step.From || !wanted(i)) continue;
                boxes.Add(items[i].Box);
                indexes.Add(i);
            }
            int picked = NavPick.Nearest(items[step.From].Box, boxes, step.Way);
            return picked < 0 ? -1 : indexes[picked];
        }
    }
}
