using System;
using System.Collections.Generic;
using XUIExample.Shared.Panel.Join;
using XUIExample.Shared.Panel.Protocol;
using XUIExample.Shared.Players;

namespace XUIExample.Features.Showcase
{
    // A tab of its own with one section per page: every block, option and list row XUI draws, each doing something you can see.
    // Delete this folder, and its lines in XUIExampleMod, when your mod needs no tab.
    public sealed class ShowcaseFeature
    {
        private readonly BlocksPage _blocks;
        private readonly OptionsPage _options;
        private readonly ListsPage _lists;
        private readonly StagedPage _staged;

        public ShowcaseFeature(ModuleLink xui, PlayerBook players)
        {
            _blocks = new BlocksPage(xui);
            _options = new OptionsPage(xui, players);
            _lists = new ListsPage(xui);
            _staged = new StagedPage(xui);
            xui.Tab(Pages);
        }

        // Built for one player each time, so a page never holds what that player may not see. No pages hides the tab.
        private List<PanelPage> Pages(PlayerRights rights) =>
            rights.IsAdmin ? new List<PanelPage> { _blocks.Build(), _options.Build(), _lists.Build(), _staged.Build() } : new List<PanelPage>();

        // The tab's buttons run commands like any other, declared with no row in the Commands tab. AdminsOnly also keeps them out of the Groups tab.
        public static ModuleCommand ForTab(ModuleLink xui, string name, Action<CommandCall> run) => xui.Command(name, name, run).For(ModuleAccess.AdminsOnly).OnlyInTab();
    }
}
