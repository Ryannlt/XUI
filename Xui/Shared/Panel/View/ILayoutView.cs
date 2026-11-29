using UnityEngine;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View
{
    // A page drawn its own way instead of as list and option columns, picked by the page's layout name.
    public interface ILayoutView
    {
        void Build(Transform body, PanelPage page);
    }
}
