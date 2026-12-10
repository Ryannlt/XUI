using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Xui.Shared.Panel.Kit
{
    // A table's parts: lines of cells, a header, names with their regiment tag, badges, stripes and sorting headers.
    // Cells share a line by fixed width or weight, never by what they hold, so the columns of every row line up.
    public sealed class Tables
    {
        private const float BadgeInset = 5f;
        private const int DropPad = 8;
        private const int Sides = 2;

        private readonly KitParts _p;

        public Tables(KitParts parts)
        {
            _p = parts;
        }

        // A one-line row of cells, inset at the sides as every list's rows are.
        public GameObject Line(Transform parent, float height, string name = "Line")
        {
            GameObject row = _p.Node(name, parent);
            KitParts.Size(row, 0f, height);
            _p.Row(row, Sizes.CellGap, new RectOffset((int)Sizes.Pad, (int)Sizes.Pad, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            return row;
        }

        // A line that takes clicks, Raised while picked, as the list rows are.
        public GameObject PickLine(Transform parent, bool picked, System.Action clicked)
        {
            GameObject row = Line(parent, Sizes.Row, KitNames.Row);
            Pickable(row, picked, clicked);
            return row;
        }

        // A row's own buttons, right-aligned; width 0 lets the area take what the cells leave.
        public Transform Actions(Transform line, float width)
        {
            GameObject area = _p.Node("Actions", line);
            if (width > 0f) KitParts.Size(area, width, Sizes.Row);
            _p.Row(area, Sizes.ActionGap).childAlignment = TextAnchor.MiddleRight;
            return area.transform;
        }

        // The box that opens under a picked row: indented, Raised, rounded at the bottom, with a colored edge on its left; its contents stack with a Gap.
        public Transform Drop(Transform list, (float Indent, Color Edge) look)
        {
            GameObject holder = _p.Node("Actions", list);
            _p.Column(holder, 0f, new RectOffset((int)look.Indent, (int)Sizes.Pad, 0, DropPad));
            GameObject box = _p.Node("Box", holder.transform);
            _p.Box(box, Palette.Raised, Color.clear);
            _p.Round(box, Corners.Bottom);
            Stripe(box.transform, look.Edge);
            _p.Column(box, Sizes.Gap, new RectOffset(DropPad + (int)Sizes.Stripe, DropPad, DropPad, DropPad));
            return box.transform;
        }

        // What a drop's contents may fill, from the list's width and the drop's indent.
        public static float DropInner(float listWidth, float indent) => listWidth - indent - Sizes.Pad - DropPad * Sides - Sizes.Stripe;

        // Any row or tile that picks something: Raised while picked, with the marker the pad reads, hover otherwise.
        public void Pickable(GameObject node, bool picked, System.Action clicked) => _p.Pickable(node, picked, clicked);

        // The column labels over a table, Dim and uppercase, with a Line under them.
        public GameObject Header(Transform parent)
        {
            GameObject header = Line(parent, Sizes.Header, "Header");
            _p.Edge(header.transform, Palette.Line, Side.Bottom);
            return header;
        }

        // A column label sized as its rows' cells are, by a fixed width or a weight (weight 1 when it has neither).
        public TextMeshProUGUI HeaderCell(Transform header, string label, (float Width, float Weight) size) =>
            Cell(header, new CellSpec(label.ToUpperInvariant(), size.Width, TextStyle.SmallDim, size.Weight));

        public TextMeshProUGUI Cell(Transform line, CellSpec cell)
        {
            TextMeshProUGUI text = _p.Text(line, cell.Text, cell.Style);
            Fit(text.gameObject, cell);
            return text;
        }

        // A player's name with the regiment tag in Gold; a bot says so after its name.
        public TextMeshProUGUI Name(Transform line, CellSpec cell, bool isBot = false)
        {
            TextMeshProUGUI text = _p.Text(line, isBot ? RichName.Bot(cell.Text) : RichName.Tagged(cell.Text), cell.Style.Rich());
            Fit(text.gameObject, cell);
            return text;
        }

        // A short word in a box bordered in its own color: a kind of kill, a setting's origin.
        public void Badge(Transform line, (string Text, Color Color) mark, float width)
        {
            GameObject slot = _p.Node("Mark", line);
            KitParts.Size(slot, width, Sizes.Row);
            GameObject box = _p.Node("Box", slot.transform);
            KitParts.Stretch((RectTransform)box.transform, BadgeInset);
            _p.Box(box, Color.clear, mark.Color).raycastTarget = false;
            KitParts.Stretch(_p.Text(box.transform, mark.Text, TextStyle.Small.Colored(mark.Color).Aligned(TextAlignmentOptions.Center)).rectTransform, 0f);
        }

        // A thin bar of color down a row's left edge: a faction, a teamkill.
        public void Stripe(Transform line, Color color) => _p.Strip(line, color, (Side.Left, Sizes.Stripe));

        // A header label that sorts: its own node takes the click, so the label never lights up as a bar.
        public void Sorter(Transform header, ButtonSpec spec, float width)
        {
            GameObject node = _p.Node("Sort", header);
            Fit(node, new CellSpec(string.Empty, width, TextStyle.SmallDim));
            _p.Clickable(node, Color.clear, spec.Clicked);
            KitParts.Stretch(_p.Text(node.transform, spec.Label, TextStyle.SmallDim).rectTransform, 0f);
        }

        private static void Fit(GameObject node, CellSpec cell)
        {
            if (cell.Width > 0f) KitParts.Size(node, cell.Width, Sizes.Row);
            else KitParts.Share(node, cell.Weight, Sizes.Row);
        }
    }
}
