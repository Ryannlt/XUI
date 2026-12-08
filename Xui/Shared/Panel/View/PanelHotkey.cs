using Holdfast.Modding;
using UnityEngine;
using Xui.Shared.Panel.Pad;

namespace Xui.Shared.Panel.View
{
    // F5 opens and closes the panel (Ryan, 2026-11-17), read through the game's input gates so typing in chat or the console never toggles it.
    // On a pad, holding d-pad down opens it (Ryan, 2026-12-07): L3 + R3 is the game's P menu, and every pad button does something on a tap.
    // The hold only opens; with the panel up, d-pad down moves the selection and the back button closes it.
    public sealed class PanelHotkey
    {
        private const InputStateFlags Gates =
            InputStateFlags.IncludeWhileMenuOpen | InputStateFlags.IncludeWhileCursorUnlocked | InputStateFlags.IncludeWhileDead |
            InputStateFlags.IncludeWhileSpectating | InputStateFlags.IncludeWhileScoreboardOpen | InputStateFlags.IncludeWhileWheelOpen;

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
            _queries != null && _queries.TryGetInputBindingState(Key, out QueryInputState state, Gates) && state.PressedThisFrame;

        public bool PadHeldLongEnough()
        {
            bool held = _queries != null && _queries.TryGetInputBindingState(PadHold, out QueryInputState state, Gates) && state.IsHeld;
            return _hold.Fires(held, Time.unscaledTime);
        }
    }
}
