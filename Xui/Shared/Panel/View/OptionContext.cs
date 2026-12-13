using UnityEngine;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View
{
    public readonly struct OptionContext
    {
        public OptionContext(Transform control, PanelPage page, PanelEntry entry, PanelOption option)
        {
            Control = control;
            Page = page;
            Entry = entry;
            Option = option;
        }

        public Transform Control { get; }

        public OptionContext With(Transform control) => new(control, Page, Entry, Option);
        public PanelPage Page { get; }
        public PanelEntry Entry { get; }
        public PanelOption Option { get; }
    }
}
