using System;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.Kit
{
    // What a dropdown's face reads: the picked choice's label, Dim while that is the default (empty) row; a value no choice knows shows as it is; nothing at all reads the request's empty label in Dim.
    // Every dropdown on every tab reads its face here, so an empty value never shows blank on one tab and raw on another.
    public static class DropdownText
    {
        public const string PickOne = "Pick one";

        public static (string Label, bool IsDefault) Of(PopupRequest request)
        {
            string current = request.Current ?? string.Empty;
            PanelChoice match = request.Choices.Find(c => string.Equals(c.Value, current, StringComparison.OrdinalIgnoreCase));
            if (match != null) return (match.Label.Length > 0 ? match.Label : match.Value, current.Length == 0);
            return current.Length == 0 ? (request.EmptyLabel, true) : (current, false);
        }
    }
}
