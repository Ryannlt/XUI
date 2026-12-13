using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Players.Client;
using Xui.Shared.Panel.Kit;

namespace Xui.Features.Players.View
{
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
        private const float ButtonGap = 4f;
        private const float LabelGap = 4f;
        private const int DropIndent = 62;
        private const int SplitIndent = 24;
        private const int Pair = 2;
        private const int QuickButtons = 4;
        private const string More = "All commands";
        private const string MoreShort = "More";
        private const string CaptionHint = "Point at a button to see what it does.";

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly RosterPresenter _presenter;
        private readonly ActionIcons _icons;

        public RosterRows(UiKit kit, RosterPresenter presenter)
        {
            _kit = kit;
            _w = kit.Parts;
            _presenter = presenter;
            _icons = new ActionIcons(kit.Parts.Shapes);
        }

        public void Header(Transform parent, bool compact)
        {
            Transform row = _kit.Tables.Header(parent).transform;
            _kit.Tables.Sorter(row, new ButtonSpec("ID", () => _presenter.SetSort(RosterSort.Id)), IdWidth);
            _kit.Tables.Cell(row, new CellSpec(string.Empty, MarkWidth, TextStyle.SmallDim));
            _kit.Tables.Sorter(row, new ButtonSpec("Class", () => _presenter.SetSort(RosterSort.Class)), MarkWidth);
            _kit.Tables.Sorter(row, new ButtonSpec("Name", () => _presenter.SetSort(RosterSort.Name)), 0f);
            if (!compact) _kit.Tables.Cell(row, new CellSpec("State", Scaled(StateWidth), TextStyle.SmallDim));
            KitParts.Size(_w.Node("Actions", row), QuickWidth(compact), Sizes.Row);
        }

        // The quick buttons sit in a fixed area, so State lines up with its header whatever a row's buttons are.
        private static float QuickWidth(bool compact) => compact ? QuickButtons * (Sizes.IconButton + ButtonGap) : Scaled(ListQuickWidth);

        // A width that holds words, given for the smallest text.
        private static float Scaled(float width) => width * Sizes.Small / Sizes.Floor;

        public void Section(LongList list, RosterSection section, bool compact)
        {
            bool named = section.Name.Length > 0;
            if (named) SectionHeader(list.Now(), section);
            if (named && _presenter.IsFolded(section.Name)) return;

            Players(list, section.Players, compact);
        }

        private void Players(LongList list, List<RosterPlayer> players, bool compact)
        {
            foreach (RosterPlayer player in players)
            {
                if (player.PlayerId == _presenter.Picked) Player(list.Now(), player, compact);
                else list.Add(parent => Player(parent, player, compact));
            }
        }

        // A regiment's name is its tag, so it reads Gold as tags do everywhere.
        public void Regiment(LongList list, RosterSection regiment)
        {
            bool open = _presenter.IsOpen(regiment.Name);
            GameObject row = _kit.Tables.Line(list.Now(), Sizes.Row, "Regiment");
            _w.Clickable(row, open ? Palette.RowHover : Color.clear, () => _presenter.ToggleRegiment(regiment.Name));
            _kit.Lists.FoldMark(row.transform, FoldWidth, open);
            string name = $"{RichName.Colored(RichName.Plain(regiment.Name), Palette.Gold)}  {regiment.Players.Count} players";
            _kit.Tables.Cell(row.transform, new CellSpec(name, 0f, TextStyle.Small.Rich()));
            _kit.Tables.Cell(row.transform, new CellSpec($"{Count(regiment, p => p.Side == PlayerSide.Attacking)} attacking", CountWidth, TextStyle.SmallDim));
            _kit.Tables.Cell(row.transform, new CellSpec($"{Count(regiment, p => p.Side == PlayerSide.Defending)} defending", CountWidth, TextStyle.SmallDim));
            _kit.Tables.Cell(row.transform, new CellSpec($"{Count(regiment, p => p.IsAlive)} alive", CountWidth, TextStyle.SmallDim));
            if (!open) return;

            Players(list, regiment.Players, false);
        }

        // A picked row's own buttons give way to its dropdown, which holds them all.
        private void Player(Transform list, RosterPlayer player, bool compact)
        {
            bool picked = player.PlayerId == _presenter.Picked;
            bool open = picked && player.Allowed.Count > 0;
            GameObject row = _kit.Tables.Line(list, Sizes.Row, "Player");
            _kit.Tables.Pickable(row, picked, () => _presenter.Pick(player.PlayerId));
            _kit.Tables.Stripe(row.transform, FactionColors.Of(player.Faction));
            Cells(row.transform, player, compact);
            Transform area = _kit.Tables.Actions(row.transform, QuickWidth(compact));
            if (!open) Quick(area, player, compact);
            else if (_presenter.HasCommands) ButtonNode(area, new ButtonSpec(compact ? MoreShort : More, () => _presenter.OpenCommands(player)), compact);
            if (open) Drop(row, player, compact);
        }

