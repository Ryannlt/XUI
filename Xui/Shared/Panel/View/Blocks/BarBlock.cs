using System.Collections.Generic;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;
using UnityEngine;

namespace Xui.Shared.Panel.View.Blocks
{
    // A bar across the tab: segments, chips, a search, a dropdown, buttons, words and a spacer, left to right.
    // A bar holding segments is the tab's mode bar, for L2 and R2 to find (phase 13).
    public sealed class BarBlock : IBlockBuilder
    {
        public string Type => BlockTypes.Bar;

        public void Build(BlockContext ctx, Transform parent, PanelBlock block)
        {
            bool modes = block.Items.Exists(i => i.Type == BlockTypes.Segments);
            Transform bar = KitParts.IsPadded(parent) ? ctx.Kit.Frames.ButtonRow(parent) : ctx.Kit.Frames.Bar(parent, modes ? KitNames.ModeBar : "Bar");
            foreach (PanelBlock item in block.Items) Item(ctx, bar, item);
        }

        private static void Item(BlockContext ctx, Transform bar, PanelBlock item)
        {
            switch (item.Type)
            {
                case BlockTypes.Segments: ctx.Kit.Choices.Segments(bar, Specs(ctx, item.Items)); break;
                case BlockTypes.Chips: Specs(ctx, item.Items).ForEach(spec => ctx.Kit.Choices.Chip(bar, spec)); break;
                case BlockTypes.Search: Search(ctx, bar, item); break;
                case BlockTypes.Dropdown: Dropdown(ctx, bar, item); break;
                case BlockTypes.Button: ctx.Kit.Buttons.Press(bar, ctx.ButtonOf(item, item.Primary)); break;
                case BlockTypes.Text: ctx.Kit.Parts.Text(bar, item.Text, BlockContext.StyleOf(item.Tone, TextStyle.Small)); break;
                case BlockTypes.Spacer: ctx.Kit.Frames.Spacer(bar); break;
            }
        }

        // An item's On marks the segment or chip that is on.
        private static List<ButtonSpec> Specs(BlockContext ctx, List<PanelBlock> items) =>
            items.ConvertAll(i => ctx.ButtonOf(i, i.On));

        // With an id the search filters that table on the client; with a run it sends the text to the module.
        private static void Search(BlockContext ctx, Transform bar, PanelBlock item)
        {
            string current = item.Id.Length > 0 && ctx.Filters.TryGetValue(ctx.Scoped(item.Id), out string kept) ? kept : item.Current;
            ctx.Kit.Fields.Search(bar, new FieldSpec(current, item.Placeholder, (float)item.Width), text =>
            {
                if (item.Id.Length > 0) Filter(ctx, item.Id, text);
                else ctx.Run(item.Run, text);
            });
        }

        private static void Filter(BlockContext ctx, string table, string text)
        {
            string filter = (text ?? string.Empty).Trim();
            string key = ctx.Scoped(table);
            if (ctx.Filters.TryGetValue(key, out string kept) ? kept == filter : filter.Length == 0) return;

            ctx.Filters[key] = filter;
            ctx.Redraw();
        }

        private static void Dropdown(BlockContext ctx, Transform bar, PanelBlock item)
        {
            var request = new PopupRequest { Choices = item.Choices, Current = item.Current, Width = (float)item.Width, Picked = value => ctx.Run(item.Run, value) };
            if (item.Placeholder.Length > 0) request.EmptyLabel = item.Placeholder;
            ctx.Kit.Choices.Dropdown(bar, request);
        }
    }
}
