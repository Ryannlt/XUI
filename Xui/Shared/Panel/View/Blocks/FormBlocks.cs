using System.Collections.Generic;
using UnityEngine;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View.Blocks
{
    // A form (2.1): the page entry whose label is the block's id, drawn as option rows under an optional heading.
    // The entry stays in the page's groups, so its typed values, staging and Apply work as on a list page.
    public sealed class FormBlock : IBlockBuilder
    {
        public string Type => BlockTypes.Form;

        public void Build(BlockContext ctx, Transform parent, PanelBlock block)
        {
            PanelEntry entry = EntryOf(ctx.Page, block.Id);
            if (entry == null) return;

            if (block.Label.Length > 0)
            {
                ctx.GapAbove(parent);
                ctx.Kit.Lists.Heading(parent, new HeadingSpec(block.Label));
            }
            ctx.Entries.Form(TextBlocks.Placed(ctx, parent, "Form"), ctx.Page, entry);
        }

        private static PanelEntry EntryOf(PanelPage page, string label)
        {
            foreach (PanelGroup group in page.Groups)
            {
                PanelEntry entry = group.Entries.Find(e => e.Label == label);
                if (entry != null) return entry;
            }
            return null;
        }
    }

    // The staged page's Apply and Revert (2.1), then the block's own actions.
    public sealed class ApplyBlock : IBlockBuilder
    {
        public string Type => BlockTypes.Apply;

        public void Build(BlockContext ctx, Transform parent, PanelBlock block)
        {
            ctx.GapAbove(parent);
            ctx.Entries.ApplyButtons(parent, block.Actions.ConvertAll(ctx.ButtonOf));
        }
    }

    // Named swatches (2.1), three to a line, the one that is on Accent-filled; a press sends the item's run.
    public sealed class SwatchesBlock : IBlockBuilder
    {
        public string Type => BlockTypes.Swatches;

        public void Build(BlockContext ctx, Transform parent, PanelBlock block)
        {
            var colors = new List<(string Name, Color Color)>();
            foreach (PanelBlock item in block.Items) colors.Add((item.Label, RichName.TryParseHex(item.Swatch, out Color color) ? color : Palette.Dim));
            int on = block.Items.FindIndex(i => i.On);
            ctx.Kit.Pickers.ColorChoices(parent, colors, (on, index => ctx.Run(block.Items[index].Run)));
        }
    }
}
