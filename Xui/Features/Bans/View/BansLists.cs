using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Bans.Client;
using Xui.Shared.Panel.View;

namespace Xui.Features.Bans.View
{
    // The list half of the Bans tab: each mode's chips, header and rows, cut to the columns marked Narrow while the side column is open.
    public sealed class BansLists
    {
        private const float ChipsHeight = 40f;
        private const float ChipHeight = 26f;
        private const float HeaderHeight = 30f;
        private const float Grow = 0f;
        private const float Wide = 220f;
        private const float NarrowWide = 150f;
        private const float By = 100f;
        private const float When = 110f;
        private const float Ends = 130f;
        private const float Where = 100f;
        private const float Kind = 80f;
        private const float Action = 140f;
        private const int EmptyPad = 24;

        private static readonly Column[] BanColumns =
        {
            new("Player", Grow, true, true), new("Reason", Wide, true), new("By", By), new("Banned", When), new("Ends", Ends, true), new("Where", Where),
        };
        private static readonly Column[] MuteColumns =
        {
            new("Player", Grow, true, true), new("Mutes", Kind, true), new("Reason", Wide), new("By", By), new("Muted", When), new("Ends", Ends, true),
        };
        private static readonly Column[] WarningColumns =
        {
            new("Player", Grow, true, true), new("Active", Kind, true), new("Last reason", Wide, true), new("Last by", By), new("Last", When),
        };
        private static readonly Column[] RecordColumns =
        {
            new("When", When, true), new("Admin", By), new("Action", Action, true), new("Player", Grow, true, true), new("Detail", Wide),
        };

        private readonly BansCells _cells;
        private readonly Widgets _w;
        private readonly BansPresenter _presenter;
        private Column[] _columns = Array.Empty<Column>();
        private bool _narrow;

        public BansLists(BansCells cells, BansPresenter presenter)
        {
            _cells = cells;
            _w = cells.W;
            _presenter = presenter;
        }

        private DateTime Now => _presenter.Now;

        public ScrollRect Build(Transform column, bool narrow)
        {
            _narrow = narrow;
            switch (_presenter.Mode)
            {
                case BansMode.Bans: return Bans(column);
                case BansMode.Mutes: return Mutes(column);
                case BansMode.Warnings: return Warnings(column);
                default: return Record(column);
            }
        }

        private ScrollRect Bans(Transform column)
        {
            List<(BanRow Row, int Index)> shown = _presenter.Shown(BanRowKind.Ban);
            var chips = new List<ButtonSpec>
            {
                new("XUI bans", () => _presenter.ToggleChip(BansChip.Xui), _presenter.Has(BansChip.Xui)),
                new("Game ban list", () => _presenter.ToggleChip(BansChip.GameList), _presenter.Has(BansChip.GameList)),
                new("Ended in the last 30 days", () => _presenter.ToggleChip(BansChip.Ended), _presenter.Has(BansChip.Ended)),
            };
            ChipRow(column, chips, $"{shown.Count} shown");
            Transform list = List(column, BanColumns, out ScrollRect scroll);
            if (shown.Count == 0) Empty(list, _presenter.Search.Length > 0 ? "No ban matches. Clear the search or turn on the chips above." : "No one is banned. New bans a player, or use rc admin ban.");
            foreach ((BanRow row, int index) in shown)
            {
                string reason = row.Kind == BanRowKind.GameList ? "No reason in the game's list" : row.Reason;
                Draw(list, new ListRow(BansPresenter.KeyOf(row), !row.IsActive, row.Name, reason, Or(row.By), BansTime.Ago(Now, row.At), BansTime.Ends(Now, row), WhereOf(row)));
            }
            return scroll;
        }

        private ScrollRect Mutes(Transform column)
        {
            List<(BanRow Row, int Index)> shown = _presenter.Shown(BanRowKind.Mute);
            Transform list = List(column, MuteColumns, out ScrollRect scroll);
            if (shown.Count == 0) Empty(list, "No one is muted. New mutes a player's chat, voice or both, for a while or for good.");
            foreach ((BanRow row, int index) in shown)
            {
                Draw(list, new ListRow(BansPresenter.KeyOf(row), !row.IsActive, row.Name, Title(row.Scope), row.Reason, row.By, BansTime.Ago(Now, row.At), BansTime.Ends(Now, row)));
            }
            return scroll;
        }

        private ScrollRect Warnings(Transform column)
        {
            Ladder(column);
            List<WarningGroup> groups = _presenter.WarningGroups();
            Transform list = List(column, WarningColumns, out ScrollRect scroll);
            if (groups.Count == 0) Empty(list, "No warnings. New warns a player with a reason they see.");
            foreach (WarningGroup group in groups)
            {
                Draw(list, new ListRow(BansPresenter.WarningsKey + group.BackendId, group.Active == 0, group.Name, group.Active.ToString(), group.Last.Reason, group.Last.By, BansTime.Ago(Now, group.Last.At)));
            }
            return scroll;
        }

