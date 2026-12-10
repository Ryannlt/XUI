using System;
using Xui.Shared.Panel.Kit;

namespace Xui.Shared.Panel.Pad
{
    public enum BackAction
    {
        CloseKeyboard,
        ClosePopup,
        LeaveColumn,
        CloseGroup,
        ClosePanel,
    }

    [Flags]
    public enum OpenLayers
    {
        None = 0,
        Keyboard = 1,
        Popup = 2,
        LaterColumn = 4,
        Group = 8,
    }

    // The back button undoes the nearest layer first: from deep in an open group it folds the group in one press (Ryan, 2026-12-07), and only then closes the panel.
    public static class BackStep
    {
        public static BackAction Decide(OpenLayers open)
        {
            if ((open & OpenLayers.Keyboard) != 0) return BackAction.CloseKeyboard;
            if ((open & OpenLayers.Popup) != 0) return BackAction.ClosePopup;
            if ((open & OpenLayers.LaterColumn) != 0) return BackAction.LeaveColumn;
            return (open & OpenLayers.Group) != 0 ? BackAction.CloseGroup : BackAction.ClosePanel;
        }
    }
}
