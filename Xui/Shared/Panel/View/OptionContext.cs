using UnityEngine;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View
{
    // Where an option's control goes, and what it belongs to.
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

        // The same option, placed in the control slot its row built.
        public OptionContext With(Transform control) => new(control, Page, Entry, Option);
        public PanelPage Page { get; }
        public PanelEntry Entry { get; }
        public PanelOption Option { get; }
    }
}
