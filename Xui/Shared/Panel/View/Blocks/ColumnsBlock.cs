using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View.Blocks
{
    // Scrolling columns side by side, filling the height under the bars; each holds blocks and keeps its scroll by its place.
    public sealed class ColumnsBlock : IBlockBuilder
    {
        public string Type => BlockTypes.Columns;

        public void Build(BlockContext ctx, Transform parent, PanelBlock block)
        {
            Transform split = ctx.Kit.Frames.Split(parent);
            for (int i = 0; i < block.Items.Count; i++)
            {
                PanelBlock column = block.Items[i];
                string name = BlockTypes.Column + i.ToString(CultureInfo.InvariantCulture);
                ScrollRect scroll = ctx.Scrolls.Keep(name, ctx.Kit.Frames.Column(split, new ColumnSpec(name, (float)column.Width, column.Rail)));
                ctx.View.BuildAll(scroll.content, column.Items);
            }
        }
    }

    // Today's list, options and help, drawn from the page's groups, filling the room under the bars.
    public sealed class EntriesBlock : IBlockBuilder
    {
        public string Type => BlockTypes.Entries;

        public void Build(BlockContext ctx, Transform parent, PanelBlock block) => ctx.Entries.Build(ctx.Kit.Frames.Split(parent), ctx.Page);
    }
}
