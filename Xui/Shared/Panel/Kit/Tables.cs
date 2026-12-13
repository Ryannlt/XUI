using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Xui.Shared.Panel.Kit
{
    // Cells share a line by fixed width or weight, never by what they hold, so the columns of every row line up.
    public sealed class Tables
    {
        private const float BadgeInset = 5f;
        private const int DropTop = 4;
        private const int DropBottom = 10;

        private readonly KitParts _p;

        public Tables(KitParts parts)
        {
            _p = parts;
        }

        public GameObject Line(Transform parent, float height, string name = "Line")
        {
            GameObject row = _p.Node(name, parent);
            KitParts.Size(row, 0f, height);
            _p.Row(row, Sizes.CellGap, new RectOffset((int)Sizes.Pad, (int)Sizes.Pad, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            return row;
        }

        public GameObject PickLine(Transform parent, bool picked, System.Action clicked)
        {
            GameObject row = Line(parent, Sizes.Row, KitNames.Row);
            Pickable(row, picked, clicked);
            return row;
        }

        // A width of 0 lets the area take what the cells leave.
        public Transform Actions(Transform line, float width)
        {
            GameObject area = _p.Node("Actions", line);
            if (width > 0f) KitParts.Size(area, width, Sizes.Row);
            _p.Row(area, Sizes.ActionGap).childAlignment = TextAnchor.MiddleRight;
            return area.transform;
        }

        // Joined to the picked row above it: one fill and one stripe down both, its content starting at the indent.
        public Transform Drop(GameObject row, (float Indent, Color Stripe) look)
        {
            _p.Round(row, Corners.Top);
            GameObject box = _p.Node("Actions", row.transform.parent);
            _p.Box(box, Palette.Raised, Color.clear);
            _p.Round(box, Corners.Bottom);
            Stripe(box.transform, look.Stripe);
            _p.Column(box, Sizes.Gap, new RectOffset((int)look.Indent, (int)Sizes.Pad, DropTop, DropBottom));
            return box.transform;
        }

        public static float DropInner(float listWidth, float indent) => listWidth - indent - Sizes.Pad;

        public void Pickable(GameObject node, bool picked, System.Action clicked) => _p.Pickable(node, picked, clicked);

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

        public TextMeshProUGUI Name(Transform line, CellSpec cell, bool isBot = false)
        {
            TextMeshProUGUI text = _p.Text(line, isBot ? RichName.Bot(cell.Text) : RichName.Tagged(cell.Text), cell.Style.Rich());
            Fit(text.gameObject, cell);
            return text;
        }

        public void Badge(Transform line, (string Text, Color Color) mark, float width)
        {
            GameObject slot = _p.Node("Mark", line);
            KitParts.Size(slot, width, Sizes.Row);
            GameObject box = _p.Node("Box", slot.transform);
            KitParts.Stretch((RectTransform)box.transform, BadgeInset);
            _p.Box(box, Color.clear, mark.Color).raycastTarget = false;
            KitParts.Stretch(_p.Text(box.transform, mark.Text, TextStyle.Small.Colored(mark.Color).Aligned(TextAlignmentOptions.Center)).rectTransform, 0f);
        }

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
