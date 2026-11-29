using System.Collections.Generic;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel
{
    // One feature's tabs, built for one player, since pages are private and differ by rank.
    public interface IPageSource
    {
        List<PanelPage> For(int playerId);
    }

    public static class PanelPages
    {
        public static PanelPage Denied(string module, string tab, string icon, int order) =>
            new() { Module = module, Tab = tab, Icon = icon, Order = order, Denied = true };

        // A page's tab and texts with no groups or players, to fill with what one player may see.
        public static PanelPage Header(PanelPage page) => new()
        {
            Module = page.Module, Tab = page.Tab, Icon = page.Icon, Order = page.Order, Page = page.Page,
            PageIndex = page.PageIndex, PageCount = page.PageCount, Empty = page.Empty, Staged = page.Staged,
        };
    }
}
