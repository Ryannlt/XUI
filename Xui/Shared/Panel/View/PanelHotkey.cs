using Holdfast.Modding;
using UnityEngine;
using Xui.Shared.Panel.Pad;

namespace Xui.Shared.Panel.View
{
    // Read through the game's input gates, so typing in chat or the console never toggles the panel.
    // A pad opens it by holding d-pad down, since L3 + R3 is the game's P menu and every pad button does something on a tap.
    // The hold only opens; with the panel up, d-pad down moves the selection and the back button closes it.
    public sealed class PanelHotkey
    {
        public const float HoldSeconds = 0.5f;

        private static readonly GamepadBinding PadHold = GamepadBinding.For(GamepadElement.DPadDown);

        // A single binding, not a set: a set with no pad half makes the game log that the key can't be used on a controller.
        private static readonly InputBinding Key = KeyboardMouseBinding.ForKey(KeyCode.F5);

        private readonly IClientModQueries _queries;
        private readonly HoldTrigger _hold = new(HoldSeconds);

        public PanelHotkey(IClientModQueries queries)
        {
            _queries = queries;
        }

        public bool KeyPressedThisFrame() =>
            _queries != null && _queries.TryGetInputBindingState(Key, out QueryInputState state, PadReader.Gates) && state.PressedThisFrame;

        public bool PadHeldLongEnough()
        {
            bool held = _queries != null && _queries.TryGetInputBindingState(PadHold, out QueryInputState state, PadReader.Gates) && state.IsHeld;
            return _hold.Fires(held, Time.unscaledTime);
        }
    }
}
