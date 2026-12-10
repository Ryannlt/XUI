using System;
using System.Collections.Generic;
using UnityEngine;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View.Blocks
{
    // A table: a header from its columns, then sections that fold, each with rows of cells and the row's buttons.
    // In a column it draws in place; at the top level it scrolls on its own.
    // A search block with this table's id filters its rows by their words, on the client.
    public sealed class TableBlock : IBlockBuilder
    {
        public string Type => BlockTypes.Table;

        public void Build(BlockContext ctx, Transform parent, PanelBlock block)
        {
            GameObject header = ctx.Kit.Tables.Header(parent);
            foreach (PanelBlock column in block.Columns) ctx.Kit.Tables.HeaderCell(header.transform, column.Label, SizeOf(column));
            Transform rows = KitParts.IsPadded(parent) ? parent : ctx.Scrolls.Keep(block.Id.Length > 0 ? block.Id : $"{BlockTypes.Table}{parent.childCount}", ctx.Kit.Frames.List(parent)).content;
            string filter = ctx.Filters.TryGetValue(ctx.Scoped(block.Id), out string text) ? text : string.Empty;
            foreach (PanelBlock section in block.Items) Section(ctx, rows, (block, section, filter));
        }

        private static void Section(BlockContext ctx, Transform rows, (PanelBlock Table, PanelBlock Section, string Filter) at)
        {
            List<PanelBlock> shown = at.Filter.Length == 0 ? at.Section.Items : at.Section.Items.FindAll(row => Matches(row, at.Filter));
            if (at.Filter.Length > 0 && shown.Count == 0) return;

            bool open = Open(ctx, at.Table.Id, at.Section) || at.Filter.Length > 0;
            if (at.Section.Label.Length > 0) Heading(ctx, rows, (at.Table.Id, at.Section, open));
            if (!open) return;

            foreach (PanelBlock row in shown) Row(ctx, rows, (at.Table, row));
        }

        private static bool Open(BlockContext ctx, string table, PanelBlock section) =>
            !(ctx.Folds.TryGetValue(FoldKey(ctx, table, section), out bool folded) ? folded : section.Folded);

        private static string FoldKey(BlockContext ctx, string table, PanelBlock section) => $"{ctx.Scoped(table)}|{section.Label}";

        private static void Heading(BlockContext ctx, Transform rows, (string Table, PanelBlock Section, bool Open) at)
        {
            string key = FoldKey(ctx, at.Table, at.Section);
            void Fold()
            {
                ctx.Folds[key] = at.Open;
                ctx.Redraw();
            }
            IconSpec? icon = RichName.TryParseHex(at.Section.Swatch, out Color color) ? new IconSpec(null, string.Empty, color) : null;
            ctx.Kit.Lists.Heading(rows, new HeadingSpec(at.Section.Label, Fold, at.Open), icon);
        }

        private static void Row(BlockContext ctx, Transform rows, (PanelBlock Table, PanelBlock Row) at)
        {
            GameObject line = ctx.Kit.Tables.Line(rows, Sizes.Row);
            for (int i = 0; i < at.Row.Items.Count; i++) Cell(ctx, line.transform, (at.Row.Items[i], ColumnAt(at.Table, i)));
            if (at.Row.Actions.Count == 0) return;

            Transform area = ctx.Kit.Tables.Actions(line.transform, 0f);
            foreach (PanelAction action in at.Row.Actions) ctx.Kit.Buttons.Row(area, ctx.ButtonOf(action));
        }

        // A cell takes its column's width or weight; a row with more cells than columns shares out the rest.
        private static void Cell(BlockContext ctx, Transform line, (PanelBlock Cell, PanelBlock Column) at)
        {
            (float width, float weight) = SizeOf(at.Column);
            var spec = new CellSpec(at.Cell.Text, width, BlockContext.StyleOf(at.Cell.Tone, TextStyle.Small), weight);
            if (at.Cell.Tagged) ctx.Kit.Tables.Name(line, spec);
            else ctx.Kit.Tables.Cell(line, spec);
        }

        // The header and every row size a column the same way, so a weighted column's label sits over its cells.
        private static (float Width, float Weight) SizeOf(PanelBlock column) =>
            column == null ? (0f, 1f) : ((float)column.Width, column.Weight > 0 ? (float)column.Weight : 1f);

        private static PanelBlock ColumnAt(PanelBlock table, int index) => index < table.Columns.Count ? table.Columns[index] : null;

        private static bool Matches(PanelBlock row, string filter) =>
            row.Items.Exists(cell => cell.Text.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0);
    }
}
