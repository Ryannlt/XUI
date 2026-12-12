using UnityEngine;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View
{
    // A layout whose search and filters sit on the same bar as the tab's sections, so a tab never spends two bars on them (Ryan, 2026-12-12).
    public interface IBarView : ILayoutView
    {
        // Called before Build, with the sections already on the bar.
        void BuildBar(Transform bar, PanelPage page);
    }
}
