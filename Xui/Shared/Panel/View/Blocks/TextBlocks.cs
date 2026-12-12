using System;
using UnityEngine;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View.Blocks
{
    // The blocks that only say something: a heading, a note in a tone, the tab's status with one action, and facts.
    public sealed class TextBlocks
    {
        public IBlockBuilder Heading { get; } = new Simple(BlockTypes.Heading, (ctx, parent, block) =>
        {
            ctx.GapAbove(parent);
            ctx.Kit.Lists.Heading(parent, new HeadingSpec(block.Text));
        });

        public IBlockBuilder Note { get; } = new Simple(BlockTypes.Note, (ctx, parent, block) =>
            ctx.Kit.Frames.Note(Placed(ctx, parent, "Note"), block.Text, BlockContext.StyleOf(block.Tone, TextStyle.Body)));

        public IBlockBuilder Status { get; } = new Simple(BlockTypes.Status, (ctx, parent, block) =>
        {
            PanelAction action = block.Actions.Count > 0 ? block.Actions[0] : null;
            ButtonSpec? spec = action != null ? ctx.ButtonOf(action) : null;
            ctx.Kit.Frames.Status(parent, block.Text, spec);
        });

        public IBlockBuilder Facts { get; } = new Simple(BlockTypes.Facts, (ctx, parent, block) =>
            ctx.Kit.Frames.Facts(Placed(ctx, parent, "Facts"), block.Items.ConvertAll(fact => (fact.Label, fact.Text))));

        // Words in a padded container take its padding; words straight on the screen get an inset of their own.
        internal static Transform Placed(BlockContext ctx, Transform parent, string name) =>
            KitParts.IsPadded(parent) ? parent : ctx.Kit.Frames.Inset(parent, name);

        private sealed class Simple : IBlockBuilder
        {
            private readonly Action<BlockContext, Transform, PanelBlock> _build;

            public Simple(string type, Action<BlockContext, Transform, PanelBlock> build)
            {
                Type = type;
                _build = build;
            }

            public string Type { get; }

            public void Build(BlockContext ctx, Transform parent, PanelBlock block) => _build(ctx, parent, block);
        }
    }
}
