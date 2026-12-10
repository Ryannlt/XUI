using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Players.Client;
using Xui.Shared.Panel.Kit;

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
        private const float ButtonGap = 3f;
        private const float CategoryGap = 14f;
        private const float CaptionHeight = 22f;
        private const int DropIndent = 40;
        private const int ListQuick = 4;
        private const int SplitQuick = 2;
        private const string More = "All commands";
        private const string MoreShort = "More";
        private const string IconHint = "Point at a button for its name.";
        private const string WordHint = "Kick and Ban ask twice.";

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly RosterPresenter _presenter;
        private readonly ActionIcons _icons = new();

        public RosterRows(UiKit kit, RosterPresenter presenter)
        {
            _kit = kit;
            _w = kit.Parts;
            _presenter = presenter;
        }

        public void Header(Transform parent, bool compact)
        {
            Transform row = _kit.Tables.Header(parent).transform;
            _kit.Tables.Sorter(row, new ButtonSpec("ID", () => _presenter.SetSort(RosterSort.Id)), IdWidth);
            _kit.Tables.Cell(row, new CellSpec(string.Empty, MarkWidth, TextStyle.SmallDim));
            _kit.Tables.Sorter(row, new ButtonSpec("Class", () => _presenter.SetSort(RosterSort.Class)), MarkWidth);
            _kit.Tables.Sorter(row, new ButtonSpec("Name", () => _presenter.SetSort(RosterSort.Name)), 0f);
            if (!compact) _kit.Tables.Cell(row, new CellSpec("State", StateWidth, TextStyle.SmallDim));
            KitParts.Size(_w.Node("Actions", row), QuickWidth(compact), Sizes.Row);
        }

        // The quick buttons sit in a fixed area, so State lines up with its header whatever a row's buttons are.
        private static float QuickWidth(bool compact) => compact ? SplitQuick * (Sizes.IconButton + ButtonGap) : ListQuickWidth;

        public void Section(Transform list, RosterSection section, bool compact)
        {
            bool named = section.Name.Length > 0;
            if (named) SectionHeader(list, section);
            if (named && _presenter.IsFolded(section.Name)) return;

            foreach (RosterPlayer player in section.Players) Player(list, player, compact);
        }

        // A regiment's name is its tag, so it reads Gold as tags do everywhere.
        public void Regiment(Transform list, RosterSection regiment)
        {
            bool open = _presenter.IsOpen(regiment.Name);
            GameObject row = _kit.Tables.Line(list, Sizes.Row, "Regiment");
            _w.Clickable(row, open ? Palette.Hover : Color.clear, () => _presenter.ToggleRegiment(regiment.Name));
            _kit.Lists.FoldMark(row.transform, FoldWidth, open);
            string name = $"{RichName.Colored(RichName.Plain(regiment.Name), Palette.Gold)}  {regiment.Players.Count} players";
            _kit.Tables.Cell(row.transform, new CellSpec(name, 0f, TextStyle.Small.Rich()));
            _kit.Tables.Cell(row.transform, new CellSpec($"{Count(regiment, p => p.Side == PlayerSide.Attacking)} attacking", CountWidth, TextStyle.SmallDim));
            _kit.Tables.Cell(row.transform, new CellSpec($"{Count(regiment, p => p.Side == PlayerSide.Defending)} defending", CountWidth, TextStyle.SmallDim));
            _kit.Tables.Cell(row.transform, new CellSpec($"{Count(regiment, p => p.IsAlive)} alive", CountWidth, TextStyle.SmallDim));
            if (!open) return;

            foreach (RosterPlayer player in regiment.Players) Player(list, player, false);
        }

        private void Player(Transform list, RosterPlayer player, bool compact)
        {
            bool picked = player.PlayerId == _presenter.Picked;
            GameObject row = _kit.Tables.Line(list, Sizes.Row, "Player");
            _kit.Tables.Pickable(row, picked, () => _presenter.Pick(player.PlayerId));
            _kit.Tables.Stripe(row.transform, FactionColors.Of(player.Faction));
            Cells(row.transform, player, compact);
            var context = new DropContext(player, compact, null);
            Transform area = _kit.Tables.Actions(row.transform, QuickWidth(compact));
            List<RosterAction> quick = _presenter.ActionsFor(player).FindAll(action => action.Quick);
            for (int i = 0; i < Math.Min(compact ? SplitQuick : ListQuick, quick.Count); i++) ActionButton(area, quick[i], context);
            if (picked) Drop(list, player, compact);
        }

        private void Cells(Transform row, RosterPlayer player, bool compact)
        {
            _kit.Tables.Cell(row, new CellSpec(player.PlayerId.ToString(), IdWidth, TextStyle.SmallDim.Aligned(TextAlignmentOptions.Right)));
            _kit.Tables.Badge(row, (player.Platform, Palette.Dim), MarkWidth);
            ClassMark(row, player);
            string tag = player.RegimentTag.Length > 0 ? $"{RichName.Colored(RichName.Plain(player.RegimentTag), Palette.Gold)} " : string.Empty;
            TextStyle style = player.IsAlive ? TextStyle.Small : TextStyle.SmallDim;
            _kit.Tables.Cell(row, new CellSpec($"{tag}{RichName.Plain(player.Name)}", 0f, style.Rich()));
            if (!compact) _kit.Tables.Cell(row, new CellSpec(player.IsAlive ? "Alive" : "Dead", StateWidth, TextStyle.SmallDim));
        }

        // The game's class icon for a spawned player, else the class's letters.
        private void ClassMark(Transform row, RosterPlayer player)
        {
            Sprite icon = player.IsAlive && player.Spawn != null ? _kit.Sprites.ClassOf(player.PlayerId, player.Spawn.PlayerClass) : null;
            if (icon == null)
            {
                _kit.Tables.Badge(row, (ClassCodes.Of(player), Palette.Dim), MarkWidth);
                return;
            }
            GameObject slot = _w.Node("Mark", row);
            KitParts.Size(slot, MarkWidth, Sizes.Row);
            KitParts.Centered((RectTransform)_w.Icon(slot.transform, new IconSpec(icon, string.Empty)).transform, new Vector2(Sizes.Icon, Sizes.Icon));
        }

        // The mockup's dropdown, each category kept whole and flowing along the line, then the caption.
        // Its edge is Accent in List mode and the player's side color in Split mode, where each column is one side (Ryan, 2026-12-10).
        private void Drop(Transform list, RosterPlayer player, bool compact)
        {
            Transform box = _kit.Tables.Drop(list, (DropIndent, compact ? FactionColors.Of(player.Faction) : Palette.Accent));
            var flow = new Flow(_w, box, Tables.DropInner(compact ? SplitWidth : ListWidth, DropIndent)) { LineHeight = Sizes.CompactButton };
            TextMeshProUGUI caption = Caption(box, compact);
            var context = new DropContext(player, compact, caption);
            foreach (List<RosterAction> category in Categories(_presenter.ActionsFor(player))) flow.Add(Category(flow.Box, category, context));
            flow.Add(Category(flow.Box, null, context));
            if (_presenter.Writing) _kit.Fields.Text(box, new FieldSpec(string.Empty, $"Message to {player.Name}, Enter sends"), text => _presenter.SendMessage(player, text)).ActivateInputField();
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
            KitParts.Size(block, width, Sizes.CompactButton);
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

        // Kick and Ban ask twice through the kit's confirm, so an armed one reads Confirm in its word button.
        private float ActionButton(Transform parent, RosterAction action, DropContext context)
        {
            RosterPlayer player = context.Player;
            var spec = new ButtonSpec(action.Label, () => _presenter.Run(player, action), false, _presenter.ConfirmKeyOf(player, action));
            GameObject node = ButtonNode(parent, spec, context);
            if (context.Caption != null) KitParts.OnHover(node, () => context.Caption.text = $"{action.Label}: {RichName.Colored(RichName.Plain(action.Help), Palette.Dim)}");
            return LayoutWidth(node);
        }

        private float Button(Transform parent, ButtonSpec spec, DropContext context) =>
            LayoutWidth(ButtonNode(parent, spec, context));

        private GameObject ButtonNode(Transform parent, ButtonSpec spec, DropContext context) =>
            context.Icons ? _kit.Buttons.Icon(parent, spec, _icons.For(spec.Label)) : _kit.Buttons.Row(parent, spec);

        private float Label(Transform parent, string category)
        {
            return _w.Fitted(parent, category.ToUpperInvariant(), (TextStyle.SmallDim.Strong(), Sizes.CompactButton)).GetComponent<LayoutElement>().preferredWidth;
        }

        private TextMeshProUGUI Caption(Transform box, bool icons)
        {
            TextMeshProUGUI caption = _w.Text(box, icons ? IconHint : WordHint, TextStyle.SmallDim.Rich());
            KitParts.Size(caption.gameObject, 0f, CaptionHeight);
            return caption;
        }

        // The kit's one heading, folding its section; a faction's section shows the game's emblem, or the faction's color before the game has one.
        private void SectionHeader(Transform list, RosterSection section)
        {
            string text = $"{section.Name} ({section.Players.Count}, {Count(section, p => p.IsAlive)} alive)";
            var spec = new HeadingSpec(text, () => _presenter.ToggleFold(section.Name), !_presenter.IsFolded(section.Name));
            IconSpec? icon = section.Faction.HasValue ? _kit.Sprites.MarkOf(section.Faction.Value) : null;
            _kit.Lists.Heading(list, spec, icon);
        }

        private static float LayoutWidth(GameObject node) => node.GetComponent<LayoutElement>().preferredWidth;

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
