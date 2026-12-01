using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Players.Client;
using Xui.Shared.Panel.View;

namespace Xui.Features.Players.View
{
    // The Players tab's rows: section headers, one line per player, regiments, and the picked player's dropdown of actions.
    // List draws actions as words; Split, with half the room, draws them as icons, and the dropdown's caption names whichever the pointer is on.
    public sealed class RosterRows
    {
        private const float ListWidth = 1060f;
        private const float SplitWidth = 530f;
        private const float IdWidth = 36f;
        private const float MarkWidth = 52f;
        private const float ListQuickWidth = 280f;
        private const float StateWidth = 54f;
        private const float CountWidth = 110f;
        private const float FoldWidth = 16f;
        private const float Spacing = 8f;
        private const float ButtonGap = 3f;
        private const float CategoryGap = 14f;
        private const float Stripe = 3f;
        private const float Half = 0.5f;
        private const float SmallHeight = 28f;
        private const float IconButton = 32f;
        private const float IconSize = 16f;
        private const float SectionHeight = 28f;
        private const float BadgeInset = 5f;
        private const float CaptionHeight = 22f;

        // Both sides of a compact button's label.
        private const float SmallPadding = 20f;
        private const int Inset = 16;
        private const int DropIndent = 40;
        private const int DropPad = 8;
        private const int Pair = 2;
        private const int ListQuick = 4;
        private const int SplitQuick = 2;
        private const string Gold = "#D9B365";
        private const string Dim = "#9A8F96";
        private const string More = "All commands";
        private const string MoreShort = "More";
        private const string IconHint = "Point at a button for its name.";
        private const string WordHint = "Kick and Ban ask twice.";

        private readonly Widgets _w;
        private readonly RosterPresenter _presenter;
        private readonly ActionIcons _icons = new();

        public RosterRows(Widgets widgets, RosterPresenter presenter)
        {
            _w = widgets;
            _presenter = presenter;
        }

        public void Header(Transform parent, bool compact)
        {
            GameObject row = Line(parent, "Header", Sizes.Row);
            _w.Edge(row.transform, Palette.Line, Side.Bottom);
            Sorter(row.transform, new ButtonSpec("ID", () => _presenter.SetSort(RosterSort.Id)), IdWidth);
            Fixed(Cell(row.transform, string.Empty, TextStyle.SmallDim), MarkWidth);
            Sorter(row.transform, new ButtonSpec("Class", () => _presenter.SetSort(RosterSort.Class)), MarkWidth);
            Sorter(row.transform, new ButtonSpec("Name", () => _presenter.SetSort(RosterSort.Name)), 0f);
            if (!compact) Fixed(Cell(row.transform, "State", TextStyle.SmallDim), StateWidth);
            Widgets.Size(_w.Node("Actions", row.transform), QuickWidth(compact), Sizes.Row);
        }

        // The quick buttons sit in a fixed area, so State lines up with its header whatever a row's buttons are.
        private static float QuickWidth(bool compact) => compact ? SplitQuick * (IconButton + ButtonGap) : ListQuickWidth;

        public void Section(Transform list, RosterSection section, bool compact)
        {
            bool named = section.Name.Length > 0;
            if (named) SectionHeader(list, section);
            if (named && _presenter.IsFolded(section.Name)) return;

            foreach (RosterPlayer player in section.Players) Player(list, player, compact);
        }

