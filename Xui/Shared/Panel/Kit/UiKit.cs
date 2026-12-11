using System;
using Xui.Shared.Panel.Client;

namespace Xui.Shared.Panel.Kit
{
    // The one surface every tab view and the block renderer draw through, so each element is built one way everywhere.
    // A new element is a method on its family and a spec; a new family is a class and a property here (memory xui-ui-kit).
    // Views arrange with the Parts primitives (nodes, rows, columns, plain text) and take every control from a family.
    public sealed class UiKit : IDisposable
    {
        public UiKit(KitParts parts, Popup popup, PanelPresenter presenter)
        {
            Parts = parts;
            Popup = popup;
            Confirms = new ConfirmButtons(presenter);
            Buttons = new Buttons(parts, Confirms);
            Choices = new Choices(parts, popup);
            Fields = new Fields(parts);
            Numbers = new Numbers(parts, Fields);
            Lists = new Lists(parts);
            Tables = new Tables(parts);
            Frames = new Frames(parts, Buttons, Choices);
            Pickers = new Pickers(parts, Fields, Buttons);
        }

        public KitParts Parts { get; }
        public Popup Popup { get; }
        public ConfirmButtons Confirms { get; }
        public Buttons Buttons { get; }
        public Choices Choices { get; }
        public Fields Fields { get; }
        public Numbers Numbers { get; }
        public Lists Lists { get; }
        public Tables Tables { get; }
        public Frames Frames { get; }
        public Pickers Pickers { get; }

        // The game's sprites, set once the window knows its host; null answers until then.
        public GameSprites Sprites { get; set; } = new(null, null);

        public void Dispose()
        {
            Confirms.Dispose();
            Pickers.Dispose();
        }
    }
}