        private void Quick(Transform area, RosterPlayer player, bool compact)
        {
            var context = new DropContext(player, compact, null);
            List<RosterAction> quick = _presenter.ActionsFor(player).FindAll(action => action.Quick);
            for (int i = 0; i < Math.Min(QuickButtons, quick.Count); i++) ActionButton(area, quick[i], context);
        }

        private void Cells(Transform row, RosterPlayer player, bool compact)
        {
            _kit.Tables.Cell(row, new CellSpec(player.PlayerId.ToString(), IdWidth, TextStyle.SmallDim.Aligned(TextAlignmentOptions.Right)));
            _kit.Tables.Badge(row, (player.Platform, Palette.Dim), MarkWidth);
            ClassMark(row, player);
            string tag = player.RegimentTag.Length > 0 ? $"{RichName.Colored(RichName.Plain(player.RegimentTag), Palette.Gold)} " : string.Empty;
            TextStyle style = player.IsAlive ? TextStyle.Small : TextStyle.SmallDim;
            _kit.Tables.Cell(row, new CellSpec($"{tag}{RichName.Plain(player.Name)}", 0f, style.Rich()));
            if (!compact) _kit.Tables.Cell(row, new CellSpec(player.IsAlive ? "Alive" : "Dead", Scaled(StateWidth), TextStyle.SmallDim));
        }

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

        private void Drop(GameObject row, RosterPlayer player, bool compact)
        {
            int indent = compact ? SplitIndent : DropIndent;
            Transform box = _kit.Tables.Drop(row, (indent, FactionColors.Of(player.Faction)));
            TextMeshProUGUI caption = Caption(box);
            var context = new DropContext(player, compact, caption);
            Groups(box, context, Tables.DropInner(compact ? SplitWidth : ListWidth, indent));
            if (_presenter.Writing) _kit.Fields.Text(box, new FieldSpec(string.Empty, $"Message to {player.Name}, Enter sends"), text => _presenter.SendMessage(player, text)).ActivateInputField();
            caption.transform.SetAsLastSibling();
        }

        // Two categories a line with their edges lined up, or one a line when two don't fit.
        private void Groups(Transform box, DropContext context, float inner)
        {
            Transform grid = _w.Node("Groups", box).transform;
            _w.Column(grid.gameObject, Sizes.Gap);
            List<GameObject> blocks = Blocks(grid, context);
            float left = Widest(blocks, 0);
            int columns = left + Sizes.Group + Widest(blocks, 1) <= inner ? Pair : 1;
            Transform line = null;
            for (int i = 0; i < blocks.Count; i++)
            {
                if (i % columns == 0)
                {
                    line = Line(grid);
                    KitParts.Size(blocks[i], left, Sizes.CompactButton);
                }
                blocks[i].transform.SetParent(line, false);
            }
        }

        private Transform Line(Transform grid)
        {
            GameObject line = _w.Node("Line", grid);
            _w.Row(line, Sizes.Group);
            KitParts.Size(line, 0f, Sizes.CompactButton);
            return line.transform;
        }

        private static float Widest(List<GameObject> blocks, int from)
        {
            float widest = 0f;
            for (int i = from; i < blocks.Count; i += Pair) widest = Math.Max(widest, LayoutWidth(blocks[i]));
            return widest;
        }

        // Each category's label with its buttons right after it, as one block.
        private List<GameObject> Blocks(Transform grid, DropContext context)
        {
            List<List<RosterAction>> categories = Categories(_presenter.ActionsFor(context.Player));
            List<GameObject> blocks = categories.ConvertAll(_ => _w.Node("Category", grid));
            for (int i = 0; i < blocks.Count; i++)
            {
                _w.Row(blocks[i], ButtonGap);
                GameObject label = _w.Fitted(blocks[i].transform, categories[i][0].Category, (TextStyle.SmallDim, Sizes.CompactButton)).gameObject;
                float width = LayoutWidth(label) + LabelGap;
                KitParts.Size(label, width, Sizes.CompactButton);
                foreach (RosterAction action in categories[i]) width += ButtonGap + ActionButton(blocks[i].transform, action, context);
                KitParts.Size(blocks[i], width, Sizes.CompactButton);
            }
            return blocks;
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
            var spec = new ButtonSpec(action.Label, () => _presenter.Run(player, action), false, _presenter.ConfirmKeyOf(player, action));
            GameObject node = ButtonNode(parent, spec, context.Icons);
            if (context.Caption != null) KitParts.OnHover(node, () => context.Caption.text = $"{action.Label}: {action.Help}");
            return LayoutWidth(node);
        }

        private GameObject ButtonNode(Transform parent, ButtonSpec spec, bool icons) =>
            icons ? _kit.Buttons.Icon(parent, spec, _icons.For(spec.Label)) : _kit.Buttons.Row(parent, spec);

        private TextMeshProUGUI Caption(Transform box)
        {
            TextMeshProUGUI caption = _w.Text(box, CaptionHint, TextStyle.SmallDim);
            KitParts.Size(caption.gameObject, 0f, Sizes.CompactButton);
            return caption;
        }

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