        public void Regiment(Transform list, RosterSection regiment)
        {
            bool open = _presenter.IsOpen(regiment.Name);
            GameObject row = Line(list, "Regiment", Sizes.Row);
            _w.Clickable(row, open ? Palette.Hover : Color.clear, () => _presenter.ToggleRegiment(regiment.Name));
            _w.FoldMark(row.transform, FoldWidth, open);
            Grow(Rich(Cell(row.transform, $"<color={Gold}><noparse>{regiment.Name}</noparse></color>  {regiment.Players.Count} players", TextStyle.Small)));
            Fixed(Cell(row.transform, $"{Count(regiment, p => p.Side == PlayerSide.Attacking)} attacking", TextStyle.SmallDim), CountWidth);
            Fixed(Cell(row.transform, $"{Count(regiment, p => p.Side == PlayerSide.Defending)} defending", TextStyle.SmallDim), CountWidth);
            Fixed(Cell(row.transform, $"{Count(regiment, p => p.IsAlive)} alive", TextStyle.SmallDim), CountWidth);
            if (!open) return;

            foreach (RosterPlayer player in regiment.Players) Player(list, player, false);
        }

        private void Player(Transform list, RosterPlayer player, bool compact)
        {
            bool picked = player.PlayerId == _presenter.Picked;
            GameObject row = Line(list, "Player", Sizes.Row);
            _w.Clickable(row, picked ? Palette.AccentFill : Color.clear, () => _presenter.Pick(player.PlayerId));
            StripeOf(row.transform, FactionColors.Of(player.Faction));
            Cells(row.transform, player, compact);
            var context = new DropContext(player, compact, null);
            GameObject area = _w.Node("Quick", row.transform);
            Widgets.Size(area, QuickWidth(compact), Sizes.Row);
            _w.Row(area, ButtonGap).childAlignment = TextAnchor.MiddleRight;
            List<RosterAction> quick = _presenter.ActionsFor(player).FindAll(action => action.Quick);
            for (int i = 0; i < Math.Min(compact ? SplitQuick : ListQuick, quick.Count); i++) ActionButton(area.transform, quick[i], context);
            if (picked) Drop(list, player, compact);
        }

        private void Cells(Transform row, RosterPlayer player, bool compact)
        {
            Fixed(Cell(row, player.PlayerId.ToString(), TextStyle.SmallDim.Aligned(TextAlignmentOptions.MidlineRight)), IdWidth);
            Badge(row, player.Platform);
            Badge(row, ClassCodes.Of(player));
            string tag = player.RegimentTag.Length > 0 ? $"<color={Gold}><noparse>{player.RegimentTag}</noparse></color> " : string.Empty;
            TextStyle style = player.IsAlive ? TextStyle.Small : TextStyle.SmallDim;
            Grow(Rich(Cell(row, $"{tag}<noparse>{player.Name}</noparse>", style)));
            if (!compact) Fixed(Cell(row, player.IsAlive ? "Alive" : "Dead", TextStyle.SmallDim), StateWidth);
        }

        // The mockup's dropdown: an indented box with an Accent edge, each category kept whole and flowing along the line, then the caption.
        private void Drop(Transform list, RosterPlayer player, bool compact)
        {
            GameObject holder = _w.Node("Actions", list);
            _w.Column(holder, 0f, new RectOffset(DropIndent, Inset, 0, DropPad));
            GameObject box = _w.Node("Box", holder.transform);
            _w.Box(box, Palette.Raised, Color.clear);
            _w.Round(box, Corners.Bottom);
            StripeOf(box.transform, Palette.Accent);
            _w.Column(box, Sizes.Gap, new RectOffset(DropPad + (int)Stripe, DropPad, DropPad, DropPad));
            float width = (compact ? SplitWidth : ListWidth) - DropIndent - Inset - DropPad * Pair - Stripe;
            var flow = new Flow(_w, box.transform, width) { LineHeight = SmallHeight };
            TextMeshProUGUI caption = Caption(box.transform, compact);
            var context = new DropContext(player, compact, caption);
            foreach (List<RosterAction> category in Categories(_presenter.ActionsFor(player))) flow.Add(Category(flow.Box, category, context));
            flow.Add(Category(flow.Box, null, context));
            if (_presenter.Writing) _w.Field(box.transform, $"Message to {player.Name}, Enter sends", text => _presenter.SendMessage(player, text)).ActivateInputField();
            caption.transform.SetAsLastSibling();
        }

