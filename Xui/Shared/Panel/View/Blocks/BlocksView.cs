using System.Collections.Generic;
using UnityEngine;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View.Blocks
{
    // One block type's builder; there is one per type, picked by the block's type name (Factory Method), and a new block type is one more builder.
    public interface IBlockBuilder
    {
        string Type { get; }

        void Build(BlockContext ctx, Transform parent, PanelBlock block);
    }

    // A module's blocks page (layout "blocks", protocol v2), drawn from the kit's elements so it looks and works like XUI's own tabs.
    // The module keeps every rule: a press sends its run text and the module answers with the page again.
    // Only a table's filter text, its folded sections and the scroll stay on the client.
    public sealed class BlocksView : ILayoutView
    {
        private readonly Dictionary<string, IBlockBuilder> _builders = new();
        private readonly BlockContext _ctx;

        public BlocksView(UiKit kit, PanelPresenter presenter, PageView entries)
        {
            _ctx = new BlockContext(kit, presenter, this) { Entries = entries };
            var text = new TextBlocks();
            foreach (IBlockBuilder builder in new IBlockBuilder[] { new BarBlock(), new ColumnsBlock(), new EntriesBlock(), new TableBlock(), text.Heading, text.Note, text.Status, text.Facts, new FormBlock(), new ApplyBlock(), new SwatchesBlock() })
            {
                _builders[builder.Type] = builder;
            }
        }

        public void Build(Transform body, PanelPage page)
        {
            _ctx.Page = page;
            _ctx.Scrolls.Begin($"{page.Module}|{page.Tab}|{page.PageIndex}");
            Transform screen = _ctx.Kit.Frames.Screen(body, "Blocks");
            BuildAll(screen, page.Blocks);
            _ctx.Scrolls.Restore();
        }

        // A block type this XUI doesn't know is skipped, so a page from a newer revision still draws everything else.
        public void BuildAll(Transform parent, List<PanelBlock> blocks)
        {
            foreach (PanelBlock block in blocks)
            {
                if (_builders.TryGetValue(block.Type, out IBlockBuilder builder)) builder.Build(_ctx, parent, block);
            }
        }
    }

    // What every builder works with: the kit, the page, the way back to the module, and the state kept on the client.
    public sealed class BlockContext
    {
        private readonly PanelPresenter _presenter;

        public BlockContext(UiKit kit, PanelPresenter presenter, BlocksView view)
        {
            Kit = kit;
            _presenter = presenter;
            View = view;
        }

        public UiKit Kit { get; }
        public BlocksView View { get; }
        public PanelPage Page { get; set; }
        public PageView Entries { get; set; }
        public ScrollMemory Scrolls { get; } = new();

        // A table's filter text by table id, and a section's fold by table id and section name, each scoped to its page (Scoped).
        public Dictionary<string, string> Filters { get; } = new();
        public Dictionary<string, bool> Folds { get; } = new();

        public void Run(string run, string value = "")
        {
            string text = RunText.Fill(run, value);
            if (text.Length > 0) _presenter.RunAction(new PanelAction { Text = text });
        }

        public void Redraw() => _presenter.Refresh();

        // A heading after other blocks in a column starts a new group, so it gets the group's room above it.
        public void GapAbove(Transform parent)
        {
            if (parent.childCount == 0) return;

            KitParts.Size(Kit.Parts.Node("Gap", parent), 0f, Sizes.Group - Sizes.Gap);
        }

        // A table id within this page, so two modules' tables of the same id never share a filter or a fold.
        public string Scoped(string id) => $"{Page.Module}|{Page.Tab}|{Page.PageIndex}|{id}";

        public static TextStyle StyleOf(string tone, TextStyle style) => tone switch
        {
            "dim" => style.Colored(Palette.Dim),
            "ok" => style.Colored(Palette.Ok),
            "refused" => style.Colored(Palette.Refused),
            "staged" => style.Colored(Palette.Gold),
            _ => style,
        };

        // A block item's or a row action's button; a run that asks twice is keyed by its run text.
        public ButtonSpec ButtonOf(PanelBlock item, bool on) => new(item.Label, () => Run(item.Run), on, ConfirmKeyOf(item.Confirm, item.Run));

        public ButtonSpec ButtonOf(PanelAction action) => new(action.Label, () => Run(action.Text), false, ConfirmKeyOf(action.Confirm, action.Text));

        public static string ConfirmKeyOf(bool confirm, string run) => confirm ? run : string.Empty;
    }
}