        private ScrollRect Record(Transform column)
        {
            List<(RecordRow Row, int Index)> shown = _presenter.ShownRecord();
            var chips = new List<ButtonSpec>();
            foreach (RecordCategory category in (RecordCategory[])Enum.GetValues(typeof(RecordCategory))) chips.Add(new ButtonSpec(category.ToString(), () => _presenter.ToggleCategory(category), _presenter.Has(category)));
            ChipRow(column, chips, $"{shown.Count} of {_presenter.Data.Record.Count}, kept 90 days");
            Transform list = List(column, RecordColumns, out ScrollRect scroll);
            if (shown.Count == 0) Empty(list, "Nothing matches. Clear the search or turn on the chips above.");
            foreach ((RecordRow row, int index) in shown) Draw(list, new ListRow(BansPresenter.KeyOf(row), false, BansTime.Ago(Now, row.At), row.Actor, row.Action, row.Name, Or(row.Detail)));
            return scroll;
        }

        private void Ladder(Transform column)
        {
            BansRulesData rules = _presenter.Data.Rules;
            GameObject strip = _cells.Line(column, "Ladder", ChipsHeight);
            _w.Edge(strip.transform, Palette.Line, Side.Bottom);
            string kick = rules.KickAt > 0 ? $"{rules.KickAt} warnings kick" : "No automatic kick";
            string ban = rules.BanAt > 0 ? $"{rules.BanAt} ban for {LengthText(rules.LadderBan)}" : "no automatic ban";
            _cells.Cell(strip.transform, new CellSpec($"{kick}, {ban}. Warnings last {rules.WarningDays} days.", Grow), TextStyle.SmallDim);
        }

        private void ChipRow(Transform column, List<ButtonSpec> chips, string count)
        {
            GameObject row = _cells.Line(column, "Chips", ChipsHeight);
            _w.Edge(row.transform, Palette.Line, Side.Bottom);
            foreach (ButtonSpec chip in chips) _w.Chip(row.transform, chip, ChipHeight);
            _cells.Cell(row.transform, new CellSpec(count, Grow), TextStyle.SmallDim.Aligned(TextAlignmentOptions.MidlineRight));
        }

        // The header and a scrolling list under it, whose rows follow these columns.
        private Transform List(Transform column, Column[] columns, out ScrollRect scroll)
        {
            _columns = columns;
            GameObject header = _cells.Line(column, "Header", HeaderHeight);
            _w.Edge(header.transform, Palette.Line, Side.Bottom);
            foreach (Column c in columns)
            {
                if (Shows(c)) _cells.Cell(header.transform, new CellSpec(c.Label.ToUpperInvariant(), WidthOf(c)), TextStyle.SmallDim);
            }
            GameObject area = _w.Node("Scroll", column);
            Widgets.Size(area, 0f, 0f).flexibleHeight = 1f;
            scroll = _w.Scroll(area, 0f);
            _w.Column(scroll.content.gameObject, 0f);
            return scroll.content;
        }

        private void Draw(Transform list, ListRow row)
        {
            GameObject line = _cells.Line(list, "Row", Sizes.Row);
            _w.Clickable(line, _presenter.Picked == row.Key ? Palette.AccentFill : Color.clear, () => _presenter.Pick(row.Key));
            for (int i = 0; i < _columns.Length && i < row.Texts.Length; i++)
            {
                Column c = _columns[i];
                if (!Shows(c)) continue;

                var cell = new CellSpec(row.Texts[i], WidthOf(c));
                if (c.IsName) _cells.Name(line.transform, cell);
                else _cells.Cell(line.transform, cell, row.Past ? TextStyle.SmallDim : TextStyle.Small);
            }
        }

        private bool Shows(Column column) => !_narrow || column.Narrow;

        private float WidthOf(Column column) => _narrow ? Math.Min(column.Width, NarrowWide) : column.Width;

        // The mockup's empty state sits in from the edges: the row inset sideways, more above and below.
        private void Empty(Transform list, string text)
        {
            GameObject box = _w.Node("Empty", list);
            _w.Column(box, 0f, new RectOffset(BansCells.Inset, BansCells.Inset, EmptyPad, EmptyPad));
            _cells.Note(box.transform, text, TextStyle.SmallDim);
        }

        private static string WhereOf(BanRow row) => row.Kind == BanRowKind.GameList ? "Game list" : row.InGameList ? "XUI + game" : "XUI";

        private static string Or(string text) => string.IsNullOrEmpty(text) ? "-" : text;

        private static string Title(string word) => word.Length == 0 ? word : char.ToUpperInvariant(word[0]) + word.Substring(1);

        private static string LengthText(string word) => SanctionLength.TryParse(word, out TimeSpan length) ? SanctionLength.Text(length).ToLowerInvariant() : word;

        private readonly struct Column
        {
            public Column(string label, float width, bool narrow = false, bool isName = false)
            {
                Label = label;
                Width = width;
                Narrow = narrow;
                IsName = isName;
            }

            public string Label { get; }
            public float Width { get; }

            // Still shown while the side column is open.
            public bool Narrow { get; }

            // Drawn as a player's name, the regiment tag in Gold.
            public bool IsName { get; }
        }

        private readonly struct ListRow
        {
            public ListRow(string key, bool past, params string[] texts)
            {
                Key = key;
                Past = past;
                Texts = texts;
            }

            public string Key { get; }

            // Ended or expired, drawn Dim.
            public bool Past { get; }

            // One text per column, in the columns' order.
            public string[] Texts { get; }
        }
    }
}