        // A category's label and buttons as one item, so a line never splits them; null makes the closing More item.
        private GameObject Category(Transform parent, List<RosterAction> actions, DropContext context)
        {
            GameObject block = _w.Node("Category", parent);
            _w.Row(block, ButtonGap, new RectOffset(0, (int)CategoryGap, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            float width = CategoryGap;
            if (actions == null) width += Button(block.transform, new ButtonSpec(context.Icons ? MoreShort : More, () => _presenter.OpenCommands(context.Player)), context);
            else
            {
                width += Label(block.transform, actions[0].Category) + ButtonGap;
                foreach (RosterAction action in actions) width += ActionButton(block.transform, action, context) + ButtonGap;
            }
            Widgets.Size(block, width, SmallHeight);
            return block;
        }

        private static List<List<RosterAction>> Categories(List<RosterAction> actions)
        {
            var categories = new List<List<RosterAction>>();
            foreach (RosterAction action in actions)
            {
                if (categories.Count == 0 || categories[^1][0].Category != action.Category) categories.Add(new List<RosterAction>());
                categories[^1].Add(action);
            }
            return categories;
        }

        private float ActionButton(Transform parent, RosterAction action, DropContext context)
        {
            RosterPlayer player = context.Player;
            bool armed = _presenter.IsArmed(player, action);
            var spec = new ButtonSpec(armed ? "Confirm" : action.Label, () => _presenter.Run(player, action), armed);
            GameObject node = context.Icons && !armed ? IconOrWord(parent, spec) : Word(parent, spec);
            if (context.Caption != null) node.AddComponent<PointerRelay>().Entered = () => context.Caption.text = $"{action.Label}: <color={Dim}>{action.Help}</color>";
            return LayoutWidth(node);
        }

        private float Button(Transform parent, ButtonSpec spec, DropContext context) => LayoutWidth(context.Icons ? IconOrWord(parent, spec) : Word(parent, spec));

        // A compact button: its fill turns Accent and its label dark while a confirm is armed.
        private GameObject Word(Transform parent, ButtonSpec spec)
        {
            GameObject node = _w.Node("Button", parent);
            TextStyle style = spec.Primary ? TextStyle.Small.Colored(Palette.OnAccent) : TextStyle.Small;
            TextMeshProUGUI text = _w.Text(node.transform, spec.Label, style.Aligned(TextAlignmentOptions.Center));
            Widgets.Stretch(text.rectTransform, 0f);
            Widgets.Size(node, text.GetPreferredValues(spec.Label).x + SmallPadding, SmallHeight);
            _w.Clickable(node, spec.Primary ? Palette.Accent : Palette.Window, spec.Clicked);
            return node;
        }

        private GameObject IconOrWord(Transform parent, ButtonSpec spec)
        {
            Sprite sprite = _icons.For(spec.Label);
            if (sprite == null) return Word(parent, spec);

            GameObject node = _w.Node("Icon", parent);
            Widgets.Size(node, IconButton, SmallHeight);
            _w.Clickable(node, Palette.Window, spec.Clicked);
            GameObject icon = _w.Node("Glyph", node.transform);
            Widgets.Stretch((RectTransform)icon.transform, (SmallHeight - IconSize) * Half);
            Image image = icon.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.color = Palette.Ink;
            image.raycastTarget = false;
            return node;
        }

        private float Label(Transform parent, string category)
        {
            TextMeshProUGUI label = _w.Text(parent, category.ToUpperInvariant(), TextStyle.SmallDim.Strong());
            float width = label.GetPreferredValues(label.text).x;
            Widgets.Size(label.gameObject, width, SmallHeight);
            return width;
        }

        private TextMeshProUGUI Caption(Transform box, bool icons)
        {
            TextMeshProUGUI caption = Rich(_w.Text(box, icons ? IconHint : WordHint, TextStyle.SmallDim));
            Widgets.Size(caption.gameObject, 0f, CaptionHeight);
            return caption;
        }

        private void SectionHeader(Transform list, RosterSection section)
        {
            GameObject header = Line(list, "Section", SectionHeight);
            _w.Clickable(header, Palette.Rail, () => _presenter.ToggleFold(section.Name));
            _w.FoldMark(header.transform, FoldWidth, !_presenter.IsFolded(section.Name));
            if (section.Faction.HasValue) _w.Swatch(header.transform, FactionColors.Of(section.Faction));
            string text = $"{section.Name} ({section.Players.Count}, {Count(section, p => p.IsAlive)} alive)";
            Grow(Cell(header.transform, text.ToUpperInvariant(), TextStyle.SmallDim.Strong()));
        }

        // A header label that sorts: its own node takes the click, so the label never lights up as a bar.
        private void Sorter(Transform row, ButtonSpec spec, float width)
        {
            GameObject node = _w.Node("Sort", row);
            LayoutElement size = Widgets.Size(node, width, Sizes.Row);
            if (width <= 0f) size.flexibleWidth = 1f;
            _w.Clickable(node, Color.clear, spec.Clicked);
            Widgets.Stretch(_w.Text(node.transform, spec.Label, TextStyle.SmallDim).rectTransform, 0f);
        }

        private void Badge(Transform row, string text)
        {
            GameObject slot = _w.Node("Mark", row);
            Widgets.Size(slot, MarkWidth, Sizes.Row);
            GameObject box = _w.Node("Box", slot.transform);
            Widgets.Stretch((RectTransform)box.transform, BadgeInset);
            _w.Box(box, Color.clear, Palette.Line);
            Widgets.Stretch(_w.Text(box.transform, text, TextStyle.SmallDim.Aligned(TextAlignmentOptions.Center)).rectTransform, 0f);
        }

        private void StripeOf(Transform row, Color color)
        {
            GameObject stripe = _w.Node("Side", row);
            stripe.AddComponent<LayoutElement>().ignoreLayout = true;
            var rect = (RectTransform)stripe.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.up;
            rect.pivot = new Vector2(0f, Half);
            rect.sizeDelta = new Vector2(Stripe, 0f);
            rect.anchoredPosition = Vector2.zero;
            Image image = stripe.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        // One row tall; the caller gives it a width or lets it grow.
        private TextMeshProUGUI Cell(Transform row, string text, TextStyle style)
        {
            TextMeshProUGUI cell = _w.Text(row, text, style);
            Widgets.Size(cell.gameObject, 0f, Sizes.Row);
            return cell;
        }

        // Names and tags arrive inside noparse, so only XUI's own color tags are read as markup.
        private static TextMeshProUGUI Rich(TextMeshProUGUI cell)
        {
            cell.richText = true;
            return cell;
        }

        private static void Fixed(TextMeshProUGUI cell, float width) => Widgets.Size(cell.gameObject, width, 0f);

        private static void Grow(TextMeshProUGUI cell) => cell.GetComponent<LayoutElement>().flexibleWidth = 1f;

        private static float LayoutWidth(GameObject node) => node.GetComponent<LayoutElement>().preferredWidth;

        private GameObject Line(Transform parent, string name, float height)
        {
            GameObject row = _w.Node(name, parent);
            Widgets.Size(row, 0f, height);
            _w.Row(row, Spacing, new RectOffset(Inset, Inset, 0, 0)).childAlignment = TextAnchor.MiddleLeft;
            return row;
        }

        private static int Count(RosterSection section, Predicate<RosterPlayer> counted) => section.Players.FindAll(counted).Count;

        // Who the buttons act on, whether they draw as icons, and the dropdown's caption to name them (null on a row).
        private readonly struct DropContext
        {
            public DropContext(RosterPlayer player, bool icons, TextMeshProUGUI caption)
            {
                Player = player;
                Icons = icons;
                Caption = caption;
            }

            public RosterPlayer Player { get; }

            public bool Icons { get; }

            public TextMeshProUGUI Caption { get; }
        }
    }
}
